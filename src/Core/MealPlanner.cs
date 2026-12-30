using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using VikingCoach.Core.Ai;

namespace VikingCoach.Core
{
    /// <summary>Một bước chế biến không phải công thức: nướng thịt, nướng bánh, xay bột, ủ rượu.</summary>
    public sealed class Conversion { public string From = "", To = "", ToName = "", FromName = "", StationName = ""; public int Produced = 1; }

    public sealed class Meal
    {
        public CatalogItem Food;
        public int Portions;
        public bool Mine, Team, Feast;
        /// <summary>Thiếu tính tới nguyên liệu gốc: thiếu bánh mì thì ghi là thiếu lúa mạch.</summary>
        public List<Lack> Lacks = new List<Lack>();
        public string StationName = "";
        public int StationLevel, StationHave;
        public bool StationOk => StationHave >= StationLevel;
    }

    public sealed class MealPlan
    {
        public int People = 1, Rounds = 1, Stage;
        public PlayStyle Style;
        public List<Meal> Meals = new List<Meal>();
        /// <summary>Cây nên trồng thêm, gộp từ mọi món ở trên.</summary>
        public List<Lack> Plant = new List<Lack>();
    }

    /// <summary>
    /// Chọn món nên nấu cho bản thân và cả nhóm. Hàm thuần, chạy trên máy, không gọi AI.
    /// Chỉ số món và công thức đọc từ game; chỉ nguồn nguyên liệu là bảng viết tay trong Knowledge.
    /// </summary>
    public sealed class MealPlanner
    {
        public const int FeastPortions = 10;
        readonly Catalog _catalog;
        readonly Dictionary<string, CraftRecipe> _recipes;
        readonly Dictionary<string, Conversion> _conversions;
        readonly Dictionary<string, string> _names = new Dictionary<string, string>();

        /// <summary>Một món ăn kèm nguyên liệu gốc, bàn cần có và mọi thứ có thể đụng tới khi nấu. Tính một lần vì công thức không đổi trong lúc chơi.</summary>
        sealed class Dish { public CatalogItem Food; public List<string> Bases, Parts; public CraftRecipe Station; }
        readonly List<Dish> _dishes;

        public MealPlanner(Catalog catalog, IEnumerable<CraftRecipe> recipes, IEnumerable<Conversion> conversions)
        {
            _catalog = catalog;
            var list = recipes.Where(r => r.Needs.Count > 0).ToList();
            _recipes = list.GroupBy(r => r.ItemId).ToDictionary(g => g.Key, g => g.First());
            _conversions = conversions.Where(c => c.From.Length > 0 && c.From != c.To).GroupBy(c => c.To).ToDictionary(g => g.Key, g => g.First());
            foreach (var n in list.SelectMany(r => r.Needs)) _names[n.Id] = n.Name;
            foreach (var c in _conversions.Values) { _names[c.From] = c.FromName; _names[c.To] = c.ToName; }
            _dishes = catalog.Items.Where(f => f.IsFood).Select(f => new Dish { Food = f, Bases = Bases(f.Id).Keys.ToList(), Station = HardestStation(f.Id), Parts = Parts(f.Id) }).ToList();
        }

        string NameOf(string id) => _names.TryGetValue(id, out var n) && n.Length > 0 ? n : _catalog.Find(id)?.Name ?? id;

