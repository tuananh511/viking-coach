using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using VikingCoach.Core.Ai;

namespace VikingCoach.Core
{
    /// <summary>Nhắc nhở riêng do AI soạn theo lời người chơi. Mọi điều kiện đặt ra phải cùng đúng thì mới hiện. Chạy tại chỗ, không gọi AI.</summary>
    public sealed class Reminder
    {
        public const int MaxLength = 140;
        public string Message = "", Biome = "", WeaponSkill = "", HasEffect = "", MissingEffect = "", Wearing = "", NotWearing = "", InBag = "";
        /// <summary>Phần trăm, hoặc số món/chỉ số giáp. 0 = không dùng.</summary>
        public float HpBelow, StaminaBelow, EitrBelow, WeightAbove, FoodsBelow, ArmorBelow;
        public bool Important;

        public bool HasCondition => Biome.Length + WeaponSkill.Length + HasEffect.Length + MissingEffect.Length + Wearing.Length + NotWearing.Length + InBag.Length > 0
            || HpBelow + StaminaBelow + EitrBelow + WeightAbove + FoodsBelow + ArmorBelow > 0;

        static bool Under(float value, float max, float percent) => percent <= 0 || (max > 0 && value / max * 100 < percent);
        static bool Same(string id, string token) => Brief.Token(id).Equals(token, StringComparison.OrdinalIgnoreCase);

        public bool Matches(PlayerSnapshot s) =>
            (Biome.Length == 0 || Biome.Equals(s.Biome, StringComparison.OrdinalIgnoreCase))
            && (WeaponSkill.Length == 0 || s.Items.Any(i => i.Equipped && i.Skill.Equals(WeaponSkill, StringComparison.OrdinalIgnoreCase)))
            && (HasEffect.Length == 0 || Coach.Has(s, HasEffect)) && (MissingEffect.Length == 0 || !Coach.Has(s, MissingEffect))
            && (Wearing.Length == 0 || s.Items.Any(i => i.Equipped && Same(i.Id, Wearing)))
            && (NotWearing.Length == 0 || !s.Items.Any(i => i.Equipped && Same(i.Id, NotWearing)))
            && (InBag.Length == 0 || s.Items.Any(i => !i.Equipped && Same(i.Id, InBag)))
            && Under(s.Health, s.MaxHealth, HpBelow) && Under(s.Stamina, s.MaxStamina, StaminaBelow) && Under(s.Eitr, s.MaxEitr, EitrBelow)
            && (WeightAbove <= 0 || (s.MaxWeight > 0 && s.Weight / s.MaxWeight * 100 > WeightAbove))
            && (FoodsBelow <= 0 || s.Foods.Count < FoodsBelow) && (ArmorBelow <= 0 || s.Armor < ArmorBelow);

        static readonly string[] Texts = { "biome", "weapon_skill", "has_effect", "missing_effect", "wearing", "not_wearing", "in_bag" };
        static readonly string[] Numbers = { "hp_below", "stamina_below", "eitr_below", "weight_above", "foods_below", "armor_below" };
        public static bool IsKnownField(string k) => k == "text" || k == "important" || Texts.Contains(k) || Numbers.Contains(k);

        static float N(object o, string k) => MiniJson.Get(o, k) is double d ? (float)Math.Max(0, Math.Min(1000, d)) : 0;

        public static Reminder From(object o) => new Reminder
        {
            Message = MiniJson.Str(o, "text").Replace('\n', ' ').Trim(), Biome = MiniJson.Str(o, "biome"), WeaponSkill = MiniJson.Str(o, "weapon_skill"),
            HasEffect = MiniJson.Str(o, "has_effect"), MissingEffect = MiniJson.Str(o, "missing_effect"), Wearing = Brief.Token(MiniJson.Str(o, "wearing")),
            NotWearing = Brief.Token(MiniJson.Str(o, "not_wearing")), InBag = Brief.Token(MiniJson.Str(o, "in_bag")),
            HpBelow = N(o, "hp_below"), StaminaBelow = N(o, "stamina_below"), EitrBelow = N(o, "eitr_below"), WeightAbove = N(o, "weight_above"),
            FoodsBelow = N(o, "foods_below"), ArmorBelow = N(o, "armor_below"), Important = MiniJson.Get(o, "important") is bool b && b
        };

