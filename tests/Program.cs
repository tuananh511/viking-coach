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

    sealed class FakeTools : IAgentTools
    {
        public CoachProfile Profile = new CoachProfile();
        public string PlayerBrief() => Profile.ToJson();
        public string RecentDeaths(int count) => "none";
        public Catalog Items() => Program.Items();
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
