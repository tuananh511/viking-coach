// Chạy VikingCoach.dll thật với Unity và Valheim giả lập (stubs/).
//   dotnet run --project tools/sim            kiểm tra nhanh: nạp, vẽ, kéo bảng, lưu, ghi lần chết
//   dotnet run --project tools/sim -- demo    in lệnh vẽ từng khung hình cho tools/sim/render.py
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
        try { return args.Contains("demo") ? Demo() : Smoke(); }
        finally { Directory.Delete(_dir, true); }
    }

    // ---------- khởi động plugin mà không có BepInEx Chainloader ----------
    static void Start(Action<ConfigFile> configure = null)
    {
        foreach (var name in new[] { "BepInExRootPath", "CachePath" })
            typeof(Paths).GetProperty(name).GetSetMethod(true).Invoke(null, new object[] { name == "CachePath" ? Path.Combine(_dir, "cache") : _dir });
        _ = Localization.instance; // buộc nạp assembly_valheim
        _config = new ConfigFile(Path.Combine(_dir, "test.cfg"), true);
        var log = new ManualLogSource("sim");
        log.LogEvent += (s, e) => Log.Add(e.Level + " " + e.Data);

        // Hàm dựng của BaseUnityPlugin cần Chainloader, nên tạo object trống rồi tự chạy phần khởi tạo field.
        _plugin = (VikingCoach.Plugin)RuntimeHelpers.GetUninitializedObject(typeof(VikingCoach.Plugin));
        foreach (var f in typeof(VikingCoach.Plugin).GetFields(Any).Where(f => f.Name is "_vitals" or "_deaths" or "_tips"))
            f.SetValue(_plugin, Activator.CreateInstance(f.FieldType));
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

    static void Frame()
    {
        Time.FakeNow += Time.FakeDelta;
        GUI.FakeCommands.Clear();
        Call("Update");
        Call("OnGUI");
        Input.FakeDown.Clear();
        Array.Clear(Input.FakeMouseDown);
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
        Check(Directory.GetFiles(Path.Combine(_dir, "cache", "VikingCoach")).Length == 4, "phông và giấy phép được chép ra cache");
        p.inv.items[0].icon = null;
        for (var i = 0; i < 12; i++) Frame();
        Check(Texts.Contains("Ki"), "mất icon thì hiện chữ thay thế");

        foreach (var (w, h) in new[] { (1280, 720), (1920, 1080), (2560, 1440), (3440, 1440) })
        {
            Screen.FakeWidth = w; Screen.FakeHeight = h; Frame();
            var frames = GUI.FakeCommands.Where(c => (string)c[0] == "box" && (float)c[9] == 1f && (float)c[3] > 200 * h / 1080f).Select(c => new Rect((float)c[1], (float)c[2], (float)c[3], (float)c[4])).ToList();
            var inside = frames.All(r => r.x >= 0 && r.y >= 0 && r.x + r.width <= w && r.y + r.height <= h);
            var overlap = frames.Where((a, i) => frames.Skip(i + 1).Any(b => a.x < b.x + b.width && b.x < a.x + a.width && a.y < b.y + b.height && b.y < a.y + a.height)).Any();
            Check(frames.Count == 5 && inside && !overlap, $"{w}x{h}: 5 bảng trong màn hình, không đè nhau");
        }
        Screen.FakeWidth = 1920; Screen.FakeHeight = 1080;

        Cursor(false); Input.FakeDown.Add(KeyCode.F8); Frame(); Frame();
        Check(Texts.Any(t => t.Contains("Esc")), "chuột bị khóa thì nhắc nhấn Esc");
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

        p.Hit(new HitData { m_hitType = HitType.EnemyHit, attacker = new Character { m_name = "$enemy_blob" } });
        p.health = 0; p.inv.items.Clear();
        for (var i = 0; i < 5; i++) Frame();
        var deaths = File.ReadLines(Directory.GetFiles(Path.Combine(_dir, "VikingCoach")).Single()).Where(l => l.Contains("\"death\"")).ToList();
        Check(deaths.Count == 1 && deaths[0].Contains("$enemy_blob") && deaths[0].Contains("$item_sword"), "ghi một lần chết, kèm đồ trước khi chết");
        Check(!Log.Any(l => l.StartsWith("Warning")), "không có cảnh báo: " + string.Join("; ", Log.Where(l => l.StartsWith("Warning"))));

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
            At("vitals", 0.0125f, 0.02f); At("food", 0.0125f, 0.273f); At("coach", 0.5f, 0.53f); At("gear", 0.987f, 0.02f); At("session", 0.987f, 0.265f);
        });
        var p = Player.m_localPlayer = NewPlayer();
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
}
