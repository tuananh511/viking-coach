using System;
using System.Collections.Generic;
using System.Linq;

namespace VikingCoach.Core
{
    public enum Tone { Normal, Muted, Good, Warning, Critical, Health, Stamina, Eitr }

    /// <summary>Một dòng trên bảng. Bar >= 0 thì vẽ thanh; Tip thì vẽ dấu màu và cho xuống dòng; Icon là sprite của game.</summary>
    public sealed class Row
    {
        public string Left = "", Right = "";
        public float Bar = -1f;
        public Tone Tone = Tone.Normal;
        public bool Tip, HasIcon;
        public object Icon;
    }

    /// <summary>Ô vuông nhỏ có icon và độ bền, dùng cho bảng trang bị.</summary>
    public sealed class Tile
    {
        public string Name = "";
        public object Icon;
        public int Quality = 1;
        public float Bar = -1f;
        public Tone Tone = Tone.Good;
    }

    public sealed class Panel
    {
        public string Id = "", Title = "";
        /// <summary>Chữ nhỏ bên phải tiêu đề.</summary>
        public string Aside = "";
        public float Width;
        public List<Row> Rows = new List<Row>();
        public List<Tile> Tiles = new List<Tile>();
    }

    /// <summary>Biến dữ liệu thành nội dung bảng. Không chứa kích thước hay màu, việc đó của Hud.</summary>
    public static class PanelBuilder
    {
        public static readonly string[] Ids = { "vitals", "food", "coach", "gear", "session", "craft", "meal" };

        public static List<Panel> Build(PlayerSnapshot s, SessionStats session, List<Tip> tips, string planName = "", GearPlan plan = null, DateTime utcNow = default, MealPlan meals = null) => new List<Panel>
        {
            Vitals(s), Food(s), CoachPanel(tips, planName), Gear(s), Session(s, session), Craft(plan, utcNow), Kitchen(meals)
        };

        static Panel New(string id, float width, string aside) => new Panel { Id = id, Title = Text.Get("panel." + id), Width = width, Aside = aside };

        static Panel Vitals(PlayerSnapshot s)
        {
            var p = New("vitals", 240, s.Biome == "None" ? "" : s.Biome);
            void Bar(string key, float v, float max, Tone tone) => p.Rows.Add(new Row
            { Left = Text.Get(key), Right = Text.Num(v) + " / " + Text.Num(max), Bar = max > 0 ? Clamp01(v / max) : 0, Tone = tone });
            Bar("hp", s.Health, s.MaxHealth, Tone.Health);
            Bar("stamina", s.Stamina, s.MaxStamina, Tone.Stamina);
            if (s.MaxEitr > 0) Bar("eitr", s.Eitr, s.MaxEitr, Tone.Eitr);
            Bar("weight", s.Weight, s.MaxWeight, s.MaxWeight > 0 && s.Weight / s.MaxWeight >= 0.9f ? Tone.Warning : Tone.Muted);
            return p;
        }

        static Panel Food(PlayerSnapshot s)
        {
            var p = New("food", 240, s.Foods.Count + "/" + FoodPlanner.Slots);
            foreach (var f in s.Foods)
                p.Rows.Add(new Row
                {
                    Left = f.Name, Right = Text.Duration(f.Remaining), Bar = Clamp01(f.Fraction), Icon = f.Icon, HasIcon = true,
                    Tone = f.Remaining < 180 ? Tone.Critical : f.CanRefresh ? Tone.Warning : Tone.Good
                });
            for (var i = s.Foods.Count; i < FoodPlanner.Slots; i++)
                p.Rows.Add(new Row { Left = Text.Get("food.empty"), Bar = 0, Tone = Tone.Muted, HasIcon = true });
            return p;
        }

        static Panel CoachPanel(List<Tip> tips, string planName)
        {
            var p = New("coach", 330, planName);
            foreach (var t in tips)
                p.Rows.Add(new Row
                {
                    Left = t.Message, Tip = true,
                    Tone = t.Severity == Severity.Critical ? Tone.Critical : t.Severity == Severity.Warning ? Tone.Warning : Tone.Muted
                });
            if (tips.Count == 0) p.Rows.Add(new Row { Left = Text.Get("coach.ok"), Tone = Tone.Good, Tip = true });
            return p;
        }

        static Panel Gear(PlayerSnapshot s)
        {
            var p = New("gear", 240, Text.Get("armor", Text.Num(s.Armor)));
            foreach (var i in s.Items.Where(i => i.Equipped))
                p.Tiles.Add(new Tile
                {
                    Name = i.Name, Icon = i.Icon, Quality = i.Quality, Bar = i.UsesDurability ? Clamp01(i.DurabilityFraction) : -1,
                    Tone = i.DurabilityFraction < 0.08f ? Tone.Critical : i.DurabilityFraction < 0.2f ? Tone.Warning : Tone.Good
                });
            if (p.Tiles.Count == 0) p.Rows.Add(new Row { Left = Text.Get("gear.none"), Tone = Tone.Muted });
            return p;
        }

