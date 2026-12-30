// Chạy VikingCoach.dll thật với Unity và Valheim giả lập (stubs/).
//   dotnet run --project tools/sim            kiểm tra nhanh: nạp, vẽ, kéo bảng, lưu, ghi lần chết
//   dotnet run --project tools/sim -- demo          in lệnh vẽ từng khung hình cho tools/sim/render.py
//   dotnet run --project tools/sim -- demo-chat     như trên, cho cửa sổ chat, với máy chủ AI giả
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;
using VikingCoach.Core.Ai;
using Input = UnityEngine.Input;

static class Sim
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    static VikingCoach.Plugin _plugin;
    static ConfigFile _config;
    static string _dir;
    static readonly List<string> Log = new List<string>();

    static int Main(string[] args)
    {
        _dir = Directory.CreateTempSubdirectory("vc-sim-").FullName;
        try { return args.Contains("demo-chat") ? DemoChat() : args.Contains("demo") ? Demo() : Smoke(); }
        finally { Directory.Delete(_dir, true); }
    }

    // ---------- khởi động plugin mà không có BepInEx Chainloader ----------
    static void Start(Action<ConfigFile> configure = null)
    {
        foreach (var name in new[] { "BepInExRootPath", "CachePath" })
            typeof(Paths).GetProperty(name).GetSetMethod(true).Invoke(null, new object[] { name == "CachePath" ? Path.Combine(_dir, "cache") : _dir });
        _ = Localization.instance; // buộc nạp assembly_valheim
        VikingCoach.AiStore.DirOverride = Path.Combine(_dir, "user");
        _config = new ConfigFile(Path.Combine(_dir, "test.cfg"), true);
        var log = new ManualLogSource("sim");
        log.LogEvent += (s, e) => Log.Add(e.Level + " " + e.Data);

        // Hàm dựng của BaseUnityPlugin cần Chainloader, nên tạo object trống rồi tự chạy phần khởi tạo field.
        _plugin = (VikingCoach.Plugin)RuntimeHelpers.GetUninitializedObject(typeof(VikingCoach.Plugin));
        foreach (var f in typeof(VikingCoach.Plugin).GetFields(Any).Where(f => f.Name is "_vitals" or "_io" or "_deaths" or "_tips" or "_habits" or "_habitsSince"))
            f.SetValue(_plugin, f.Name == "_io" ? System.Threading.Tasks.Task.CompletedTask : Activator.CreateInstance(f.FieldType));
        foreach (var f in typeof(BaseUnityPlugin).GetFields(Any))
        {
            if (f.FieldType == typeof(ConfigFile)) f.SetValue(_plugin, _config);
            if (f.FieldType == typeof(ManualLogSource)) f.SetValue(_plugin, log);
        }
        Call("Awake");
        configure?.Invoke(_config);
    }

    static void Call(string method)
    {
        try { typeof(VikingCoach.Plugin).GetMethod(method, Any).Invoke(_plugin, null); }
        catch (TargetInvocationException e) { throw new Exception(method, e.InnerException); }
    }

    static bool GameLocksCursor;

    static void Frame()
    {
        Time.FakeNow += Time.FakeDelta;
        GUI.FakeCommands.Clear();
        Call("Update");
        // Game giành lại chuột mỗi khung hình; ở đây Harmony không chạy nên đang thử đường dự phòng trong LateUpdate.
        if (GameLocksCursor) GameCamera.instance.LateUpdate();
        Call("LateUpdate");
        Call("OnGUI");
        // Khung hình ở đây trôi nhanh hơn thật rất nhiều, nên đợi các việc ở luồng nền cho kết quả ổn định.
        WaitBackground();
        Input.FakeDown.Clear();
        Array.Clear(Input.FakeMouseDown);
    }

    static void WaitBackground()
    {
        object Field(object o, string name) => o.GetType().GetField(name, Any).GetValue(o);
        foreach (var task in new[] { Field(Field(_plugin, "_advisor"), "_task"), Field(_plugin, "_io") }) (task as System.Threading.Tasks.Task)?.Wait(5000);
    }

    static void Mouse(float x, float y) => Input.FakeMouse = new Vector3 { x = x, y = Screen.height - y };
    static void Cursor(bool free) { UnityEngine.Cursor.visible = free; UnityEngine.Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked; }
    static IEnumerable<string> Texts => GUI.FakeCommands.Where(c => (string)c[0] == "text").SelectMany(c => c.Skip(12)).Cast<string>();
    static void Set<T>(ConfigFile c, string section, string key, T value) => ((ConfigEntry<T>)c[section, key]).Value = value;
    static float Get(string section, string key) => ((ConfigEntry<float>)_config[section, key]).Value;

    static ItemData Item(string id, string name, ItemType type, float durability = 1, int quality = 1, SkillType skill = SkillType.None, float armor = 0)
    {
        Localization.FakeWords["$item_" + id] = name;
        return new ItemData
        {
            m_equipped = true, m_quality = quality, m_durability = 200 * durability, armor = armor, icon = new Sprite(id),
            m_shared = new SharedData { m_name = "$item_" + id, m_itemType = type, m_skillType = skill, m_useDurability = type != ItemType.Utility }
        };
    }

    static ItemData Meal(string id, string name, float health, float stamina)
    {
        var i = Item(id, name, ItemType.Consumable);
        i.m_equipped = i.m_shared.m_useDurability = false;
        i.m_shared.m_food = health; i.m_shared.m_foodStamina = stamina; i.m_shared.m_foodBurnTime = 1500;
        return i;
    }

    static Player NewPlayer()
    {
        var p = new Player { health = 100, maxHealth = 100, stamina = 105, maxStamina = 105, bodyArmor = 46, biome = Biome.Swamp };
        p.inv.items.AddRange(new[]
        {
            Item("sword", "Kiếm sắt", ItemType.OneHandedWeapon, 0.72f, 3, SkillType.Swords), Item("shield", "Khiên sắt", ItemType.Shield, 0.61f, 2),
            Item("helmet", "Mũ sắt", ItemType.Helmet, 0.88f, 2, armor: 16), Item("chest", "Giáp sắt", ItemType.Chest, 0.17f, 2, armor: 16),
            Item("legs", "Quần sắt", ItemType.Legs, 0.74f, 1, armor: 14), Item("cape", "Áo choàng", ItemType.Shoulder, 0.93f, armor: 1), Item("belt", "Đai lực", ItemType.Utility)
        });
        p.foods.Add(new Food { m_item = Meal("sausage", "Xúc xích", 55, 18), m_time = 1220 });
        p.foods.Add(new Food { m_item = Meal("stew", "Súp củ cải", 18, 55), m_time = 655 });
        p.se.list.Add(new StatusEffect { name = "Rested", m_name = "$se_rested_name" });
        p.skills.list.Add(new Skill { m_level = 38, m_info = new SkillDef { m_skill = SkillType.Swords } });
        Localization.FakeWords["$enemy_blob"] = "Blob";
        return p;
    }

    /// <summary>Đồ trong ObjectDB giả. Chỉ số đặt cho giống thật về tương quan, KHÔNG phải số của Valheim.</summary>
    static void FillObjectDb(Player p)
    {
        ObjectDB.instance = new ObjectDB();
        void Add(string id, string name, ItemType type, bool known, Action<SharedData> set)
        {
            var i = Item(id, name, type);
            var s = i.m_shared;
            s.m_icons = new[] { i.icon }; s.m_maxQuality = type == ItemType.Consumable ? 1 : 4;
            set(s);
            if (known) p.m_knownRecipes.Add(s.m_name);
            ObjectDB.instance.m_items.Add(new GameObject { FakeComponent = new ItemDrop { m_itemData = i } });
        }
        void Armor(string id, string name, ItemType type, bool known, float armor, float move, float eitr, string set) =>
            Add(id, name, type, known, s => { s.m_armor = armor; s.m_armorPerLevel = 2; s.m_movementModifier = move; s.m_eitrRegenModifier = eitr; s.m_setName = set; s.m_setSize = set.Length > 0 ? 2 : 0; });
        Armor("chest_iron", "Giáp sắt", ItemType.Chest, true, 14, -0.05f, 0, ""); Armor("legs_iron", "Quần sắt", ItemType.Legs, true, 14, -0.05f, 0, "");
        Armor("chest_robe", "Áo phép", ItemType.Chest, true, 9, 0, 0.4f, "robe"); Armor("legs_robe", "Quần phép", ItemType.Legs, true, 9, 0, 0.4f, "robe");
        Add("staff", "Gậy lửa", ItemType.TwoHandedWeapon, true, s => { s.m_skillType = SkillType.ElementalMagic; s.m_damages = new DamageTypes { m_fire = 120 }; s.m_attack.m_attackEitr = 35; });
        Add("soup", "Súp nấm phép", ItemType.Consumable, true, s => { s.m_food = 28; s.m_foodStamina = 10; s.m_foodEitr = 85; s.m_foodBurnTime = 1500; });
    }

    /// <summary>Công thức, tiến trình và rương nhà giả. Số vật liệu đặt để thấy đủ các tình huống trên bảng, KHÔNG phải công thức của Valheim.</summary>
    static void FillWorld(Player p)
    {
        ItemDrop Mat(string id, string name) { Localization.FakeWords["$item_" + id] = name; p.m_knownMaterial.Add("$item_" + id); return new ItemDrop { m_itemData = new ItemData { m_shared = new SharedData { m_name = "$item_" + id } } }; }
        ItemDrop Find(string id) => ObjectDB.instance.m_items.Select(g => (ItemDrop)g.FakeComponent).First(d => d.m_itemData.m_shared.m_name == "$item_" + id);
        Localization.FakeWords["$piece_forge"] = "Lò rèn"; Localization.FakeWords["$piece_magetable"] = "Bàn phép";
        ItemDrop iron = Mat("iron", "Sắt"), hide = Mat("deerhide", "Da hươu"), linen = Mat("elderbark", "Vỏ cây cổ");
        void Add(string id, string station, int level, params (ItemDrop, int, int)[] needs) => ObjectDB.instance.m_recipes.Add(new Recipe { m_item = Find(id), m_minStationLevel = level, m_craftingStation = new CraftingStation { m_name = station },
            m_amount = id == "sausage" ? 4 : 1, m_resources = needs.Select(n => new Piece.Requirement { m_resItem = n.Item1, m_amount = n.Item2, m_amountPerLevel = n.Item3 }).ToArray() });
        Add("chest_iron", "$piece_forge", 2, (iron, 20, 5), (hide, 2, 0)); Add("legs_iron", "$piece_forge", 2, (iron, 20, 5), (hide, 2, 0));
        Add("chest_robe", "$piece_magetable", 1, (linen, 20, 10)); Add("legs_robe", "$piece_magetable", 1, (linen, 20, 10)); Add("staff", "$piece_magetable", 1, (linen, 12, 4), (iron, 4, 2));
        ItemDrop pig = Mat("boar_meat", "Thịt heo rừng"), guts = Mat("entrails", "Ruột"), turnip = Mat("turnip", "Củ cải"), thistle = Mat("thistle", "Cây kế");
        Localization.FakeWords["$piece_cauldron"] = "Nồi";
        foreach (var (id, name, hp, st) in new[] { ("sausage", "Xúc xích", 55f, 18f), ("stew", "Súp củ cải", 18f, 55f) })
        { var m = Meal(id, name, hp, st); m.m_shared.m_icons = new[] { m.icon }; ObjectDB.instance.m_items.Add(new GameObject { FakeComponent = new ItemDrop { m_itemData = m } }); }
        Add("sausage", "$piece_cauldron", 2, (guts, 4, 0), (pig, 1, 0), (thistle, 1, 0)); Add("stew", "$piece_cauldron", 2, (pig, 1, 0), (turnip, 3, 0));
        p.m_knownStations["$piece_cauldron"] = 2; ZNet.instance.players.AddRange(new ZNet.PlayerInfo[3]);
        p.m_knownStations["$piece_forge"] = 3; p.m_knownStations["$piece_magetable"] = 1;
        ZoneSystem.instance.keys.AddRange(new[] { "defeated_eikthyr", "defeated_gdking" });
        Game.instance.profile.hasBed = true;
        UnityEngine.Object.FakeAll.Clear();
        var chest = new Container { FakeParent = new Piece() };
        foreach (var (id, n) in new[] { ("iron", 34), ("deerhide", 12), ("elderbark", 14), ("entrails", 16), ("boar_meat", 14), ("thistle", 5), ("turnip", 12) }) chest.inv.items.Add(new ItemData { m_stack = n, m_shared = new SharedData { m_name = "$item_" + id } });
        UnityEngine.Object.FakeAll.Add(chest);
    }

    static Dictionary<string, object> Args(params object[] kv)
    {
        var d = new Dictionary<string, object>();
        for (var i = 0; i < kv.Length; i += 2) d[(string)kv[i]] = kv[i + 1];
        return d;
    }

    static readonly string[] Heavy = { "chest_iron", "legs_iron" }, Robe = { "chest_robe", "legs_robe", "soup" };

    /// <summary>Bấm vào chỗ có chữ này (chữ vẽ sau cùng, vì bóng vẽ trước).</summary>
    static void Click(string text)
    {
        // Chữ trong vùng cuộn có tọa độ tính từ góc vùng đó, nên phải cộng lại.
        float gx = 0, gy = 0;
        (float x, float y)? at = null;
        foreach (var c in GUI.FakeCommands)
        {
            if ((string)c[0] == "group") { gx = (float)c[1]; gy = (float)c[2]; }
            else if ((string)c[0] == "end") gx = gy = 0;
            else if ((string)c[0] == "text" && c.Skip(12).Cast<string>().Any(t => t.Contains(text))) at = (gx + (float)c[1] + (float)c[3] / 2, gy + (float)c[2] + (float)c[4] / 2);
        }
        if (at == null) throw new Exception("không thấy chữ: " + text);
        Mouse(at.Value.x, at.Value.y);
        Input.FakeMouseDown[0] = true;
        Frame();
    }

    /// <summary>Chờ luồng mạng thật, tối đa 5 giây.</summary>
    static bool WaitFor(Func<bool> done)
    {
        for (var i = 0; i < 500; i++) { Frame(); if (done()) return true; System.Threading.Thread.Sleep(10); }
        return false;
    }

    static void SmokeChat(Player p, Action<bool, string> check)
    {
        using var ai = new MockAi();
        // ---------- chế đồ ----------
        FillObjectDb(p);
        FillWorld(p);
        p.inv.items.First(i => i.m_shared.m_name == "$item_chest").armor = 8;
        check(Texts.Contains("Chế đồ tiếp theo") && Texts.Contains("Đang xem công thức..."), "chế đồ: chưa đọc xong công thức thì nói đang đọc");
        for (var i = 0; i < 400 && !string.Join(" ", Texts).Contains("Giáp sắt: đủ đồ"); i++) Frame();
        var all = string.Join(" ", Texts);
        check(all.Contains("Giáp sắt: đủ đồ. Làm ở Lò rèn cấp 2."), "chế đồ: đếm đồ trong rương nhà, ra món làm được ngay");
        check(all.Contains("Bạn nên ăn: Xúc xích, Súp củ cải") && Texts.Contains("3 người, 3 bữa") && all.Contains("Xúc xích x9 (55 máu): đủ nguyên liệu") && all.Contains("Trồng thêm: 15 Củ cải"), "bếp: tính cho cả nhóm, nói cần trồng gì");
        check(File.Exists(Path.Combine(_dir, "VikingCoach", "gamedata-1.0.21.json")), "xuất dữ liệu của bản game đang chạy");
        check(all.Contains("Swamp cần kháng độc") && Texts.Contains("Swamp"), "chế đồ: thấy vùng nhóm đang nhắm tới và kháng còn thiếu");
        check(Directory.GetFiles(Path.Combine(_dir, "user"), "home-*.json").Length == 1 && !File.ReadAllText(Directory.GetFiles(Path.Combine(_dir, "user"), "home-*.json")[0]).Contains("777"), "chế đồ: kho nhà lưu trên máy, không ghi mã thế giới");
        p.transform.position = new Vector3 { x = 500 };
        for (var i = 0; i < 150; i++) Frame();
        check(string.Join(" ", Texts).Contains("Giáp sắt: đủ đồ"), "chế đồ: đi xa vẫn nhớ kho nhà");
        Set(_config, "Panel.coach", "Visible", true);
        Input.FakeDown.Add(KeyCode.F9); Frame(); Frame();
        check(Texts.Contains("Chọn AI") && Texts.Contains("Có train") && Texts.Contains("Không train"), "chat: lần đầu mở màn chọn AI, thấy nhãn train");
        check(ai.Requests.Count == 0, "chat: chưa đồng ý thì chưa gửi gì");
        Click("Google AI Studio"); Frame();
        Click("Xem model"); Frame();
        check(ai.Requests.Count == 0 && Texts.Contains("gemini-3.8-flash") && string.Join(" ", Texts).Contains("Chưa có key"), "chat: xem model khi chưa có key thì hiện danh sách miễn phí, không báo lỗi 404");
        Click("gemini-3.8-flash"); Frame(); Frame();
        check(Texts.Any(t => t.Contains("người thật có thể đọc")) || string.Join(" ", Texts).Contains("người thật có thể đọc"), "chat: đọc được điều khoản của bên đang chọn");
        Click("Đồng ý"); Frame();
        check(Texts.Contains("Chọn AI") && string.Join(" ", Texts).Contains("Bấm Lấy key"), "chat: thiếu key thì không qua, và nói phải làm gì");

        Set(_config, "AI", "CustomUrl", "http://example.com/v1"); Click("Địa chỉ khác"); Frame(); Click("Đồng ý"); Frame();
        check(Texts.Any(t => t.Contains("https")), "chat: từ chối địa chỉ không mã hóa");
        Set(_config, "AI", "CustomUrl", ai.Url);
        GUI.FakeTyped["vc_key"] = "sk-test-key"; Frame();
        ai.Replies.Enqueue((200, "{\"data\":[{\"id\":\"models/mock-chat\"},{\"id\":\"whisper-1\"}]}"));
        Click("Xem model");
        check(WaitFor(() => Texts.Contains("mock-chat")) && !Texts.Contains("whisper-1"), "chat: tải danh sách model, bỏ model không trò chuyện");
        Click("mock-chat"); Frame();
        ai.Replies.Enqueue((404, "{\"error\":{\"message\":\"no such path\"}}")); Click("Xem model");
        check(WaitFor(() => string.Join(" ", Texts).Contains("no such path")), "chat: lỗi khi tải model thì nói rõ lý do của máy chủ");
        ai.Replies.Enqueue((200, MiniJson.Write(Args("data", Enumerable.Range(0, 60).Select(i => Args("id", "model-" + i.ToString("00"))).Append(Args("id", "mock-chat")).ToArray()))));
        GUI.FakeTyped["vc_model"] = "model-"; Frame(); _config["AI", "Model"].BoxedValue = ""; Input.FakeDown.Add(KeyCode.F9); Frame(); Input.FakeDown.Add(KeyCode.F9); Frame(); Frame(); GUI.FakeTyped["vc_key"] = "sk-test-key"; Frame(); Click("Xem model");
        WaitFor(() => Texts.Contains("model-00")); var firstPage = Texts.Contains("model-40"); Mouse(960, 700);
        for (var i = 0; i < 20; i++) { Input.FakeScroll = new Vector2(0, -1); Frame(); } Input.FakeScroll = default; Frame();
        check(!firstPage && Texts.Contains("model-59"), "chat: danh sách dài thì lăn chuột được tới cuối"); check(!Texts.Any(t => t.StartsWith("Đồng ý gửi")), "chat: đang che điều khoản thì không có nút đồng ý");
        for (var i = 0; i < 12; i++) Click("Trước"); check(Texts.Contains("model-00"), "chat: nút Trước về đầu danh sách");
        Click("Sau"); Frame(); check(!Texts.Contains("model-00"), "chat: nút Sau sang trang kế");
        var bar = GUI.FakeCommands.Last(c => (string)c[0] == "box" && (float)c[4] > 150 && (float)c[3] < 20);
        Mouse((float)bar[1] + 5, (float)bar[2] + (float)bar[4] - 1); Input.FakeMouseDown[0] = Input.FakeMouseHeld[0] = true; Frame(); Input.FakeMouseHeld[0] = false; Frame();
        check(Texts.Contains("model-59"), "chat: kéo thanh cuộn tới cuối");
        GUI.FakeTyped["vc_model"] = "mock"; Frame(); Frame(); Click("mock-chat"); Frame(); Click("Đồng ý"); Frame();
        check(Texts.Contains("Chỉnh lối chơi") && Texts.Contains("Gợi ý đang không hợp với mình"), "chat: vào màn chat, có câu gợi ý");
        check(!File.ReadAllText(Path.Combine(_dir, "test.cfg")).Contains("sk-test-key") && File.ReadAllText(Path.Combine(_dir, "user", "custom.key")) == "sk-test-key", "chat: key không nằm trong file cấu hình");

        ai.Call(("search_items", Args("kind", "magic", "known_only", true)), ("evaluate_loadout", Args("items", Robe)));
        ai.Call(("update_coach", Args("name", "Pháp sư", "goal", "Chơi phép", "food_style", "Mage", "mute", new[] { "rested" }, "items", new[] { "chest_robe" },
            "reminders", new[] { Args("text", "Eitr cạn, lùi lại", "biome", "Swamp") })));
        ai.Say("**Áo phép** hợp hơn.");
        GUI.FakeTyped["vc_input"] = "Chơi phép thì mặc gì?"; Frame();
        Input.FakeDown.Add(KeyCode.Return); Frame();
        check(WaitFor(() => Texts.Contains("Áo phép hợp hơn.")), "chat: hỏi, agent tra 3 lần rồi trả lời");
        var chats = ai.Requests.Where(r => r.path.EndsWith("/chat/completions")).ToList();
        check(chats.Count == 3 && chats.All(r => r.auth == "Bearer sk-test-key" && r.body.Contains("mock-chat")), "chat: đúng key và model");
        check(chats[2].body.Contains("eitr regen +80%") && chats[2].body.Contains("2/2 ACTIVE"), "chat: kết quả tra từ ObjectDB quay lại model");
        check(Texts.Contains("Đã chỉnh khung gợi ý") && Texts.Any(t => t.Contains("Tắt nhắc: chưa có Rested")), "chat: thẻ thay đổi hiện đúng những gì đã đổi");
        check(WaitFor(() => Texts.Contains("Eitr cạn, lùi lại")), "chat: khung gợi ý chạy ngay nhắc riêng mới");
        var sent = ai.Requests.Count;
        for (var i = 0; i < 60; i++) Frame();
        check(ai.Requests.Count == sent, "chat: khung gợi ý chạy tiếp mà không gọi AI");
        Click("Hoàn tác"); for (var i = 0; i < 12; i++) Frame();
        check(!Texts.Contains("Eitr cạn, lùi lại") && Texts.Any(t => t.Contains("về như trước")), "chat: hoàn tác trả khung về như cũ");
        ai.Call(("update_coach", Args("name", "Pháp sư", "reminders", new[] { Args("text", "Nhắc một", "biome", "Swamp"), Args("text", "Nhắc hai", "biome", "Swamp") }))); ai.Say("Rồi.");
        GUI.FakeTyped["vc_input"] = "Chỉnh lại"; Frame(); Input.FakeDown.Add(KeyCode.Return); Frame(); WaitFor(() => Texts.Contains("Rồi."));
        Click("Khung gợi ý"); Frame(); Click("Nhắc một"); Frame(); Frame();
        check(!File.ReadAllText(Path.Combine(_dir, "user", "profile.json")).Contains("Nhắc một") && File.ReadAllText(Path.Combine(_dir, "user", "profile.json")).Contains("Nhắc hai"), "xem khung: bấm để xóa một nhắc riêng, không cần AI");
        Click("về mặc định"); Frame(); Frame();
        check(Texts.Any(t => t.Contains("Chưa chỉnh gì")), "xem khung: đưa về mặc định");
        Click("Quay lại"); Frame();

        ai.DelayMs = 200;
        ai.Say("Trả lời sau.");
        GUI.FakeTyped["vc_input"] = "Còn gì nữa?"; Frame(); Input.FakeDown.Add(KeyCode.Return); Frame();
        Input.FakeDown.Add(KeyCode.F9); Frame();
        check(WaitFor(() => string.Join(" ", Texts).Contains("Coach đã trả lời")), "chat: đóng cửa sổ vẫn nhận trả lời, HUD báo");
        Input.FakeDown.Add(KeyCode.F9); Frame(); Frame();
        check(Texts.Contains("Trả lời sau.") && !string.Join(" ", Texts).Contains("Coach đã trả lời"), "chat: mở lại thấy câu trả lời");
        // Giới hạn theo phút: tự chờ rồi gửi tiếp. Theo ngày (máy chủ bảo chờ lâu): báo ngay.
        ai.RetryAfter = 3; ai.Replies.Enqueue((429, "")); ai.Say("Chờ xong rồi trả lời.");
        GUI.FakeTyped["vc_input"] = "z"; Frame(); Click("Gửi");
        check(WaitFor(() => Texts.Any(t => t.Contains("tự gửi tiếp"))) && WaitFor(() => Texts.Contains("Chờ xong rồi trả lời.")), "chat: chạm giới hạn ngắn hạn thì tự chờ rồi gửi tiếp");
        ai.RetryAfter = 4000;
        ai.Replies.Enqueue((429, "{\"error\":{\"message\":\"slow down\"}}"));
        GUI.FakeTyped["vc_input"] = "x"; Frame(); Click("Gửi");
        check(WaitFor(() => string.Join(" ", Texts).Contains("Hết lượt miễn phí")), "chat: báo hết lượt bằng lời dễ hiểu");
        ai.Say("Được rồi đó."); Click("Thử lại");
        check(WaitFor(() => Texts.Contains("Được rồi đó.")), "chat: bấm Thử lại ngay ở dòng lỗi");
        ai.Replies.Enqueue((401, "")); GUI.FakeTyped["vc_input"] = "y"; Frame(); Click("Gửi"); WaitFor(() => Texts.Contains("Nhập lại key")); Click("Nhập lại key"); Frame();
        check(Texts.Contains("Chọn AI"), "chat: lỗi key thì có nút đưa thẳng tới chỗ nhập key");
        Input.FakeDown.Add(KeyCode.F9); Frame(); Frame();
        check(!Texts.Contains("Chỉnh lối chơi") && !VikingCoach.InputBlock.Active, "chat: đóng thì trả phím lại cho game");
    }

    // ---------- kiểm tra nhanh ----------
    static int Smoke()
    {
        var failed = 0;
        void Check(bool ok, string what) { Console.WriteLine((ok ? "ok    " : "HỎNG  ") + what); if (!ok) failed++; }

        Start();
        Frame();
        Check(GUI.FakeCommands.Count == 0, "ngoài thế giới thì không vẽ gì");
        var p = Player.m_localPlayer = NewPlayer();
        for (var i = 0; i < 15; i++) Frame();
        Check(Texts.Contains("Kiếm sắt") == false && Texts.Contains("Xúc xích") && Texts.Contains("Trang bị"), "vẽ đủ bảng");
        Check(GUI.FakeCommands.Count(c => (string)c[0] == "icon") == 9, "đủ icon: 7 trang bị, 2 món ăn");
        Check(GUI.FakeCommands.Where(c => (string)c[0] != "box").All(c => c.Skip(1).Take(4).All(v => (float)v == MathF.Round((float)v))), "chữ và icon nằm đúng pixel");
        p.health = 63; for (var i = 0; i < 12; i++) Frame(); Check(Texts.Contains("63 / 100"), "máu đổi thì bảng đổi theo ngay, không đợi lượt đọc đầy đủ"); p.health = 100;
        foreach (var kind in new[] { EventType.Layout, EventType.KeyDown, EventType.MouseDown }) { GUI.FakeCommands.Clear(); Event.current.type = kind; Call("OnGUI"); Check(GUI.FakeCommands.Count == 0, "không vẽ thừa ở lượt " + kind); }
        Event.current.type = EventType.Repaint; Frame();
        p.inv.items[0].icon = null;
        for (var i = 0; i < 12; i++) Frame();
        Check(Texts.Contains("Ki"), "mất icon thì hiện chữ thay thế");

        foreach (var (w, h) in new[] { (1280, 720), (1920, 1080), (2560, 1440), (3440, 1440) })
        {
            Screen.FakeWidth = w; Screen.FakeHeight = h; Frame();
            var frames = GUI.FakeCommands.Where(c => (string)c[0] == "box" && (float)c[9] == 1f && (float)c[3] > 200 * h / 1080f).Select(c => new Rect((float)c[1], (float)c[2], (float)c[3], (float)c[4])).ToList();
            var inside = frames.All(r => r.x >= 0 && r.y >= 0 && r.x + r.width <= w && r.y + r.height <= h);
            var overlap = frames.Where((a, i) => frames.Skip(i + 1).Any(b => a.x < b.x + b.width && b.x < a.x + a.width && a.y < b.y + b.height && b.y < a.y + a.height)).Any();
            Check(frames.Count == 7 && inside && !overlap, $"{w}x{h}: 7 bảng trong màn hình, không đè nhau");
        }
        Screen.FakeWidth = 1920; Screen.FakeHeight = 1080;

        GameLocksCursor = true; Frame();
        Check(UnityEngine.Cursor.lockState == CursorLockMode.Locked, "bình thường chuột thuộc về game");
        Input.FakeDown.Add(KeyCode.F8); Frame(); Frame();
        Check(UnityEngine.Cursor.lockState == CursorLockMode.None && UnityEngine.Cursor.visible && Texts.Any(t => t.Contains("chuột trái")), "F8: chuột hiện ra dù game khóa lại mỗi khung hình");
        GameLocksCursor = false;
        Cursor(true);
        float x = Get("Panel.coach", "X") * (1920 - 330) + 30, y = 700;
        Mouse(x, y); Input.FakeMouseDown[0] = Input.FakeMouseHeld[0] = true; Frame();
        Mouse(x + 800, y - 300); Frame(); Input.FakeMouseHeld[0] = false; Frame();
        var dropped = Get("Panel.coach", "X");
        Check(Math.Abs(dropped * (1920 - 330) - (x - 30 + 800)) < 2, "kéo chuột đúng khoảng cách");
        Input.FakeMouseDown[0] = Input.FakeMouseHeld[0] = true; Mouse(dropped * (1920 - 330) + 30, y - 300); Frame();
        Mouse(35, 850); Frame(); Input.FakeMouseHeld[0] = false; Frame();
        Check(Math.Round(Get("Panel.coach", "X") * (1920 - 330)) == 12, "gần mép thì hút vào lề");
        dropped = Get("Panel.coach", "X");
        Mouse(0, 0); Frame();
        Check(Get("Panel.coach", "X") == dropped, "thả ra thì đứng yên");
        Input.FakeHeld.Add(KeyCode.RightArrow); Frame(); Input.FakeHeld.Clear();
        Check(Get("Panel.coach", "X") > dropped, "phím mũi tên dịch được");
        Input.FakeDown.Add(KeyCode.Delete); Frame(); Input.FakeDown.Add(KeyCode.F8); Frame(); Frame();
        Check(!Texts.Contains("Gợi ý"), "ẩn bảng");
        Check(File.ReadAllText(Path.Combine(_dir, "test.cfg")).Contains("Visible = false"), "lưu cấu hình khi thoát chỉnh");

        SmokeChat(p, Check);

        p.Hit(new HitData { m_hitType = HitType.EnemyHit, attacker = new Character { m_name = "$enemy_blob" } });
        // Chết rồi hồi sinh: công thức phải còn nguyên, không đọc lại từ đầu.
        var loads = Log.Count(l => l.Contains("Item catalog"));
        p.health = 0; p.inv.items.Clear();
        for (var i = 0; i < 5; i++) Frame();
        var deaths = File.ReadLines(Directory.GetFiles(Path.Combine(_dir, "VikingCoach"), "*.jsonl").Single()).Where(l => l.Contains("\"death\"")).ToList();
        Check(deaths.Count == 1 && deaths[0].Contains("$enemy_blob") && deaths[0].Contains("$item_sword"), "ghi một lần chết, kèm đồ trước khi chết");
        Player.m_localPlayer = null; for (var i = 0; i < 20; i++) Frame();
        Player.m_localPlayer = NewPlayer(); for (var i = 0; i < 300; i++) Frame();
        Check(loads == 1 && Log.Count(l => l.Contains("Item catalog")) == 1 && !Texts.Contains("Đang xem công thức..."), "hồi sinh không phải đọc lại toàn bộ công thức");
        // Harmony của BepInEx 5 chỉ chạy trên Mono (như trong game), không chạy trên .NET 8, nên cảnh báo này là bình thường ở đây.
        var warnings = Log.Where(l => l.StartsWith("Warning") && !l.Contains("Input block:")).ToList();
        Check(warnings.Count == 0, "không có cảnh báo " + string.Join("; ", warnings));

        Console.WriteLine(failed == 0 ? "\nChạy thử đạt" : $"\n{failed} mục hỏng");
        return failed == 0 ? 0 : 1;
    }

    // ---------- kịch bản cho GIF ----------
    static int Demo()
    {
        // Màn hình ảo 1200x676; Scale lớn để chữ đọc được trong GIF.
        Screen.FakeWidth = 1200; Screen.FakeHeight = 676;
        Directory.CreateDirectory(Path.Combine(_dir, "VikingCoach"));
        const string past = "{\"t\":\"death\",\"ts\":\"2026-01-01T00:00:00Z\",\"killer\":\"$enemy_blob\",\"killerName\":\"Blob\",\"hitType\":\"Poisoned\",\"biome\":\"Swamp\",\"foodCount\":3}\n";
        File.WriteAllText(Path.Combine(_dir, "VikingCoach", "session-20260101-000000.jsonl"), past + past);
        Start(c =>
        {
            Set(c, "Display", "Scale", 1.6f); Set(c, "Coach", "MaxTips", 3);
            void At(string id, float px, float py) { Set(c, "Panel." + id, "X", px); Set(c, "Panel." + id, "Y", py); }
            At("vitals", 0.0125f, 0.02f); At("food", 0.0125f, 0.273f); At("coach", 0.5f, 0.53f); At("gear", 0.987f, 0.02f); At("session", 0.987f, 0.265f); At("craft", 0.987f, 0.56f); At("meal", 0.987f, 0.72f); Set(c, "Panel.meal", "Visible", false);
        });
        var p = Player.m_localPlayer = NewPlayer();
        FillObjectDb(p); FillWorld(p); p.inv.items.First(i => i.m_shared.m_name == "$item_chest").armor = 8;
        var steak = Meal("snake", "Thịt rắn hầm", 80, 26); p.inv.items.Add(steak);
        var mead = Item("mead_poisonres", "Thuốc kháng độc", ItemType.Consumable); mead.m_equipped = false; p.inv.items.Add(mead);

        var frames = new List<object>();
        void Until(float end, string caption, Action<float> step)
        {
            while (Time.FakeNow < end - 0.01f)
            {
                step(Time.FakeNow);
                foreach (var f in p.foods) f.m_time -= Time.FakeDelta;
                Frame();
                var m = Input.FakeMouse;
                frames.Add(new { caption, cursor = UnityEngine.Cursor.visible ? new[] { m.x, Screen.height - m.y } : null, draw = GUI.FakeCommands.ToArray() });
            }
        }
        float Lerp(float a, float b, float t) { t = Math.Clamp(t, 0, 1); return a + (b - a) * t * t * (3 - 2 * t); }

        Cursor(false);
        Until(3f, "Bảng Gợi ý đang che nhân vật", t => { });
        Input.FakeDown.Add(KeyCode.F8);
        Until(4.4f, "Nhấn F8 để chỉnh vị trí", t => { });
        Cursor(true);
        Until(5.2f, "Kéo bảng tới chỗ trống", t => Mouse(Lerp(700, 560, (t - 4.4f) / 0.7f), Lerp(560, 440, (t - 4.4f) / 0.7f)));
        Input.FakeMouseDown[0] = Input.FakeMouseHeld[0] = true;
        Until(7.6f, "Kéo bảng tới chỗ trống", t => Mouse(Lerp(560, 138, (t - 5.3f) / 2), Lerp(440, 471, (t - 5.3f) / 2)));
        Input.FakeMouseHeld[0] = false;
        Until(8.4f, "Kéo bảng tới chỗ trống", t => { });
        Input.FakeDown.Add(KeyCode.F8); Cursor(false);
        Until(10f, "Đang đánh nhau ở Swamp", t => { p.health = 100 - (t - 8.4f) * 17; p.stamina = 105 - (t - 8.4f) * 38; });
        p.se.list.Add(new StatusEffect { name = "Poison", m_name = "$se_poison_name" });
        Until(12.6f, "Trúng độc, máu tụt: gợi ý đổi theo", t => { p.health = 73 - (t - 10) * 19; p.stamina = 45 + (t - 10) * 12; });
        p.se.list.RemoveAt(1); p.se.list.Add(new StatusEffect { name = "Potion_poisonresist" }); p.inv.items.Remove(mead);
        Until(15f, "Uống thuốc kháng độc", t => { p.health = 24 + (t - 12.6f) * 14; p.stamina = Math.Min(105, 76 + (t - 12.6f) * 20); });
        p.foods.Add(new Food { m_item = steak, m_time = 1500 }); p.inv.items.Remove(steak); p.maxHealth = 180; p.maxStamina = 131;
        Until(18.5f, "Ăn món được gợi ý", t => { p.health = 58 + (t - 15) * 26; p.stamina = Math.Min(131, 105 + (t - 15) * 20); });

        Console.WriteLine(JsonSerializer.Serialize(new { fps = 10, width = Screen.width, height = Screen.height, frames }));
        return 0;
    }

    /// <summary>Hội thoại dựng sẵn: khung gợi ý đang lệch, người chơi trò chuyện, khung đổi theo và tự chạy tiếp. Số liệu khớp với ObjectDB giả ở trên.</summary>
    static int DemoChat()
    {
        Screen.FakeWidth = 1200; Screen.FakeHeight = 750;
        using var ai = new MockAi();
        Start(c =>
        {
            Set(c, "Display", "Scale", 1.44f); Set(c, "Coach", "MaxTips", 3); Set(c, "AI", "WindowX", 0.62f); Set(c, "AI", "WindowY", 0.08f);
            void At(string id, float px, float py) { Set(c, "Panel." + id, "X", px); Set(c, "Panel." + id, "Y", py); }
            At("vitals", 0.0125f, 0.02f); At("food", 0.0125f, 0.285f); At("coach", 0.0137f, 0.55f); At("gear", 0.987f, 0.02f); At("craft", 0.987f, 0.32f); Set(c, "Panel.meal", "Visible", false); Set(c, "Panel.session", "Visible", false);
        });
        var p = Player.m_localPlayer = NewPlayer();
        FillObjectDb(p); FillWorld(p);
        p.eitr = p.maxEitr = 25; p.stamina = p.maxStamina = 110;
        ItemData Bag(ItemData i) { i.m_equipped = false; p.inv.items.Add(i); return i; }
        var robe = Bag(Item("chest_robe", "Áo phép", ItemType.Chest, armor: 9)); var skirt = Bag(Item("legs_robe", "Quần phép", ItemType.Legs, armor: 9));
        var staff = Bag(Item("staff", "Gậy lửa", ItemType.TwoHandedWeapon, 0.9f, skill: SkillType.ElementalMagic));
        var steak = Bag(Meal("snake", "Thịt rắn hầm", 80, 26)); var soup = Bag(Meal("soup", "Súp nấm phép", 28, 10)); soup.m_shared.m_foodEitr = 85;
        p.skills.list.Add(new Skill { m_level = 14, m_info = new SkillDef { m_skill = SkillType.ElementalMagic } });
        p.inv.items.First(i => i.m_shared.m_name == "$item_chest").m_durability = 160;
        p.se.list.Clear(); p.se.list.Add(new StatusEffect { name = "Potion_poisonresist" });

        Cursor(true); Mouse(1150, 700);
        var frames = new List<object>();
        void Snap(string caption) => frames.Add(new { caption, cursor = UnityEngine.Cursor.visible ? new[] { Input.FakeMouse.x, Screen.height - Input.FakeMouse.y } : null, draw = GUI.FakeCommands.ToArray() });
        void Hold(float seconds, string caption, Action each = null) { for (var i = 0; i < seconds * 10; i++) { each?.Invoke(); foreach (var f in p.foods) f.m_time -= 0.1f; Frame(); Snap(caption); } }
        void Ask(string text, string caption, params string[] steps)
        {
            for (var i = 2; i <= text.Length + 1; i += 2) { GUI.FakeTyped["vc_input"] = text.Substring(0, Math.Min(i, text.Length)); Frame(); Snap(caption); }
            Input.FakeDown.Add(KeyCode.Return); Frame(); Snap(caption);
            var shown = 0;
            // Máy chủ giả trả lời tức thì; giữ mỗi bước một lúc cho người xem kịp đọc.
            while (_chatAgent.Busy) { Hold(0.9f, shown < steps.Length ? steps[shown++] : steps.Last()); System.Threading.Thread.Sleep(30); }
        }

        // Bên Groq đã được đồng ý từ trước; trỏ sang máy chủ giả để chạy.
        var groq = Provider.Find("groq"); groq.BaseUrl = ai.Url;
        var store = new VikingCoach.AiStore(VikingCoach.AiStore.DefaultDir); store.SaveKey(groq, "demo"); store.Agree(groq, ai.Url);
        _chatAgent = ((VikingCoach.ChatWindow)typeof(VikingCoach.Plugin).GetField("_chat", Any).GetValue(_plugin)).Agent;

        Cursor(false);
        Hold(3.6f, "Khung gợi ý đang theo lối đánh kiếm");
        Cursor(true); Input.FakeDown.Add(KeyCode.F9);
        Hold(2.4f, "Thấy lệch thì nhấn F9 và nói chuyện");
        ai.Call(("search_items", Args("kind", "magic", "known_only", true)), ("evaluate_loadout", Args("items", Robe, "quality", 1)));
        ai.Say("Đồ phép bạn có sẵn trong túi: hồi eitr +80%, không bị chậm. Đổi lại chỉ còn 18 giáp, nên không đứng đổi đòn được.\n\nBạn muốn đứng xa bắn, hay áp sát kiểu liều?");
        Ask("Mình chán kiếm rồi, muốn chơi phép", "Nói lối chơi bạn muốn", "Agent xem đồ bạn có và cách bạn hay chơi");
        Hold(3.6f, "Agent nói rõ được gì, mất gì");
        ai.Call(("update_coach", Args("name", "Pháp sư đánh xa", "goal", "Đứng xa bắn phép, tránh cận chiến", "food_style", "Mage", "skills", new[] { "ElementalMagic" },
            "items", new[] { "chest_robe", "legs_robe", "staff" }, "mute", new[] { "rested" }, "hp_warning", 45,
            "reminders", new[] { Args("text", "Eitr sắp cạn: lùi ra xa, chờ hồi rồi mới bắn tiếp.", "weapon_skill", "ElementalMagic", "eitr_below", 40, "important", true) })));
        ai.Say("Xong. Từ giờ khung sẽ nhắc món cho eitr, báo máu thấp sớm hơn vì giáp mỏng, và nhắc bạn lùi khi eitr cạn.");
        Ask("Đứng xa bắn", "Nói lối chơi bạn muốn", "Agent chỉnh khung gợi ý");
        Hold(5f, "Thấy đúng những gì đã đổi, hoàn tác được");
        Input.FakeDown.Add(KeyCode.F9); Cursor(false);
        Hold(3.4f, "Đóng chat: khung đã theo lối chơi mới");
        foreach (var i in p.inv.items.Where(i => i.m_shared.m_itemType is ItemType.Chest or ItemType.Legs or ItemType.OneHandedWeapon or ItemType.Shield)) i.m_equipped = false;
        robe.m_equipped = skirt.m_equipped = staff.m_equipped = true; p.bodyArmor = 34;
        p.foods.Add(new Food { m_item = soup, m_time = 1500 }); p.inv.items.Remove(soup); p.eitr = p.maxEitr = 110; p.maxHealth = 128;
        Hold(2.4f, "Mặc đồ và ăn theo gợi ý");
        Hold(5f, "Eitr cạn: nhắc riêng hiện ngay, không cần gọi AI", () => p.eitr = Math.Max(12, p.eitr - 4));

        Console.WriteLine(JsonSerializer.Serialize(new { fps = 10, width = Screen.width, height = Screen.height, note = "Mô phỏng: giao diện và luật do mã của mod chạy, lời AI viết sẵn, chỉ số món đồ là số giả", frames }));
        return 0;
    }

    static Agent _chatAgent;
}
