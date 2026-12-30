using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace LifeVerseHub
{
    /// <summary>
    /// Tiền, thống kê, bộ sưu tập, vật phẩm và nhân vật của người chơi trong game đang chơi.
    /// Đọc từ bản lưu trên máy nên gọi lúc nào cũng được, không phải chờ.
    /// </summary>
    public sealed class ProfileService
    {
        internal ProfileService() { }

#pragma warning disable CS0067
        /// <summary>Báo khi có bất kỳ số liệu nào đổi. Giao diện tiền, kho đồ nên cập nhật ở đây.</summary>
        public event Action Changed;
#pragma warning restore CS0067

        /// <summary>Số dư, ví dụ GetBalance("money"). Tên sai so với contract thì ném ArgumentException.</summary>
        public long GetBalance(string name) => throw NotWritten.Yet();

        /// <summary>Thống kê, ví dụ GetStatistic("customers_served").</summary>
        public double GetStatistic(string name) => throw NotWritten.Yet();

        /// <summary>Các phần tử đã có trong một bộ sưu tập, ví dụ GetCollection("upgrades").</summary>
        public IReadOnlyList<string> GetCollection(string name) => throw NotWritten.Yet();

        /// <summary>Bộ sưu tập đã có phần tử này chưa, ví dụ Has("upgrades", "mo_rong_2").</summary>
        public bool Has(string collection, string element) => throw NotWritten.Yet();

        /// <summary>Ngoại hình nhân vật; null khi người chơi chưa tạo nhân vật.</summary>
        public AvatarData Avatar => throw NotWritten.Yet();

        /// <summary>Lưu ngoại hình mới. SDK gửi sự kiện avatar.updated.</summary>
        public SendResult SaveAvatar(AvatarData avatar) => throw NotWritten.Yet();

        /// <summary>Tải lại hồ sơ từ server. Bình thường không cần gọi, SDK tự tải khi có thay đổi.</summary>
        public Task RefreshAsync() => throw NotWritten.Yet();
    }

    /// <summary>Các mã hợp lệ nằm trong contracts/character/v1.json.</summary>
    public sealed class AvatarData
    {
        /// <summary>"m" hoặc "f".</summary>
        public string BodyType { get; set; }
        public string FaceId { get; set; }
        public string EyesId { get; set; }
        public string BrowsId { get; set; }
        public string MouthId { get; set; }
        public string SkinColorId { get; set; }
        public string HairColorId { get; set; }
    }
}
