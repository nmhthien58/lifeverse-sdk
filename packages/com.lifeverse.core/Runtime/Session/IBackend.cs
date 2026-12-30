using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace LifeVerseHub
{
    /// <summary>
    /// Đường nối tới server. Mock mode dùng <see cref="MockBackend"/>; bản gọi server thật sẽ là một lớp khác cùng mẫu này.
    /// Mọi lỗi đều là <see cref="LifeVerseException"/>.
    /// </summary>
    internal interface IBackend
    {
        /// <summary>Mã riêng của tài khoản đang có phiên trên máy, dùng đặt tên thư mục lưu. null: chưa đăng nhập.</summary>
        string Account { get; }

        Task SignInAsync(CancellationToken cancel);
        Task SignOutAsync();

        /// <summary>Gọi một API trong openapi.yaml, ví dụ ("GET", "/v1/me/profile", null).</summary>
        Task<JObject> CallAsync(string method, string path, JObject body);
    }
}
