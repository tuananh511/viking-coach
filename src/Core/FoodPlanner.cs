using System.Collections.Generic;
using System.Linq;

namespace VikingCoach.Core
{
    public enum PlayStyle { Auto, Tank, Balanced, Stamina, Mage }

    /// <summary>Chấm điểm đồ ăn từ chỉ số game cung cấp lúc chạy, nên món mới hay món bị chỉnh vẫn đúng.</summary>
    public static class FoodPlanner
    {
        public const int Slots = 3;

        public static PlayStyle Resolve(PlayStyle configured, PlayerSnapshot s)
        {
            if (configured != PlayStyle.Auto) return configured;
            var skill = s.Items.FirstOrDefault(i => i.Equipped && i.IsWeapon)?.Skill ?? "";
            if (skill == "ElementalMagic" || skill == "BloodMagic") return PlayStyle.Mage;
            if (skill == "Bows" || skill == "Crossbows") return PlayStyle.Stamina;
            return s.Items.Any(i => i.Equipped && i.Type == "Shield") ? PlayStyle.Tank : PlayStyle.Balanced;
        }

        public static float Score(PlayStyle style, float health, float stamina, float eitr)
        {
            switch (style)
            {
                case PlayStyle.Tank: return health * 0.7f + stamina * 0.3f;
                case PlayStyle.Stamina: return health * 0.4f + stamina * 0.6f;
                case PlayStyle.Mage: return health * 0.3f + stamina * 0.1f + eitr * 0.6f;
                default: return health * 0.5f + stamina * 0.5f;
            }
        }

        /// <summary>Các món nên ăn vào ô trống, tốt nhất trước. Bỏ món đang có tác dụng vì game không cho ăn trùng.</summary>
        public static List<ItemInfo> SuggestForEmptySlots(PlayerSnapshot s, PlayStyle style)
        {
            var free = Slots - s.Foods.Count;
            if (free <= 0) return new List<ItemInfo>();
            var active = new HashSet<string>(s.Foods.Select(f => f.Id));
            return s.Items.Where(i => i.IsFood && !active.Contains(i.Id))
                .GroupBy(i => i.Id).Select(g => g.First())
                .OrderByDescending(i => Score(style, i.FoodHealth, i.FoodStamina, i.FoodEitr))
                .Take(free).ToList();
        }
    }
}
