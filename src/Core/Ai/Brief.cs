using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace VikingCoach.Core.Ai
{
    /// <summary>
    /// Bản tóm tắt nhân vật gửi kèm mỗi câu hỏi. ĐÂY LÀ TOÀN BỘ dữ liệu chơi rời khỏi máy (cùng với kết quả tra cứu của agent).
    /// Không thêm tên nhân vật, người chơi khác, server, tọa độ. Đổi nội dung ở đây thì sửa cả "ai.sent" trong Text.cs và docs/AI_PROVIDERS.md.
    /// </summary>
    public static class Brief
    {
        static string N(float v) => v.ToString("0", CultureInfo.InvariantCulture);
        public static string Token(string id) => id.Replace("$item_", "").Replace("$enemy_", "");

        public static string Player(PlayerSnapshot s, SessionStats st, IReadOnlyList<DeathRecord> deaths, CoachProfile profile, Habits habits, IEnumerable<Tip> tips, WorldState world = null, GearPlan plan = null, MealPlan meals = null)
        {
            var l = new List<string>
            {
                "current hint setup: " + (profile.IsEmpty ? "default, nothing tuned yet" : profile.ToJson()),
                "hints on screen right now: " + Join(tips.Select(t => t.Message)),
                "how they actually play: " + habits.Describe(),
                $"hp {N(s.Health)}/{N(s.MaxHealth)}, stamina {N(s.Stamina)}/{N(s.MaxStamina)}, eitr {N(s.Eitr)}/{N(s.MaxEitr)}, armor {N(s.Armor)}, carry {N(s.Weight)}/{N(s.MaxWeight)}, biome {s.Biome}",
                "equipped: " + Join(s.Items.Where(i => i.Equipped).Select(i => $"{Token(i.Id)} lv{i.Quality}" + (i.UsesDurability ? $" {N(i.DurabilityFraction * 100)}%" : ""))),
                "foods active: " + Join(s.Foods.Select(f => $"{Token(f.Id)} ({Text.Duration(f.Remaining)} left)")),
                "bag gear: " + Join(s.Items.Where(i => !i.Equipped && (i.IsArmorPiece || i.IsWeapon || i.Type == "Shield")).Select(i => $"{Token(i.Id)} lv{i.Quality}").Take(12)),
                "bag food: " + Join(s.Items.Where(i => i.IsFood).Select(i => $"{Token(i.Id)} x{i.Stack}").Distinct().Take(12)),
                "effects: " + Join(s.Effects.Select(e => e.Name).Where(n => n.Length > 0).Take(8)),
                "skills: " + Join(s.Skills.Where(k => k.Value >= 1).OrderByDescending(k => k.Value).Take(10).Select(k => k.Key + " " + N(k.Value))),
                $"this session: {N(st.PlaySeconds / 60)} min, {st.Deaths} deaths" + (s.TotalDeaths >= 0 ? $", {s.TotalDeaths} deaths total" : "")
            };
            if (world != null)
            {
                l.Add("group progress: bosses defeated " + Join(Knowledge.Stages.Where(b => world.Keys.Contains(b.BossKey, System.StringComparer.OrdinalIgnoreCase)).Select(b => b.Boss)) + "; working on " + Knowledge.BiomeName(world.Stage));
                if (world.Home != null)
                    l.Add("materials in home chests (seen " + world.Home.TimeUtc + "): " + Join(world.Home.Items.Where(i => Knowledge.StageOfMaterial(Token(i.Key)) >= 0)
                        .OrderByDescending(i => Knowledge.StageOfMaterial(Token(i.Key))).ThenByDescending(i => i.Value).Take(20).Select(i => Token(i.Key) + " x" + i.Value)));
            }
            // Kèm sẵn để AI khỏi tốn thêm một lượt gọi plan_gear cho lối chơi hiện tại.
            if (plan != null) l.Add("best next gear, computed by the mod:\n" + GearPlanner.Describe(plan));
            if (meals != null) l.Add(MealPlanner.Describe(meals));
            if (deaths.Count > 0)
            {
                l.Add($"last {deaths.Count} deaths: killers {Top(deaths.Select(d => d.KillerId.Length > 0 ? Token(d.KillerId) : d.HitType))}; damage {Top(deaths.Select(d => d.HitType))}; biomes {Top(deaths.Select(d => d.Biome))}");
                l.Add($"at death on average: {deaths.Average(d => d.FoodCount).ToString("0.0", CultureInfo.InvariantCulture)}/3 foods, armor {N(deaths.Average(d => d.Armor))}, max hp {N(deaths.Average(d => d.MaxHealth))}, rested {N(100f * deaths.Count(d => d.Rested) / deaths.Count)}%, survived {N(deaths.Average(d => d.LifeSeconds) / 60)} min");
            }
            else l.Add("no deaths recorded by this mod yet");
            return string.Join("\n", l);
        }

        public static string Deaths(IReadOnlyList<DeathRecord> deaths, int count) => deaths.Count == 0 ? "No deaths recorded." : string.Join("\n",
            deaths.Skip(System.Math.Max(0, deaths.Count - count)).Reverse().Select((d, i) =>
                $"#{i + 1} (newest first) {(d.KillerId.Length > 0 ? Token(d.KillerId) : "unknown")} by {d.HitType} in {d.Biome}, lived {N(d.LifeSeconds / 60)} min, armor {N(d.Armor)}, max hp {N(d.MaxHealth)}, rested {(d.Rested ? "yes" : "no")}, foods [{Token(d.Foods)}], gear [{Token(d.Gear)}]"));

        static string Join(IEnumerable<string> x) { var s = string.Join(", ", x); return s.Length > 0 ? s : "none"; }
        static string Top(IEnumerable<string> x) => string.Join(", ", x.Where(v => v.Length > 0).GroupBy(v => v).OrderByDescending(g => g.Count()).Take(4).Select(g => g.Key + " x" + g.Count()));
    }
}