        /// <summary>
        /// Lấy n món từ kho; thiếu thì truy ngược cách làm ra nó cho tới nguyên liệu gốc. Phần làm dư trả lại kho.
        /// Kho bị trừ dần, nên hai món dùng chung nguyên liệu không bị đếm trùng.
        /// </summary>
        void Take(string id, int n, Dictionary<string, int> stock, Dictionary<string, int> lacks, HashSet<string> path)
        {
            stock.TryGetValue(id, out var have);
            var use = Math.Min(have, n);
            if (use > 0) stock[id] = have - use;
            n -= use;
            if (n <= 0) return;
            void Lack() { lacks.TryGetValue(id, out var l); lacks[id] = l + n; }
            if (path.Count > 6 || !path.Add(id)) { Lack(); return; }
            int made;
            if (_conversions.TryGetValue(id, out var c))
            {
                var times = (n + c.Produced - 1) / Math.Max(1, c.Produced);
                Take(c.From, times, stock, lacks, path);
                made = times * c.Produced;
            }
            else if (_recipes.TryGetValue(id, out var r))
            {
                var times = (n + r.Amount - 1) / Math.Max(1, r.Amount);
                foreach (var need in r.Needs.Where(x => x.Amount > 0)) Take(need.Id, need.Amount * times, stock, lacks, path);
                made = times * r.Amount;
            }
            else { Lack(); path.Remove(id); return; }
            path.Remove(id);
            if (made > n) { stock.TryGetValue(id, out var left); stock[id] = left + made - n; }
        }

        /// <summary>Nguyên liệu gốc của một món, bất kể đang có gì.</summary>
        Dictionary<string, int> Bases(string id) { var l = new Dictionary<string, int>(); Take(id, 1, new Dictionary<string, int>(), l, new HashSet<string>()); return l; }

        /// <summary>Món đó và mọi thứ nằm trong chuỗi làm ra nó.</summary>
        List<string> Parts(string id)
        {
            var all = new List<string> { id };
            for (var k = 0; k < all.Count; k++)
            {
                if (_conversions.TryGetValue(all[k], out var c)) { if (!all.Contains(c.From)) all.Add(c.From); }
                else if (_recipes.TryGetValue(all[k], out var r)) foreach (var n in r.Needs) if (!all.Contains(n.Id)) all.Add(n.Id);
            }
            return all;
        }

        /// <summary>Bàn cần cấp cao nhất trong cả chuỗi làm ra món.</summary>
        CraftRecipe HardestStation(string id, int depth = 0)
        {
            if (depth > 6) return null;
            if (_conversions.TryGetValue(id, out var c)) return HardestStation(c.From, depth + 1);
            if (!_recipes.TryGetValue(id, out var r)) return null;
            return r.Needs.Select(n => HardestStation(n.Id, depth + 1)).Concat(new[] { r }).Where(x => x != null && x.Station.Length > 0).OrderByDescending(x => x.StationLevel).FirstOrDefault();
        }

        static float Value(char slot, CatalogItem f)
        {
            var v = slot == 'H' ? f.Food + 0.3f * f.FoodStamina : slot == 'S' ? f.FoodStamina + 0.3f * f.Food : f.FoodEitr + 0.3f * f.Food;
            return v * (0.9f + Math.Min(50, f.FoodMinutes) / 300);
        }

        /// <summary>H máu, S thể lực, E eitr. Người chơi thật chia ba ô như vậy, thay vì ăn ba món cùng loại.</summary>
        static string Slots(PlayStyle style)
        {
            switch (style) { case PlayStyle.Mage: return "EEH"; case PlayStyle.Tank: return "HHS"; case PlayStyle.Stamina: return "SSH"; default: return "HSS"; }
        }

