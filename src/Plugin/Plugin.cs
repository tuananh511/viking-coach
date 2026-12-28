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
        public const string Version = "0.5.0";

        const float VitalsInterval = 0.1f;

        ConfigEntry<bool> _enabled, _logEnabled, _aiEnabled;
        ConfigEntry<KeyboardShortcut> _toggleKey, _editKey, _chatKey;
        ConfigEntry<HudLanguage> _language;
        ConfigEntry<PlayStyle> _style;
        ConfigEntry<int> _maxTips, _keepSessions;
        ConfigEntry<float> _interval, _logInterval;

        GameReader _reader;
        Hud _hud;
        ChatWindow _chat;
        AiStore _store;
        Catalog _catalog;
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
            _logEnabled = Config.Bind("Log", "Enabled", true, "Write local session logs. Nothing is ever sent over the network.");
            _logInterval = Config.Bind("Log", "SampleSeconds", 10f, new ConfigDescription("Seconds between logged samples.", new AcceptableValueRange<float>(2f, 300f)));
            _keepSessions = Config.Bind("Log", "KeepSessions", 50, "Keep this many newest session files. 0 keeps everything.");

            VikingCoach.Core.Text.Language = _language.Value;
            _language.SettingChanged += (s, e) => VikingCoach.Core.Text.Language = _language.Value;

            var ui = new Ui(Config, new HudFonts(Path.Combine(Paths.CachePath, "VikingCoach"), Logger));
            _hud = new Hud(Config, ui);
            _store = new AiStore(AiStore.DefaultDir);
            _chat = new ChatWindow(Config, ui, _store, new Tools(this), id => _catalog?.Find(id)?.Name ?? _reader.Localize("$item_" + id));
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
                if (_profileVersion != _store.ProfileVersion) { _profileVersion = _store.ProfileVersion; _habitsSince = new Habits(); }
                _tips = Coach.Evaluate(_snapshot, _deaths, _style.Value, _maxTips.Value, _store.Profile, _habitsSince, _chatKey.Value.ToString());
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
            _hud.Panels = PanelBuilder.Build(_snapshot, _tracker.Stats, tips, _store.Profile.Name);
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
            public string PlayerBrief() => Brief.Player(_p._snapshot ?? new PlayerSnapshot(), _p._tracker?.Stats ?? new SessionStats(), _p._deaths, _p._store.Profile, _p._habits, _p._tips);
            public string RecentDeaths(int count) => Brief.Deaths(_p._deaths, count);

            public Catalog Items()
            {
                if (_p._catalog != null) return _p._catalog;
                var player = _p._reader.LocalPlayer();
                var catalog = new Catalog(player == null ? new List<CatalogItem>() : _p._reader.ReadCatalog(player));
                if (catalog.Count > 0) { _p._catalog = catalog; _p.Logger.LogInfo("Item catalog: " + catalog.Count + " items."); }
                return catalog;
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