        public Dictionary<string, object> ToJson()
        {
            var d = new Dictionary<string, object> { ["text"] = Message };
            void T(string k, string v) { if (v.Length > 0) d[k] = v; }
            void F(string k, float v) { if (v > 0) d[k] = (double)v; }
            T("biome", Biome); T("weapon_skill", WeaponSkill); T("has_effect", HasEffect); T("missing_effect", MissingEffect);
            T("wearing", Wearing); T("not_wearing", NotWearing); T("in_bag", InBag);
            F("hp_below", HpBelow); F("stamina_below", StaminaBelow); F("eitr_below", EitrBelow); F("weight_above", WeightAbove); F("foods_below", FoodsBelow); F("armor_below", ArmorBelow);
            if (Important) d["important"] = true;
            return d;
        }

        /// <summary>Điều kiện viết ngắn cho người đọc, ví dụ "Swamp, máu &lt; 50%".</summary>
        public string When()
        {
            string P(float v) => v.ToString("0", CultureInfo.InvariantCulture);
            var p = new List<string>();
            if (Biome.Length > 0) p.Add(Biome);
            if (WeaponSkill.Length > 0) p.Add(Text.Get("when.weapon", Text.Skill(WeaponSkill)));
            if (HpBelow > 0) p.Add(Text.Get("hp") + " < " + P(HpBelow) + "%");
            if (StaminaBelow > 0) p.Add(Text.Get("stamina") + " < " + P(StaminaBelow) + "%");
            if (EitrBelow > 0) p.Add("Eitr < " + P(EitrBelow) + "%");
            if (WeightAbove > 0) p.Add(Text.Get("weight") + " > " + P(WeightAbove) + "%");
            if (FoodsBelow > 0) p.Add(Text.Get("panel.food") + " < " + P(FoodsBelow));
            if (ArmorBelow > 0) p.Add(Text.Get("armor", "< " + P(ArmorBelow)));
            if (HasEffect.Length > 0) p.Add("+" + HasEffect);
            if (MissingEffect.Length > 0) p.Add("-" + MissingEffect);
            if (Wearing.Length > 0) p.Add(Text.Get("when.wearing", Wearing));
            if (NotWearing.Length > 0) p.Add(Text.Get("when.notwearing", NotWearing));
            if (InBag.Length > 0) p.Add(Text.Get("when.inbag", InBag));
            return string.Join(", ", p);
        }
    }

    /// <summary>
    /// Hồ sơ lối chơi: kết quả của cuộc trò chuyện với AI, đứng giữa AI và khung gợi ý.
    /// AI chỉ được sửa qua Apply(), nơi mọi giá trị đều bị kiểm tra. Coach đọc hồ sơ này cùng các luật có sẵn.
    /// </summary>
    public sealed class CoachProfile
    {
        public const int MaxReminders = 8, MaxItems = 10;

        /// <summary>Tên AI dùng tới tiền tố khóa gợi ý được phép tắt (nhiều khóa cách nhau bằng |). Cảnh báo nguy hiểm (máu thấp, lạnh cóng, trúng độc) cố ý không có ở đây.</summary>
        public static readonly Dictionary<string, string> Mutable = new Dictionary<string, string>
        {
            ["rested"] = "tip.rested", ["weight"] = "tip.weight", ["armor_upgrade"] = "tip.armor", ["weapon_skill"] = "tip.skill", ["food_refresh"] = "tip.food.refresh",
            ["food_empty"] = "tip.food.eat|tip.food.none", ["death_food"] = "tip.death.food", ["death_killer"] = "tip.death.killer", ["swamp_poison"] = "tip.swamp", ["repair"] = "tip.repair"
        };

