using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using VikingCoach.Core.Ai;

namespace VikingCoach.Core
{
    public enum GearState { AtHome, Ready, Short, Locked }

    public sealed class Lack { public string Id = "", Name = ""; public int Have, Need, Stage = -1; }

    public sealed class GearIdea
    {
        public CatalogItem Item;
        /// <summary>Cấp sẽ có sau khi làm: 1 là chế mới, lớn hơn là nâng món đang mặc.</summary>
        public int Quality = 1;
        public GearState State;
        public float Gain;
        public bool Target;
        public string Instead = "";
        public List<Lack> Lacks = new List<Lack>();
        public string StationName = "";
        public int StationLevel, StationHave;
        /// <summary>Vật liệu có trong rương nhà nhưng nhân vật chưa từng nhặt, nên game chưa mở công thức.</summary>
        public string Touch = "";
        public int Stage;
    }

    public sealed class GearPlan
    {
        public List<GearIdea> Ideas = new List<GearIdea>();
        public int Stage;
        public PlayStyle Style;
        public List<string> Skills = new List<string>();
        /// <summary>Muốn chơi vũ khí này nhưng chưa có cây nào, nên chưa thể coi là chơi lệch.</summary>
        public bool Switching;
        /// <summary>Bậc sớm nhất có vũ khí của lối chơi này; -1 nếu không biết.</summary>
        public int UnlockStage = -1;
        /// <summary>Loại kháng vùng đang nhắm tới cần mà người chơi chưa có gì để dùng. Rỗng nếu đã ổn.</summary>
        public string MissingResist = "";
        public bool HomeKnown;
        /// <summary>Phiên bản game nếu khác bản mà bảng kiến thức được kiểm tra; rỗng nếu khớp.</summary>
        public string NewerGame = "";
        public string HomeTimeUtc = "";
    }

    /// <summary>
    /// Chọn món nên chế hoặc nâng tiếp theo. Hàm thuần, chạy trên máy, không gọi AI.
    /// Không viết sẵn từng tình huống: chấm điểm từng món theo lối chơi rồi trừ đi điểm món đang mặc, nên món mới của game cũng tính được.
    /// </summary>
    public static class GearPlanner
    {
        static readonly string[] ArmorSlots = { "Helmet", "Chest", "Legs", "Shoulder" };
        static readonly string[] Magic = { "ElementalMagic", "BloodMagic" };

        /// <summary>Phải hơn món đang mặc chừng này điểm thì mới đáng tốn vật liệu.</summary>
        const float MinArmorGain = 1.5f, MinWeaponGain = 0.12f, ResistBonus = 12;

        /// <summary>
        /// Điểm một món giáp. Trọng số chọn để bộ phép thắng giáp dày khi chơi phép, giáp dày thắng khi chơi đỡ đòn, giáp nhẹ thắng khi chơi né.
        /// Chỉnh ở đây thì chạy lại test "Bộ chấm điểm với số liệu thật".
        /// </summary>
        public static float ArmorScore(PlayStyle style, float armor, float move, float eitrRegen)
        {
            switch (style)
            {
                case PlayStyle.Mage: return armor * 0.5f + eitrRegen * 100 + move * 50;
                case PlayStyle.Tank: return armor + move * 30;
                case PlayStyle.Stamina: return armor + move * 150;
                default: return armor + move * 100;
            }
        }

