using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace LifeVerseHub
{
    /// <summary>Vật phẩm dùng chung giữa các game: danh mục, đồ đang có, đồ đang mặc.</summary>
    public sealed class ItemService
    {
        internal ItemService() { }

        /// <summary>Mọi vật phẩm đã phát hành, kèm cách hiển thị trong game đang chơi.</summary>
        public IReadOnlyList<Item> Catalogue => throw NotWritten.Yet();

        /// <summary>Vật phẩm người chơi đang có.</summary>
        public IReadOnlyList<OwnedItem> Owned => throw NotWritten.Yet();

        /// <summary>Đồ đang mặc. Vị trí trống thì không có trong danh sách.</summary>
        public IReadOnlyDictionary<ItemSlot, EquippedItem> Outfit => throw NotWritten.Yet();

        /// <summary>Mặc một món. Cần có mạng. colorId chỉ dùng cho món đổi màu được.</summary>
        public Task EquipAsync(string itemId, string colorId = null) => throw NotWritten.Yet();

        /// <summary>Cởi món đang mặc ở vị trí này. Cần có mạng.</summary>
        public Task UnequipAsync(ItemSlot slot) => throw NotWritten.Yet();
    }

    public enum ItemSlot { Hair, Top, Bottom, Shoes, Hat, Accessory }

    public enum ItemType { Cosmetic, Collectible, Badge }

    public enum ItemDisplay
    {
        /// <summary>Có model trong game này.</summary>
        Model,
        /// <summary>Dùng tạm model của vật phẩm khác.</summary>
        Fallback,
        /// <summary>Chỉ hiện biểu tượng.</summary>
        Badge
    }

    public sealed class Item
    {
        public string Id { get; internal set; }
        public string NameVi { get; internal set; }
        public string NameEn { get; internal set; }
        public ItemType Type { get; internal set; }
        /// <summary>Vị trí mặc; null khi không phải đồ mặc.</summary>
        public ItemSlot? Slot { get; internal set; }
        public bool Recolorable { get; internal set; }
        public string DefaultColorId { get; internal set; }
        /// <summary>Không còn được trao nữa, ai có rồi thì vẫn dùng được.</summary>
        public bool Retired { get; internal set; }
        public ItemDisplay Display { get; internal set; }
        /// <summary>Tên file model cho nhân vật nam và nữ; null khi chỉ hiện biểu tượng.</summary>
        public string AssetMale { get; internal set; }
        public string AssetFemale { get; internal set; }
        /// <summary>Các vùng thân bị món này che, module Avatar dùng để ẩn da.</summary>
        public IReadOnlyList<string> HidesRegions { get; internal set; } = Array.Empty<string>();
        public bool HidesHair { get; internal set; }
    }

    public sealed class OwnedItem
    {
        public Item Item { get; internal set; }
        public DateTime GrantedAtUtc { get; internal set; }
        /// <summary>false khi chưa xác minh sở hữu game trả phí.</summary>
        public bool Usable { get; internal set; }
    }

    public sealed class EquippedItem
    {
        public Item Item { get; internal set; }
        /// <summary>null khi món này không đổi màu được.</summary>
        public string ColorId { get; internal set; }
    }
}
