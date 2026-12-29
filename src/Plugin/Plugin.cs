using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;
using VikingCoach.Core;
using VikingCoach.Core.Ai;

namespace VikingCoach
{
    [BepInPlugin(Guid, "Viking Coach", Version)]
    public sealed class Plugin : BaseUnityPlugin
    {
        // Đổi Guid sẽ đổi tên file config và làm người dùng mất cài đặt cũ.
        public const string Guid = "vikingcoach.client";
        public const string Version = "0.7.0";

        const float VitalsInterval = 0.1f, PlanInterval = 10f, NearBed = 20f;

        ConfigEntry<bool> _enabled, _logEnabled, _aiEnabled;
        ConfigEntry<KeyboardShortcut> _toggleKey, _editKey, _chatKey;
        ConfigEntry<HudLanguage> _language;
        ConfigEntry<PlayStyle> _style;
        ConfigEntry<int> _maxTips, _keepSessions, _team, _rounds;
        ConfigEntry<float> _interval, _logInterval, _homeRadius;

        GameReader _reader;
        Hud _hud;
        ChatWindow _chat;
        AiStore _store;
        Catalog _catalog;
        List<CraftRecipe> _recipes = new List<CraftRecipe>();
        WorldState _world;
        HomeStock _home;
        GearPlan _plan;
        List<Conversion> _conversions = new List<Conversion>();
        MealPlanner _kitchen;
        MealPlan _meals;
        string _worldId = "";
        float _nextPlan, _homeSince = -1;
        SessionLog _log;
        SessionTracker _tracker;
        List<DeathRecord> _deaths = new List<DeathRecord>();
        readonly PlayerSnapshot _vitals = new PlayerSnapshot();
        PlayerSnapshot _snapshot;
        List<Tip> _tips = new List<Tip>();
        Habits _habits = new Habits(), _habitsSince = new Habits();
        int _profileVersion;
        float _cursorCheck;
        bool _cursorLogged;
        string _logDir;
        float _nextVitals, _nextFull, _nextLog, _lastVitals;
        bool _inWorld, _gameHudHidden, _logBroken;

        void Awake()
        {
            _enabled = Config.Bind("General", "Enabled", true, "Show the HUD.");
            _language = Config.Bind("General", "Language", HudLanguage.Vietnamese, "HUD language. Item names follow the game's own language.");
            _toggleKey = Config.Bind("Hotkeys", "ToggleHud", new KeyboardShortcut(KeyCode.F7), "Show or hide the HUD.");
            _editKey = Config.Bind("Hotkeys", "EditLayout", new KeyboardShortcut(KeyCode.F8), "Enter or leave layout edit mode.");
            _chatKey = Config.Bind("Hotkeys", "OpenChat", new KeyboardShortcut(KeyCode.F9), "Open or close the AI chat.");
            _aiEnabled = Config.Bind("AI", "Enabled", true, "Allow the AI chat window. Nothing is sent until you pick a provider, agree to its data terms and send a message.");
            _style = Config.Bind("Coach", "PlayStyle", PlayStyle.Auto, "Food priority when the playstyle profile from the chat does not set one. Auto decides from the equipped weapon and shield.");
            _maxTips = Config.Bind("Coach", "MaxTips", 4, new ConfigDescription("Tips shown at once.", new AcceptableValueRange<int>(1, 8)));
            _interval = Config.Bind("Performance", "RefreshSeconds", 1f, new ConfigDescription("Seconds between full reads of inventory, food and skills.", new AcceptableValueRange<float>(0.25f, 10f)));
            _homeRadius = Config.Bind("Coach", "HomeRadius", 40f, new ConfigDescription("Chests within this many meters of your bed count as home storage. Only chests you may open are read.", new AcceptableValueRange<float>(5f, 45f)));
            _team = Config.Bind("Kitchen", "TeamSize", 0, new ConfigDescription("People to cook for. 0 counts the players online.", new AcceptableValueRange<int>(0, 10)));
            _rounds = Config.Bind("Kitchen", "Meals", 3, new ConfigDescription("Meals to prepare per person.", new AcceptableValueRange<int>(1, 10)));
            _team.SettingChanged += (s, e) => _nextPlan = 0;
            _rounds.SettingChanged += (s, e) => _nextPlan = 0;
            _logEnabled = Config.Bind("Log", "Enabled", true, "Write local session logs. Nothing is ever sent over the network.");
            _logInterval = Config.Bind("Log", "SampleSeconds", 10f, new ConfigDescription("Seconds between logged samples.", new AcceptableValueRange<float>(2f, 300f)));
            _keepSessions = Config.Bind("Log", "KeepSessions", 50, "Keep this many newest session files. 0 keeps everything.");

            VikingCoach.Core.Text.Language = _language.Value;
            _language.SettingChanged += (s, e) => VikingCoach.Core.Text.Language = _language.Value;

            var ui = new Ui(Config, new HudFonts(Path.Combine(Paths.CachePath, "VikingCoach"), Logger));
            _hud = new Hud(Config, ui);
            _store = new AiStore(AiStore.DefaultDir);
            _chat = new ChatWindow(Config, ui, _store, new Tools(this), new[] { _team, _rounds }, () => _meals?.People ?? 1, id => _catalog?.Find(id)?.Name ?? _reader.Localize("$item_" + id));
            _reader = new GameReader(FindGameType, o => !(o is UnityEngine.Object u) || u != null);
            _reader.Problem += what => Logger.LogWarning("Valheim member not available: " + what + ". Related data will be empty.");

            // Mod chỉ đọc game bằng reflection nên không tự kéo các thư viện này lên; phải nạp trước thì mới vá kịp.
            foreach (var name in new[] { "assembly_utils", "assembly_guiutils", "assembly_valheim" })
                try { System.Reflection.Assembly.Load(name); } catch (Exception e) when (e is IOException || e is BadImageFormatException) { }
            InputBlock.Install(FindGameType, Logger);

            _logDir = Path.Combine(Paths.BepInExRootPath, "VikingCoach");
            TryLog(() =>
            {
                SessionLog.Prune(_logDir, _keepSessions.Value);
                _deaths = SessionLog.LoadRecentDeaths(_logDir, 30);
                SessionLog.LoadHabits(_logDir, 10, _store.Profile.UpdatedUtc, _habits, _habitsSince);
            });
            Logger.LogInfo("Viking Coach " + Version + " loaded. Read-only, client-side.");
        }

