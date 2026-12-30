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
        public const string Version = "0.7.2";

        const float VitalsInterval = 0.1f;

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
        Advisor _advisor;
        System.Threading.Tasks.Task _io = System.Threading.Tasks.Task.CompletedTask;
        CostMeter _cost;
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
        bool _inWorld, _gameHudHidden, _yielded;
        volatile bool _logBroken;
        (int, int, int, int, int, int, bool) _shown;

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
            _team.SettingChanged += (s, e) => _advisor.Refresh();
            _rounds.SettingChanged += (s, e) => _advisor.Refresh();
            _logEnabled = Config.Bind("Log", "Enabled", true, "Write local session logs. Nothing is ever sent over the network.");
            _logInterval = Config.Bind("Log", "SampleSeconds", 10f, new ConfigDescription("Seconds between logged samples.", new AcceptableValueRange<float>(2f, 300f)));
            _keepSessions = Config.Bind("Log", "KeepSessions", 50, "Keep this many newest session files. 0 keeps everything.");

            VikingCoach.Core.Text.Language = _language.Value;
            _language.SettingChanged += (s, e) => VikingCoach.Core.Text.Language = _language.Value;
            // Mod không dùng GUILayout, nên bỏ được một lượt vẽ nháp mỗi khung hình.
            useGUILayout = false;

            var ui = new Ui(Config);
            _hud = new Hud(Config, ui);
            _store = new AiStore(AiStore.DefaultDir);
            _chat = new ChatWindow(Config, ui, _store, new Tools(this), new[] { _team, _rounds }, () => _advisor.Meals?.People ?? 1, id => _advisor.Catalog?.Find(id)?.Name ?? _reader.Localize("$item_" + id));
            _reader = new GameReader(FindGameType, o => !(o is UnityEngine.Object u) || u != null);
            _reader.Problem += what => Logger.LogWarning("Valheim member not available: " + what + ". Related data will be empty.");
            _advisor = new Advisor(_reader, _store, Logger, () => Input(_store.Profile), (name, content) => TryLog(() =>
            {
                var file = Path.Combine(_logDir, name);
                if (File.Exists(file)) return;
                Directory.CreateDirectory(_logDir);
                File.WriteAllText(file, content());
            }));
            _cost = new CostMeter(Logger);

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

        Advisor.Input Input(CoachProfile profile) => new Advisor.Input
        {
            Player = _snapshot, Profile = profile, ProfileVersion = _store.ProfileVersion, Style = _style.Value,
            Team = _team.Value > 0 ? _team.Value : _reader.PlayersOnline(), Rounds = _rounds.Value, HomeRadius = _homeRadius.Value
        };

        void Update()
        {
            _cost.Begin();
            Run();
            _cost.EndUpdate(_inWorld, Time.unscaledTime);
        }

        void Run()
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
                // Nhường khung hình này cho lượt đọc nhân vật, trừ khi máy chậm tới mức khung hình nào cũng có lượt đọc.
                _yielded = !_yielded;
            }
            else _yielded = false;
            if (_snapshot != null && !_yielded) _advisor.Tick(_reader.LocalPlayer(), now);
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
                if (_snapshot != null) LogSkills();
                _snapshot = null;
                _advisor.PlayerGone(now);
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
                LogLater(t => _log.Death(death, t, Version));
            }

            var full = _snapshot == null || now >= _nextFull;
            if (full)
            {
                _nextFull = now + _interval.Value;
                var first = _snapshot == null;
                _snapshot = _reader.ReadAll(player);
                _gameHudHidden = _reader.HudHidden();
                _tracker.OnSnapshot(_snapshot);
                if (_profileVersion != _store.ProfileVersion) { _profileVersion = _store.ProfileVersion; _habitsSince = new Habits(); _advisor.Refresh(); }
                _tips = Coach.Evaluate(_snapshot, _deaths, _style.Value, _maxTips.Value, _store.Profile, _habitsSince, _chatKey.Value.ToString(), _advisor.Gear != null && _advisor.Gear.Switching);
                if (first) LogSkills();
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
                var sample = _snapshot;
                LogLater(t => _log.Sample(sample, t, Version));
            }

            // Dựng lại bảng khi có số nào người chơi nhìn thấy vừa đổi; đứng yên thì mỗi giây một lần.
            var shown = ((int)Math.Round(_snapshot.Health), (int)Math.Round(_snapshot.MaxHealth), (int)Math.Round(_snapshot.Stamina), (int)Math.Round(_snapshot.MaxStamina), (int)Math.Round(_snapshot.Eitr), (int)Math.Round(_snapshot.MaxEitr), _chat.Unread);
            if (!full && shown.Equals(_shown)) return;
            _shown = shown;
            var tips = _tips;
            if (_chat.Unread) tips = new List<Tip>(_tips) { new Tip { Key = "ai.ready", Message = VikingCoach.Core.Text.Get("ai.ready", _chatKey.Value) } };
            _hud.Panels = PanelBuilder.Build(_snapshot, _tracker.Stats, tips, _store.Profile.Name, _advisor.Gear, DateTime.UtcNow, _advisor.Meals);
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

        /// <summary>Ghi nhật ký ở luồng nền, lần lượt. Trình diệt virus có thể làm một lần ghi mất hàng chục mili giây.</summary>
        void LogLater(Action<DateTime> write)
        {
            if (!_logEnabled.Value || _logBroken) return;
            var time = DateTime.UtcNow;
            _io = _io.ContinueWith(_ => TryLog(() => write(time)), System.Threading.Tasks.TaskScheduler.Default);
        }

        void LogSkills() { var s = _snapshot; LogLater(t => _log.Skills(s, t, Version)); }

        void OnGUI()
        {
            if (_snapshot == null) return;
            // Unity gọi hàm này cho cả từng lần bấm phím, di chuột. Bảng chỉ để nhìn nên chỉ cần lượt vẽ thật; cửa sổ chat thì cần mọi lượt.
            var paint = Event.current.type == EventType.Repaint;
            if (!paint && !_chat.Open) return;
            _cost.Begin();
            if (paint && _enabled.Value && (!_gameHudHidden || _hud.Editing)) _hud.Draw(_editKey.Value.ToString());
            _chat.Draw();
            if (InputBlock.Active) Ui.DrawPointerIfHidden();
            _cost.EndDraw(paint);
        }

        /// <summary>Những gì agent xem được. Chạy trên luồng chính nên đọc game an toàn.</summary>
        sealed class Tools : IAgentTools
        {
            readonly Plugin _p;
            public Tools(Plugin p) { _p = p; }
            public string PlayerBrief() => Brief.Player(_p._snapshot ?? new PlayerSnapshot(), _p._tracker?.Stats ?? new SessionStats(), _p._deaths, _p._store.Profile, _p._habits, _p._tips, _p._advisor.World, _p._advisor.Gear, _p._advisor.Meals);
            public string RecentDeaths(int count) => Brief.Deaths(_p._deaths, count);

            public Catalog Items() => _p._advisor.LoadNow(_p._reader.LocalPlayer(), Time.unscaledTime);

            public string PlanGear(string style, List<string> skills)
            {
                if (_p._advisor.Catalog == null) return "Recipes are still loading, try again in a few seconds.";
                var profile = _p._store.Profile.Clone();
                var o = new Dictionary<string, object>();
                if (style.Length > 0) o["food_style"] = style;
                if (skills.Count > 0) o["skills"] = skills.ConvertAll(k => (object)k);
                profile.Apply(o, _p._advisor.Catalog, out _, out _);
                return _p._advisor.Describe(_p.Input(profile));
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
            if (_log != null && _snapshot != null) LogSkills();
            _io.Wait(1000);
        }
    }
}
