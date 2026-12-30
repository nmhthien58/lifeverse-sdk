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

        public OwnershipState State => LifeVerse.Session.Ownership;

        /// <summary>Báo khi trạng thái đổi, ví dụ vừa xác minh xong thì mở nút chơi co-op.</summary>
        public event Action<OwnershipState> Changed;

        /// <summary>Tính năng này có đang bị khóa vì chưa xác minh không.</summary>
        public bool IsLocked(LockedFeature feature) => LifeVerse.Session.IsLocked(feature);

        /// <summary>
        /// Xác minh bằng download key người chơi dán vào.
        /// Lỗi thường gặp: StoreProofInvalid (key sai), DownloadKeyUsed (tài khoản khác đang dùng), RateLimited.
        /// </summary>
        public async Task<OwnershipState> VerifyDownloadKeyAsync(string downloadKey) => await LifeVerse.SignedInSession.VerifyDownloadKeyAsync(downloadKey);

        /// <summary>Nút "Check again": hỏi lại itch.io xem tài khoản đã liên kết có mua game này chưa.</summary>
        public async Task<OwnershipCheck> CheckAgainAsync() => await LifeVerse.SignedInSession.CheckAgainAsync();

        internal void RaiseChanged(OwnershipState state) => PlayerSession.Raise(Changed, state);
        internal void ClearHandlers() => Changed = null;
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
