using System;

namespace LifeVerseHub
{
    /// <summary>Các bảng có sẵn của SDK, giống nhau ở mọi game.</summary>
    public sealed class PanelService
    {
        internal PanelService() { }

        /// <summary>Có bảng nào của SDK đang mở không.</summary>
        public bool IsOpen => throw NotWritten.Yet();

#pragma warning disable CS0067
        /// <summary>true khi mở, false khi đóng. Game dùng để hiện con trỏ chuột và tạm ngừng điều khiển nhân vật.</summary>
        public event Action<bool> OpenChanged;
#pragma warning restore CS0067

        /// <summary>Bảng tài khoản: tên, quyền sở hữu, liên kết itch.io, đăng xuất.</summary>
        public void OpenAccount() => throw NotWritten.Yet();
        /// <summary>Bảng bạn bè và lời mời.</summary>
        public void OpenFriends() => throw NotWritten.Yet();
        /// <summary>Hộp thoại xác minh sở hữu game, có ô dán download key.</summary>
        public void OpenOwnership() => throw NotWritten.Yet();
        public void Close() => throw NotWritten.Yet();
    }
}
