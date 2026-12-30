using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace VikingCoach.Core.Ai
{
    /// <summary>Chỉ số gốc của một món đồ, đọc từ ObjectDB của bản game đang chạy.</summary>
    public sealed class CatalogItem
    {
        public string Id = "", Name = "", Type = "", Skill = "";
        public int MaxQuality = 1;
        public float Armor, ArmorPerLevel, Weight, Move, EitrRegen;
        public float Food, FoodStamina, FoodEitr, FoodMinutes;
        public float AttackStamina, AttackEitr, Block;
        /// <summary>Loại sát thương tới giá trị, ví dụ "slash" tới 55.</summary>
        public Dictionary<string, float> Damage = new Dictionary<string, float>();
        /// <summary>"Fire:Resistant"...</summary>
        public List<string> Resist = new List<string>();
        public string SetId = "", SetEffect = "", Effect = "";
        public int SetSize;
        /// <summary>Nhân vật đã mở khóa công thức hoặc từng nhặt món này.</summary>
        public bool Known;

        public string Token => Id.StartsWith("$item_") ? Id.Substring(6) : Id;
        public bool IsArmor => Type == "Helmet" || Type == "Chest" || Type == "Legs" || Type == "Shoulder";
        public bool IsWeapon => Type.Contains("Weapon") || Type == "Bow";
        /// <summary>Thịt sống, bột và bánh chưa nướng cũng có chỉ số ăn trong dữ liệu game, nhưng không ăn được.</summary>
        public bool IsFood => Type == "Consumable" && FoodMinutes > 0 && Food + FoodStamina + FoodEitr > 0;
        public float ArmorAt(int quality) => Armor + Math.Max(0, Math.Min(quality, MaxQuality) - 1) * ArmorPerLevel;
        public float TotalDamage => Damage.Where(d => d.Key != "chop" && d.Key != "pickaxe").Sum(d => d.Value);
    }

    /// <summary>Phần tính toán giao cho mã làm, vì model ngôn ngữ hay cộng sai và bịa chỉ số.</summary>
    public sealed class Catalog
    {
        const int MaxRows = 14;
        readonly List<CatalogItem> _items;
        readonly Dictionary<string, CatalogItem> _index = new Dictionary<string, CatalogItem>(StringComparer.OrdinalIgnoreCase);
        /// <summary>Trùng token thì lấy bản có chỉ số ăn, vì mâm tiệc có hai bản cùng tên.</summary>
        public Catalog(IEnumerable<CatalogItem> items)
        {
            _items = items.GroupBy(i => i.Id).Select(g => g.OrderByDescending(i => i.IsFood).First()).ToList();
            // Thứ tự ưu tiên: mã đầy đủ, mã ngắn, rồi tới tên. Trùng thì giữ món đứng trước.
            foreach (var i in _items) { if (!_index.ContainsKey(i.Id)) _index[i.Id] = i; }
            foreach (var i in _items) { if (!_index.ContainsKey(i.Token)) _index[i.Token] = i; }
            foreach (var i in _items) { if (!_index.ContainsKey(i.Name)) _index[i.Name] = i; }
        }
        public int Count => _items.Count;
        public IReadOnlyList<CatalogItem> Items => _items;

        public CatalogItem Find(string id) => _index.TryGetValue(id.Trim(), out var i) ? i : null;

        static string N(float v) => v.ToString("0.#", CultureInfo.InvariantCulture);
        static string Pct(float v) => (v * 100).ToString("+0;-0;0", CultureInfo.InvariantCulture) + "%";

        public static string Row(CatalogItem i)
        {
            var p = new List<string> { i.Token, i.Name, i.Type };
            if (i.Armor > 0) p.Add("armor " + N(i.Armor) + (i.MaxQuality > 1 ? ".." + N(i.ArmorAt(i.MaxQuality)) + " at lv" + i.MaxQuality : ""));
            if (i.IsWeapon) p.Add("skill " + i.Skill);
            if (i.Damage.Count > 0) p.Add("dmg " + string.Join("+", i.Damage.Select(d => N(d.Value) + " " + d.Key)));
            if (i.AttackStamina > 0) p.Add("stamina/attack " + N(i.AttackStamina));
            if (i.AttackEitr > 0) p.Add("eitr/attack " + N(i.AttackEitr));
            if (i.Block > 0 && (i.IsWeapon || i.Type == "Shield")) p.Add("block " + N(i.Block));
            if (Math.Abs(i.Move) > 0.001f) p.Add("move " + Pct(i.Move));
            if (Math.Abs(i.EitrRegen) > 0.001f) p.Add("eitr regen " + Pct(i.EitrRegen));
            if (i.IsFood) p.Add("hp " + N(i.Food) + " st " + N(i.FoodStamina) + " eitr " + N(i.FoodEitr) + " " + N(i.FoodMinutes) + "min");
            if (i.Resist.Count > 0) p.Add(string.Join(",", i.Resist));
            if (i.SetSize > 0) p.Add("set " + i.SetId + " x" + i.SetSize + (i.SetEffect.Length > 0 ? " (" + i.SetEffect + ")" : ""));
            if (i.Effect.Length > 0) p.Add("effect: " + i.Effect);
            p.Add("wt " + N(i.Weight));
            p.Add(i.Known ? "known" : "not discovered");
            return string.Join(" | ", p);
        }

        public string Search(string kind, string query, bool knownOnly)
        {
            kind = (kind ?? "").ToLowerInvariant();
            IEnumerable<CatalogItem> q = _items;
            switch (kind)
            {
                case "armor": q = q.Where(i => i.IsArmor); break;
                case "weapon": q = q.Where(i => i.IsWeapon); break;
                case "magic": q = q.Where(i => i.Skill == "ElementalMagic" || i.Skill == "BloodMagic" || i.EitrRegen > 0 || i.FoodEitr > 0); break;
                case "shield": q = q.Where(i => i.Type == "Shield"); break;
                case "food": q = q.Where(i => i.IsFood); break;
                case "accessory": q = q.Where(i => i.Type == "Utility" || i.Type == "Trinket"); break;
                case "potion": q = q.Where(i => i.Type == "Consumable" && !i.IsFood); break;
            }
            var words = (query ?? "").Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
            // Ghép được càng nhiều từ càng xếp trước; không từ nào khớp thì bỏ.
            var ranked = q.Where(i => !knownOnly || i.Known)
                .Select(i => new { i, hit = words.Count(w => Row(i).IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0) })
                .Where(x => words.Length == 0 || x.hit > 0)
                .OrderByDescending(x => x.hit).ThenByDescending(x => x.i.Known).ThenByDescending(x => Power(x.i)).Select(x => x.i).ToList();
            if (ranked.Count == 0) return knownOnly ? "No discovered item matches. Retry with known_only=false to see undiscovered ones." : "No item matches. Try fewer words or another kind.";
            var rows = string.Join("\n", ranked.Take(MaxRows).Select(Row));
            return ranked.Count > MaxRows ? rows + "\n(" + (ranked.Count - MaxRows) + " more, narrow the query)" : rows;
        }

        static float Power(CatalogItem i) => i.ArmorAt(i.MaxQuality) + i.TotalDamage + (i.IsFood ? i.Food + i.FoodStamina + i.FoodEitr : 0) + i.EitrRegen * 100;

        /// <summary>
        /// Sát thương nhận vào theo công thức giáp của game: giáp từ nửa đòn trở lên thì còn đòn²/(4×giáp), ngược lại là đòn trừ giáp.
        /// </summary>
        public static float DamageTaken(float hit, float armor) => armor < hit / 2 ? hit - armor : hit * hit / (4 * armor);

        /// <summary>Cộng tổng một bộ đồ và món ăn. quality 0 = cấp tối đa.</summary>
        public string Evaluate(IEnumerable<string> ids, int quality)
        {
            var found = new List<CatalogItem>();
            var unknown = new List<string>();
            foreach (var id in ids) { var i = Find(id); if (i == null) unknown.Add(id); else found.Add(i); }
            if (found.Count == 0) return "Unknown items: " + string.Join(", ", unknown) + ". Use ids from search_items.";

            float armor = found.Where(i => i.IsArmor).Sum(i => i.ArmorAt(quality <= 0 ? i.MaxQuality : quality));
            var worn = found.Where(i => !i.IsFood).ToList();
            var food = found.Where(i => i.IsFood).ToList();
            var lines = new List<string>
            {
                "items: " + string.Join(", ", found.Select(i => i.Name + (i.Known ? "" : " (not discovered)"))),
                "armor " + N(armor) + ", move speed " + Pct(worn.Sum(i => i.Move)) + ", eitr regen " + Pct(worn.Sum(i => i.EitrRegen)) + ", weight " + N(worn.Sum(i => i.Weight)),
                "damage taken from one hit of 40/80/120: " + string.Join("/", new[] { 40f, 80f, 120f }.Select(h => N(DamageTaken(h, armor)))) + " (before resistances)"
            };
            if (food.Count > 0)
                lines.Add("food adds hp " + N(food.Sum(i => i.Food)) + ", stamina " + N(food.Sum(i => i.FoodStamina)) + ", eitr " + N(food.Sum(i => i.FoodEitr)) + (food.Count > FoodPlanner.Slots ? " (only 3 foods can be active!)" : ""));
            var resist = worn.SelectMany(i => i.Resist).Distinct().ToList();
            if (resist.Count > 0) lines.Add("resist: " + string.Join(", ", resist));
            foreach (var set in worn.Where(i => i.SetSize > 0).GroupBy(i => i.SetId))
                lines.Add("set " + set.Key + ": " + set.Count() + "/" + set.First().SetSize + (set.Count() >= set.First().SetSize ? " ACTIVE " : " incomplete ") + set.First().SetEffect);
            foreach (var clash in worn.Where(i => i.IsArmor).GroupBy(i => i.Type).Where(g => g.Count() > 1))
                lines.Add("INVALID: " + clash.Count() + " items share slot " + clash.Key);
            if (unknown.Count > 0) lines.Add("unknown ids ignored: " + string.Join(", ", unknown));
            return string.Join("\n", lines);
        }
    }
}