        public static GearPlan Build(PlayerSnapshot s, CoachProfile profile, PlayStyle configured, Catalog catalog, IEnumerable<CraftRecipe> recipes, WorldState world, int max)
        {
            var plan = new GearPlan { Stage = world.Stage, HomeKnown = world.Home != null, HomeTimeUtc = world.Home?.TimeUtc ?? "", NewerGame = world.KnowledgeOutdated ? world.GameVersion : "" };
            var held = s.Items.FirstOrDefault(i => i.Equipped && i.IsWeapon);
            var style = profile.FoodStyle != PlayStyle.Auto ? profile.FoodStyle : profile.Skills.Any(k => Magic.Contains(k)) ? PlayStyle.Mage : configured;
            plan.Style = FoodPlanner.Resolve(style, s);
            var magic = plan.Style == PlayStyle.Mage;
            plan.Skills = profile.Skills.Count > 0 ? profile.Skills : style == PlayStyle.Mage ? Magic.ToList() : held != null ? new List<string> { held.Skill } : new List<string>();
            plan.MissingResist = MissingResist(s, world, catalog, plan.Stage);

            var made = recipes.Where(r => r.Needs.Count > 0).Select(r => new { r, item = catalog.Find(r.ItemId) }).Where(x => x.item != null && x.item.Id == x.r.ItemId).ToList();
            int Have(string id) => s.Items.Where(i => i.Id == id).Sum(i => i.Stack) + (world.Home?.Count(id) ?? 0);
            var bag = new HashSet<string>(s.Items.Select(i => i.Id));

            GearIdea Idea(CatalogItem item, CraftRecipe r, int quality, float gain, string instead)
            {
                var idea = new GearIdea { Item = item, Quality = quality, Gain = gain, Instead = instead, Target = quality == 1 && profile.Targets(item.Id), Stage = r.Stage, StationName = r.StationName, StationLevel = r.StationLevel + quality - 1 };
                idea.StationHave = r.Station.Length == 0 ? idea.StationLevel : world.Stations.TryGetValue(r.Station, out var lv) ? lv : 0;
                if (quality == 1 && !bag.Contains(item.Id) && (world.Home?.Count(item.Id) ?? 0) > 0) { idea.State = GearState.AtHome; return idea; }
                foreach (var n in r.Needs)
                {
                    int need = n.At(quality), have = Have(n.Id);
                    if (need <= 0) continue;
                    if (have > 0 && !world.Known.Contains(n.Id) && idea.Touch.Length == 0) idea.Touch = n.Name;
                    if (have < need) idea.Lacks.Add(new Lack { Id = n.Id, Name = n.Name, Have = have, Need = need, Stage = Knowledge.StageOfMaterial(Brief.Token(n.Id)) });
                }
                idea.State = idea.Lacks.Count == 0 ? GearState.Ready : idea.Lacks.Any(l => l.Have == 0 && !world.Known.Contains(l.Id)) ? GearState.Locked : GearState.Short;
                return idea;
            }

            // Vượt quá chỗ nhóm đang đứng thì không gợi ý, trừ khi người chơi đã mở được công thức.
            // Vật liệu bảng viết tay chưa biết thì cũng coi là ngoài tầm cho tới khi người chơi tự nhặt được.
            bool InReach(Need n) => n.Amount <= 0 || world.Known.Contains(n.Id) || (Knowledge.StageOfIngredient(Brief.Token(n.Id)) is int t && t >= 0 && t <= plan.Stage);
            bool Reachable(CatalogItem i, CraftRecipe r) => world.Known.Contains(i.Id) || (r.Stage >= 0 && r.Stage <= plan.Stage && r.Needs.All(InReach));
            var ideas = new List<GearIdea>();

            // Muốn chơi phép mà nhóm chưa tới vùng có gậy phép thì chọn giáp như lối cân bằng, vì lúc này vẫn phải đánh tay.
            var staffs = made.Where(x => x.item.Skill == "ElementalMagic" && x.r.Stage >= 0).Select(x => x.r.Stage).ToList();
            var armorStyle = magic && staffs.Count > 0 && staffs.Min() > plan.Stage ? PlayStyle.Balanced : plan.Style;

            var need2 = Knowledge.Stages[plan.Stage].Resist;
            var resisted = need2.Length == 0 || s.Items.Where(i => i.Equipped).Any(i => Resists(catalog.Find(i.Id), need2));
            foreach (var slot in ArmorSlots)
            {
                var worn = s.Items.FirstOrDefault(i => i.Equipped && i.Type == slot);
                var wornItem = worn == null ? null : catalog.Find(worn.Id);
                float Bonus(CatalogItem i) => i != null && !resisted && Resists(i, need2) ? ResistBonus : 0;
                // Món người chơi đã nhắm thì so theo đúng ý họ, không xúi đổi sang món khác.
                if (worn != null && profile.Targets(worn.Id)) { AddUpgrade(worn, wornItem); continue; }
                var now = worn == null ? 0 : ArmorScore(armorStyle, worn.Armor, wornItem?.Move ?? 0, wornItem?.EitrRegen ?? 0) + Bonus(wornItem);
                foreach (var x in made.Where(x => x.item.Type == slot && x.item.Id != worn?.Id && !bag.Contains(x.item.Id) && Reachable(x.item, x.r)))
                {
                    var gain = ArmorScore(armorStyle, x.item.Armor, x.item.Move, x.item.EitrRegen) + Bonus(x.item) - now;
                    if (gain >= MinArmorGain || profile.Targets(x.item.Id)) ideas.Add(Idea(x.item, x.r, 1, gain, worn?.Name ?? ""));
                }
                AddUpgrade(worn, wornItem);
            }

            var wanted = plan.Skills.Where(k => k.Length > 0).ToList();
            var own = s.Items.Where(i => i.IsWeapon && wanted.Contains(i.Skill)).ToList();
            var arsenal = made.Where(x => x.item.IsWeapon && wanted.Contains(x.item.Skill) && x.item.TotalDamage > 0).ToList();
            plan.Switching = wanted.Count > 0 && own.Count == 0;
            if (plan.Switching)
            {
                var stages = arsenal.Select(x => x.r.Stage).Where(t => t >= 0).ToList();
                plan.UnlockStage = stages.Count > 0 ? stages.Min() : -1;
            }
            var best = own.OrderByDescending(i => i.Equipped).ThenByDescending(i => catalog.Find(i.Id)?.TotalDamage ?? 0).FirstOrDefault();
            var bestItem = best == null ? null : catalog.Find(best.Id);
            var power = bestItem?.TotalDamage ?? 0;
            var bestStage = made.FirstOrDefault(x => x.item == bestItem)?.r.Stage ?? -1;
            foreach (var x in arsenal.Where(x => !bag.Contains(x.item.Id) && Reachable(x.item, x.r)))
            {
                // Cùng skill nhưng khác kiểu cầm (kiếm một tay với đại kiếm) thì sát thương không so thẳng được.
                if (best != null && x.item.Skill == best.Skill && x.item.Type != best.Type && !profile.Targets(x.item.Id)) continue;
                if (best != null && x.item.Skill != best.Skill) { if (!profile.Targets(x.item.Id)) continue; }
                // Sát thương ghi trên gậy phép là của từng viên đạn, từ 24 tới 240, nên không so được; xét theo bậc.
                var gain = power <= 0 ? 1 : Magic.Contains(x.item.Skill) ? (x.r.Stage > bestStage ? 0.3f : 0) : x.item.TotalDamage / power - 1;
                if (gain >= MinWeaponGain || profile.Targets(x.item.Id)) ideas.Add(Idea(x.item, x.r, 1, gain * 20 + (plan.Switching ? 100 + x.item.TotalDamage / 100 : 0), best?.Name ?? ""));
            }
            AddUpgrade(best, bestItem);

            void AddUpgrade(ItemInfo worn, CatalogItem item)
            {
                if (worn == null || item == null || worn.Quality >= item.MaxQuality) return;
                var r = made.FirstOrDefault(x => x.item == item)?.r;
                if (r == null || r.Needs.All(n => n.PerLevel <= 0)) return;
                // Nâng cấp ít điểm hơn chế món mới, nhưng thường rẻ và làm được ngay.
                var gain = item.IsWeapon ? 1.5f : 0.75f * (ArmorScore(armorStyle, item.ArmorPerLevel, 0, 0) - ArmorScore(armorStyle, 0, 0, 0));
                ideas.Add(Idea(item, r, worn.Quality + 1, gain, worn.Name));
            }

            plan.Ideas = ideas.GroupBy(i => i.Item.IsWeapon ? "Weapon" : i.Item.Type).Select(g => g.OrderByDescending(Rank).First()).OrderByDescending(Rank).Take(max).ToList();
            return plan;
        }

