using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace LifeVerseHub
{
    /// <summary>
    /// Tiền, thống kê, bộ sưu tập, vật phẩm và nhân vật của người chơi trong game đang chơi.
    /// Đọc từ bản lưu trên máy nên gọi lúc nào cũng được, không phải chờ.
    /// </summary>
    public sealed class ProfileService
    {
        internal ProfileService() { }

        /// <summary>Báo khi có bất kỳ số liệu nào đổi. Giao diện tiền, kho đồ nên cập nhật ở đây.</summary>
        public event Action Changed;

        /// <summary>Số dư, ví dụ GetBalance("money"). Tên sai so với contract thì ném ArgumentException.</summary>
        public long GetBalance(string name) => Find(LifeVerse.Session.State.Balances, name);

        /// <summary>Thống kê, ví dụ GetStatistic("customers_served").</summary>
        public double GetStatistic(string name) => Find(LifeVerse.Session.State.Statistics, name);

        /// <summary>Các phần tử đã có trong một bộ sưu tập, ví dụ GetCollection("upgrades").</summary>
        public IReadOnlyList<string> GetCollection(string name) => Find(LifeVerse.Session.State.Collections, name).ToArray();

        /// <summary>Bộ sưu tập đã có phần tử này chưa, ví dụ Has("upgrades", "mo_rong_2").</summary>
        public bool Has(string collection, string element) => Find(LifeVerse.Session.State.Collections, collection).Contains(element);

        /// <summary>Ngoại hình nhân vật; null khi người chơi chưa tạo nhân vật.</summary>
        public AvatarData Avatar
        {
            get
            {
                JObject a = LifeVerse.Session.State.Avatar;
                return a == null ? null : new AvatarData
                {
                    BodyType = (string)a["bodyType"], FaceId = (string)a["faceId"], EyesId = (string)a["eyesId"], BrowsId = (string)a["browsId"],
                    MouthId = (string)a["mouthId"], SkinColorId = (string)a["skinColorId"], HairColorId = (string)a["hairColorId"]
                };
            }
        }

        /// <summary>Lưu ngoại hình mới. SDK gửi sự kiện avatar.updated.</summary>
        public SendResult SaveAvatar(AvatarData avatar) => LifeVerse.Events.Send(PlatformEvents.AvatarUpdated,
            ("bodyType", avatar.BodyType), ("faceId", avatar.FaceId), ("eyesId", avatar.EyesId), ("browsId", avatar.BrowsId),
            ("mouthId", avatar.MouthId), ("skinColorId", avatar.SkinColorId), ("hairColorId", avatar.HairColorId));

        /// <summary>Tải lại hồ sơ từ server. Bình thường không cần gọi, SDK tự tải khi có thay đổi.</summary>
        public async Task RefreshAsync() => await LifeVerse.SignedInSession.RefreshAsync();

        internal void RaiseChanged() => PlayerSession.Raise(Changed);
        internal void ClearHandlers() => Changed = null;

        private static T Find<T>(Dictionary<string, T> values, string name) =>
            values.TryGetValue(name, out T value) ? value : throw new ArgumentException($"Contract không có \"{name}\"", nameof(name));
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