        static Panel Craft(GearPlan plan, DateTime now)
        {
            var p = New("craft", 300, plan == null ? "" : Knowledge.BiomeName(plan.Stage));
            void Line(string text, Tone tone) { if (text.Length > 0) p.Rows.Add(new Row { Left = text, Tip = true, Tone = tone }); }
            if (plan == null) { Line(Text.Get("craft.wait"), Tone.Muted); return p; }
            Line(GearPlanner.SaySwitch(plan), Tone.Muted);
            if (plan.MissingResist.Length > 0) Line(Text.Get("craft.resist", Knowledge.BiomeName(plan.Stage), Text.Get("resist." + plan.MissingResist)), Tone.Warning);
            foreach (var i in plan.Ideas)
                Line(GearPlanner.Say(i), i.State == GearState.AtHome || (i.State == GearState.Ready && i.StationHave >= i.StationLevel) ? Tone.Good : i.State == GearState.Locked ? Tone.Muted : Tone.Warning);
            if (plan.Ideas.Count == 0) Line(Text.Get("craft.none"), Tone.Good);
            if (plan.NewerGame.Length > 0) Line(Text.Get("craft.version", plan.NewerGame, Knowledge.GameVersion), Tone.Muted);
            if (!plan.HomeKnown) Line(Text.Get("craft.nohome"), Tone.Muted);
            else if (DateTime.TryParse(plan.HomeTimeUtc, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal, out var seen) && (now - seen).TotalMinutes >= 10)
                Line(Text.Get("craft.old", Text.Ago((float)(now - seen).TotalMinutes)), Tone.Muted);
            return p;
        }

        static Panel Kitchen(MealPlan plan)
        {
            var p = New("meal", 300, plan == null ? "" : Text.Get("meal.aside", plan.People, plan.Rounds));
            void Line(string text, Tone tone) { if (text.Length > 0) p.Rows.Add(new Row { Left = text, Tip = true, Tone = tone }); }
            if (plan == null) { Line(Text.Get("craft.wait"), Tone.Muted); return p; }
            Line(MealPlanner.SayMine(plan), Tone.Muted);
            foreach (var m in plan.Meals) Line(MealPlanner.Say(m), m.Lacks.Count == 0 && (m.StationName.Length == 0 || m.StationOk) ? Tone.Good : Tone.Warning);
            Line(MealPlanner.SayPlant(plan), Tone.Muted);
            return p;
        }

        static Panel Session(PlayerSnapshot s, SessionStats st)
        {
            var p = New("session", 240, Text.Duration(st.PlaySeconds));
            void Kv(string key, string v) => p.Rows.Add(new Row { Left = Text.Get(key), Right = v });
            Kv("life", Text.Duration(st.LifeSeconds));
            Kv("deaths.session", s.TotalDeaths >= 0 ? Text.Get("deaths.value", st.Deaths, s.TotalDeaths) : st.Deaths.ToString());
            Kv("damage", Text.Num(st.HealthLost));
            if (st.LastDeath != null) Kv("last.killer", Text.Killer(st.LastDeath.KillerId, st.LastDeath.KillerName, st.LastDeath.HitType));
            return p;
        }

        static float Clamp01(float v) => Math.Max(0f, Math.Min(1f, v));
    }

    /// <summary>
    /// Vị trí lưu dạng tỉ lệ 0..1 của khoảng trống còn lại: 0 = sát trái/trên, 1 = sát phải/dưới.
    /// "anchor" là kích thước dùng để tính khoảng trống. Chiều dọc dùng một số cố định thay cho chiều cao thật,
    /// để mép trên đứng yên khi bảng dài ngắn khác nhau; bảng chỉ bị đẩy lên khi sắp tràn đáy màn hình.
    /// </summary>
    public static class PanelLayout
    {
        public static float ToPixel(float norm, float size, float screen, float anchor)
        {
            var px = Math.Max(0, Math.Min(1, norm)) * Math.Max(0, screen - anchor);
            return (float)Math.Round(Math.Min(px, Math.Max(0, screen - size)));
        }

        public static float FromPixel(float px, float size, float screen, float anchor)
        {
            if (screen - anchor <= 0) return 0;
            // Chạm mép dưới/phải thì ghi hẳn 1, để bảng luôn bám mép dù sau đó đổi kích thước.
            return px >= screen - size ? 1 : Math.Max(0, px / (screen - anchor));
        }

        /// <summary>Hút px về mốc gần nhất nếu cách không quá range.</summary>
        public static float Snap(float px, float range, IEnumerable<float> targets)
        {
            var best = px;
            foreach (var t in targets)
                if (Math.Abs(t - px) <= range && (best == px || Math.Abs(t - px) < Math.Abs(best - px))) best = t;
            return best;
        }

        public static readonly Dictionary<string, float[]> Defaults = new Dictionary<string, float[]>
        {
            ["vitals"] = new[] { 0.01f, 0.17f }, ["food"] = new[] { 0.01f, 0.37f }, ["coach"] = new[] { 0.01f, 0.63f },
            ["gear"] = new[] { 0.99f, 0.36f }, ["session"] = new[] { 0.99f, 0.54f }, ["craft"] = new[] { 0.99f, 0.76f }, ["meal"] = new[] { 0.79f, 0.76f },
        };
    }
}
