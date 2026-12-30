using System;
using System.Threading;
using System.Threading.Tasks;

namespace LifeVerseHub
{
    /// <summary>
    /// Cửa vào duy nhất của SDK. Game chỉ gọi SDK qua lớp này.
    /// Mọi hàm gọi từ main thread của Unity, mọi event cũng chạy trên main thread.
    /// Hàm có đuôi Async khi thất bại thì ném <see cref="LifeVerseException"/>.
    /// </summary>
    public static class LifeVerse
    {
        /// <summary>Phiên bản SDK, gửi kèm mọi sự kiện. Phải trùng với package.json.</summary>
        public const string SdkVersion = "0.1.0";

        /// <summary>Đang ở bước nào của việc đăng nhập.</summary>
        public static SignInState State { get; private set; } = SignInState.NotStarted;

        /// <summary>Tên và player tag của người đang đăng nhập; null khi chưa đăng nhập.</summary>
        public static PlayerInfo Player { get; private set; }

        public static EventService Events { get; } = new EventService();
        public static ProfileService Profile { get; } = new ProfileService();
        public static OwnershipService Ownership { get; } = new OwnershipService();
        public static ItemService Items { get; } = new ItemService();
        public static OtherGameService OtherGames { get; } = new OtherGameService();
        public static FriendService Friends { get; } = new FriendService();
        public static NotificationService Notifications { get; } = new NotificationService();
        public static PanelService Panels { get; } = new PanelService();

#pragma warning disable CS0067 // Event chưa được dùng cho tới khi viết phần bên trong.
        /// <summary>Báo khi <see cref="State"/> đổi, kể cả khi phiên hết hạn hoặc tài khoản bị khóa giữa chừng.</summary>
        public static event Action<SignInState> StateChanged;
#pragma warning restore CS0067

        /// <summary>
        /// Gọi một lần khi mở game. SDK đọc cấu hình rồi thử dùng lại phiên đã lưu trên máy.
        /// Trả về true: đã đăng nhập sẵn, vào game luôn. Trả về false: hiện nút đăng nhập.
        /// </summary>
        public static Task<bool> StartAsync(CancellationToken cancel = default) => throw NotWritten.Yet();

        /// <summary>
        /// Mở trình duyệt để người chơi đăng nhập. Xong khi đã đăng nhập và tải được hồ sơ.
        /// Hủy bằng <paramref name="cancel"/> hoặc quá 5 phút thì ném lỗi <see cref="LifeVerseError.Cancelled"/>.
        /// </summary>
        public static Task SignInAsync(CancellationToken cancel = default) => throw NotWritten.Yet();

        /// <summary>Đăng xuất. Mọi game LifeVerse trên máy này cũng bị đăng xuất vì dùng chung một phiên.</summary>
        public static Task SignOutAsync() => throw NotWritten.Yet();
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
        internal static Exception Yet() => new NotImplementedException("Hàm này mới có tên để duyệt, chưa viết phần bên trong.");
    }
}
