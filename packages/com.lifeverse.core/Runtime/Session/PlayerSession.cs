using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace LifeVerseHub
{
    /// <summary>
    /// Một lần chơi của người đang đăng nhập. Giữ hai bản số liệu:
    /// confirmed: số server đã xác nhận; local: confirmed cộng thêm các sự kiện chưa gửi. Game luôn đọc local.
    /// </summary>
    internal sealed class PlayerSession
    {
        private const int BatchSize = 100;
        private const int SendAtCount = 20;
        private const double SendEvery = 10, RetryFirst = 5, RetryLongest = 60;

        private readonly GameContract contract;
        private readonly IBackend backend;
        private readonly Func<long> clock;
        private readonly string cachePath;
        private readonly EventQueue queue;
        private readonly string sessionId = Guid.NewGuid().ToString();
        private readonly List<RejectedEvent> rejected = new List<RejectedEvent>();

        private PlayerState confirmed, local;
        private JObject info;                       // phần còn lại của hồ sơ: player, ownership, lockedFeatures...
        private int sequence;
        private bool needRefresh = true, urgent, closed;
        private TaskCompletionSource<bool> syncing;
        private double nextSend, retryDelay;

        internal event Action ProfileChanged;
        internal event Action<RejectedEvent> EventRejected;
        internal event Action<OwnershipState> OwnershipChanged;
        /// <summary>Tài khoản bị khóa hoặc phiên hết hạn giữa chừng.</summary>
        internal event Action<LifeVerseError> Lost;

        internal PlayerState State => local;
        internal GameContract Contract => contract;
        internal int PendingCount => queue.Count;
        internal PlayerInfo Player => new PlayerInfo { DisplayName = (string)info["player"]["displayName"], PlayerTag = (string)info["player"]["playerTag"] };
        internal OwnershipState Ownership => Json.FromCode((string)info["ownership"]["state"], OwnershipState.NotVerified);

        private PlayerSession(GameContract contract, IBackend backend, string directory, Func<long> clock)
        {
            this.contract = contract;
            this.backend = backend;
            this.clock = clock;
            Directory.CreateDirectory(directory);
            cachePath = Path.Combine(directory, "profile.json");
            JObject cache = Json.ReadFile(cachePath);
            info = cache?["info"] as JObject;
            confirmed = info != null && cache["state"] is JObject state ? PlayerState.FromJson(contract, state) : new PlayerState(contract);
            queue = new EventQueue(Path.Combine(directory, "events.jsonl"), contract);
            RebuildLocal();
        }

        /// <summary>Mở phiên: gửi sự kiện còn lại từ lần trước rồi tải hồ sơ. Mất mạng thì dùng hồ sơ lưu trên máy.</summary>
        internal static async Task<PlayerSession> OpenAsync(GameContract contract, IBackend backend, string directory, Func<long> clock)
        {
            var session = new PlayerSession(contract, backend, directory, clock);
            try
            {
                await session.SyncAsync();
            }
            catch (LifeVerseException e) when (e.Code == LifeVerseError.Offline && session.info != null)
            {
                Debug.Log("LifeVerse: không có mạng, dùng hồ sơ lưu trên máy.");
            }
            catch
            {
                session.Close();
                throw;
            }
            session.Send(PlatformEvents.SessionStarted, new JObject());
            return session;
        }

        internal void Close()
        {
            closed = true;
            queue.Dispose();
        }

        internal bool IsLocked(LockedFeature feature)
        {
            string name = char.ToLowerInvariant(feature.ToString()[0]) + feature.ToString().Substring(1);
            return info["lockedFeatures"].Values<string>().Contains(name);
        }

        // ---------- Gửi sự kiện

        internal SendResult Send(string type, JObject payload)
        {
            long at = Math.Max(clock(), local.Last ?? 0);     // không bao giờ ghi thời gian lùi (BR-32)
            Verdict verdict = ContractEngine.Submit(contract, local, type, payload, at);
            if (!verdict.Accepted)
            {
                // Hai lý do này là lỗi trong code game, không phải do người chơi.
                if (verdict.Reason == RejectReason.UnknownEventType || verdict.Reason == RejectReason.InvalidPayload)
                    Debug.LogError($"LifeVerse: sự kiện {type} bị bỏ: {verdict.Message}");
                return new SendResult(false, verdict.Reason);
            }
            bool kept = queue.Add(new JObject
            {
                ["eventId"] = Guid.NewGuid().ToString(),
                ["type"] = type,
                ["gameId"] = contract.GameId,
                ["schemaVersion"] = contract.Version,
                ["sessionId"] = sessionId,
                ["sequence"] = sequence++,
                ["occurredAt"] = GameTime.ToText(at),
                ["client"] = new JObject { ["sdkVersion"] = LifeVerse.SdkVersion, ["platform"] = PlatformName(), ["channel"] = "direct" },
                ["payload"] = payload
            });
            if (!kept)
            {
                Debug.LogWarning($"LifeVerse: hơn {EventQueue.Limit} sự kiện chưa gửi được, đã bỏ bớt sự kiện cũ nhất.");
                needRefresh = true;
            }
            urgent |= contract.Events[type].Priority;
            Raise(ProfileChanged);
            return new SendResult(true, null);
        }

        /// <summary>Gọi mỗi khung hình. Tự gửi sau 10 giây, khi đủ 20 sự kiện, hoặc ngay khi có sự kiện quan trọng.</summary>
        internal void Tick(double now)
        {
            if (closed) return;
            if (!needRefresh && rejected.Count > 0)
            {
                RejectedEvent[] list = rejected.ToArray();
                rejected.Clear();
                foreach (RejectedEvent e in list) Raise(EventRejected, e);
            }
            if (closed || syncing != null) return;
            if (queue.Count == 0 && !needRefresh)
            {
                nextSend = now + SendEvery;
                return;
            }
            bool retrying = retryDelay > 0;
            if (now >= nextSend || (!retrying && (urgent || queue.Count >= SendAtCount))) SyncInBackground(now);
        }

        private async void SyncInBackground(double now)
        {
            nextSend = now + SendEvery;
            try
            {
                await SyncAsync();
                retryDelay = 0;
            }
            catch (Exception e)
            {
                if (closed) return;
                // Mỗi lần chờ lâu hơn, để server vừa chạy lại không bị gọi dồn.
                retryDelay = Math.Min(retryDelay == 0 ? RetryFirst : retryDelay * 2, RetryLongest);
                nextSend = now + retryDelay;
                if ((e as LifeVerseException)?.Code != LifeVerseError.Offline) Debug.LogWarning($"LifeVerse: chưa gửi được sự kiện: {e}");
            }
        }

        internal Task RefreshAsync()
        {
            needRefresh = true;
            return SyncAsync();
        }

        /// <summary>Gửi hết hàng đợi, rồi tải lại hồ sơ nếu cần. Chỉ có một lượt chạy tại một thời điểm.</summary>
        internal Task SyncAsync()
        {
            if (syncing != null) return syncing.Task;
            var run = new TaskCompletionSource<bool>();
            syncing = run;
            RunSync(run);
            return run.Task;
        }

        private async void RunSync(TaskCompletionSource<bool> run)
        {
            Exception error = null;
            try
            {
                while (!closed && (queue.Count > 0 || needRefresh))
                {
                    if (queue.Count > 0) await SendBatchAsync();
                    else await LoadProfileAsync();
                }
            }
            catch (Exception e)
            {
                error = e;
            }
            syncing = null;
            if (error == null)
            {
                run.SetResult(true);
                return;
            }
            run.SetException(error);
            if (!closed && error is LifeVerseException l && (l.Code == LifeVerseError.AccountSuspended || l.Code == LifeVerseError.Unauthenticated))
                Lost?.Invoke(l.Code);
        }

        private async Task SendBatchAsync()
        {
            urgent = false;
            List<JObject> batch = queue.Events.Take(BatchSize).ToList();
            JObject response = await backend.CallAsync("POST", "/v1/events", new JObject { ["events"] = new JArray(batch) });
            if (closed) return;

            foreach (JToken result in response["results"])
            {
                JObject sent = batch.Find(e => (string)e["eventId"] == (string)result["eventId"]);
                if (sent == null) continue;
                switch ((string)result["status"])
                {
                    case "accepted":
                        GameTime.TryParse((string)sent["occurredAt"], out long at);
                        // Server nhận mà bản trên máy không tính được thì hai bên đang lệch, lấy số của server.
                        needRefresh |= !ContractEngine.Submit(contract, confirmed, (string)sent["type"], (JObject)sent["payload"], at).Accepted;
                        break;
                    case "duplicate":
                        needRefresh = true;     // lần trước server đã nhận nhưng máy chưa kịp nghe trả lời
                        break;
                    default:
                        needRefresh = true;
                        rejected.Add(new RejectedEvent
                        {
                            EventId = (string)sent["eventId"],
                            Type = (string)sent["type"],
                            Reason = Json.FromCode((string)result["reason"], RejectReason.InvalidEnvelope),
                            Message = (string)result["message"]
                        });
                        break;
                }
            }
            needRefresh |= confirmed.Balances.Any(b => response["balances"]?[b.Key] is JToken server && (long)server != b.Value);
            int before = queue.Count;
            queue.Remove(new HashSet<string>(response["results"].Select(r => (string)r["eventId"])));
            if (queue.Count == before) throw new LifeVerseException(LifeVerseError.InternalError, "Server không trả kết quả cho sự kiện nào");
            SaveCache();
        }

        private async Task LoadProfileAsync()
        {
            JObject profile = await backend.CallAsync("GET", "/v1/me/profile", null);
            if (closed) return;
            needRefresh = false;
            OwnershipState? before = info == null ? (OwnershipState?)null : Ownership;
            confirmed.ReadProfile(profile);
            foreach (string name in new[] { "balances", "statistics", "collections", "avatar" }) profile.Remove(name);
            info = profile;
            SaveCache();
            RebuildLocal();
            Raise(ProfileChanged);
            if (before != null && before != Ownership) Raise(OwnershipChanged, Ownership);
        }

        /// <summary>Tính lại số game đang thấy: số của server cộng các sự kiện chưa gửi.</summary>
        private void RebuildLocal()
        {
            local = confirmed.Clone();
            foreach (JObject e in queue.Events)
                if (GameTime.TryParse((string)e["occurredAt"], out long at))
                    ContractEngine.Submit(contract, local, (string)e["type"], (JObject)e["payload"], at);
        }

        private void SaveCache()
        {
            if (info == null) return;
            try
            {
                Json.ReplaceFile(cachePath, Json.Write(new JObject { ["state"] = confirmed.ToJson(), ["info"] = info }));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError($"LifeVerse: không lưu được hồ sơ xuống máy: {e.Message}");
            }
        }

        // ---------- Quyền sở hữu

        internal async Task<OwnershipState> VerifyDownloadKeyAsync(string key)
        {
            await backend.CallAsync("POST", "/v1/me/ownership/download-key", new JObject { ["downloadKey"] = key?.Trim() });
            await RefreshAsync();
            return Ownership;
        }

        internal async Task<OwnershipCheck> CheckAgainAsync()
        {
            JObject result = await backend.CallAsync("POST", "/v1/me/ownership/recheck", null);
            await RefreshAsync();
            return new OwnershipCheck(Ownership, (bool)result["storeLinked"]);
        }

        // ---------- Phụ trợ

        private static string PlatformName() =>
            Application.isEditor ? "editor" : Application.platform == RuntimePlatform.Android ? "android" : "windows";

        // Lỗi trong code của game không được làm hỏng việc gửi sự kiện.
        internal static void Raise(Action handlers)
        {
            if (handlers == null) return;
            foreach (Action handler in handlers.GetInvocationList())
            {
                try { handler(); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }

        internal static void Raise<T>(Action<T> handlers, T value)
        {
            if (handlers == null) return;
            foreach (Action<T> handler in handlers.GetInvocationList())
            {
                try { handler(value); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }
    }
}