        /// <summary>Lấy từ rương rồi tới làm được ngay, rồi tới gần đủ. Món đã nhắm luôn đứng trước món tự tìm.</summary>
        static float Rank(GearIdea i)
        {
            var ready = i.State == GearState.AtHome ? 1.2f : i.State == GearState.Ready ? (i.StationHave >= i.StationLevel ? 1f : 0.8f)
                : (i.State == GearState.Short ? 0.7f : 0.25f) * (1 - 0.6f * i.Lacks.Average(l => 1 - (float)l.Have / l.Need));
            return (i.Target ? 1000 : 0) + Math.Max(0.5f, i.Gain) * ready;
        }

        static bool Resists(CatalogItem i, string element) => i != null && i.Resist.Any(r => r.StartsWith(element + ":", StringComparison.OrdinalIgnoreCase) && (r.EndsWith("Resistant", StringComparison.Ordinal) || r.EndsWith("Immune", StringComparison.Ordinal)));

        static string MissingResist(PlayerSnapshot s, WorldState w, Catalog c, int stage)
        {
            var st = Knowledge.Stages[stage];
            if (st.Resist.Length == 0) return "";
            if (s.Items.Any(i => Resists(c.Find(i.Id), st.Resist))) return "";
            var owned = s.Items.Select(i => i.Id).Concat(w.Home?.Items.Keys ?? Enumerable.Empty<string>()).Concat(s.Effects.Select(e => e.Id));
            // Nước cốt chưa lên men thì chưa uống được.
            return owned.Where(id => id.IndexOf("base", StringComparison.OrdinalIgnoreCase) < 0).Any(id => st.Potions.Any(p => id.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0)) ? "" : st.Resist;
        }

