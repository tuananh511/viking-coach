// Test runner không phụ thuộc thư viện: `dotnet run --project tests`. Trả mã thoát 1 nếu có test hỏng.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VikingCoach.Core;

static class Program
{
    static int _failed, _count;

    static void Check(bool ok, string what) { if (!ok) throw new Exception(what); }
    static void Eq<T>(T expected, T actual, string what) => Check(EqualityComparer<T>.Default.Equals(expected, actual), $"{what}: cần {expected}, nhận {actual}");
    static void Near(float e, float a, string what) => Check(Math.Abs(e - a) < 0.01f, $"{what}: cần {e}, nhận {a}");

    static void Test(string name, Action body)
    {
        _count++;
        Text.Language = HudLanguage.Vietnamese;
        try { body(); Console.WriteLine("ok    " + name); }
        catch (Exception e) { _failed++; Console.WriteLine("HỎNG  " + name + "\n      " + e.Message); }
    }

    static ItemInfo Food(string id, float hp, float st, float ei = 0) => new ItemInfo { Id = id, Name = id, Type = "Consumable", FoodHealth = hp, FoodStamina = st, FoodEitr = ei, FoodBurnTime = 1200 };
    static FoodInfo Eaten(string id, float left) => new FoodInfo { Id = id, Name = id, Remaining = left, BurnTime = 1200 };
    static ItemInfo Gear(string id, string type, bool on, float armor = 0, string skill = "", float dur = 1) => new ItemInfo
    { Id = id, Name = id, Type = type, Equipped = on, Armor = armor, Skill = skill, UsesDurability = true, MaxDurability = 100, Durability = dur * 100 };
    static PlayerSnapshot Healthy()
    {
        var s = new PlayerSnapshot { Health = 100, MaxHealth = 100, Stamina = 100, MaxStamina = 100, Weight = 10, MaxWeight = 300, Biome = "Meadows" };
        s.Foods.AddRange(new[] { Eaten("a", 1000), Eaten("b", 1000), Eaten("c", 1000) });
        s.Effects.Add(new EffectInfo { Id = "Rested $se_rested_name" });
        return s;
    }
    static List<string> Keys(PlayerSnapshot s, params DeathRecord[] d) => Coach.Evaluate(s, d, PlayStyle.Auto, 20).Select(t => t.Key).ToList();
    static DeathRecord Death(string killer, string biome, int foods = 3, string hit = "EnemyHit") => new DeathRecord { KillerId = killer, KillerName = killer, Biome = biome, FoodCount = foods, HitType = hit };

