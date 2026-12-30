using System;

namespace LifeVerseHub
{
    /// <summary>Lỗi của mọi hàm Async trong SDK. Xem <see cref="Code"/> để biết phải làm gì.</summary>
    public sealed class LifeVerseException : Exception
    {
        public LifeVerseError Code { get; }

        public LifeVerseException(LifeVerseError code, string message, Exception inner = null) : base(message, inner)
        {
            Code = code;
        }
    }

    public enum LifeVerseError
    {
        // Lỗi do SDK tự phát hiện
        /// <summary>Chưa gọi StartAsync, hoặc cấu hình SDK còn thiếu.</summary>
        NotStarted,
        /// <summary>Chưa đăng nhập.</summary>
        NotSignedIn,
        /// <summary>Người chơi hủy, hoặc hết thời gian chờ.</summary>
        Cancelled,
        /// <summary>Không có mạng hoặc không gọi được server.</summary>
        Offline,

        // Lỗi server trả về, trùng danh sách code trong contracts/api/openapi.yaml
        ValidationError,
        Unauthenticated,
        AccountSuspended,
        Forbidden,
        NotFound,
        RateLimited,
        InternalError,
        ServiceUnavailable,
        ContractVersionUnknown,
        ItemNotOwned,
        ItemSlotMismatch,
        OwnershipRequired,
        StoreProofInvalid,
        DownloadKeyUsed,
        PlayerNotFound,
        AlreadyFriendsOrPending,
        FriendLimitReached,
        RoomUnavailable,
        GameVersionMismatch,
        InvitationPending,
        InvitationExpired
    }
}