        static readonly string[] SkillIds = { "Swords", "Knives", "Clubs", "Polearms", "Spears", "Axes", "Bows", "Crossbows", "ElementalMagic", "BloodMagic", "Unarmed" };

        public string Name = "", Goal = "", UpdatedUtc = "";
        public PlayStyle FoodStyle = PlayStyle.Auto;
        public List<string> Skills = new List<string>(), Items = new List<string>(), Muted = new List<string>();
        public float HpWarn = 30;
        public List<Reminder> Reminders = new List<Reminder>();

        public bool IsEmpty => Name.Length + Goal.Length + Skills.Count + Items.Count + Muted.Count + Reminders.Count == 0 && FoodStyle == PlayStyle.Auto && HpWarn == 30;
        public bool Mutes(string tipKey) => Muted.Any(m => Mutable.TryGetValue(m, out var keys) && keys.Split('|').Any(k => tipKey.StartsWith(k, StringComparison.Ordinal)));
        public bool Targets(string itemId) => Items.Contains(Brief.Token(itemId), StringComparer.OrdinalIgnoreCase);

        public string ToJson() => MiniJson.Write(new Dictionary<string, object>
        {
            ["name"] = Name, ["goal"] = Goal, ["food_style"] = FoodStyle.ToString(), ["skills"] = Skills, ["items"] = Items, ["mute"] = Muted,
            ["hp_warning"] = (double)HpWarn, ["reminders"] = Reminders.Select(r => r.ToJson()).ToList(), ["updated"] = UpdatedUtc
        });

        public static CoachProfile Parse(string json)
        {
            var p = new CoachProfile();
            if (string.IsNullOrWhiteSpace(json)) return p;
            try
            {
                var o = MiniJson.Parse(json);
                p.Apply(o, null, out _, out _);
                p.UpdatedUtc = MiniJson.Str(o, "updated");
            }
            catch (FormatException) { }
            return p;
        }

        /// <summary>Chọn nhanh lối chơi không cần AI. Chỉ đụng tới kiểu đồ ăn và skill phép, giữ nguyên mọi thứ khác.</summary>
        public CoachProfile WithStyle(PlayStyle style)
        {
            var next = Clone();
            next.FoodStyle = style;
            next.Skills.RemoveAll(k => k == "ElementalMagic" || k == "BloodMagic");
            if (style == PlayStyle.Mage) next.Skills = new List<string> { "ElementalMagic", "BloodMagic" };
            // Tên cũ do AI đặt không còn đúng với lối chơi mới.
            next.Name = "";
            return next;
        }

        /// <summary>Lối chơi ở nhà trồng trọt, nấu nướng: ăn nhiều thể lực, không nhắc chuyện vũ khí hợp skill.</summary>
        public CoachProfile AsFarmer()
        {
            var next = WithStyle(PlayStyle.Stamina);
            next.Name = Text.Get("pick.Farmer");
            next.Skills.Clear();
            if (!next.Muted.Contains("weapon_skill")) next.Muted.Add("weapon_skill");
            return next;
        }

        public CoachProfile Clone() => Parse(ToJson());

        static string Cut(string s, int max) { s = s.Replace('\n', ' ').Trim(); return s.Length > max ? s.Substring(0, max) : s; }

