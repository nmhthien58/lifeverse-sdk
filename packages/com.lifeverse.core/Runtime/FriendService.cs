using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace LifeVerseHub
{
    /// <summary>
    /// Bạn bè và trạng thái online. SDK có sẵn bảng bạn bè (<see cref="PanelService.OpenFriends"/>),
    /// game chỉ cần lớp này khi muốn tự làm giao diện riêng.
    /// </summary>
    public sealed class FriendService
    {
        internal FriendService() { }

        public IReadOnlyList<Friend> All => throw NotWritten.Yet();
        /// <summary>Lời mời kết bạn người khác gửi tới.</summary>
        public IReadOnlyList<FriendRequest> Incoming => throw NotWritten.Yet();
        /// <summary>Lời mời kết bạn mình đã gửi, đang chờ.</summary>
        public IReadOnlyList<FriendRequest> Outgoing => throw NotWritten.Yet();

#pragma warning disable CS0067
        /// <summary>Báo khi danh sách, lời mời hoặc trạng thái online đổi.</summary>
        public event Action Changed;
#pragma warning restore CS0067

        /// <summary>Gửi lời mời kết bạn theo player tag, ví dụ "Minh#4821".</summary>
        public Task SendRequestAsync(string playerTag) => throw NotWritten.Yet();
        public Task AcceptAsync(FriendRequest request) => throw NotWritten.Yet();
        public Task DeclineAsync(FriendRequest request) => throw NotWritten.Yet();
        /// <summary>Hủy lời mời mình đã gửi.</summary>
        public Task CancelAsync(FriendRequest request) => throw NotWritten.Yet();
        public Task RemoveAsync(Friend friend) => throw NotWritten.Yet();
    }

    public sealed class Friend
    {
        public string FriendshipId { get; internal set; }
        public string DisplayName { get; internal set; }
        public string PlayerTag { get; internal set; }
        public PresenceState Presence { get; internal set; }
        /// <summary>Game bạn đang chơi; null khi offline.</summary>
        public string GameId { get; internal set; }
        /// <summary>Mã phòng vào được; null khi bạn không ở trong phòng nào vào được.</summary>
        public string JoinableRoomCode { get; internal set; }
    }

    public enum PresenceState { Offline, Online, InRoom }

    public sealed class FriendRequest
    {
        public string RequestId { get; internal set; }
        public string DisplayName { get; internal set; }
        public string PlayerTag { get; internal set; }
        public DateTime CreatedAtUtc { get; internal set; }
    }
}
