using System;
using System.Globalization;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace LifeVerseHub
{
    /// <summary>Báo cho server biết người chơi vừa làm gì. Dùng được cả khi mất mạng.</summary>
    public sealed class EventService
    {
        internal EventService() { }

        /// <summary>Số sự kiện đã ghi trên máy nhưng server chưa nhận.</summary>
        public int PendingCount => LifeVerse.Session.PendingCount;

        /// <summary>
        /// Server từ chối một sự kiện mà trước đó SDK đã nhận. Hiếm khi xảy ra.
        /// SDK tự tải lại hồ sơ rồi mới báo event này, nên lúc đó số liệu đã đúng theo server.
        /// </summary>
        public event Action<RejectedEvent> Rejected;

        /// <summary>
        /// Ghi một việc vừa xảy ra. Trả lời ngay, không chờ mạng.
        /// Ví dụ: Send("order.paid", ("dishId", "com_suon"), ("price", 35000), ("tip", 0)).
        /// Ok là true: sự kiện đã ghi xuống máy, hồ sơ trên máy đã cập nhật, SDK sẽ tự gửi.
        /// Ok là false: sự kiện không hợp lệ (ví dụ không đủ tiền) và bị bỏ; game không cho việc đó xảy ra.
        /// </summary>
        /// <param name="type">Loại sự kiện, có trong contract của game.</param>
        /// <param name="payload">Từng cặp tên và giá trị. Giá trị là chuỗi, số hoặc bool.</param>
        public SendResult Send(string type, params (string name, object value)[] payload)
        {
            PlayerSession session = LifeVerse.SignedInSession;
            var json = new JObject();
            foreach ((string name, object value) in payload)
            {
                JToken token = ToJson(value);
                if (token == null || json.ContainsKey(name))
                {
                    UnityEngine.Debug.LogError($"LifeVerse: sự kiện {type} bị bỏ: {name} bị ghi hai lần hoặc không phải chuỗi, số, bool");
                    return new SendResult(false, RejectReason.InvalidPayload);
                }
                json[name] = token;
            }
            return session.Send(type, json);
        }

        /// <summary>Gửi ngay mọi sự kiện đang chờ. Nên gọi trước khi thoát game; bình thường SDK tự gửi. Mất mạng thì ném lỗi Offline, sự kiện vẫn còn trên máy.</summary>
        public async Task FlushAsync() => await LifeVerse.SignedInSession.SyncAsync();

        internal void RaiseRejected(RejectedEvent e) => PlayerSession.Raise(Rejected, e);
        internal void ClearHandlers() => Rejected = null;

        private static JToken ToJson(object value)
        {
            switch (value)
            {
                case string s: return new JValue(s);
                case bool b: return new JValue(b);
                case int _: case long _: case short _: case byte _: return new JValue(Convert.ToInt64(value));
                // Đổi qua chữ để 4.1f thành 4.1, không thành 4.099999904...
                case float f: return Number(double.Parse(f.ToString("R", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture));
                case double d: return Number(d);
                case decimal m: return Number((double)m);
                default: return null;
            }
        }

        private static JToken Number(double d) => double.IsNaN(d) || double.IsInfinity(d) ? null : new JValue(d);
    }

    public readonly struct SendResult
    {
        public bool Ok { get; }
        /// <summary>Lý do bị từ chối, chỉ có khi Ok là false.</summary>
        public RejectReason? Reason { get; }

        internal SendResult(bool ok, RejectReason? reason)
        {
            Ok = ok;
            Reason = reason;
        }
    }

    public sealed class RejectedEvent
    {
        public string EventId { get; internal set; }
        public string Type { get; internal set; }
        public RejectReason Reason { get; internal set; }
        /// <summary>Chi tiết cho lập trình viên, không hiện cho người chơi.</summary>
        public string Message { get; internal set; }
    }

    /// <summary>Trùng danh sách RejectReason trong contracts/api/openapi.yaml.</summary>
    public enum RejectReason
    {
        InvalidEnvelope,
        GameMismatch,
        UnknownSchemaVersion,
        UnknownEventType,
        InvalidPayload,
        FutureTime,
        Expired,
        OutOfOrder,
        RateLimit,
        AlreadyOwned,
        InsufficientBalance,
        BalanceLimit
    }
}