        static Type FindGameType(string name)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (!asm.GetName().Name.StartsWith("assembly_", StringComparison.Ordinal)) continue;
                var t = asm.GetType(name, false);
                if (t != null) return t;
            }
            return null;
        }

        void Update()
        {
            if (_toggleKey.Value.IsDown()) _enabled.Value = !_enabled.Value;
            if (_editKey.Value.IsDown()) { _hud.ToggleEdit(); if (_hud.Editing) _enabled.Value = true; }

            var now = Time.unscaledTime;
            if (now >= _nextVitals)
            {
                var dt = _inWorld ? now - _lastVitals : 0f;
                _lastVitals = now;
                _nextVitals = now + VitalsInterval;
                Poll(now, dt);
            }
            _chat.Tick();
            if (_snapshot == null)
            {
                if (_chat.Open) _chat.Toggle();
            }
            else
            {
                if (_aiEnabled.Value && _chatKey.Value.IsDown()) _chat.Toggle();
                // Đang gõ chat thì phím mũi tên, Home... thuộc về ô nhập, không phải chế độ chỉnh vị trí.
                if (_chat.Open) _chat.HandleInput(); else _hud.HandleInput();
            }
            var block = _snapshot != null && (_chat.Open || _hud.Editing);
            if (block && !InputBlock.Active) _cursorCheck = Time.unscaledTime + 0.5f;
            InputBlock.Active = block;
        }

        void LateUpdate()
        {
            if (!InputBlock.Active) return;
            // Ghi một dòng cho lần mở đầu tiên, để biết ngay chuột có bị game giành lại không.
            if (!_cursorLogged && Time.unscaledTime >= _cursorCheck)
            {
                _cursorLogged = true;
                Logger.LogInfo("Cursor check: patches " + InputBlock.Patched + ", lock " + Cursor.lockState + ", visible " + Cursor.visible);
            }
            InputBlock.FreeCursor();
        }

        void Poll(float now, float dt)
        {
            var player = _reader.LocalPlayer();
            if (player == null)
            {
                // Lúc hồi sinh player cũng biến mất vài giây; giữ nguyên phiên, chỉ dừng đọc.
                _inWorld = false;
                _tracker?.OnPlayerGone();
                if (_snapshot != null) TryLog(() => _log.Skills(_snapshot, DateTime.UtcNow, Version));
                _snapshot = null;
                _catalog = null;
                _plan = null;
                _meals = null;
                _world = null;
                _nextPlan = now + 3f;
                _homeSince = -1;
                return;
            }
            _inWorld = true;
            if (_tracker == null) _tracker = new SessionTracker();
            if (_log == null) _log = new SessionLog(_logDir, DateTime.UtcNow);

            _reader.ReadVitals(player, _vitals);
            var death = _tracker.OnVitals(_vitals.Health, _vitals.MaxHealth, _vitals.Dead, dt, () => _reader.ReadLastHit(player), DateTime.UtcNow);
            if (death != null)
            {
                _deaths.Add(death);
                TryLog(() => _log.Death(death, DateTime.UtcNow, Version));
            }

            if (_snapshot == null || now >= _nextFull)
            {
                _nextFull = now + _interval.Value;
                var first = _snapshot == null;
                _snapshot = _reader.ReadAll(player);
                _gameHudHidden = _reader.HudHidden();
                _tracker.OnSnapshot(_snapshot);
                if (_profileVersion != _store.ProfileVersion) { _profileVersion = _store.ProfileVersion; _habitsSince = new Habits(); _nextPlan = Math.Min(_nextPlan, now); }
                if (first) _nextPlan = Math.Max(_nextPlan, now + 3f);
                if (now >= _nextPlan) { _nextPlan = now + PlanInterval; UpdatePlan(player, now); }
                _tips = Coach.Evaluate(_snapshot, _deaths, _style.Value, _maxTips.Value, _store.Profile, _habitsSince, _chatKey.Value.ToString(), _plan != null && _plan.Switching);
                if (first) TryLog(() => _log.Skills(_snapshot, DateTime.UtcNow, Version));
            }
            else
            {
                _snapshot.Health = _vitals.Health; _snapshot.MaxHealth = _vitals.MaxHealth;
                _snapshot.Stamina = _vitals.Stamina; _snapshot.MaxStamina = _vitals.MaxStamina;
                _snapshot.Eitr = _vitals.Eitr; _snapshot.MaxEitr = _vitals.MaxEitr; _snapshot.Dead = _vitals.Dead;
            }

            if (now >= _nextLog && !_snapshot.Dead)
            {
                _nextLog = now + _logInterval.Value;
                _habits.Add(_snapshot, _logInterval.Value);
                _habitsSince.Add(_snapshot, _logInterval.Value);
                TryLog(() => _log.Sample(_snapshot, DateTime.UtcNow, Version));
            }

            var tips = _tips;
            if (_chat.Unread) tips = new List<Tip>(_tips) { new Tip { Key = "ai.ready", Message = VikingCoach.Core.Text.Get("ai.ready", _chatKey.Value) } };
            _hud.Panels = PanelBuilder.Build(_snapshot, _tracker.Stats, tips, _store.Profile.Name, _plan, DateTime.UtcNow, _meals);
        }

        /// <summary>Đọc tiến trình, rương nhà rồi tính lại đồ nên chế. Lần đầu đọc toàn bộ công thức nên đợi vài giây sau khi vào thế giới.</summary>
        void UpdatePlan(object player, float now)
        {
            var catalog = LoadCatalog();
            if (catalog.Count == 0) return;
            _world = _reader.ReadWorld(player);
            foreach (var i in catalog.Items) i.Known = _world.Known.Contains(i.Id);

            var id = _reader.WorldId();
            if (id != _worldId || _home == null) { _worldId = id; _home = _store.LoadHome(id); }
            var stock = _reader.ReadHome(player, new Bridge(), NearBed, _homeRadius.Value);
            if (stock == null) _homeSince = -1;
            else if (_homeSince < 0) { _homeSince = now; _nextPlan = now + 5f; } // rương vừa tải có thể chưa có đồ, đợi lần sau
            else
            {
                _home = new HomeStock { Items = stock, TimeUtc = Json.Time(DateTime.UtcNow) };
                _store.SaveHome(id, _home);
            }
            _world.Home = _home;
            _plan = Plan(_store.Profile);
            _meals = Meals(_plan.Style);
        }

        GearPlan Plan(CoachProfile profile) => GearPlanner.Build(_snapshot, profile, _style.Value, _catalog, _recipes, _world, 3);

        MealPlan Meals(PlayStyle style) => _kitchen.Build(_snapshot, style, _world, _team.Value > 0 ? _team.Value : _reader.PlayersOnline(), _rounds.Value);

        Catalog LoadCatalog()
        {
            if (_catalog != null) return _catalog;
            var player = _reader.LocalPlayer();
            var catalog = new Catalog(player == null ? new List<CatalogItem>() : _reader.ReadCatalog(player));
            if (catalog.Count > 0)
            {
                _catalog = catalog;
                _recipes = _reader.ReadRecipes();
                _conversions = _reader.ReadConversions();
                _kitchen = new MealPlanner(catalog, _recipes, _conversions);
                var version = _reader.ReadWorld(player);
                if (version.KnowledgeOutdated) Logger.LogWarning("Game version " + version.GameVersion + " differs from the version this mod is based on (" + Knowledge.GameVersion + "). Item stats and recipes are read live, but biome order and material sources may be off. See docs/KNOWLEDGE.md to update them.");
                foreach (var gap in GameData.Check(catalog, _recipes, _conversions)) Logger.LogInfo("Knowledge gap: " + gap);
                if (version.GameVersion.Length > 0)
                    TryLog(() => { var file = Path.Combine(_logDir, GameData.FileName(version.GameVersion)); if (!File.Exists(file)) { Directory.CreateDirectory(_logDir); File.WriteAllText(file, GameData.Write(version.GameVersion, catalog, _recipes, _conversions)); } });
                Logger.LogInfo("Item catalog: " + catalog.Count + " items, " + _recipes.Count + " recipes, " + _conversions.Count + " cooking steps.");
            }
            return catalog;
        }

        sealed class Bridge : IUnity
        {
            public IEnumerable<object> All(Type type) => UnityEngine.Object.FindObjectsByType(type, FindObjectsSortMode.None);
            public object InParent(object component, Type type) { var c = component is Component x ? x.GetComponentInParent(type) : null; return c != null ? c : null; }
            public object Position(object component) => component is Component c ? (object)c.transform.position : null;
        }

        /// <summary>Lỗi đĩa không được ảnh hưởng tới HUD: báo một lần rồi ngừng ghi trong phiên này.</summary>
        void TryLog(Action write)
        {
            if (!_logEnabled.Value || _logBroken) return;
            try { write(); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                _logBroken = true;
                Logger.LogWarning("Session log disabled for this run: " + e.GetType().Name);
            }
        }

        void OnGUI()
        {
            if (_snapshot == null) return;
            if (_enabled.Value && (!_gameHudHidden || _hud.Editing)) _hud.Draw(_editKey.Value.ToString());
            _chat.Draw();
            if (InputBlock.Active) Ui.DrawPointerIfHidden();
        }

        /// <summary>Những gì agent xem được. Chạy trên luồng chính nên đọc game an toàn.</summary>
        sealed class Tools : IAgentTools
        {
            readonly Plugin _p;
            public Tools(Plugin p) { _p = p; }
            public string PlayerBrief() => Brief.Player(_p._snapshot ?? new PlayerSnapshot(), _p._tracker?.Stats ?? new SessionStats(), _p._deaths, _p._store.Profile, _p._habits, _p._tips, _p._world, _p._plan, _p._meals);
            public string RecentDeaths(int count) => Brief.Deaths(_p._deaths, count);

            public Catalog Items() => _p.LoadCatalog();

            public string PlanGear(string style, List<string> skills)
            {
                if (_p._world == null || _p._snapshot == null || _p._catalog == null) return "Recipes are still loading, try again in a few seconds.";
                var profile = _p._store.Profile.Clone();
                var o = new Dictionary<string, object>();
                if (style.Length > 0) o["food_style"] = style;
                if (skills.Count > 0) o["skills"] = skills.ConvertAll(k => (object)k);
                profile.Apply(o, _p._catalog, out _, out _);
                var gear = GearPlanner.Build(_p._snapshot, profile, _p._style.Value, _p._catalog, _p._recipes, _p._world, 5);
                return GearPlanner.Describe(gear) + "\n" + MealPlanner.Describe(_p.Meals(gear.Style));
            }

            public void UpdateCoach(object args, out List<string> changes, out List<string> problems)
            {
                var next = _p._store.Profile.Clone();
                next.Apply(args, Items(), out changes, out problems);
                if (changes.Count > 0 || next.Name != _p._store.Profile.Name) _p._store.Replace(next);
            }
        }

        void OnDestroy()
        {
            InputBlock.Active = false;
            if (_log != null && _snapshot != null) TryLog(() => _log.Skills(_snapshot, DateTime.UtcNow, Version));
        }
    }
}
