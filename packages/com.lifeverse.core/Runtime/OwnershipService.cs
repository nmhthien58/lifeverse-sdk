using System;
using System.Threading.Tasks;

namespace LifeVerseHub
{
    /// <summary>
    /// Người chơi đã sở hữu game này chưa. Chưa xác minh vẫn chơi được, chỉ khóa vài tính năng.
    /// SDK tự kiểm tra qua itch app và tài khoản itch.io đã liên kết mỗi lần vào game.
    /// </summary>
    public sealed class OwnershipService
    {
        internal OwnershipService() { }

        public OwnershipState State => throw NotWritten.Yet();

#pragma warning disable CS0067
        /// <summary>Báo khi trạng thái đổi, ví dụ vừa xác minh xong thì mở nút chơi co-op.</summary>
        public event Action<OwnershipState> Changed;
#pragma warning restore CS0067

        /// <summary>Tính năng này có đang bị khóa vì chưa xác minh không.</summary>
        public bool IsLocked(LockedFeature feature) => throw NotWritten.Yet();

        /// <summary>
        /// Xác minh bằng download key người chơi dán vào.
        /// Lỗi thường gặp: StoreProofInvalid (key sai), DownloadKeyUsed (tài khoản khác đang dùng), RateLimited.
        /// </summary>
        public Task<OwnershipState> VerifyDownloadKeyAsync(string downloadKey) => throw NotWritten.Yet();

        /// <summary>Nút "Check again": hỏi lại itch.io xem tài khoản đã liên kết có mua game này chưa.</summary>
        public Task<OwnershipCheck> CheckAgainAsync() => throw NotWritten.Yet();
    }

    public enum OwnershipState
    {
        /// <summary>Game miễn phí, không cần xác minh.</summary>
        Free,
        Verified,
        NotVerified
    }

    public enum LockedFeature
    {
        CrossGameRewards,
        SharedItems,
        Multiplayer
    }

    public readonly struct OwnershipCheck
    {
        public OwnershipState State { get; }
        /// <summary>false: người chơi chưa liên kết itch.io, nên mời họ liên kết.</summary>
        public bool StoreLinked { get; }

        internal OwnershipCheck(OwnershipState state, bool storeLinked)
        {
            State = state;
            StoreLinked = storeLinked;
        }
    }
}
