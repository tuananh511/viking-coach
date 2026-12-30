// Test runner không phụ thuộc thư viện: `dotnet run --project tests`. Trả mã thoát 1 nếu có test hỏng.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VikingCoach.Core;
using VikingCoach.Core.Ai;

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

    /// <summary>dotnet run --project tests -- gamedata-X.Y.Z.json : soi bảng viết tay với dữ liệu mod xuất ra từ game.</summary>
    static int CheckGameData(string path)
    {
        GameData.Read(File.ReadAllText(path), out var version, out var catalog, out var recipes, out var conversions);
        Console.WriteLine($"Game {version}, bảng viết tay cho {Knowledge.GameVersion}: {catalog.Count} món, {recipes.Count} công thức, {conversions.Count} bước chế biến");
        var gaps = GameData.Check(catalog, recipes, conversions);
        foreach (var g in gaps) Console.WriteLine("  " + g);
        Console.WriteLine(gaps.Count == 0 ? "Không thấy chỗ nào phải sửa." : gaps.Count + " chỗ cần bổ sung trong src/Core/Knowledge.cs");
        var kitchen = new MealPlanner(catalog, recipes, conversions);
        for (var stage = 0; stage < Knowledge.Stages.Length; stage++)
        {
            var w = new WorldState(); for (var i = 0; i < stage; i++) w.Keys.Add(Knowledge.Stages[i].BossKey);
            foreach (var id in recipes.SelectMany(r => r.Needs).Select(n => n.Id).Concat(conversions.Select(c => c.From)).Distinct()) { var t = Knowledge.StageOfIngredient(Brief.Token(id)); if (t >= 0 && t <= stage) w.Known.Add(id); }
            foreach (var r in recipes) w.Stations[r.Station] = 10;
            Console.WriteLine($"{Knowledge.BiomeName(stage),-13}" + string.Join(" | ", new[] { PlayStyle.Tank, PlayStyle.Stamina, PlayStyle.Mage }.Select(x => x + ": " + string.Join(", ", kitchen.Build(new PlayerSnapshot(), x, w, 1, 1).Meals.Select(m => m.Food.Name)))));
        }
        var all = catalog.Items.ToDictionary(i => i.Id);
        var worn = new[] { "", "chest_leather legs_leather bow", "chest_bronze legs_bronze helmet_bronze sword_bronze", "chest_iron legs_iron helmet_iron sword_iron", "chest_wolf legs_wolf helmet_drake cape_wolf sword_silver", "chest_pcuirass legs_pgreaves helmet_padded cape_lox sword_blackmetal", "chest_carapace legs_carapace helmet_carapace cape_feather sword_mistwalker", "chest_flametal legs_flametal helmet_flametal cape_ash sword_niedhogg" };
        for (var stage = 0; stage < Knowledge.Stages.Length; stage++)
        {
            var w = new WorldState { Home = new HomeStock() }; for (var i = 0; i < stage; i++) w.Keys.Add(Knowledge.Stages[i].BossKey);
            foreach (var n in recipes.SelectMany(r => r.Needs).Where(n => Knowledge.StageOfMaterial(Brief.Token(n.Id)) is int t && t >= 0 && t <= stage)) { w.Known.Add(n.Id); w.Home.Items[n.Id] = 99; }
            foreach (var r in recipes.Where(r => r.Needs.Count > 0 && r.Needs.All(n => w.Known.Contains(n.Id)))) w.Known.Add(r.ItemId);
            foreach (var r in recipes) w.Stations[r.Station] = 10;
            foreach (var style in new[] { PlayStyle.Tank, PlayStyle.Stamina, PlayStyle.Mage })
            {
                var s = new PlayerSnapshot();
                foreach (var id in worn[stage].Split(' ').Where(x => all.ContainsKey("$item_" + x))) { var c = all["$item_" + id]; s.Items.Add(new ItemInfo { Id = c.Id, Name = c.Name, Type = c.Type, Skill = c.Skill, Equipped = true, Quality = 2, Armor = c.IsArmor ? c.ArmorAt(2) : 0 }); }
                var plan = GearPlanner.Build(s, new CoachProfile().WithStyle(style), PlayStyle.Auto, catalog, recipes, w, 6);
                Console.WriteLine($"{Knowledge.BiomeName(stage),-13}{style,-8}" + string.Join(", ", plan.Ideas.Select(i => i.Item.Name + (i.Quality > 1 ? "+" : ""))) + (plan.MissingResist.Length > 0 ? " [thiếu kháng " + plan.MissingResist + "]" : ""));
            }
        }
        return 0;
    }

    static int Main(string[] args)
    {
        if (args.Length > 0) return CheckGameData(args[0]);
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
            
            global::ObjectDB.instance = new global::ObjectDB();
            var robe = new global::ItemData { m_shared = new global::SharedData { m_name = "$item_robe", m_itemType = global::ItemType.Chest, m_armor = 9, m_eitrRegenModifier = 0.4f, m_icons = new[] { new UnityEngine.Sprite("x") }, m_damageModifiers = { new global::DamageModPair { m_type = "Frost", m_modifier = "Resistant" } }, m_setSize = 3, m_setName = "mage", m_setStatusEffect = new global::StatusEffect { m_name = "$se_mage", tooltip = "<color=orange>+15</color>\nskill" } } };
            foreach (var d in new[] { robe, new global::ItemData { m_shared = new global::SharedData { m_name = "$item_noicon" } }, new global::ItemData { m_shared = new global::SharedData { m_name = "wolf_bite" } } })
                global::ObjectDB.instance.m_items.Add(new UnityEngine.GameObject { FakeComponent = new global::ItemDrop { m_itemData = d } });
            p.m_knownRecipes.Add("$item_robe");
            var cat = r.ReadCatalog(p).Single();
            Check(cat.Known && cat.Resist[0] == "Frost:Resistant" && cat.SetEffect == "mage: +15, skill", cat.SetEffect); Eq("", string.Join(",", r.Missing), "thiếu khi đọc ObjectDB");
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

        // ----- AI -----
        Test("MiniJson đọc, ghi và từ chối JSON hỏng", () =>
        {
            const string j = "{\"a\":[1,-2.5e1,true,null,\"x\\\"\\n\\u1ebf\"],\"b\":{}}";
            var v = MiniJson.Parse(j);
            Eq("x\"\nế", (string)MiniJson.List(v, "a")[4], "chuỗi"); Eq(-25d, (double)MiniJson.List(v, "a")[1], "số");
            Eq(MiniJson.Write(v), MiniJson.Write(MiniJson.Parse(MiniJson.Write(v))), "đi và về");
            foreach (var bad in new[] { "", "{", "[1", "{\"a\"}", "\"abc", "[1] x", "nul", "\"\\u12" })
                try { MiniJson.Parse(bad); throw new Exception("phải lỗi: " + bad); } catch (FormatException) { }
        });
        Test("Tra cứu và cộng bộ đồ", () =>
        {
            var c = Items();
            var heavy = c.Evaluate(new[] { "chest_iron", "legs_iron" }, 0);
            Check(heavy.Contains("armor 40,") && heavy.Contains("move speed -10%") && heavy.Contains("incomplete") == false, heavy);
            var mage = c.Evaluate(new[] { "chest_mage", "legs_mage", "soup", "nope" }, 1);
            Check(mage.Contains("eitr regen +80%") && mage.Contains("2/2 ACTIVE") && mage.Contains("eitr 85") && mage.Contains("unknown ids ignored: nope"), mage);
            Check(c.Evaluate(new[] { "chest_iron", "chest_mage" }, 0).Contains("INVALID"), "trùng ô");
            Check(c.Search("magic", "", false).Split('\n').Length == 3, "đồ phép"); Check(!c.Search("armor", "", true).Contains("mage"), "chỉ đồ đã biết");
            Near(80 * 80 / 160f, Catalog.DamageTaken(80, 40), "giáp cao"); Near(60, Catalog.DamageTaken(80, 20), "giáp thấp");
        });
        Test("Agent tra công cụ rồi trả lời, giữ nguyên tool_calls và lưu mục tiêu", () =>
        {
            var t = new FakeTools(); var a = new Agent(t);
            a.Ask("chơi phép?");
            Check(a.NextRequest("m", true).Contains("\"data_collection\":\"deny\""), "OpenRouter phải chặn thu thập");
            Check(!a.NextRequest("m", false).Contains("data_collection"), "bên khác không gửi trường lạ");
            Check(a.OnReply(Reply("", "[{\"id\":\"c1\",\"type\":\"function\",\"extra_content\":{\"google\":{\"thought_signature\":\"SIG\"}},\"function\":{\"name\":\"search_items\",\"arguments\":\"{\\\"kind\\\":\\\"magic\\\"}\"}},{\"id\":\"c2\",\"function\":{\"name\":\"update_coach\",\"arguments\":\"{\\\"goal\\\":\\\"Pháp sư\\\",\\\"food_style\\\":\\\"Mage\\\"}\"}}]")), "phải gửi tiếp");
            var next = MiniJson.Parse(a.NextRequest("m", false)); var msgs = MiniJson.List(next, "messages");
            Eq(5, msgs.Count, "số tin"); Check(MiniJson.Write(msgs[2]).Contains("SIG"), "chữ ký Gemini"); Check(MiniJson.Str(msgs[3], "content").Contains("chest_mage"), "kết quả tra");
            Eq("Pháp sư", t.Profile.Goal, "mục tiêu"); Eq(PlayStyle.Mage, t.Profile.FoodStyle, "kiểu ăn"); Check(a.Lines.Any(l => l.IsChange && l.Message.Contains("ưu tiên eitr")), "thẻ thay đổi do mã viết");
            Check(!a.OnReply(Reply("<think>x</think>**Mặc áo phép**\n* nhẹ")), "xong"); Eq("Mặc áo phép\n- nhẹ", a.Lines.Last().Message, "bỏ Markdown"); Check(!a.Busy, "rảnh");
            a.Ask("tiếp"); Eq(4, MiniJson.List(MiniJson.Parse(a.NextRequest("m", false)), "messages").Count, "lịch sử bỏ kết quả tra cũ");
        });
        Test("Agent không tra cứu vô hạn, tham số hỏng không làm lỗi", () =>
        {
            var a = new Agent(new FakeTools()); a.Ask("x");
            for (var i = 0; i < Agent.MaxRounds; i++)
            {
                Eq(i == Agent.MaxRounds - 1 ? "none" : "auto", MiniJson.Str(MiniJson.Parse(a.NextRequest("m", false)), "tool_choice"), "vòng " + i);
                Check(a.OnReply(Reply("", "[{\"id\":\"c\",\"function\":{\"name\":\"evaluate_loadout\",\"arguments\":\"{hỏng\"}}]")), "vòng " + i);
            }
            Check(!a.OnReply(Reply("", "[{\"id\":\"c\",\"function\":{\"name\":\"x\",\"arguments\":\"\"}}]")) && !a.Busy && a.Lines.Last().IsError, "phải dừng");
        });
        Test("Lỗi API: model không có công cụ thì hỏi lại, key không lộ ra màn hình", () =>
        {
            var a = new Agent(new FakeTools()); a.Ask("x");
            Check(a.OnError(400, "{\"error\":{\"message\":\"tool calling not supported\"}}"), "thử lại"); var r = a.NextRequest("m", false);
            Check(!r.Contains("\"tools\"") && r.Contains("DISCOVERED ARMOR"), "nhét dữ liệu sẵn");
            Check(!a.OnError(401, "{\"error\":{\"message\":\"bad key gsk_abcdefghijklmnopqrstuvwxyz0123\"}}"), "dừng");
            Check(a.Lines.Last().IsError && !a.Lines.Last().Message.Contains("abcdefgh"), a.Lines.Last().Message);
            foreach (var body in new[] { "", "<html>", "[]", "{\"choices\":[]}", "null" }) { a.Ask("y"); Check(!a.OnReply(body) && !a.Busy, body); a.Ask("y"); Check(!a.OnError(500, body), body); }
        });
        Test("Dữ liệu gửi đi không có thông tin định danh", () =>
        {
            var (r, p) = MakeGame(); p.m_name = "TênRiêng";
            var brief = Brief.Player(r.ReadAll(p), new SessionStats(), new[] { Death("player", "Swamp"), Death("$enemy_blob", "Swamp") }, new CoachProfile(), new Habits(), new List<Tip>());
            Check(!brief.Contains("TênRiêng") && brief.Contains("blob x1") && brief.Contains("sword"), brief);
        });
        Test("Nhà cung cấp: đủ điều khoản, địa chỉ an toàn", () =>
        {
            foreach (var p in Provider.All)
            {
                Check(p.Policy.All(x => x.Length > 40) && p.Checked.Length == 10 && Text.Table.ContainsKey("ai.training." + p.Training), p.Id);
                if (p.Id != "custom") Check(Provider.IsSafeUrl(p.BaseUrl) && Provider.IsSafeUrl(p.PolicyUrl) && p.Model.Length > 0, p.Id);
            }
            Check(!Provider.IsSafeUrl("http://example.com/v1") && !Provider.IsSafeUrl("") && !Provider.IsSafeUrl("https://u:p@x.com") && Provider.IsSafeUrl("http://127.0.0.1:1/v1"), "luật địa chỉ");
        });

        // ----- hồ sơ lối chơi -----
        Test("Hồ sơ: giá trị sai bị từ chối, cảnh báo nguy hiểm không tắt được", () =>
        {
            var p = Profile("{\"mute\":[\"rested\",\"hp\",\"tip.freezing\"],\"skills\":[\"bows\",\"Laser\"],\"items\":[\"chest_mage\",\"nope\"],\"food_style\":\"Vegan\",\"hp_warning\":0,"
                + "\"reminders\":[{\"text\":\"luôn hiện\"},{\"text\":\"lạ\",\"moon_phase\":1,\"biome\":\"Swamp\"},{\"text\":\"ổn\",\"biome\":\"Swamp\"},{\"text\":\"đồ lạ\",\"wearing\":\"zzz\"}]}", out var bad);
            Eq("rested", string.Join(",", p.Muted), "tắt"); Eq("Bows", string.Join(",", p.Skills), "skill"); Eq("chest_mage", string.Join(",", p.Items), "đồ"); Eq(PlayStyle.Auto, p.FoodStyle, "kiểu ăn");
            Near(15, p.HpWarn, "ngưỡng máu thấp nhất"); Eq("ổn", string.Join(",", p.Reminders.Select(r => r.Message)), "nhắc"); Eq(8, bad.Count, string.Join(" | ", bad));
            var s = Healthy(); s.Health = 10; Check(Tuned(s, p)[0] == "tip.hp", "vẫn báo máu thấp");
            Eq(p.ToJson(), CoachProfile.Parse(p.ToJson()).ToJson(), "lưu và đọc lại"); Check(CoachProfile.Parse("{hỏng").IsEmpty, "file hỏng");
        });
        Test("Hồ sơ: trường không gửi thì giữ nguyên", () =>
        {
            var p = Profile("{\"goal\":\"A\",\"mute\":[\"rested\"]}", out _); p.Apply(MiniJson.Parse("{\"goal\":\"B\"}"), Items(), out var ch, out _);
            Eq("rested", string.Join(",", p.Muted), "giữ"); Eq("Mục tiêu: B", ch.Single(), "chỉ báo cái đổi");
        });
        Test("Nhắc riêng: mọi điều kiện phải cùng đúng", () =>
        {
            var p = Profile("{\"reminders\":[{\"text\":\"lùi\",\"weapon_skill\":\"ElementalMagic\",\"eitr_below\":30,\"missing_effect\":\"poisonres\",\"important\":true}]}", out var bad); Eq(0, bad.Count, string.Join("|", bad));
            var s = Healthy(); s.MaxEitr = 100; s.Eitr = 20; Check(!Tuned(s, p).Contains("lùi"), "chưa cầm gậy");
            s.Items.Add(Gear("gậy", "TwoHandedWeapon", true, 0, "ElementalMagic")); Eq("lùi", Tuned(s, p)[0], "đủ điều kiện, lên đầu");
            s.Eitr = 50; Check(!Tuned(s, p).Contains("lùi"), "eitr còn nhiều"); s.Eitr = 20; s.Effects.Add(new EffectInfo { Id = "Potion_poisonresist" }); Check(!Tuned(s, p).Contains("lùi"), "đã kháng độc");
        });
        Test("Luật cũ nhường hồ sơ: tắt nhắc, không xúi đổi áo phép sang giáp dày, nhắc đúng vũ khí", () =>
        {
            var s = Healthy(); s.Effects.Clear();
            s.Items.AddRange(new[] { Gear("$item_chest_mage", "Chest", true, 9), Gear("$item_chest_iron", "Chest", false, 20), Gear("$item_legs_mage", "Legs", false, 9), Gear("kiếm", "OneHandedWeapon", true, 0, "Swords"), Gear("gậy", "TwoHandedWeapon", false, 0, "ElementalMagic") });
            var before = Tuned(s, new CoachProfile()); Check(before.Contains("tip.armor") && before.Contains("tip.rested"), string.Join(",", before));
            Eq("tip.plan.wear,tip.plan.weapon", string.Join(",", Tuned(s, Profile("{\"items\":[\"chest_mage\",\"legs_mage\"],\"skills\":[\"ElementalMagic\"],\"mute\":[\"rested\"]}", out _))), "sau khi chỉnh");
        });
        Test("Kiểu ăn trong hồ sơ thắng kiểu tự động; tắt nhắc ô trống", () =>
        {
            var s = Healthy(); s.Foods.RemoveAt(0); s.Items.AddRange(new[] { Food("bánh", 20, 80), Food("nấm phép", 25, 10, 80) });
            Check(Coach.Evaluate(s, new DeathRecord[0], PlayStyle.Auto, 9, Profile("{\"food_style\":\"Mage\"}", out _), null, "").Any(t => t.Message.Contains("nấm phép")), "chọn món eitr");
            Eq(0, Tuned(s, Profile("{\"mute\":[\"food_empty\"]}", out _)).Count, "đã tắt");
        });
        Test("Lệch lối chơi: chỉ mời chỉnh lại khi đã chơi đủ lâu", () =>
        {
            var p = Profile("{\"name\":\"Pháp sư\",\"skills\":[\"ElementalMagic\"]}", out _); var h = new Habits();
            h.Add("Swords", "Swamp", 20, 1, 3, true, 1000); Check(!Tuned(Healthy(), p, h).Contains("tip.plan.drift"), "chưa đủ lâu");
            h.Add("Swords", "Swamp", 20, 1, 3, true, 1000); Check(Tuned(Healthy(), p, h).Contains("tip.plan.drift"), "đủ lâu");
            h.Add("ElementalMagic", "Swamp", 20, 1, 3, true, 2000); Check(!Tuned(Healthy(), p, h).Contains("tip.plan.drift"), "đã chơi phép");
        });
        Test("Thói quen đọc từ nhật ký, tách phần trước và sau khi chỉnh", () =>
        {
            var dir = Path.Combine(Path.GetTempPath(), "vc-test-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                var t = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc); var log = new SessionLog(dir, t);
                var s = Healthy(); s.Items.Add(Gear("kiếm", "OneHandedWeapon", true, 0, "Swords"));
                foreach (var sec in new[] { 0, 10, 20, 5000, 5010 }) log.Sample(s, t.AddSeconds(sec), "x");
                Habits all = new Habits(), since = new Habits(); SessionLog.LoadHabits(dir, 5, Json.Time(t.AddSeconds(60)), all, since);
                Near(30, all.Seconds, "bỏ khoảng nghỉ"); Near(10, since.Seconds, "sau khi chỉnh"); Eq("Swords", all.TopSkill, "vũ khí"); Near(30, all.FedSeconds, "đủ món");
            }
            finally { Directory.Delete(dir, true); }
        });
        Test("Model không có công cụ vẫn chỉnh được khung bằng dòng COACH_UPDATE", () =>
        {
            var t = new FakeTools(); var a = new Agent(t); a.Ask("x"); a.OnError(400, "{\"error\":\"tools unsupported\"}");
            Check(a.NextRequest("m", false).Contains("COACH_UPDATE"), "có hướng dẫn");
            a.OnReply(Reply("Xong rồi.\nCOACH_UPDATE {\"goal\":\"Cung thủ\",\"mute\":[\"rested\"]}"));
            Eq("Cung thủ", t.Profile.Goal, "đã chỉnh"); Eq("Xong rồi.", a.Lines.Last().Message, "không lộ JSON"); Check(a.Lines[1].IsChange, "thẻ thay đổi");
        });
        Test("Danh sách model: đọc kiểu OpenAI và kiểu Gemini, miễn phí đứng trước", () =>
        {
            var g = Provider.Find("gemini");
            var list = g.ParseModels("{\"models\":[{\"name\":\"models/gemini-9-pro\",\"supportedGenerationMethods\":[\"generateContent\"]},{\"name\":\"models/gemini-embedding-2\",\"supportedGenerationMethods\":[\"embedContent\"]},{\"name\":\"models/gemini-3.8-flash\",\"supportedGenerationMethods\":[\"generateContent\"]},{\"name\":\"models/gemini-3.5-flash-lite\",\"supportedGenerationMethods\":[\"generateContent\"]}]}");
            Eq("gemini-3.5-flash-lite,gemini-3.8-flash", string.Join(",", list), "Gemini: bỏ model trả phí");
            var or = Provider.Find("openrouter");
            string M(string id, string price) => "{\"id\":\"" + id + "\",\"pricing\":{\"prompt\":\"" + price + "\",\"completion\":\"" + price + "\"}}";
            Eq("openrouter/free,x/promo,z/a:free", string.Join(",", or.ParseModels("{\"data\":[" + M("a/paid", "0.000001") + "," + M("z/a:free", "0") + "," + M("x/promo", "0") + "," + M("openrouter/auto", "-1") + "," + M("openrouter/free", "0") + "]}")), "OpenRouter: chỉ giá 0");
            Check(or.MayCost("a/paid") && !or.MayCost("x/promo") && !Provider.Find("groq").MayCost("bất kỳ") && Provider.Find("gemini").MayCost("gemini-9-pro"), "cảnh báo model mất phí khi tự gõ");
            foreach (var p in Provider.All.Where(p => p.Free.Length > 0)) Check(p.Free.Contains(p.Model), p.Id + ": model mặc định phải nằm trong danh sách miễn phí");
        });
        Test("Lỗi nói rõ lý do và đưa nút xử lý đúng", () =>
        {
            string E(int st, string body = "") { var (k, f) = Agent.Explain(st, body); return k.Replace("ai.err.", "") + ":" + string.Join("+", f); }
            Eq("network:retry", E(0), "mất mạng"); Eq("key:key+provider", E(401), "key sai"); Eq("key:key+provider", E(400, "API key not valid"), "Google báo key sai bằng 400");
            Eq("limit:retry+provider", E(429), "hết lượt"); Eq("model:model", E(404), "model mất"); Eq("policy:model", E(404, "No endpoints found matching your data policy"), "bị chặn vì train");
            var a = new Agent(new FakeTools()); a.Ask("câu hỏi"); a.OnError(503, ""); Eq("retry", a.Lines.Last().Fixes[0], "nút"); Check(a.Retry() && a.Busy && a.Lines.Count == 1 && a.Lines[0].Message == "câu hỏi", "thử lại giữ nguyên câu hỏi");
        });
        // ----- chế đồ -----
        Test("Bộ chấm điểm với số liệu thật: đúng món cho từng lối chơi", () =>
        {
            string Best(int stage, PlayStyle style, string wear) => string.Join(",", Craft(stage, style, wear).Ideas.Where(i => i.Quality == 1).Select(i => i.Item.Token).OrderBy(x => x));
            Eq("chest_iron,helmet_iron,legs_iron,sword_iron", Best(2, PlayStyle.Tank, "chest_bronze legs_bronze helmet_bronze sword_bronze"), "Swamp, đỡ đòn");
            Check(Best(5, PlayStyle.Mage, "chest_padded sword_bronze").Contains("chest_mage") && Best(5, PlayStyle.Mage, "chest_padded sword_bronze").Contains("stafffireball"), "Mistlands, phép");
            Check(Best(5, PlayStyle.Tank, "chest_padded sword_iron").Contains("chest_carapace"), "Mistlands, đỡ đòn");
            Check(!Best(5, PlayStyle.Stamina, "chest_padded").Contains("chest_fenris"), "lối né không bị xúi lùi về giáp quá mỏng");
            Check(Best(3, PlayStyle.Stamina, "chest_iron cape_wolf").Contains("chest_fenris"), "Mountain, né: đã có áo chống lạnh thì không cần giáp sói");
        });
        Test("Chưa tới lúc thì nói rõ vùng mở lối chơi, không gợi ý đồ ngoài tầm", () =>
        {
            var p = Craft(2, PlayStyle.Mage, "chest_bronze sword_bronze");
            Check(p.Switching && p.UnlockStage == 5 && GearPlanner.SaySwitch(p).Contains("Mistlands") && p.Ideas.All(i => i.Stage <= 2), "phép khi đang ở Swamp");
            Eq("Poison", p.MissingResist, "thiếu kháng độc");
            Check(!Craft(2, PlayStyle.Tank, "sword_iron").Switching, "có sẵn vũ khí thì không phải đang chuyển");
        });
        Test("Đếm vật liệu: túi cộng rương, nâng cấp, bàn chế tạo, món có sẵn, công thức chưa mở", () =>
        {
            GearIdea One(Action<PlayerSnapshot, WorldState> set, string wear = "chest_bronze") => Craft(2, PlayStyle.Tank, wear, set).Ideas.First(i => i.Item.Type == "Chest");
            var i = One((s, w) => { w.Home.Items.Clear(); w.Home.Items["$item_iron"] = 9; s.Items.Add(new ItemInfo { Id = "$item_iron", Stack = 5 }); w.Home.Items["$item_deerhide"] = 2; });
            Eq("chest_iron: còn thiếu 6 iron.", GearPlanner.Say(i), "20 - 9 - 5");
            i = One((s, w) => w.Stations["$piece_forge"] = 1); Eq("chest_iron: đủ đồ, nhưng cần Forge cấp 2 (đang có cấp 1).", GearPlanner.Say(i), "bàn chưa đủ cấp");
            i = One((s, w) => w.Home.Items["$item_chest_iron"] = 1); Eq(GearState.AtHome, i.State, "có sẵn");
            i = One((s, w) => { w.Known.Remove("$item_iron"); w.Known.Remove("$item_chest_iron"); }); Check(GearPlanner.Say(i).Contains("Nhặt iron"), "người vào server sau");
            i = Craft(2, PlayStyle.Tank, "chest_iron").Ideas.First(x => x.Item.Type == "Chest"); Eq(3, i.Quality, "đang cấp 2 thì gợi ý nâng cấp 3"); Eq(4, i.StationLevel, "cấp bàn tăng theo cấp đồ");
            Eq(10, Real().First(r => r.Item1.ItemId == "$item_chest_iron").Item1.Needs[0].At(3), "5 mỗi cấp, lên cấp 3 cần 10");
        });
        Test("Kháng: vùng lạnh thì ưu tiên món chống lạnh, có thuốc thì thôi báo", () =>
        {
            Check(Craft(3, PlayStyle.Balanced, "chest_iron").Ideas.Any(i => i.Item.Token == "cape_wolf"), "áo choàng sói");
            Eq("Frost", Craft(3, PlayStyle.Balanced, "chest_iron").MissingResist, "chưa có gì");
            Eq("", Craft(3, PlayStyle.Balanced, "chest_iron", (s, w) => w.Home.Items["$item_mead_frostres"] = 3).MissingResist, "có thuốc trong rương");
        });
        Test("Bếp: món đúng lối chơi, đếm tới nguyên liệu gốc, không đếm trùng", () =>
        {
            var p = Cook(2, PlayStyle.Tank, 4, 3); string Row(MealPlan q, string id) => MealPlanner.Say(q.Meals.First(m => m.Food.Token == id));
            Eq("sausages:12,blacksoup:3,turnipstew:12", string.Join(",", p.Meals.Where(m => m.Mine).Select(m => m.Food.Token + ":" + m.Portions)), "Swamp, đỡ đòn, 4 người 3 bữa");
            Eq("sausages x12 (55 máu): còn thiếu 12 entrails (Swamp), 3 boar_meat (Meadows), 3 thistle (Black Forest).", Row(p, "sausages"), "mỗi mẻ ra 4 cái");
            Eq("Trồng thêm: 39 turnip.", MealPlanner.SayPlant(p), "36 cho hầm, 3 cho súp");
            p = Cook(2, PlayStyle.Tank, 4, 3, (s, w) => { w.Home.Items["$item_turnip"] = 38; w.Home.Items["$item_sausages"] = 9; }); Eq("Trồng thêm: 1 turnip.", MealPlanner.SayPlant(p), "hai món chung một kho"); Check(Row(p, "sausages").Contains("còn thiếu 4 entrails"), "đã có 9 cái, thiếu 3 thì nấu thêm một mẻ");
            p = Cook(4, PlayStyle.Balanced, 1, 2); Check(p.Meals.All(m => !m.Team), "một mình thì không có phần nhóm"); Check(Row(p, "loxpie").Contains("8 barley (trồng)"), "bánh: từ bột ngược về lúa mạch");
            p = Cook(5, PlayStyle.Mage, 1, 1); Check(p.Meals[0].Food.FoodEitr > 0 && p.Meals.Any(m => m.Food.Food > 70), "phép: có eitr và có máu");
            p = Cook(2, PlayStyle.Mage, 1, 1); Check(p.Meals.Any(m => m.Food.FoodStamina > 40), "phép khi chưa có eitr: ăn cân bằng");
            p = Cook(2, PlayStyle.Tank, 1, 1, (s, w) => { w.Stations["Cauldron"] = 1; foreach (var i in new[] { "entrails", "boar_meat", "thistle", "bloodbag", "honey", "turnip" }) w.Home.Items["$item_" + i] = 50; }); Check(Row(p, "sausages").Contains("cần Cauldron cấp 2 (đang có cấp 1)"), "nồi chưa đủ cấp");
            Check(Cook(1, PlayStyle.Tank, 1, 1).Meals.All(m => m.Food.Token != "sausages"), "không gợi ý món ngoài tầm");
        });
        Test("Dữ liệu game xuất ra đọc lại đúng, và chỉ ra chỗ bảng viết tay còn thiếu", () =>
        {
            var (foods, recipes, conv) = Foods(); recipes[0].Needs.Add(new Need { Id = "$item_rau_moi", Amount = 1 });
            GameData.Read(GameData.Write("1.1.0", new Catalog(foods), recipes, conv), out var v, out var c, out var r, out var k);
            Eq("1.1.0", v, "bản"); Eq(foods.Count, c.Count, "món"); Eq(4, r.First(x => x.ItemId == "$item_sausages").Amount, "số ra mỗi mẻ"); Eq(conv.Count, k.Count, "chế biến");
            Eq("no source for food ingredient $item_rau_moi", string.Join(",", GameData.Check(c, r, k)), "nguyên liệu lạ");
        });
        Test("Đọc game: nướng, xay, ủ, đếm người, nông dân", () =>
        {
            var (r, p) = MakeGame(); global::ItemDrop Drop(string id) => new global::ItemDrop { m_itemData = new global::ItemData { m_shared = new global::SharedData { m_name = id } } };
            var f = new global::Fermenter { m_name = "$piece_fermenter" }; f.m_conversion.Add(new global::Fermenter.ItemConversion { m_from = Drop("$item_base"), m_to = Drop("$item_mead") });
            var o = new global::CookingStation { m_name = "$piece_oven" }; o.m_conversion.Add(new global::CookingStation.ItemConversion { m_from = Drop("$item_dough"), m_to = Drop("$item_bread") });
            global::ZNetScene.instance.m_prefabs.Clear(); global::ZNetScene.instance.m_prefabs.Add(new UnityEngine.GameObject { FakeComponent = f }); global::ZNetScene.instance.m_prefabs.Add(new UnityEngine.GameObject { FakeComponent = o });
            var c = r.ReadConversions(); Eq("$item_mead:6,$item_bread:1", string.Join(",", c.Select(x => x.To + ":" + x.Produced)), "chế biến");
            global::ZNet.instance.players.Clear(); Eq(1, r.PlayersOnline(), "một mình"); global::ZNet.instance.players.AddRange(new global::ZNet.PlayerInfo[3]); Eq(3, r.PlayersOnline(), "ba người"); global::ZNet.instance.players.Clear();
            var farmer = new CoachProfile().AsFarmer(); Check(farmer.FoodStyle == PlayStyle.Stamina && farmer.Mutes("tip.skill"), "nông dân"); Eq(1, farmer.AsFarmer().Muted.Count, "bấm hai lần không nhân đôi");
        });
        Test("Đọc từng phần: mỗi bước một món, tìm class một lần, đồ bị phá giữa chừng thì bỏ qua", () =>
        {
            var asked = 0; var dead = new HashSet<object>();
            MakeGame();
            var r = new GameReader(n => { asked++; return typeof(global::Player).Assembly.GetType(n); }, o => o != null && !dead.Contains(o));
            r.ReadVitals(r.LocalPlayer(), new PlayerSnapshot()); var first = asked;
            for (var i = 0; i < 50; i++) r.ReadVitals(r.LocalPlayer(), new PlayerSnapshot());
            Eq(first, asked, "tìm class lại từ đầu mỗi lần đọc là nguyên nhân tụt FPS trước 0.7.2");

            global::ObjectDB.instance = new global::ObjectDB();
            foreach (var n in new[] { "a", "b", "c" }) global::ObjectDB.instance.m_items.Add(new UnityEngine.GameObject { FakeComponent = new global::ItemDrop { m_itemData = new global::ItemData { m_shared = new global::SharedData { m_name = "$item_" + n, m_icons = new[] { new UnityEngine.Sprite("x") } } } } });
            using (var steps = r.CatalogSteps(null).GetEnumerator())
            {
                steps.MoveNext(); Eq("$item_a", steps.Current.Id, "bước đầu");
                dead.Add(global::ObjectDB.instance.m_items[1]); global::ObjectDB.instance.m_items.RemoveAt(2);
                steps.MoveNext(); Check(steps.Current == null, "món đã bị hủy"); steps.MoveNext(); Eq("$item_c", steps.Current.Id, "danh sách gốc đổi giữa chừng vẫn đọc tiếp"); Check(!steps.MoveNext(), "hết");
            }
        });
        Test("Tra món đồ: mã đầy đủ, mã ngắn, tên, không phân biệt hoa thường", () =>
        {
            var c = new Catalog(new[] { new CatalogItem { Id = "$item_bow", Name = "Cung" }, new CatalogItem { Id = "$item_x", Name = "bow" } });
            Check(c.Find(" BOW ").Name == "Cung" && c.Find("$item_x").Name == "bow" && c.Find("cung").Id == "$item_bow" && c.Find("nope") == null, "tra cứu");
        });
        Test("Đồ sống không phải đồ ăn: thịt sống, bột bánh có chỉ số ăn trong game nhưng không ăn được", () =>
        {
            Check(!new CatalogItem { Type = "Material", Food = 120, FoodMinutes = 60 }.IsFood && new CatalogItem { Type = "Consumable", Food = 75, FoodMinutes = 30 }.IsFood, "bánh chưa nướng (thấy trong dữ liệu 1.0.21)");
            var s = Healthy(); s.Foods.RemoveAt(0); s.Items.Add(new ItemInfo { Id = "$item_deer_meat", Name = "Thịt nai sống", Type = "Material", FoodHealth = 20, FoodBurnTime = 1200 }); Check(!Keys(s).Contains("tip.food.eat"), "không khuyên ăn thịt sống");
        });
        Test("Gậy phép so theo bậc, không theo sát thương từng viên đạn", () =>
        {
            CatalogItem Staff(string id, float dmg) { var c = new CatalogItem { Id = "$item_" + id, Name = id, Type = "TwoHandedWeapon", Skill = "ElementalMagic" }; c.Damage["fire"] = dmg; return c; }
            CraftRecipe R(string id, int tier, string need) => new CraftRecipe { ItemId = "$item_" + id, IdolTier = tier, Needs = { new Need { Id = "$item_" + need, Name = need, Amount = 1 } } };
            var w = new WorldState(); for (var i = 0; i < 6; i++) w.Keys.Add(Knowledge.Stages[i].BossKey); var s = Healthy(); s.Items.Add(new ItemInfo { Id = "$item_embers", Name = "embers", Type = "TwoHandedWeapon", Skill = "ElementalMagic", Equipped = true });
            var plan = GearPlanner.Build(s, new CoachProfile().WithStyle(PlayStyle.Mage), PlayStyle.Auto, new Catalog(new[] { Staff("embers", 240), Staff("frost", 30), Staff("fracturing", 24) }), new[] { R("embers", 5, "eitr"), R("frost", 5, "eitr"), R("fracturing", 6, "charredbone") }, w, 5);
            Eq("fracturing", string.Join(",", plan.Ideas.Select(i => i.Item.Name)), "gậy Ashlands ghi 24 vẫn là bước tiếp theo của gậy Mistlands ghi 240");
        });
        Test("Game khác phiên bản: chỉ số đọc từ game vẫn đúng, và có báo cho người chơi", () =>
        {
            Check(!new WorldState { GameVersion = "1.0.21" }.KnowledgeOutdated && !new WorldState().KnowledgeOutdated && new WorldState { GameVersion = "1.0.32" }.KnowledgeOutdated, "gốc là 1.0.21");
            var p = Craft(2, PlayStyle.Tank, "chest_bronze", (s, w) => w.GameVersion = "1.2.0");
            Check(PanelBuilder.Build(Healthy(), new SessionStats(), new List<Tip>(), "", p).First(x => x.Id == "craft").Rows.Any(r => r.Left.Contains("1.2.0")) && GearPlanner.Describe(p).Contains("1.2.0"), "bảng và AI đều biết");
        });
        Test("Tiến trình: boss vượt thứ tự, vật liệu chưa biết, lưu kho", () =>
        {
            Eq(0, Knowledge.StageOfWorld(new[] { "KilledTroll" }), "chưa hạ boss nào"); Eq(4, Knowledge.StageOfWorld(new[] { "DEFEATED_DRAGON" }), "hạ Moder");
            Eq(-1, Knowledge.StageOfMaterial("khong_co"), "lạ"); Eq(7, Knowledge.StageOfMaterial("mold_sword"), "khuôn");
            var h = HomeStock.Parse(new HomeStock { TimeUtc = "2026-01-01T00:00:00Z", Items = { ["$item_iron"] = 34 } }.ToJson()); Eq(34, h.Count("$item_iron"), "đọc lại"); Check(HomeStock.Parse("hỏng") == null, "file hỏng");
        });
        Test("Đọc game: công thức bỏ idol, rương chỉ tính cái mở được quanh giường", () =>
        {
            var (r, p) = MakeGame();
            global::ItemDrop Drop(string id) => new global::ItemDrop { m_itemData = new global::ItemData { m_shared = new global::SharedData { m_name = id } } };
            global::ObjectDB.instance = new global::ObjectDB();
            global::ObjectDB.instance.m_recipes.Add(new global::Recipe { m_item = Drop("$item_chest_iron"), m_minStationLevel = 2, m_craftingStation = new global::CraftingStation { m_name = "$piece_forge" }, m_resources = new[] {
                new global::Piece.Requirement { m_resItem = Drop("$item_iron"), m_amount = 20, m_amountPerLevel = 5 }, new global::Piece.Requirement { m_resItem = Drop("$item_upgrader_tier2 $item_upgrader_armor $item_upgrader_name"), m_amount = 1, m_upgraderResource = true } } });
            global::ObjectDB.instance.m_recipes.Add(new global::Recipe { m_enabled = false, m_item = Drop("$item_off") });
            var recipe = r.ReadRecipes().Single(); Eq(1, recipe.Needs.Count, "chỉ còn sắt"); Eq(2, recipe.IdolTier, "bậc"); Eq(2, recipe.StationLevel, "cấp bàn");
            p.m_knownStations["$piece_forge"] = 3; global::ZoneSystem.instance.keys.Add("defeated_eikthyr"); var world = r.ReadWorld(p); Eq(3, world.Stations["$piece_forge"], "bàn"); Eq(1, world.Stage, "vùng"); Eq("777", r.WorldId(), "thế giới"); Eq("1.0.21", world.GameVersion, "bản game");

            UnityEngine.Object.FakeAll.Clear(); global::PrivateArea.allow = true; global::PrivateArea.flashed = false;
            global::Container Chest(float x, int n, Action<global::Container> set = null) { var c = new global::Container { FakeParent = new global::Piece() }; c.transform.position = new UnityEngine.Vector3 { x = x }; c.inv.items.Add(new global::ItemData { m_stack = n, m_shared = new global::SharedData { m_name = "$item_iron" } }); set?.Invoke(c); UnityEngine.Object.FakeAll.Add(c); return c; }
            Chest(5, 10); Chest(30, 4); Chest(80, 100); Chest(6, 100, c => c.locked = true); Chest(7, 100, c => c.m_wagon = new global::Vagon()); Chest(8, 100, c => c.FakeParent = null); Chest(9, 100, c => c.FakeParent = new global::Piece { byPlayer = false });
            var profile = global::Game.instance.profile; Check(r.ReadHome(p, new FakeUnity(), 20, 40) == null, "chưa có giường"); profile.hasBed = true;
            Eq(14, r.ReadHome(p, new FakeUnity(), 20, 40)["$item_iron"], "chỉ hai rương hợp lệ");
            Chest(3, 50, c => c.m_checkGuardStone = true); global::PrivateArea.allow = false; Eq(14, r.ReadHome(p, new FakeUnity(), 20, 40)["$item_iron"], "rương trong ward không có quyền"); Check(!global::PrivateArea.flashed, "không làm ward nháy");
            p.transform.position = new UnityEngine.Vector3 { x = 60 }; Check(r.ReadHome(p, new FakeUnity(), 20, 40) == null, "đi xa thì không đọc"); UnityEngine.Object.FakeAll.Clear();
        });
        Test("Đổi lối chơi: nhắc AI dọn đồ cũ, chọn nhanh không cần AI, đang chuyển thì không báo lệch", () =>
        {
            var p = Profile("{\"skills\":[\"Swords\"],\"reminders\":[{\"text\":\"Nhắc cũ\",\"biome\":\"Swamp\"}]}", out _);
            p.Apply(MiniJson.Parse("{\"skills\":[\"ElementalMagic\"]}"), Items(), out _, out var bad); Check(bad.Any(b => b.Contains("Nhắc cũ")), "nhắc dọn");
            p.Apply(MiniJson.Parse("{\"skills\":[\"Bows\"],\"reminders\":[]}"), Items(), out _, out bad); Eq(0, bad.Count, "đã dọn"); Eq(0, p.Reminders.Count, "hết nhắc cũ");
            var mage = p.WithStyle(PlayStyle.Mage); Eq("ElementalMagic,BloodMagic", string.Join(",", mage.Skills), "chọn phép"); Eq(0, mage.WithStyle(PlayStyle.Tank).Skills.Count, "bỏ phép");
            var s = Healthy(); s.Items.Add(Gear("$item_sword", "OneHandedWeapon", true, 0, "Swords")); var h = new Habits(); h.Add("Swords", "Meadows", 0, 1, 3, true, 4000);
            Check(Tuned(s, mage, h).Contains("tip.plan.drift") && !Coach.Evaluate(s, new DeathRecord[0], PlayStyle.Auto, 20, mage, h, "F9", true).Any(t => t.Key == "tip.plan.drift"), "đang chuyển");
        });
        Test("OpenRouter: danh sách nơi không lưu log và cờ zdr", () =>
        {
            string E(string id, string price, string tools, string kept) => "{\"model_id\":\"" + id + "\",\"name\":\"X | " + id + "\",\"pricing\":{\"prompt\":\"" + price + "\",\"completion\":\"" + price + "\"},\"supported_parameters\":[\"" + tools + "\"],\"safety_retention\":" + kept + "}";
            Eq("a/ok:free", string.Join(",", Provider.Find("openrouter").ParseModels("{\"data\":[" + E("a/ok:free", "0", "tools", "false") + "," + E("b/paid", "0.1", "tools", "false") + "," + E("c/kept:free", "0", "tools", "true") + "," + E("d/notool:free", "0", "seed", "false") + "]}")), "lọc");
            var a = new Agent(new FakeTools()); a.Ask("x"); Check(a.NextRequest("m", true, true).Contains("\"zdr\":true") && !a.NextRequest("m", true).Contains("zdr") && !a.NextRequest("m", false, true).Contains("zdr"), "cờ zdr chỉ gửi cho OpenRouter khi bật");
        });
        Test("Cloudflare: tách mã tài khoản, không nhét linh tinh vào địa chỉ", () =>
        {
            string url = "https://x/{account}/v1", key = "0123456789abcdef0123456789abcdef:tok"; Provider.Resolve(ref url, ref key); Eq("https://x/0123456789abcdef0123456789abcdef/v1", url, "url"); Eq("tok", key, "key");
            url = "https://x/{account}/v1"; key = "../evil:tok"; Provider.Resolve(ref url, ref key); Eq("https://x/unknown/v1", url, "url xấu");
        });

        Console.WriteLine($"\n{_count - _failed}/{_count} test đạt");
        return _failed == 0 ? 0 : 1;
    }

    static Catalog Items() => new Catalog(new[]
    {
        new CatalogItem { Id = "$item_chest_iron", Name = "Giáp sắt", Type = "Chest", Armor = 14, ArmorPerLevel = 2, MaxQuality = 4, Move = -0.05f, Known = true },
        new CatalogItem { Id = "$item_legs_iron", Name = "Quần sắt", Type = "Legs", Armor = 14, ArmorPerLevel = 2, MaxQuality = 4, Move = -0.05f, Known = true },
        new CatalogItem { Id = "$item_chest_mage", Name = "Áo phép", Type = "Chest", Armor = 9, EitrRegen = 0.4f, SetId = "mage", SetSize = 2 },
        new CatalogItem { Id = "$item_legs_mage", Name = "Quần phép", Type = "Legs", Armor = 9, EitrRegen = 0.4f, SetId = "mage", SetSize = 2 },
        new CatalogItem { Id = "$item_soup", Name = "Súp nấm", Type = "Consumable", Food = 28, FoodStamina = 10, FoodEitr = 85, FoodMinutes = 25 },
    });

    static string Reply(string content, string calls = null) => "{\"choices\":[{\"message\":{\"role\":\"assistant\",\"reasoning\":\"r\",\"content\":" + Json.Str(content) + (calls == null ? "" : ",\"tool_calls\":" + calls) + "}}]}";

    sealed class FakeUnity : IUnity
    {
        public IEnumerable<object> All(Type t) => UnityEngine.Object.FindObjectsByType(t, UnityEngine.FindObjectsSortMode.None);
        public object InParent(object c, Type t) => ((UnityEngine.Component)c).GetComponentInParent(t);
        public object Position(object c) => ((UnityEngine.Component)c).transform.position;
    }

    /// <summary>
    /// Vài công thức thật của Valheim 1.0.7 (vật liệu từ danh sách của Jotunn, giáp gốc từ valheim.weirdgloop.org, tra ngày 2026-12-29).
    /// Tốc độ và hồi eitr là số xấp xỉ, đủ để thử tương quan giữa các bộ.
    /// </summary>
    static List<(CraftRecipe, CatalogItem)> Real()
    {
        var list = new List<(CraftRecipe, CatalogItem)>();
        void Add(string id, string type, int idol, int station, float armor, float move, float regen, string needs, string skill = "", float dmg = 0, string resist = "")
        {
            var r = new CraftRecipe { ItemId = "$item_" + id, IdolTier = idol, Station = "$piece_forge", StationName = "Forge", StationLevel = station };
            foreach (var n in needs.Split(' ')) { var p = n.Split(':'); r.Needs.Add(new Need { Id = "$item_" + p[0], Name = p[0], Amount = int.Parse(p[1]), PerLevel = p.Length > 2 ? int.Parse(p[2]) : 0 }); }
            var c = new CatalogItem { Id = r.ItemId, Name = id, Type = type, Armor = armor, ArmorPerLevel = armor > 0 ? 2 : 0, Move = move, EitrRegen = regen, MaxQuality = 4, Skill = skill };
            if (dmg > 0) c.Damage["slash"] = dmg;
            if (resist.Length > 0) c.Resist.Add(resist);
            list.Add((r, c));
        }
        Add("helmet_bronze", "Helmet", 1, 1, 8, 0, 0, "bronze:5:3 deerhide:2"); Add("chest_bronze", "Chest", 1, 1, 8, -0.05f, 0, "bronze:5:3 deerhide:2"); Add("legs_bronze", "Legs", 1, 1, 8, -0.05f, 0, "bronze:5:3 deerhide:2");
        Add("helmet_iron", "Helmet", 2, 1, 14, 0, 0, "iron:20:5 deerhide:2"); Add("chest_iron", "Chest", 2, 2, 14, -0.05f, 0, "iron:20:5 deerhide:2"); Add("legs_iron", "Legs", 2, 2, 14, -0.05f, 0, "iron:20:5 deerhide:2");
        Add("chest_wolf", "Chest", 3, 2, 20, -0.05f, 0, "silver:20:5 wolfpelt:5:2 chain:1", resist: "Frost:Resistant"); Add("chest_fenris", "Chest", 3, 2, 10, 0.03f, 0, "wolfhairbundle:20:5 wolfpelt:5:2 leatherscraps:10");
        Add("cape_wolf", "Shoulder", 3, 2, 1, 0, 0, "wolfpelt:6:4 silver:4:2 trophy_wolf:1", resist: "Frost:Resistant");
        Add("chest_padded", "Chest", 4, 2, 26, -0.05f, 0, "iron:10:3 linenthread:20");
        Add("chest_carapace", "Chest", 5, 1, 32, -0.05f, 0, "carapace:20:10 scalehide:3:1 iron:5 eitr:4:2"); Add("chest_mage", "Chest", 5, 1, 16, -0.02f, 0.4f, "linenthread:20:10 eitr:20:5 feathers:10 scalehide:5");
        Add("sword_bronze", "OneHandedWeapon", 1, 1, 0, 0, 0, "bronze:8:4 wood:2:1 leatherscraps:2:1", "Swords", 35); Add("sword_iron", "OneHandedWeapon", 2, 2, 0, 0, 0, "iron:20:10 wood:2:1 leatherscraps:3:1", "Swords", 55);
        Add("stafffireball", "TwoHandedWeapon", 5, 1, 0, 0, 0, "yggdrasilwood:20:10 surtlingcore:4:1 eitr:16:8", "ElementalMagic", 120);
        return list;
    }

    /// <summary>Món ăn thật: công thức từ danh sách của Jotunn (1.0.7), chỉ số từ valheim.weirdgloop.org, tra ngày 2026-12-29.</summary>
    static (List<CatalogItem>, List<CraftRecipe>, List<Conversion>) Foods()
    {
        var foods = new List<CatalogItem>(); var recipes = new List<CraftRecipe>(); var conv = new List<Conversion>();
        void Food(string id, float hp, float st, float ei, float min) => foods.Add(new CatalogItem { Id = "$item_" + id, Name = id, Type = "Consumable", Food = hp, FoodStamina = st, FoodEitr = ei, FoodMinutes = min });
        void Make(string id, int amount, int level, string needs) => recipes.Add(new CraftRecipe { ItemId = "$item_" + id, Amount = amount, Station = "Cauldron", StationName = "Cauldron", StationLevel = level, Needs = needs.Split(' ').Select(n => new Need { Id = "$item_" + n.Split(':')[0], Name = n.Split(':')[0], Amount = int.Parse(n.Split(':')[1]) }).ToList() });
        void Turn(string from, string to) => conv.Add(new Conversion { From = "$item_" + from, FromName = from, To = "$item_" + to, ToName = to });
        Food("sausages", 55, 18, 0, 25); Make("sausages", 4, 2, "entrails:4 boar_meat:1 thistle:1"); Food("turnipstew", 18, 55, 0, 25); Make("turnipstew", 1, 2, "boar_meat:1 turnip:3"); Food("blacksoup", 50, 17, 0, 20); Make("blacksoup", 1, 2, "bloodbag:1 honey:1 turnip:1");
        Food("carrotsoup", 15, 45, 0, 25); Make("carrotsoup", 1, 1, "mushroomcommon:1 carrot:3"); Food("deer_meat_cooked", 35, 12, 0, 20); Turn("deer_meat", "deer_meat_cooked");
        Food("loxpie", 75, 24, 0, 30); Make("loxpie_uncooked", 1, 1, "cloudberries:2 loxmeat:2 barleyflour:4"); Turn("loxpie_uncooked", "loxpie"); Turn("barley", "barleyflour"); Food("bloodpudding", 25, 75, 0, 30); Make("bloodpudding", 1, 4, "thistle:2 bloodbag:2 barleyflour:4");
        Food("seekeraspic", 28, 14, 85, 30); Make("seekeraspic", 2, 5, "bug_meat:2 magecap:2 royaljelly:2"); Food("mistharesupreme", 85, 28, 0, 25); Make("mistharesupremeuncooked", 1, 1, "hare_meat:1 jotunpuffs:3 carrot:2"); Turn("mistharesupremeuncooked", "mistharesupreme");
        return (foods, recipes, conv);
    }

    static MealPlan Cook(int stage, PlayStyle style, int people, int rounds, Action<PlayerSnapshot, WorldState> set = null)
    {
        var (foods, recipes, conv) = Foods(); var w = new WorldState { Home = new HomeStock { TimeUtc = "x" } }; var s = Healthy();
        for (var i = 0; i < stage; i++) w.Keys.Add(Knowledge.Stages[i].BossKey);
        foreach (var id in recipes.SelectMany(r => r.Needs).Select(n => n.Id).Concat(conv.Select(c => c.From))) { var t = Knowledge.StageOfIngredient(Brief.Token(id)); if (t >= 0 && t <= stage) w.Known.Add(id); }
        w.Stations["Cauldron"] = Math.Max(1, stage); set?.Invoke(s, w);
        return new MealPlanner(new Catalog(foods), recipes, conv).Build(s, style, w, people, rounds);
    }

    /// <summary>Lập gợi ý cho nhân vật mặc wear, nhóm đang ở stage, nhà có đủ mọi vật liệu tới vùng đó.</summary>
    static GearPlan Craft(int stage, PlayStyle style, string wear, Action<PlayerSnapshot, WorldState> set = null)
    {
        var real = Real(); var w = new WorldState { Home = new HomeStock { TimeUtc = "2026-01-01T00:00:00Z" } }; var s = Healthy();
        for (var i = 0; i < stage; i++) w.Keys.Add(Knowledge.Stages[i].BossKey);
        foreach (var n in real.SelectMany(r => r.Item1.Needs).Where(n => Knowledge.StageOfMaterial(Brief.Token(n.Id)) <= stage)) { w.Known.Add(n.Id); w.Home.Items[n.Id] = 60; }
        foreach (var r in real.Where(r => r.Item1.Needs.All(n => w.Known.Contains(n.Id)))) w.Known.Add(r.Item1.ItemId);
        w.Stations["$piece_forge"] = 4;
        foreach (var id in wear.Split(' ')) { var c = real.First(r => r.Item2.Token == id).Item2; s.Items.Add(new ItemInfo { Id = c.Id, Name = id, Type = c.Type, Skill = c.Skill, Equipped = true, Quality = 2, Armor = c.ArmorAt(2) }); }
        set?.Invoke(s, w);
        return GearPlanner.Build(s, new CoachProfile().WithStyle(style), PlayStyle.Auto, new Catalog(real.Select(r => r.Item2)), real.Select(r => r.Item1), w, 6);
    }

    sealed class FakeTools : IAgentTools
    {
        public CoachProfile Profile = new CoachProfile();
        public string PlayerBrief() => Profile.ToJson();
        public string RecentDeaths(int count) => "none";
        public Catalog Items() => Program.Items();
        public string PlanGear(string style, List<string> skills) => "plan " + style;
        public void UpdateCoach(object args, out List<string> changes, out List<string> problems) => Profile.Apply(args, Items(), out changes, out problems);
    }

    static CoachProfile Profile(string json, out List<string> problems) { var p = new CoachProfile(); p.Apply(MiniJson.Parse(json), Items(), out _, out problems); return p; }
    static List<string> Tuned(PlayerSnapshot s, CoachProfile p, Habits h = null) => Coach.Evaluate(s, new DeathRecord[0], PlayStyle.Auto, 20, p, h, "F9").Select(t => t.Key == "custom" ? t.Message : t.Key).ToList();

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
