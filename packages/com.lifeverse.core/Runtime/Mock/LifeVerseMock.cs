using System;

namespace LifeVerseHub
{
    /// <summary>
    /// Điều khiển server giả để thử các tình huống khó gặp. Chỉ có tác dụng khi Mode là Mock.
    /// Các mục này trở về mặc định mỗi lần chạy game.
    /// </summary>
    public static class LifeVerseMock
    {
        /// <summary>true: giả vờ mất mạng.</summary>
        public static bool Offline { get; set; }

        /// <summary>true: giả vờ tài khoản bị khóa.</summary>
        public static bool Suspended { get; set; }

        /// <summary>Server giả từ chối sự kiện kế tiếp với lý do này, để thử <see cref="EventService.Rejected"/>.</summary>
        public static RejectReason? RejectNext { get; set; }

        /// <summary>Thời gian chờ mỗi lần gọi server giả.</summary>
        public static TimeSpan Latency { get; set; } = DefaultLatency;

        private static TimeSpan DefaultLatency => TimeSpan.FromMilliseconds(200);

        /// <summary>Xóa người chơi giả và mọi dữ liệu của họ trên máy này, rồi đăng xuất. Lần đăng nhập sau là người mới.</summary>
        public static void DeletePlayer() => LifeVerse.DeleteMockData();

        internal static void Reset()
        {
            Offline = Suspended = false;
            RejectNext = null;
            Latency = DefaultLatency;
        }
    }
}
