using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace LifeVerseHub
{
    /// <summary>Thông báo phần thưởng, lời mời, tin hệ thống trong 30 ngày. SDK tự hiện thông báo nhỏ khi có tin mới.</summary>
    public sealed class NotificationService
    {
        internal NotificationService() { }

        public int UnreadCount => throw NotWritten.Yet();

#pragma warning disable CS0067
        /// <summary>Có thông báo mới. Game dùng khi muốn làm thêm, ví dụ phát hiệu ứng lúc nhận thưởng.</summary>
        public event Action<Notification> Received;
#pragma warning restore CS0067

        /// <summary>Lấy một trang, mới nhất trước. Trang đầu để cursor là null.</summary>
        public Task<NotificationPage> GetPageAsync(string cursor = null) => throw NotWritten.Yet();
        public Task MarkReadAsync(Notification notification) => throw NotWritten.Yet();
    }

    public enum NotificationType { Reward, FriendRequest, Invitation, System }

    public sealed class Notification
    {
        public string Id { get; internal set; }
        public NotificationType Type { get; internal set; }
        public string Title { get; internal set; }
        public string Body { get; internal set; }
        public DateTime CreatedAtUtc { get; internal set; }
        public bool Read { get; internal set; }
    }

    public sealed class NotificationPage
    {
        public IReadOnlyList<Notification> Notifications { get; internal set; }
        /// <summary>null khi đã hết.</summary>
        public string NextCursor { get; internal set; }
    }
}
