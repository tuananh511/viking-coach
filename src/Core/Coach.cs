using System;
using System.Collections.Generic;
using System.Linq;

namespace VikingCoach.Core
{
    public enum Severity { Info, Warning, Critical }

    public sealed class Tip
    {
        public string Key = "";
        public Severity Severity;
        public string Message = "";
    }

    /// <summary>Luật gợi ý. Hàm thuần: cùng đầu vào cho cùng kết quả, không đụng tới game.</summary>
    public static class Coach
    {
        public const int HistoryWindow = 5;

        public static List<Tip> Evaluate(PlayerSnapshot s, IReadOnlyList<DeathRecord> deaths, PlayStyle style, int max)
        {
            var tips = new List<Tip>();
            if (s.Dead) return tips;
            void Add(Severity sev, string key, params object[] args) =>
                tips.Add(new Tip { Key = key, Severity = sev, Message = Text.Get(key, args) });

            if (s.HealthFraction < 0.3f) Add(Severity.Critical, "tip.hp", Text.Num(s.HealthFraction * 100));

            var frost = Has(s, "frostres");
            if (Has(s, "freezing") && !frost) Add(Severity.Critical, "tip.freezing");
            var poisonRes = Has(s, "poisonres");
            if (!poisonRes && Has(s, "poison")) Add(Severity.Critical, "tip.poisoned");
            if (s.Biome == "Swamp" && !poisonRes)
                Add(Severity.Warning, s.Items.Any(i => Contains(i.Id, "poisonres")) ? "tip.swamp.drink" : "tip.swamp.none");

            FoodTips(s, FoodPlanner.Resolve(style, s), Add);

            foreach (var i in s.Items.Where(i => i.Equipped && i.DurabilityFraction < 0.2f).OrderBy(i => i.DurabilityFraction).Take(1))
                Add(i.DurabilityFraction < 0.08f ? Severity.Critical : Severity.Warning, "tip.repair", i.Name, Text.Num(i.DurabilityFraction * 100));

            if (s.MaxWeight > 0 && s.Weight / s.MaxWeight >= 0.9f)
                Add(Severity.Warning, "tip.weight", Text.Num(s.Weight / s.MaxWeight * 100));

            DeathTips(s, deaths, Add);
            BuildTips(s, Add);

            if (!Has(s, "rested")) Add(Severity.Info, "tip.rested");

            // OrderByDescending là sắp xếp ổn định: cùng mức thì giữ thứ tự luật ở trên.
            return tips.OrderByDescending(t => t.Severity).Take(Math.Max(1, max)).ToList();
        }

        static void FoodTips(PlayerSnapshot s, PlayStyle style, AddTip add)
        {
            var free = FoodPlanner.Slots - s.Foods.Count;
            if (free > 0)
            {
                var pick = FoodPlanner.SuggestForEmptySlots(s, style);
                if (pick.Count > 0) add(Severity.Warning, "tip.food.eat", free, string.Join(" + ", pick.Select(p => p.Name)));
                else add(Severity.Warning, "tip.food.none", free);
            }
            var soon = s.Foods.Where(f => f.CanRefresh).OrderBy(f => f.Remaining).FirstOrDefault();
            if (soon == null) return;
            if (s.Items.Any(i => i.Id == soon.Id)) add(Severity.Info, "tip.food.refresh", soon.Name, Text.Duration(soon.Remaining));
            else if (soon.Remaining < 180) add(Severity.Warning, "tip.food.expiring", soon.Name, Text.Duration(soon.Remaining));
        }

        static void DeathTips(PlayerSnapshot s, IReadOnlyList<DeathRecord> deaths, AddTip add)
        {
            var recent = deaths.Skip(Math.Max(0, deaths.Count - HistoryWindow)).ToList();
            // Chỉ nhắc kẻ giết quen mặt khi đang ở đúng vùng từng chết, để gợi ý không thành nhiễu.
            var worst = recent.Where(d => d.Biome == s.Biome && d.KillerId.Length > 0 && d.KillerId != "player")
                .GroupBy(d => d.KillerId).OrderByDescending(g => g.Count()).FirstOrDefault();
            if (worst != null && worst.Count() >= 2)
            {
                var last = worst.Last();
                add(Severity.Warning, "tip.death.killer", Text.Killer(last.KillerId, last.KillerName, last.HitType),
                    worst.Count(), recent.Count, Text.Advice(last.HitType));
            }
            var hungry = recent.Count(d => d.FoodCount < FoodPlanner.Slots);
            if (hungry >= 3 && s.Foods.Count < FoodPlanner.Slots) add(Severity.Warning, "tip.death.food", hungry, recent.Count);
        }

        static void BuildTips(PlayerSnapshot s, AddTip add)
        {
            foreach (var worn in s.Items.Where(i => i.Equipped && i.IsArmorPiece))
            {
                var better = s.Items.Where(i => !i.Equipped && i.Type == worn.Type && i.Armor >= worn.Armor + 1)
                    .OrderByDescending(i => i.Armor).FirstOrDefault();
                if (better == null) continue;
                add(Severity.Info, "tip.armor", better.Name, Text.Num(better.Armor), worn.Name, Text.Num(worn.Armor));
                break;
            }

            var held = s.Items.FirstOrDefault(i => i.Equipped && i.IsWeapon);
            if (held == null || held.Skill.Length == 0) return;
            s.Skills.TryGetValue(held.Skill, out var heldLevel);
            var alt = s.Items.Where(i => !i.Equipped && i.IsWeapon && s.Skills.ContainsKey(i.Skill))
                .OrderByDescending(i => s.Skills[i.Skill]).FirstOrDefault();
            if (alt != null && s.Skills[alt.Skill] >= heldLevel + 15)
                add(Severity.Info, "tip.skill", Text.Skill(alt.Skill), Text.Num(s.Skills[alt.Skill]), held.Name, Text.Num(heldLevel), alt.Name);
        }

        delegate void AddTip(Severity sev, string key, params object[] args);

        static bool Contains(string s, string part) => s.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;

        /// <summary>"poison"/"freezing" không được khớp nhầm với hiệu ứng kháng tương ứng.</summary>
        public static bool Has(PlayerSnapshot s, string part) =>
            s.Effects.Any(e => Contains(e.Id, part) && !Contains(e.Id, part + "res"));
    }
}
