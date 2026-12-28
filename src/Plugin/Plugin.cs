using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;
using VikingCoach.Core;

namespace VikingCoach
{
    [BepInPlugin(Guid, "Viking Coach", Version)]
    public sealed class Plugin : BaseUnityPlugin
    {
        // Đổi Guid sẽ đổi tên file config và làm người dùng mất cài đặt cũ.
        public const string Guid = "vikingcoach.client";
        public const string Version = "0.2.0";

        const float VitalsInterval = 0.1f;

        ConfigEntry<bool> _enabled, _logEnabled;
        ConfigEntry<KeyboardShortcut> _toggleKey, _editKey;
        ConfigEntry<HudLanguage> _language;
        ConfigEntry<PlayStyle> _style;
        ConfigEntry<int> _maxTips, _keepSessions;
        ConfigEntry<float> _interval, _logInterval;

        GameReader _reader;
        Hud _hud;
        SessionLog _log;
        SessionTracker _tracker;
        List<DeathRecord> _deaths = new List<DeathRecord>();
        readonly PlayerSnapshot _vitals = new PlayerSnapshot();
        PlayerSnapshot _snapshot;
        List<Tip> _tips = new List<Tip>();
        string _logDir;
        float _nextVitals, _nextFull, _nextLog, _lastVitals;
        bool _inWorld, _gameHudHidden, _logBroken;

        void Awake()
        {
            _enabled = Config.Bind("General", "Enabled", true, "Show the HUD.");
            _language = Config.Bind("General", "Language", HudLanguage.Vietnamese, "HUD language. Item names follow the game's own language.");
            _toggleKey = Config.Bind("Hotkeys", "ToggleHud", new KeyboardShortcut(KeyCode.F7), "Show or hide the HUD.");
            _editKey = Config.Bind("Hotkeys", "EditLayout", new KeyboardShortcut(KeyCode.F8), "Enter or leave layout edit mode.");
            _style = Config.Bind("Coach", "PlayStyle", PlayStyle.Auto, "Food priority. Auto decides from the equipped weapon and shield.");
            _maxTips = Config.Bind("Coach", "MaxTips", 4, new ConfigDescription("Tips shown at once.", new AcceptableValueRange<int>(1, 8)));
            _interval = Config.Bind("Performance", "RefreshSeconds", 1f, new ConfigDescription("Seconds between full reads of inventory, food and skills.", new AcceptableValueRange<float>(0.25f, 10f)));
            _logEnabled = Config.Bind("Log", "Enabled", true, "Write local session logs. Nothing is ever sent over the network.");
            _logInterval = Config.Bind("Log", "SampleSeconds", 10f, new ConfigDescription("Seconds between logged samples.", new AcceptableValueRange<float>(2f, 300f)));
            _keepSessions = Config.Bind("Log", "KeepSessions", 50, "Keep this many newest session files. 0 keeps everything.");

            VikingCoach.Core.Text.Language = _language.Value;
            _language.SettingChanged += (s, e) => VikingCoach.Core.Text.Language = _language.Value;

            _hud = new Hud(Config, new HudFonts(Path.Combine(Paths.CachePath, "VikingCoach"), Logger));
            _reader = new GameReader(FindGameType, o => !(o is UnityEngine.Object u) || u != null);
            _reader.Problem += what => Logger.LogWarning("Valheim member not available: " + what + ". Related data will be empty.");

            _logDir = Path.Combine(Paths.BepInExRootPath, "VikingCoach");
            TryLog(() =>
            {
                SessionLog.Prune(_logDir, _keepSessions.Value);
                _deaths = SessionLog.LoadRecentDeaths(_logDir, 20);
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
            if (_snapshot != null) _hud.HandleInput();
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
                _tips = Coach.Evaluate(_snapshot, _deaths, _style.Value, _maxTips.Value);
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
                TryLog(() => _log.Sample(_snapshot, DateTime.UtcNow, Version));
            }

            _hud.Panels = PanelBuilder.Build(_snapshot, _tracker.Stats, _tips);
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
            if (_snapshot == null || !_enabled.Value || (_gameHudHidden && !_hud.Editing)) return;
            _hud.Draw(_editKey.Value.ToString());
        }

        void OnDestroy()
        {
            if (_log != null && _snapshot != null) TryLog(() => _log.Skills(_snapshot, DateTime.UtcNow, Version));
        }
    }
}
