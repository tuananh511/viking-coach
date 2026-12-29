using System.Collections.Generic;

namespace VikingCoach.Core
{
    /// <summary>Ảnh chụp trạng thái nhân vật tại một thời điểm. Không chứa tên người chơi, server hay tọa độ.</summary>
    public sealed class PlayerSnapshot
    {
        public float Health, MaxHealth, Stamina, MaxStamina, Eitr, MaxEitr;
        public float Armor, Weight, MaxWeight;
        public bool Dead;
        /// <summary>Tên enum gốc của game, ví dụ "Swamp".</summary>
        public string Biome = "";
        public List<FoodInfo> Foods = new List<FoodInfo>();
        public List<ItemInfo> Items = new List<ItemInfo>();
        public List<EffectInfo> Effects = new List<EffectInfo>();
        /// <summary>SkillType (tên enum) -> cấp.</summary>
        public Dictionary<string, float> Skills = new Dictionary<string, float>();
        /// <summary>Tổng số lần chết game lưu cho nhân vật; -1 nếu không đọc được.</summary>
        public int TotalDeaths = -1;

        public float HealthFraction => MaxHealth > 0 ? Health / MaxHealth : 1f;
    }

    public sealed class FoodInfo
    {
        public string Id = "";
        public string Name = "";
        public float Remaining, BurnTime, Health, Stamina, Eitr;
        /// <summary>Sprite của game, Core không biết kiểu cụ thể. null nếu không đọc được.</summary>
        public object Icon;
        /// <summary>Game cho ăn lại cùng món khi thời gian còn dưới một nửa.</summary>
        public bool CanRefresh => BurnTime > 0 && Remaining < BurnTime * 0.5f;
        public float Fraction => BurnTime > 0 ? Remaining / BurnTime : 0f;
    }

    public sealed class ItemInfo
    {
        /// <summary>Token gốc ("$item_..."), không đổi theo ngôn ngữ.</summary>
        public string Id = "";
        public string Name = "";
        public string Type = "";
        public string Skill = "";
        public int Stack = 1, Quality = 1;
        public bool Equipped, UsesDurability;
        /// <summary>Sprite của game, chỉ đọc cho đồ đang mặc.</summary>
        public object Icon;
        public float Durability, MaxDurability, Armor;
        public float FoodHealth, FoodStamina, FoodEitr, FoodBurnTime;

        public float DurabilityFraction => !UsesDurability || MaxDurability <= 0 ? 1f : Durability / MaxDurability;
        /// <summary>Thịt sống và bột bánh cũng có chỉ số ăn trong dữ liệu game, nhưng không ăn được.</summary>
        public bool IsFood => Type == "Consumable" && FoodBurnTime > 0 && (FoodHealth > 0 || FoodStamina > 0 || FoodEitr > 0);
        public bool IsArmorPiece => Type == "Helmet" || Type == "Chest" || Type == "Legs" || Type == "Shoulder";
        public bool IsWeapon => Type == "OneHandedWeapon" || Type == "TwoHandedWeapon" || Type == "TwoHandedWeaponLeft" || Type == "Bow";
    }

    public sealed class EffectInfo
    {
        public string Id = "";
        public string Name = "";
        /// <summary>Giây còn lại; 0 = không có thời hạn.</summary>
        public float Remaining;
    }

    public sealed class HitInfo
    {
        /// <summary>Token quái ("$enemy_..."), "player" nếu là người chơi khác, hoặc rỗng.</summary>
        public string KillerId = "";
        public string KillerName = "";
        /// <summary>Tên enum HitData.HitType.</summary>
        public string HitType = "";
    }

    public sealed class DeathRecord
    {
        public string TimeUtc = "", KillerId = "", KillerName = "", HitType = "", Biome = "";
        public float Armor, MaxHealth, LifeSeconds;
        public int FoodCount;
        public bool Rested;
        public string Foods = "", Gear = "";
    }
}