        // ---------- lời hiện trên bảng ----------

        public static string Say(GearIdea i)
        {
            var name = i.Quality > 1 ? Text.Get("gear.upgrade", i.Item.Name, i.Quality) : i.Item.Name;
            if (i.State == GearState.AtHome) return Text.Get("gear.home", name);
            if (i.Lacks.Count == 0)
            {
                if (i.Touch.Length > 0) return Text.Get("gear.touch", name, i.Touch);
                if (i.StationName.Length == 0) return Text.Get("gear.ready", name);
                return i.StationHave >= i.StationLevel ? Text.Get("gear.ready.at", name, i.StationName, i.StationLevel)
                    : i.StationHave == 0 ? Text.Get("gear.station.none", name, i.StationName, i.StationLevel) : Text.Get("gear.station", name, i.StationName, i.StationLevel, i.StationHave);
            }
            var lacks = i.Lacks.OrderByDescending(l => l.Stage).ToList();
            var parts = lacks.Take(3).Select(l => (l.Need - l.Have) + " " + l.Name + (i.State == GearState.Locked && l.Have == 0 && l.Stage >= 0 ? " (" + Knowledge.BiomeName(l.Stage) + ")" : ""));
            return Text.Get("gear.short", name, string.Join(", ", parts) + (lacks.Count > 3 ? "..." : ""));
        }

        /// <summary>Dòng dẫn khi đang chuyển lối chơi mà chưa tới lúc có đồ. Rỗng nếu không cần.</summary>
        public static string SaySwitch(GearPlan p)
        {
            if (!p.Switching) return "";
            var skill = Text.Skill(p.Skills[0]);
            return p.UnlockStage > p.Stage ? Text.Get("gear.switch.later", skill, Knowledge.BiomeName(p.UnlockStage), Knowledge.BiomeName(p.Stage)) : "";
        }

        // ---------- bản cho AI ----------

        public static string Describe(GearPlan p)
        {
            var l = new List<string>
            {
                "scored for style " + p.Style + (p.Skills.Count > 0 ? ", weapon skills " + string.Join(", ", p.Skills) : "") + "; group is working on " + Knowledge.BiomeName(p.Stage),
                p.HomeKnown ? "home chests counted, last seen " + p.HomeTimeUtc : "home chests not seen yet, only the bag is counted"
            };
            if (p.NewerGame.Length > 0) l.Add("biome order and material sources were checked for game version " + Knowledge.GameVersion + " but the game is " + p.NewerGame + "; stats and recipes are live, treat progression advice with caution");
            if (p.Switching) l.Add("player owns no weapon for this style yet" + (p.UnlockStage > p.Stage ? "; earliest one needs materials from " + Knowledge.BiomeName(p.UnlockStage) + ", so it is not possible now" : ""));
            if (p.MissingResist.Length > 0) l.Add("no " + p.MissingResist + " resistance available for " + Knowledge.BiomeName(p.Stage));
            foreach (var i in p.Ideas)
                l.Add($"{i.Item.Token} | {i.Item.Name} | {i.Item.Type} | " + (i.Quality > 1 ? "upgrade to lv" + i.Quality : "new") + " | "
                    + (i.State == GearState.AtHome ? "already in home chest" : i.State == GearState.Ready ? "all materials available" : "missing " + string.Join(", ", i.Lacks.Select(x => $"{x.Need - x.Have} {x.Name}" + (x.Stage >= 0 ? " from " + Knowledge.BiomeName(x.Stage) : ""))))
                    + (i.State != GearState.AtHome && i.StationHave < i.StationLevel ? $" | needs {i.StationName} lv{i.StationLevel}, has lv{i.StationHave}" : "")
                    + (i.Instead.Length > 0 && i.Quality == 1 ? " | replaces " + i.Instead : "") + " | score gain " + i.Gain.ToString("0.#", CultureInfo.InvariantCulture));
            if (p.Ideas.Count == 0) l.Add("nothing craftable beats the current gear");
            return string.Join("\n", l);
        }
    }
}