        public MealPlan Build(PlayerSnapshot s, PlayStyle style, WorldState world, int people, int rounds)
        {
            people = Math.Max(1, Math.Min(FeastPortions, people));
            rounds = Math.Max(1, rounds);
            var plan = new MealPlan { People = people, Rounds = rounds, Stage = world.Stage, Style = style };
            var stock = new Dictionary<string, int>(world.Home?.Items ?? new Dictionary<string, int>());
            foreach (var i in s.Items) { stock.TryGetValue(i.Id, out var n); stock[i.Id] = n + i.Stack; }

            bool Reach(string id) => world.Known.Contains(id) || stock.ContainsKey(id) || (Knowledge.StageOfIngredient(Brief.Token(id)) is int t && t >= 0 && t <= plan.Stage);
            int Has(CraftRecipe r) => r == null ? 0 : world.Stations.TryGetValue(r.Station, out var lv) ? lv : 0;
            // Độ khó làm của một món, dùng chung cho mọi ô ăn. Nguyên liệu chưa từng thấy, khó gặp, hoặc bàn chưa đủ cấp thì món đó khó làm hơn món thua nó chút ít.
            float Ease(Dish d)
            {
                var v = 1f;
                if (d.Bases.Any(b => !world.Known.Contains(b) && !stock.ContainsKey(b))) v *= 0.75f;
                if (d.Bases.Any(b => Knowledge.IsRare(Brief.Token(b)) && !stock.ContainsKey(b))) v *= 0.8f;
                if (d.Station != null && Has(d.Station) < d.Station.StationLevel) v *= 0.8f;
                var trial = new Dictionary<string, int>(); var lacks = new Dictionary<string, int>();
                foreach (var p in d.Parts) if (stock.TryGetValue(p, out var n)) trial[p] = n;
                Take(d.Food.Id, 1, trial, lacks, new HashSet<string>());
                return v * (1 - 0.15f * lacks.Count / Math.Max(1, d.Bases.Count));
            }

            var foods = _dishes.Where(d => d.Bases.All(Reach))
                // Không có cách làm và không biết kiếm ở đâu (đồ sự kiện, đồ nhặt trong rương) thì đừng khuyên hướng tới.
                .Where(d => !d.Bases.Contains(d.Food.Id) || stock.ContainsKey(d.Food.Id) || Knowledge.SourceOf(d.Food.Token) != Source.Unknown)
                .Select(d => new { f = d.Food, station = d.Station, ease = Ease(d) }).ToList();

            Meal Pick(char slot, bool feast, Func<CatalogItem, bool> skip)
            {
                var best = foods.Where(x => Knowledge.IsFeast(x.f.Token) == feast && !skip(x.f)).Select(x => new { x.f, x.station, fit = Value(slot, x.f) * x.ease })
                    .Where(x => slot != 'E' || x.f.FoodEitr > 0).OrderByDescending(x => x.fit).FirstOrDefault();
                if (best == null) return null;
                return new Meal { Food = best.f, Feast = feast, StationName = best.station?.StationName ?? "", StationLevel = best.station?.StationLevel ?? 0, StationHave = Has(best.station) };
            }

            // Chơi phép mà nhóm chưa mở được đồ ăn cho eitr thì ăn như lối cân bằng.
            var slots = Slots(style == PlayStyle.Mage && !foods.Any(x => x.f.FoodEitr > 0) ? PlayStyle.Balanced : style);
            foreach (var slot in slots)
            {
                var m = Pick(slot, false, f => plan.Meals.Any(x => x.Food == f)) ?? Pick('H', false, f => plan.Meals.Any(x => x.Food == f));
                if (m == null) continue;
                m.Mine = true; m.Portions = rounds;
                plan.Meals.Add(m);
            }
            if (people > 1)
            {
                foreach (var slot in "HS")
                {
                    var m = Pick(slot, false, f => false);
                    if (m == null) continue;
                    var same = plan.Meals.FirstOrDefault(x => x.Food == m.Food);
                    if (same == null) plan.Meals.Add(same = m);
                    same.Team = true; same.Portions = rounds * (same.Mine ? people : people - 1);
                }
                var feast = Pick('H', true, f => false);
                if (feast != null) { feast.Team = true; feast.Portions = FeastPortions; plan.Meals.Add(feast); }
            }

            var plant = new Dictionary<string, int>();
            foreach (var m in plan.Meals)
            {
                var lacks = new Dictionary<string, int>();
                // Một công thức tiệc ra một mâm, mười người ăn được.
                Take(m.Food.Id, m.Feast ? 1 : m.Portions, stock, lacks, new HashSet<string>());
                m.Lacks = lacks.Select(l => new Lack { Id = l.Key, Name = NameOf(l.Key), Need = l.Value, Stage = Knowledge.StageOfIngredient(Brief.Token(l.Key)) }).OrderByDescending(l => l.Need).ToList();
                foreach (var l in lacks.Where(l => Knowledge.SourceOf(Brief.Token(l.Key)) == Source.Farm)) { plant.TryGetValue(l.Key, out var n); plant[l.Key] = n + l.Value; }
            }
            plan.Plant = plant.Select(p => new Lack { Id = p.Key, Name = NameOf(p.Key), Need = p.Value }).OrderByDescending(p => p.Need).ToList();
            return plan;
        }