        /// <summary>
        /// Áp dụng các trường có mặt trong o, trường vắng mặt giữ nguyên. Giá trị sai bị bỏ và ghi vào problems để AI sửa lại.
        /// changes là danh sách thay đổi do mã viết, để người chơi thấy đúng những gì đã đổi chứ không phải lời AI kể.
        /// </summary>
        public void Apply(object o, Catalog catalog, out List<string> changes, out List<string> problems)
        {
            var ch = changes = new List<string>();
            var bad = problems = new List<string>();
            bool Has(string k) => MiniJson.Get(o, k) != null;
            string before = string.Join(",", Skills), foodBefore = FoodStyle.ToString();

            if (Has("name")) Name = Cut(MiniJson.Str(o, "name"), 24);
            if (Has("goal"))
            {
                var goal = Cut(MiniJson.Str(o, "goal"), 200);
                if (goal != Goal) { Goal = goal; ch.Add(Text.Get("chg.goal", goal)); }
            }
            if (Has("food_style"))
            {
                if (!Enum.TryParse<PlayStyle>(MiniJson.Str(o, "food_style"), true, out var fs) || !Enum.IsDefined(typeof(PlayStyle), fs)) bad.Add("food_style must be Auto, Tank, Balanced, Stamina or Mage");
                else if (fs != FoodStyle) { FoodStyle = fs; ch.Add(Text.Get("chg.food", Text.Get("style." + fs))); }
            }
            if (Has("skills"))
            {
                var list = new List<string>();
                foreach (var s in MiniJson.Strings(o, "skills"))
                {
                    var id = SkillIds.FirstOrDefault(x => x.Equals(s, StringComparison.OrdinalIgnoreCase));
                    if (id == null) bad.Add("unknown skill " + s + ", use: " + string.Join(", ", SkillIds)); else if (!list.Contains(id)) list.Add(id);
                }
                if (!list.SequenceEqual(Skills)) { Skills = list; ch.Add(Text.Get("chg.skills", list.Count > 0 ? string.Join(", ", list.Select(Text.Skill)) : "-")); }
            }
            string Item(string id)
            {
                if (catalog == null) return Brief.Token(id);
                var found = catalog.Find(Brief.Token(id));
                if (found == null) bad.Add("unknown item " + id + ", take ids from search_items");
                return found?.Token;
            }
            if (Has("items"))
            {
                var list = MiniJson.Strings(o, "items").Select(Item).Where(i => i != null).Distinct().Take(MaxItems).ToList();
                if (!list.SequenceEqual(Items)) { Items = list; ch.Add(Text.Get("chg.items", list.Count > 0 ? string.Join(", ", list.Select(i => catalog?.Find(i)?.Name ?? i)) : "-")); }
            }
            if (Has("mute"))
            {
                var list = new List<string>();
                foreach (var m in MiniJson.Strings(o, "mute").Distinct())
                    if (Mutable.ContainsKey(m)) list.Add(m); else bad.Add("cannot mute " + m + ", allowed: " + string.Join(", ", Mutable.Keys));
                foreach (var m in list.Except(Muted)) ch.Add(Text.Get("chg.mute", Text.Get("mute." + m)));
                foreach (var m in Muted.Except(list)) ch.Add(Text.Get("chg.unmute", Text.Get("mute." + m)));
                Muted = list;
            }
            if (MiniJson.Get(o, "hp_warning") is double hp)
            {
                // Không cho tắt hẳn cảnh báo máu thấp.
                var v = (float)Math.Max(15, Math.Min(70, hp));
                if (v != HpWarn) { HpWarn = v; ch.Add(Text.Get("chg.hp", Text.Num(v))); }
            }
            if (Has("reminders"))
            {
                var list = new List<Reminder>();
                foreach (var raw in MiniJson.List(o, "reminders"))
                {
                    var r = Reminder.From(raw);
                    var unknown = (MiniJson.Obj(raw) ?? new Dictionary<string, object>()).Keys.FirstOrDefault(k => !Reminder.IsKnownField(k));
                    if (r.Message.Length == 0 || r.Message.Length > Reminder.MaxLength) bad.Add("reminder text must be 1.." + Reminder.MaxLength + " characters");
                    else if (unknown != null) bad.Add("reminder '" + r.Message + "' has unknown field " + unknown);
                    else if (!r.HasCondition) bad.Add("reminder '" + r.Message + "' needs at least one condition");
                    else if (list.Count >= MaxReminders) bad.Add("at most " + MaxReminders + " reminders");
                    else if (new[] { r.Wearing, r.NotWearing, r.InBag }.Where(i => i.Length > 0).All(i => Item(i) != null)) list.Add(r);
                }
                foreach (var r in list.Where(r => Reminders.All(x => x.Message != r.Message))) ch.Add(Text.Get("chg.add", r.Message, r.When()));
                foreach (var r in Reminders.Where(r => list.All(x => x.Message != r.Message))) ch.Add(Text.Get("chg.remove", r.Message));
                Reminders = list;
            }
            // Đổi hẳn lối chơi mà quên dọn đồ cũ thì nhắc AI rà lại, vì trường không gửi sẽ được giữ nguyên.
            if (before == string.Join(",", Skills) && foodBefore == FoodStyle.ToString()) return;
            if (!Has("reminders") && Reminders.Count > 0) bad.Add("playstyle changed but old reminders were kept: " + string.Join(" / ", Reminders.Select(r => r.Message)) + ". Send reminders again with only those that still fit, or [] to clear");
            if (!Has("items") && Items.Count > 0) bad.Add("old target items were kept: " + string.Join(", ", Items) + ". Send items again if they no longer fit");
        }
    }

