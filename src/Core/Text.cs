using System.Collections.Generic;
using System.Globalization;

namespace VikingCoach.Core
{
    public enum HudLanguage { Vietnamese, English }

    /// <summary>Mọi chuỗi hiển thị trên HUD. Thêm khóa mới thì phải có đủ [vi, en]; test sẽ kiểm tra.</summary>
    public static class Text
    {
        public static HudLanguage Language = HudLanguage.Vietnamese;

        public static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            ["panel.vitals"] = new[] { "Chỉ số", "Vitals" },
            ["panel.food"] = new[] { "Đồ ăn", "Food" },
            ["panel.gear"] = new[] { "Trang bị", "Gear" },
            ["panel.coach"] = new[] { "Gợi ý", "Coach" },
            ["panel.session"] = new[] { "Phiên chơi", "Session" },
            ["hp"] = new[] { "Máu", "Health" },
            ["stamina"] = new[] { "Thể lực", "Stamina" },
            ["eitr"] = new[] { "Eitr", "Eitr" },
            ["armor"] = new[] { "Giáp {0}", "Armor {0}" },
            ["weight"] = new[] { "Sức nặng", "Weight" },
            ["food.empty"] = new[] { "Ô trống", "Empty slot" },
            ["gear.none"] = new[] { "Chưa mặc gì", "Nothing equipped" },
            ["deaths.session"] = new[] { "Số lần chết", "Deaths" },
            ["deaths.value"] = new[] { "{0} (tổng {1})", "{0} ({1} total)" },
            ["damage"] = new[] { "Máu đã mất", "Health lost" },
            ["life"] = new[] { "Mạng hiện tại", "Current life" },
            ["last.killer"] = new[] { "Lần chết cuối", "Last death" },
            ["coach.ok"] = new[] { "Ổn cả, đi tiếp thôi.", "All good. Carry on." },
            ["killer.player"] = new[] { "người chơi khác", "another player" },
            ["killer.unknown"] = new[] { "không rõ", "unknown" },

            ["tip.hp"] = new[] { "Máu còn {0}%. Lùi lại hồi máu.", "Health at {0}%. Back off and heal." },
            ["tip.food.eat"] = new[] { "Trống {0} ô đồ ăn. Ăn {1}.", "{0} food slot(s) empty. Eat {1}." },
            ["tip.food.none"] = new[] { "Trống {0} ô đồ ăn, trong túi không có món nào khác để ăn.", "{0} food slot(s) empty and no other food in your bag." },
            ["tip.food.refresh"] = new[] { "{0} còn {1}. Ăn lại được rồi.", "{0} has {1} left. You can eat it again." },
            ["tip.food.expiring"] = new[] { "{0} còn {1}, trong túi không có để ăn lại.", "{0} has {1} left and there is none in your bag." },
            ["tip.freezing"] = new[] { "Đang bị lạnh cóng. Uống thuốc kháng lạnh hoặc mặc đồ chống lạnh.", "You are freezing. Drink a frost resistance mead or wear cold-proof gear." },
            ["tip.poisoned"] = new[] { "Đang trúng độc. Đừng đánh tiếp khi máu thấp.", "You are poisoned. Don't keep fighting on low health." },
            ["tip.swamp.drink"] = new[] { "Đang ở Swamp: trong túi có thuốc kháng độc, uống đi.", "In the Swamp: you carry a poison resistance mead, drink it." },
            ["tip.swamp.none"] = new[] { "Đang ở Swamp mà không có thuốc kháng độc.", "In the Swamp without a poison resistance mead." },
            ["tip.repair"] = new[] { "{0} còn {1}% độ bền. Sửa sớm.", "{0} is at {1}% durability. Repair it soon." },
            ["tip.weight"] = new[] { "Túi đồ đầy {0}% sức nặng. Quá tải là không chạy được.", "Carrying {0}% of your limit. Over it you can't run." },
            ["tip.rested"] = new[] { "Chưa có buff Rested. Nghỉ cạnh lửa trong nhà để hồi thể lực nhanh hơn.", "No Rested buff. Rest by a sheltered fire for faster stamina regen." },
            ["tip.armor"] = new[] { "{0} trong túi giáp {1}, cao hơn {2} đang mặc ({3}). Cân nhắc cả hiệu ứng bộ.", "{0} in your bag has {1} armor versus {2} worn ({3}). Weigh set bonuses too." },
            ["tip.skill"] = new[] { "Skill {0} của bạn là {1}, còn {2} đang cầm chỉ {3}. Trận khó nên dùng {4}.", "Your {0} skill is {1} but the {2} in hand is only {3}. Use {4} for hard fights." },
            ["tip.death.killer"] = new[] { "{0} đã giết bạn {1} lần trong {2} lần chết gần nhất. {3}", "{0} killed you {1} times in your last {2} deaths. {3}" },
            ["tip.death.food"] = new[] { "{0}/{1} lần chết gần nhất bạn không ăn đủ 3 món. Ăn đủ trước khi đi.", "In {0} of your last {1} deaths you had fewer than 3 foods. Fill up before leaving." },