        // ---------- lời hiện trên bảng ----------

        static string Where(Lack l)
        {
            switch (Knowledge.SourceOf(Brief.Token(l.Id)))
            {
                case Source.Farm: return Text.Get("src.farm");
                case Source.Fish: return Text.Get("src.fish");
                case Source.Sea: return Text.Get("src.sea");
                case Source.Keep: return Text.Get("src.keep");
                case Source.Trade: return Text.Get("src.trade");
                default: return l.Stage >= 0 ? Knowledge.BiomeName(l.Stage) : "";
            }
        }

        static string Stats(CatalogItem f) => string.Join(" ", new[] { ("meal.hp", f.Food), ("meal.st", f.FoodStamina), ("meal.ei", f.FoodEitr) }.Where(x => x.Item2 > 0).OrderByDescending(x => x.Item2).Take(1).Select(x => Text.Get(x.Item1, Text.Num(x.Item2))));

        public static string Say(Meal m)
        {
            var name = Text.Get(m.Feast ? "meal.feast" : "meal.name", m.Food.Name, m.Portions, Stats(m.Food));
            if (m.Lacks.Count > 0)
                return Text.Get("gear.short", name, string.Join(", ", m.Lacks.Take(3).Select(l => { var w = Where(l); return l.Need + " " + l.Name + (w.Length > 0 ? " (" + w + ")" : ""); })) + (m.Lacks.Count > 3 ? "..." : ""));
            return m.StationName.Length == 0 || m.StationOk ? Text.Get("meal.ready", name) : m.StationHave == 0 ? Text.Get("gear.station.none", name, m.StationName, m.StationLevel) : Text.Get("gear.station", name, m.StationName, m.StationLevel, m.StationHave);
        }

        public static string SayMine(MealPlan p) { var mine = p.Meals.Where(m => m.Mine).ToList(); return mine.Count == 0 ? Text.Get("meal.none") : Text.Get("meal.mine", string.Join(", ", mine.Select(m => m.Food.Name))); }
        public static string SayPlant(MealPlan p) => p.Plant.Count == 0 ? "" : Text.Get("meal.plant", string.Join(", ", p.Plant.Take(4).Select(l => l.Need + " " + l.Name)));

        public static string Describe(MealPlan p)
        {
            var l = new List<string> { $"meal plan for style {p.Style}, {p.People} people, {p.Rounds} meals each, ingredients in bag and home chests already subtracted:" };
            foreach (var m in p.Meals)
                l.Add($"{m.Food.Token} | {m.Food.Name} | hp {m.Food.Food:0} st {m.Food.FoodStamina:0} eitr {m.Food.FoodEitr:0} | {(m.Feast ? "feast for the group" : m.Mine && m.Team ? "player and group" : m.Mine ? "player" : "group")} | {m.Portions} portions | "
                    .ToString(CultureInfo.InvariantCulture) + (m.Lacks.Count == 0 ? "ingredients ready" : "missing " + string.Join(", ", m.Lacks.Select(x => x.Need + " " + x.Name + (x.Stage >= 0 ? " from " + Knowledge.BiomeName(x.Stage) : "") + " (" + Knowledge.SourceOf(Brief.Token(x.Id)) + ")")))
                    + (m.StationName.Length > 0 && !m.StationOk ? $" | needs {m.StationName} lv{m.StationLevel}, has lv{m.StationHave}" : ""));
            if (p.Meals.Count == 0) l.Add("no food recipe is reachable yet");
            return string.Join("\n", l);
        }
    }
}