    /// <summary>Thói quen chơi thật, cộng dồn từ nhật ký và phiên hiện tại. Dùng để đối chiếu với hồ sơ và gửi kèm cho AI.</summary>
    public sealed class Habits
    {
        public float Seconds, FedSeconds, RestedSeconds, ArmorSum, HpSum;
        public readonly Dictionary<string, float> SkillSeconds = new Dictionary<string, float>(), BiomeSeconds = new Dictionary<string, float>();

        public void Add(string skill, string biome, float armor, float hpFraction, int foods, bool rested, float seconds)
        {
            Seconds += seconds;
            if (foods >= FoodPlanner.Slots) FedSeconds += seconds;
            if (rested) RestedSeconds += seconds;
            ArmorSum += armor * seconds;
            HpSum += hpFraction * seconds;
            Plus(SkillSeconds, skill, seconds);
            Plus(BiomeSeconds, biome, seconds);
        }

        public void Add(PlayerSnapshot s, float seconds) =>
            Add(s.Items.FirstOrDefault(i => i.Equipped && i.IsWeapon)?.Skill ?? "", s.Biome, s.Armor, s.HealthFraction, s.Foods.Count, Coach.Has(s, "rested"), seconds);

        static void Plus(Dictionary<string, float> d, string k, float v) { if (k.Length == 0) return; d.TryGetValue(k, out var x); d[k] = x + v; }

        public float WeaponSeconds => SkillSeconds.Values.Sum();
        public float Share(IEnumerable<string> skills) => WeaponSeconds <= 0 ? 0 : SkillSeconds.Where(k => skills.Contains(k.Key)).Sum(k => k.Value) / WeaponSeconds;
        public string TopSkill => SkillSeconds.Count == 0 ? "" : SkillSeconds.OrderByDescending(k => k.Value).First().Key;

        public string Describe()
        {
            if (Seconds < 60) return "not enough play time recorded";
            string P(float v) => (v * 100).ToString("0", CultureInfo.InvariantCulture) + "%";
            string Top(Dictionary<string, float> d, float total) => d.Count == 0 ? "none" : string.Join(", ", d.OrderByDescending(k => k.Value).Take(4).Select(k => k.Key + " " + P(k.Value / total)));
            return $"{(Seconds / 60).ToString("0", CultureInfo.InvariantCulture)} min recorded; weapon time {Top(SkillSeconds, Math.Max(1, WeaponSeconds))}; biomes {Top(BiomeSeconds, Seconds)}; "
                + $"3 foods active {P(FedSeconds / Seconds)} of the time, rested {P(RestedSeconds / Seconds)}, average armor {(ArmorSum / Seconds).ToString("0", CultureInfo.InvariantCulture)}, average hp {P(HpSum / Seconds)}";
        }
    }
}