            ["advice.Poisoned"] = new[] { "Mang thuốc kháng độc.", "Bring poison resistance." },
            ["advice.Freezing"] = new[] { "Mang thuốc kháng lạnh hoặc áo choàng chống lạnh.", "Bring frost resistance or a warm cape." },
            ["advice.Burning"] = new[] { "Mang thuốc kháng lửa và tránh vũng cháy.", "Bring fire resistance and avoid burning ground." },
            ["advice.Drowning"] = new[] { "Giữ thể lực khi bơi.", "Save stamina when swimming." },
            ["advice.Fall"] = new[] { "Cẩn thận dốc cao.", "Watch out for drops." },
            ["advice.Tree"] = new[] { "Đứng lệch hướng cây đổ.", "Stand clear of falling trees." },
            ["advice.default"] = new[] { "Vào trận với máu đầy, đủ 3 món ăn và chừa thể lực để né.", "Start fights at full health, with 3 foods and stamina left to dodge." },

            ["edit.title"] = new[] { "Chỉnh vị trí: {0}", "Edit layout: {0}" },
            ["edit.mouse"] = new[] { "Kéo bảng bằng chuột trái, chuột phải để ẩn/hiện.", "Drag panels with the left button, right-click to hide or show." },
            ["edit.nomouse"] = new[] { "Nhấn Esc mở menu game để hiện con trỏ, rồi kéo bảng.", "Press Esc to open the game menu and free the cursor, then drag." },
            ["edit.keys"] = new[] { "PgUp/PgDn chọn, mũi tên dịch (Shift nhanh), Delete ẩn/hiện, Home về mặc định, {0} lưu và thoát.", "PgUp/PgDn select, arrows nudge (Shift faster), Delete hide or show, Home reset, {0} save and exit." },
            ["edit.hidden"] = new[] { "(đang ẩn)", "(hidden)" },
        };

        static readonly Dictionary<string, string[]> Skills = new Dictionary<string, string[]>
        {
            ["Swords"] = new[] { "Kiếm", "Swords" }, ["Knives"] = new[] { "Dao", "Knives" },
            ["Clubs"] = new[] { "Chùy", "Clubs" }, ["Polearms"] = new[] { "Atgeir", "Polearms" },
            ["Spears"] = new[] { "Giáo", "Spears" }, ["Axes"] = new[] { "Rìu", "Axes" },
            ["Bows"] = new[] { "Cung", "Bows" }, ["Crossbows"] = new[] { "Nỏ", "Crossbows" },
            ["ElementalMagic"] = new[] { "Phép nguyên tố", "Elemental magic" },
            ["BloodMagic"] = new[] { "Phép máu", "Blood magic" }, ["Unarmed"] = new[] { "Tay không", "Unarmed" },
        };

        public static string Get(string key, params object[] args)
        {
            if (!Table.TryGetValue(key, out var row)) return key;
            var s = row[(int)Language];
            return args.Length == 0 ? s : string.Format(CultureInfo.InvariantCulture, s, args);
        }

        public static string Skill(string id) => Skills.TryGetValue(id, out var row) ? row[(int)Language] : id;

        public static string Advice(string hitType) =>
            Table.ContainsKey("advice." + hitType) ? Get("advice." + hitType) : Get("advice.default");

        public static string Killer(string id, string name, string hitType)
        {
            if (id == "player") return Get("killer.player");
            if (!string.IsNullOrEmpty(name)) return name;
            return string.IsNullOrEmpty(hitType) || hitType == "Undefined" ? Get("killer.unknown") : hitType;
        }

        public static string Num(float v) => v.ToString("0", CultureInfo.InvariantCulture);

        public static string Duration(float seconds)
        {
            var s = seconds < 0 ? 0 : (int)seconds;
            return s >= 3600 ? $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}" : $"{s / 60}:{s % 60:00}";
        }
    }
}
