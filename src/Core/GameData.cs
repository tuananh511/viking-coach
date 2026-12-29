using System;
using System.Collections.Generic;
using System.Linq;
using VikingCoach.Core.Ai;

namespace VikingCoach.Core
{
    /// <summary>
    /// Xuất chỉ số và công thức của đúng bản game đang chạy ra một file, để đối chiếu bảng viết tay khi game đổi phiên bản.
    /// Chỉ có dữ liệu của game, không có gì của người chơi. Đừng commit file này: đó là dữ liệu của game.
    /// </summary>
    public static class GameData
    {
        public static string FileName(string version) => "gamedata-" + version + ".json";

        public static string Write(string version, Catalog catalog, IEnumerable<CraftRecipe> recipes, IEnumerable<Conversion> conversions) => MiniJson.Write(new Dictionary<string, object>
        {
            ["version"] = version,
            ["items"] = catalog.Items.Select(i => (object)new Dictionary<string, object>
            {
                ["id"] = i.Id, ["name"] = i.Name, ["type"] = i.Type, ["skill"] = i.Skill, ["armor"] = (double)i.Armor, ["armorPerLevel"] = (double)i.ArmorPerLevel, ["maxQuality"] = (double)i.MaxQuality, ["move"] = (double)i.Move,
                ["eitrRegen"] = (double)i.EitrRegen, ["damage"] = (double)i.TotalDamage, ["hp"] = (double)i.Food, ["stamina"] = (double)i.FoodStamina, ["eitr"] = (double)i.FoodEitr, ["minutes"] = (double)i.FoodMinutes, ["resist"] = i.Resist
            }).ToList(),
            ["recipes"] = recipes.Select(r => (object)new Dictionary<string, object>
            {
                ["item"] = r.ItemId, ["amount"] = (double)r.Amount, ["station"] = r.Station, ["level"] = (double)r.StationLevel, ["idol"] = (double)r.IdolTier,
                ["needs"] = r.Needs.Select(n => (object)new Dictionary<string, object> { ["id"] = n.Id, ["name"] = n.Name, ["n"] = (double)n.Amount, ["perLevel"] = (double)n.PerLevel }).ToList()
            }).ToList(),
            ["conversions"] = conversions.Select(c => (object)new Dictionary<string, object> { ["from"] = c.From, ["to"] = c.To, ["station"] = c.StationName, ["n"] = (double)c.Produced }).ToList()
        });

        public static void Read(string json, out string version, out Catalog catalog, out List<CraftRecipe> recipes, out List<Conversion> conversions)
        {
            var root = MiniJson.Parse(json);
            float F(object o, string k) => MiniJson.Get(o, k) is double d ? (float)d : 0;
            string S(object o, string k) => MiniJson.Str(o, k);
            version = S(root, "version");
            catalog = new Catalog(MiniJson.List(root, "items").Select(i =>
            {
                var c = new CatalogItem
                {
                    Id = S(i, "id"), Name = S(i, "name"), Type = S(i, "type"), Skill = S(i, "skill"), Armor = F(i, "armor"), ArmorPerLevel = F(i, "armorPerLevel"), MaxQuality = (int)F(i, "maxQuality"), Move = F(i, "move"),
                    EitrRegen = F(i, "eitrRegen"), Food = F(i, "hp"), FoodStamina = F(i, "stamina"), FoodEitr = F(i, "eitr"), FoodMinutes = F(i, "minutes"), Resist = MiniJson.Strings(i, "resist")
                };
                if (F(i, "damage") > 0) c.Damage["all"] = F(i, "damage");
                return c;
            }));
            recipes = MiniJson.List(root, "recipes").Select(r => new CraftRecipe
            {
                ItemId = S(r, "item"), Amount = Math.Max(1, (int)F(r, "amount")), Station = S(r, "station"), StationName = S(r, "station"), StationLevel = (int)F(r, "level"), IdolTier = (int)F(r, "idol"),
                Needs = MiniJson.List(r, "needs").Select(n => new Need { Id = S(n, "id"), Name = S(n, "name"), Amount = (int)F(n, "n"), PerLevel = (int)F(n, "perLevel") }).ToList()
            }).ToList();
            conversions = MiniJson.List(root, "conversions").Select(c => new Conversion { From = S(c, "from"), To = S(c, "to"), StationName = S(c, "station"), Produced = Math.Max(1, (int)F(c, "n")) }).ToList();
        }

        /// <summary>Những gì bảng viết tay chưa theo kịp bản game này. Rỗng nghĩa là không thấy gì phải sửa.</summary>
        public static List<string> Check(Catalog catalog, IReadOnlyList<CraftRecipe> recipes, IReadOnlyList<Conversion> conversions)
        {
            var r = new List<string>();
            var gear = recipes.Where(x => catalog.Find(x.ItemId) is CatalogItem i && i.Id == x.ItemId && (i.IsArmor || i.IsWeapon)).ToList();
            foreach (var x in gear.Where(x => x.Stage < 0)) r.Add("no stage for gear " + x.ItemId + ": " + string.Join(", ", x.Needs.Select(n => n.Id)));
            var forged = new HashSet<string>(recipes.Select(x => x.ItemId).Concat(conversions.Select(c => c.To)));
            foreach (var g in gear.SelectMany(x => x.Needs.Where(n => n.Amount > 0 && !forged.Contains(n.Id) && !n.Id.StartsWith("$animal_") && Knowledge.StageOfIngredient(Brief.Token(n.Id)) < 0).Select(n => new { n.Id, x.ItemId })).GroupBy(x => x.Id))
                r.Add("no source for gear material (hidden until picked up) " + g.Key + ", used by " + string.Join(", ", g.Take(3).Select(x => x.ItemId)));
            var made = new HashSet<string>(recipes.Select(x => x.ItemId).Concat(conversions.Select(c => c.To)));
            var todo = new Queue<string>(catalog.Items.Where(i => i.IsFood).Select(i => i.Id)); var seen = new HashSet<string>(todo);
            while (todo.Count > 0)
            {
                var id = todo.Dequeue();
                var parts = conversions.Where(c => c.To == id).Select(c => c.From).Concat(recipes.Where(x => x.ItemId == id).SelectMany(x => x.Needs.Select(n => n.Id))).ToList();
                foreach (var p in parts.Where(seen.Add)) todo.Enqueue(p);
                if (!made.Contains(id) && Knowledge.StageOfIngredient(Brief.Token(id)) < 0) r.Add("no source for food ingredient " + id);
            }
            return r;
        }
    }
}