    static int Main()
    {
        // ----- gợi ý -----
        Test("Nhân vật ổn thì không có gợi ý", () => Eq(0, Keys(Healthy()).Count, "số gợi ý"));
        Test("Đã chết thì không gợi ý", () => { var s = Healthy(); s.Dead = true; s.Health = 0; Eq(0, Keys(s).Count, "số gợi ý"); });
        Test("Máu thấp đứng đầu danh sách", () =>
        {
            var s = Healthy(); s.Health = 20; s.Weight = 290; s.Foods.Clear();
            Eq("tip.hp", Coach.Evaluate(s, new DeathRecord[0], PlayStyle.Auto, 1).Single().Key, "gợi ý đầu");
        });
        Test("Thuốc kháng độc tắt cảnh báo độc và Swamp", () =>
        {
            var s = Healthy(); s.Biome = "Swamp"; s.Effects.Add(new EffectInfo { Id = "Poison $se_poison_name" });
            Check(Keys(s).Contains("tip.poisoned") && Keys(s).Contains("tip.swamp.none"), "phải cảnh báo khi chưa kháng");
            s.Items.Add(new ItemInfo { Id = "$item_mead_poisonres" });
            Check(Keys(s).Contains("tip.swamp.drink"), "có thuốc trong túi thì nhắc uống");
            s.Effects.Add(new EffectInfo { Id = "Potion_poisonresist $se_mead_poisonres" });
            Eq(0, Keys(s).Count, "sau khi uống");
        });
        Test("Chỉ có hiệu ứng kháng thì không bị hiểu nhầm là trúng độc/lạnh", () =>
        {
            var s = Healthy(); s.Effects.Add(new EffectInfo { Id = "Potion_poisonresist" }); s.Effects.Add(new EffectInfo { Id = "Potion_frostresist" });
            Eq(0, Keys(s).Count, "số gợi ý");
        });
        Test("Kẻ giết quen mặt chỉ nhắc khi đang ở vùng từng chết", () =>
        {
            var d = new[] { Death("$enemy_blob", "Swamp"), Death("$enemy_troll", "BlackForest"), Death("$enemy_blob", "Swamp") };
            Check(!Keys(Healthy(), d).Contains("tip.death.killer"), "ở Meadows không nhắc");
            var s = Healthy(); s.Biome = "Swamp"; Check(Keys(s, d).Contains("tip.death.killer"), "ở Swamp phải nhắc");
        });
        Test("Hay chết khi thiếu đồ ăn", () =>
        {
            var d = new[] { Death("x", "A", 1), Death("y", "B", 0), Death("z", "C", 2) };
            Check(!Keys(Healthy(), d).Contains("tip.death.food"), "đang ăn đủ thì thôi");
            var s = Healthy(); s.Foods.RemoveAt(0); Check(Keys(s, d).Contains("tip.death.food"), "thiếu món thì nhắc");
        });
        Test("Giáp tốt hơn trong túi và skill lệch vũ khí", () =>
        {
            var s = Healthy();
            s.Items.AddRange(new[] { Gear("cũ", "Chest", true, 10), Gear("mới", "Chest", false, 18), Gear("kiếm", "OneHandedWeapon", true, 0, "Swords"), Gear("cung", "Bow", false, 0, "Bows") });
            s.Skills["Swords"] = 10; s.Skills["Bows"] = 40;
            var k = Keys(s); Check(k.Contains("tip.armor") && k.Contains("tip.skill"), string.Join(",", k));
        });
        Test("Đồ sắp hỏng", () => { var s = Healthy(); s.Items.Add(Gear("mũ", "Helmet", true, 5, "", 0.05f)); Eq("tip.repair", Keys(s).Single(), "gợi ý"); });

        // ----- đồ ăn -----
        Test("Chọn món theo phong cách, bỏ món đang có tác dụng", () =>
        {
            var s = Healthy(); s.Foods.RemoveRange(1, 2); s.Foods[0].Id = "thịt";
            s.Items.AddRange(new[] { Food("thịt", 99, 99), Food("bánh", 20, 80), Food("xúc xích", 80, 20), Food("nấm phép", 25, 10, 80) });
            Eq("xúc xích", FoodPlanner.SuggestForEmptySlots(s, PlayStyle.Tank)[0].Id, "tank");
            Eq("bánh", FoodPlanner.SuggestForEmptySlots(s, PlayStyle.Stamina)[0].Id, "stamina");
            Eq("nấm phép", FoodPlanner.SuggestForEmptySlots(s, PlayStyle.Mage)[0].Id, "mage");
            Eq(2, FoodPlanner.SuggestForEmptySlots(s, PlayStyle.Tank).Count, "đủ số ô trống");
        });

        // ----- phiên chơi -----
        Test("Mỗi lần chết ghi đúng một lần, dùng đồ lúc còn sống", () =>
        {
            var t = new SessionTracker(); var now = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            var s = Healthy(); s.Items.Add(Gear("giáp", "Chest", true, 10)); t.OnSnapshot(s);
            HitInfo Hit() => new HitInfo { KillerId = "$enemy_troll", HitType = "EnemyHit" };
            Check(t.OnVitals(100, 100, false, 1, Hit, now) == null, "còn sống");
            Check(t.OnVitals(40, 100, false, 1, Hit, now) == null, "bị đánh");
            t.OnSnapshot(new PlayerSnapshot { Dead = true });
            var d = t.OnVitals(0, 25, true, 1, Hit, now);
            Eq(3, d.FoodCount, "món ăn"); Eq("giáp", d.Gear, "đồ"); Eq("2026-01-02T03:04:05Z", d.TimeUtc, "giờ");
            Check(t.OnVitals(0, 25, true, 1, Hit, now) == null, "không ghi lặp");
            Near(100, t.Stats.HealthLost, "máu mất");
            t.OnVitals(25, 25, false, 1, Hit, now); Near(1, t.Stats.LifeSeconds, "mạng mới"); Eq(1, t.Stats.Deaths, "số lần chết");
        });
        Test("Món ăn hết hạn không tính là sát thương", () =>
        {
            var t = new SessionTracker(); t.OnVitals(100, 100, false, 1, () => null, DateTime.UtcNow); t.OnVitals(60, 60, false, 1, () => null, DateTime.UtcNow);
            Near(0, t.Stats.HealthLost, "máu mất");
        });

        // ----- nhật ký -----
        Test("Ghi rồi đọc lại lần chết, kể cả ký tự đặc biệt", () =>
        {
            var d = Death("$enemy_\"x\\y", "Swamp", 2, "Poisoned"); d.KillerName = "Đỉa\n1"; d.LifeSeconds = 12.5f; d.Rested = true;
            var r = SessionLog.ParseDeath(SessionLog.FormatDeath(d));
            Eq(d.KillerId, r.KillerId, "id"); Eq(d.KillerName, r.KillerName, "tên"); Near(12.5f, r.LifeSeconds, "mạng"); Eq(2, r.FoodCount, "món"); Check(r.Rested, "rested");
        });
        Test("Lịch sử nhiều phiên đúng thứ tự, dọn file cũ", () =>
        {
            var dir = Path.Combine(Path.GetTempPath(), "vc-test-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                for (var i = 0; i < 3; i++)
                {
                    var t = new DateTime(2026, 1, 1 + i, 0, 0, 0, DateTimeKind.Utc);
                    var log = new SessionLog(dir, t); log.Sample(Healthy(), t, "x"); log.Death(Death("k" + i, "B"), t, "x");
                    foreach (var line in File.ReadLines(Directory.GetFiles(dir)[0])) System.Text.Json.JsonDocument.Parse(line);
                }
                Eq("k1,k2", string.Join(",", SessionLog.LoadRecentDeaths(dir, 2).Select(d => d.KillerId)), "2 lần gần nhất");
                SessionLog.Prune(dir, 1); Eq(1, Directory.GetFiles(dir).Length, "sau khi dọn");
            }
            finally { Directory.Delete(dir, true); }
        });

        // ----- bố cục -----
        Test("Bảng luôn nằm trong màn hình, mép trên đứng yên khi đổi chiều cao", () =>
        {
            Near(1720, PanelLayout.ToPixel(1, 200, 1920, 200), "sát phải"); Near(0, PanelLayout.ToPixel(-3, 200, 1920, 200), "chặn trái");
            Near(0, PanelLayout.ToPixel(1, 3000, 1920, 3000), "bảng lớn hơn màn hình");
            Near(500, PanelLayout.ToPixel(PanelLayout.FromPixel(500, 200, 1920, 200), 200, 1920, 200), "đi và về");
            var y = PanelLayout.FromPixel(600, 100, 1080, 60);
            Near(600, PanelLayout.ToPixel(y, 100, 1080, 60), "cao 100"); Near(600, PanelLayout.ToPixel(y, 300, 1080, 60), "cao 300"); Near(480, PanelLayout.ToPixel(y, 600, 1080, 60), "sắp tràn thì đẩy lên");
            var bottom = PanelLayout.FromPixel(980, 100, 1080, 60); Near(780, PanelLayout.ToPixel(bottom, 300, 1080, 60), "bám đáy");
        });
        Test("Hút vào mốc gần nhất", () =>
        {
            Near(12, PanelLayout.Snap(17, 8, new[] { 30f, 12f, 23f }), "gần nhất"); Near(50, PanelLayout.Snap(50, 8, new[] { 12f }), "xa thì không hút");
        });
        Test("Mọi bảng có vị trí mặc định; mọi chuỗi có đủ 2 ngôn ngữ và cùng tham số", () =>
        {
            foreach (var id in PanelBuilder.Ids) Check(PanelLayout.Defaults.ContainsKey(id) && Text.Table.ContainsKey("panel." + id), id);
            foreach (var kv in Text.Table)
            {
                Eq(2, kv.Value.Length, kv.Key);
                string P(string s) => string.Join(",", System.Text.RegularExpressions.Regex.Matches(s, "\\{\\d\\}").Select(m => m.Value).Distinct().OrderBy(x => x));
                Eq(P(kv.Value[0]), P(kv.Value[1]), kv.Key);
            }
            Eq(string.Join(",", PanelBuilder.Ids), string.Join(",", PanelBuilder.Build(Healthy(), new SessionStats(), new List<Tip>()).Select(p => p.Id)), "thứ tự bảng");
        });

        // ----- đọc game (bản giả) -----
        Test("GameReader đọc đủ dữ liệu từ API kiểu 1.0", () =>
        {
            var (r, p) = MakeGame();
            var s = r.ReadAll(r.LocalPlayer());
            Eq("", string.Join(",", r.Missing), "thành viên thiếu");
            Near(80, s.Health, "máu"); Near(33, s.Armor, "giáp"); Near(120, s.Weight, "nặng"); Eq("Swamp", s.Biome, "vùng"); Eq(7, s.TotalDeaths, "tổng chết");
            Eq("sword", s.Items[0].Name, "tên đã dịch"); Near(0.5f, s.Items[0].DurabilityFraction, "độ bền"); Near(12, s.Items[1].Armor, "giáp món đồ");
            Eq("$item_steak", s.Foods[0].Id, "món ăn"); Check(s.Foods[0].CanRefresh, "ăn lại được"); Near(25, s.Skills["Swords"], "skill"); Check(Coach.Has(s, "rested"), "hiệu ứng"); Check(s.Items[0].Icon != null, "icon");
            Check(!r.HudHidden(), "HUD hiện"); global::Hud.instance.Hide(); Check(r.HudHidden(), "HUD ẩn"); global::Hud.instance.Hide();
        });
        Test("Thống kê kiểu cũ và kiểu dictionary vẫn đọc được", () =>
        {
            var (r, p) = MakeGame();
            global::Game.instance.profile.m_playerStats = new global::PlayerStats(); Eq(7, r.ReadAll(p).TotalDeaths, "kiểu cũ");
            global::Game.instance.profile.m_playerStats = new Dictionary<int, global::PlayerStats> { [1] = new global::PlayerStats() }; Eq(7, r.ReadAll(p).TotalDeaths, "dictionary");
        });
        Test("Cú đánh cuối: quái có tên, người chơi khác bị ẩn tên", () =>
        {
            var (r, p) = MakeGame();
            Eq("", r.ReadLastHit(p).KillerId, "chưa trúng đòn");
            p.Hit(new global::HitData { m_hitType = global::HitType.EnemyHit, attacker = new global::Character { m_name = "$enemy_draugr" } });
            Eq("$enemy_draugr", r.ReadLastHit(p).KillerId, "quái");
            p.Hit(new global::HitData { attacker = new global::Player { m_name = "TênRiêng" } });
            var h = r.ReadLastHit(p); Eq("player", h.KillerId, "người chơi"); Eq("", h.KillerName, "không lộ tên");
        });
        Test("Game đổi API: không văng lỗi, báo mỗi thứ một lần", () =>
        {
            var problems = new List<string>();
            var r = new GameReader(n => null, o => true); r.Problem += problems.Add;
            Check(r.LocalPlayer() == null && r.LocalPlayer() == null, "null"); Eq("Player", problems.Single(), "báo một lần");
            var r2 = new GameReader(n => null, o => true); var s = r2.ReadAll(new object());
            Near(0, s.Health, "máu"); Eq(-1, s.TotalDeaths, "chết"); Check(r2.Missing.Contains("Object.GetHealth"), "có ghi thiếu");
        });

        Console.WriteLine($"\n{_count - _failed}/{_count} test đạt");
        return _failed == 0 ? 0 : 1;
    }

    static (GameReader, global::Player) MakeGame()
    {
        global::Game.instance = new global::Game();
        var p = global::Player.m_localPlayer = new global::Player();
        p.inv.items.Add(new global::ItemData { m_equipped = true, icon = new UnityEngine.Sprite("sword"), m_shared = new global::SharedData { m_name = "$item_sword", m_itemType = global::ItemType.OneHandedWeapon, m_skillType = global::SkillType.Swords, m_useDurability = true } });
        p.inv.items.Add(new global::ItemData { armor = 12, m_shared = new global::SharedData { m_name = "$item_chest", m_itemType = global::ItemType.Chest } });
        p.foods.Add(new global::Food { m_time = 300, m_health = 50, m_item = new global::ItemData { m_shared = new global::SharedData { m_name = "$item_steak", m_foodBurnTime = 1200 } } });
        p.se.list.Add(new global::StatusEffect { name = "Rested", m_name = "$se_rested_name" });
        p.skills.list.Add(new global::Skill { m_level = 25, m_info = new global::SkillDef { m_skill = global::SkillType.Swords } });
        return (new GameReader(n => typeof(global::Player).Assembly.GetType(n), o => o != null), p);
    }
}
