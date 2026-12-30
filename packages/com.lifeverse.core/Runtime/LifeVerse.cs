using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace LifeVerseHub
{
    /// <summary>
    /// Cửa vào duy nhất của SDK. Game chỉ gọi SDK qua lớp này.
    /// Mọi hàm gọi từ main thread của Unity, mọi event cũng chạy trên main thread.
    /// Hàm có đuôi Async khi thất bại thì ném <see cref="LifeVerseException"/>. Gọi hàm khác lúc chưa đăng nhập cũng vậy.
    /// </summary>
    public static class LifeVerse
    {
        /// <summary>Phiên bản SDK, gửi kèm mọi sự kiện. Phải trùng với package.json.</summary>
        public const string SdkVersion = "0.1.0";

        /// <summary>Đang ở bước nào của việc đăng nhập.</summary>
        public static SignInState State { get; private set; } = SignInState.NotStarted;

        /// <summary>Tên và player tag của người đang đăng nhập; null khi chưa đăng nhập.</summary>
        public static PlayerInfo Player => session?.Player;

        public static EventService Events { get; } = new EventService();
        public static ProfileService Profile { get; } = new ProfileService();
        public static OwnershipService Ownership { get; } = new OwnershipService();
        public static ItemService Items { get; } = new ItemService();
        public static OtherGameService OtherGames { get; } = new OtherGameService();
        public static FriendService Friends { get; } = new FriendService();
        public static NotificationService Notifications { get; } = new NotificationService();
        public static PanelService Panels { get; } = new PanelService();

        /// <summary>Báo khi <see cref="State"/> đổi, kể cả khi phiên hết hạn hoặc tài khoản bị khóa giữa chừng.</summary>
        public static event Action<SignInState> StateChanged;

        /// <summary>
        /// Gọi một lần khi mở game. SDK đọc cấu hình rồi thử dùng lại phiên đã lưu trên máy.
        /// Trả về true: đã đăng nhập sẵn, vào game luôn. Trả về false: hiện nút đăng nhập.
        /// </summary>
        public static Task<bool> StartAsync(CancellationToken cancel = default)
        {
            if (State != SignInState.NotStarted) return Task.FromResult(State == SignInState.SignedIn);
            var settings = Resources.Load<LifeVerseSettings>("LifeVerseSettings");
            if (settings == null) return Task.FromException<bool>(BadSettings("Không thấy file LifeVerseSettings trong thư mục Resources"));
            if (settings.Contract == null) return Task.FromException<bool>(BadSettings("LifeVerseSettings chưa có file contract"));
            if (settings.Mode != ConnectionMode.Mock) return Task.FromException<bool>(BadSettings("Mode Online chưa viết, chọn Mock"));

            GameContract contract;
            try
            {
                contract = GameContract.Parse(settings.Contract.text,
                    Resources.Load<TextAsset>("LifeVerse/platform").text, Resources.Load<TextAsset>("LifeVerse/character").text);
            }
            catch (Exception e)
            {
                return Task.FromException<bool>(new LifeVerseException(LifeVerseError.NotStarted, $"File contract sai: {e.Message}", e));
            }
            if (contract.GameId != settings.GameId) return Task.FromException<bool>(BadSettings($"Game Id là \"{settings.GameId}\" nhưng contract của \"{contract.GameId}\""));

            Debug.LogWarning("LifeVerse: đang dùng server giả, dữ liệu chỉ nằm trên máy này.");
            LifeVerseRunner.Create();
            string directory = Path.Combine(Application.persistentDataPath, "LifeVerse", "mock");
            return StartAsync(contract, new MockBackend(contract, settings.MockOwnership, directory, GameTime.Now), directory, GameTime.Now, cancel);
        }

        /// <summary>
        /// Mở trình duyệt để người chơi đăng nhập. Xong khi đã đăng nhập và tải được hồ sơ.
        /// Hủy bằng <paramref name="cancel"/> hoặc quá 5 phút thì ném lỗi <see cref="LifeVerseError.Cancelled"/>.
        /// </summary>
        public static async Task SignInAsync(CancellationToken cancel = default)
        {
            if (State == SignInState.NotStarted) throw new LifeVerseException(LifeVerseError.NotStarted, "Phải gọi StartAsync trước");
            if (State == SignInState.SignedIn) return;
            if (State == SignInState.SigningIn) throw new InvalidOperationException("Đang đăng nhập rồi");
            CloseSession();
            SetState(SignInState.SigningIn);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            timeout.CancelAfter(SignInTimeout);
            IBackend current = backend;
            try
            {
                await current.SignInAsync(timeout.Token);
                await OpenSessionAsync();
            }
            catch (OperationCanceledException e)
            {
                if (current == backend) SetState(SignInState.SignedOut);
                throw new LifeVerseException(LifeVerseError.Cancelled, "Đã hủy đăng nhập", e);
            }
            catch (LifeVerseException e)
            {
                if (current == backend) SetState(e.Code == LifeVerseError.AccountSuspended ? SignInState.Suspended : SignInState.SignedOut);
                throw;
            }
        }

        /// <summary>
        /// Đăng xuất. Mọi game LifeVerse trên máy này cũng bị đăng xuất vì dùng chung một phiên.
        /// Sự kiện chưa gửi vẫn nằm trên máy, gửi tiếp khi đúng tài khoản đó đăng nhập lại.
        /// </summary>
        public static async Task SignOutAsync()
        {
            if (backend == null) return;
            CloseSession();
            await backend.SignOutAsync();
            SetState(SignInState.SignedOut);
        }

        // ---------- Phần bên trong

        private static readonly TimeSpan SignInTimeout = TimeSpan.FromMinutes(5);

        private static GameContract contract;
        private static IBackend backend;
        private static string directory;
        private static Func<long> clock;
        private static PlayerSession session;

        /// <summary>Phiên đang mở. Bị khóa giữa chừng thì vẫn đọc được số liệu cũ.</summary>
        internal static PlayerSession Session => session ?? throw new LifeVerseException(
            State == SignInState.NotStarted ? LifeVerseError.NotStarted : LifeVerseError.NotSignedIn, "Chưa đăng nhập");

        internal static PlayerSession SignedInSession =>
            State == SignInState.SignedIn ? Session : throw new LifeVerseException(LifeVerseError.NotSignedIn, "Chưa đăng nhập");

        internal static async Task<bool> StartAsync(GameContract gameContract, IBackend server, string dataDirectory, Func<long> time, CancellationToken cancel = default)
        {
            contract = gameContract;
            backend = server;
            directory = dataDirectory;
            clock = time;
            State = SignInState.SigningIn;      // chưa báo StateChanged, vì đây chưa phải lúc chờ người chơi
            try
            {
                if (server.Account == null)
                {
                    SetState(SignInState.SignedOut);
                    return false;
                }
                await OpenSessionAsync();
                cancel.ThrowIfCancellationRequested();
                return true;
            }
            catch (LifeVerseException e) when (e.Code == LifeVerseError.AccountSuspended || e.Code == LifeVerseError.Unauthenticated)
            {
                SetState(e.Code == LifeVerseError.AccountSuspended ? SignInState.Suspended : SignInState.SignedOut);
                return false;
            }
            catch (Exception e)
            {
                // Trở về lúc chưa gọi, để game gọi lại được.
                Shutdown();
                if (e is OperationCanceledException) throw new LifeVerseException(LifeVerseError.Cancelled, "Đã hủy", e);
                throw;
            }
        }

        private static async Task OpenSessionAsync()
        {
            IBackend current = backend;
            PlayerSession opened = await PlayerSession.OpenAsync(contract, current, Path.Combine(directory, current.Account), clock);
            if (current != backend || State != SignInState.SigningIn)
            {
                // Game đã tắt hoặc đăng xuất trong lúc chờ.
                opened.Close();
                throw new OperationCanceledException();
            }
            session = opened;
            session.ProfileChanged += Profile.RaiseChanged;
            session.EventRejected += Events.RaiseRejected;
            session.OwnershipChanged += Ownership.RaiseChanged;
            session.Lost += OnSessionLost;
            SetState(SignInState.SignedIn);
            if (session != null && session.Ownership == OwnershipState.NotVerified) RecheckQuietly(session);
        }

        /// <summary>Game mua sau khi liên kết itch.io (UC-17). Không tìm thấy hay lỗi thì không báo người chơi.</summary>
        private static async void RecheckQuietly(PlayerSession current)
        {
            try { await current.CheckAgainAsync(); }
            catch (LifeVerseException) { }
        }

        private static void OnSessionLost(LifeVerseError reason)
        {
            // Giữ session để màn hình của game còn đọc được số liệu cho tới khi đăng nhập lại.
            session.Close();
            SetState(reason == LifeVerseError.AccountSuspended ? SignInState.Suspended : SignInState.SignedOut);
        }

        internal static void Tick(double now)
        {
            if (State == SignInState.SignedIn) session.Tick(now);
        }

        internal static void DeleteMockData()
        {
            if (!(backend is MockBackend mock)) throw new LifeVerseException(LifeVerseError.NotStarted, "Chưa chạy server giả");
            CloseSession();
            mock.Discard();
            Directory.Delete(directory, true);
            backend = new MockBackend(contract, mock.StartOwnership, directory, clock);
            SetState(SignInState.SignedOut);
        }

        internal static void Shutdown()
        {
            CloseSession();
            backend = null;
            State = SignInState.NotStarted;
        }

        /// <summary>Unity có thể giữ biến static giữa hai lần bấm Play, nên phải tự dọn.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetForNewRun()
        {
            Shutdown();
            StateChanged = null;
            Profile.ClearHandlers();
            Events.ClearHandlers();
            Ownership.ClearHandlers();
            LifeVerseMock.Reset();
        }

        private static void CloseSession()
        {
            session?.Close();
            session = null;
        }

        private static void SetState(SignInState state)
        {
            if (State == state) return;
            State = state;
            PlayerSession.Raise(StateChanged, state);
        }

        private static LifeVerseException BadSettings(string message) => new LifeVerseException(LifeVerseError.NotStarted, message);
    }

    public enum SignInState
    {
        /// <summary>Chưa gọi StartAsync.</summary>
        NotStarted,
        SignedOut,
        /// <summary>Đang chờ người chơi đăng nhập trong trình duyệt.</summary>
        SigningIn,
        SignedIn,
        /// <summary>Tài khoản bị khóa. Sự kiện chưa gửi vẫn được giữ trên máy.</summary>
        Suspended
    }

    public sealed class PlayerInfo
    {
        public string DisplayName { get; internal set; }
        /// <summary>Ví dụ "Minh#4821". Dùng để kết bạn.</summary>
        public string PlayerTag { get; internal set; }
    }

    /// <summary>Tạm thời cho các hàm chưa viết phần bên trong. Xóa khi viết xong.</summary>
    internal static class NotWritten
    {
        internal static Exception Yet() => new NotImplementedException("Hàm này mới có tên, chưa viết phần bên trong.");
    }
}
