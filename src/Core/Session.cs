using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace VikingCoach.Core
{
    public sealed class SessionStats
    {
        public float PlaySeconds, LifeSeconds, HealthLost;
        public int Deaths;
        public DeathRecord LastDeath;
    }

    /// <summary>Theo dõi phiên chơi và phát hiện lúc chết bằng cách so hai lần đọc liên tiếp.</summary>
    public sealed class SessionTracker
    {
        public readonly SessionStats Stats = new SessionStats();
        PlayerSnapshot _lastAlive;
        float _lastHealth = -1, _lastMax = -1;
        bool _dead;

        /// <summary>Gọi khi vừa đọc đủ dữ liệu. Bản đọc cuối lúc còn sống được dùng làm "đang mặc gì, ăn gì" khi chết.</summary>
        public void OnSnapshot(PlayerSnapshot s) { if (!s.Dead) _lastAlive = s; }

        /// <summary>Gọi thường xuyên. Trả về bản ghi đúng một lần cho mỗi lần chết.</summary>
        public DeathRecord OnVitals(float health, float maxHealth, bool dead, float dt, Func<HitInfo> lastHit, DateTime utcNow)
        {
            Stats.PlaySeconds += dt;
            if (!dead)
            {
                if (_dead) { _dead = false; Stats.LifeSeconds = 0; _lastHealth = -1; }
                Stats.LifeSeconds += dt;
                // Máu tối đa tụt khi món ăn hết hạn không phải là sát thương.
                if (_lastHealth > health && maxHealth >= _lastMax - 0.01f) Stats.HealthLost += _lastHealth - health;
                _lastHealth = health; _lastMax = maxHealth;
                return null;
            }
            if (_dead) return null;
            _dead = true;
            if (_lastHealth > 0) Stats.HealthLost += _lastHealth;
            Stats.Deaths++;
            var hit = lastHit() ?? new HitInfo();
            var s = _lastAlive ?? new PlayerSnapshot();
            return Stats.LastDeath = new DeathRecord
            {
                TimeUtc = Json.Time(utcNow), KillerId = hit.KillerId, KillerName = hit.KillerName, HitType = hit.HitType,
                Biome = s.Biome, Armor = s.Armor, MaxHealth = s.MaxHealth, LifeSeconds = Stats.LifeSeconds,
                FoodCount = s.Foods.Count, Rested = Coach.Has(s, "rested"),
                Foods = string.Join("|", s.Foods.Select(f => f.Id)),
                Gear = string.Join("|", s.Items.Where(i => i.Equipped).Select(i => i.Id))
            };
        }

        /// <summary>Rời thế giới: bỏ mốc so sánh để không tính nhầm sát thương khi vào lại.</summary>
        public void OnPlayerGone() { _lastHealth = -1; _lastAlive = null; }
    }

    public static class Json
    {
        public static string Time(DateTime utc) => utc.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);

        public static string Str(string s)
        {
            var b = new System.Text.StringBuilder("\"");
            foreach (var c in s ?? "")
            {
                if (c == '"' || c == '\\') b.Append('\\').Append(c);
                else if (c < ' ') b.Append("\\u").Append(((int)c).ToString("x4"));
                else b.Append(c);
            }
            return b.Append('"').ToString();
        }

        public static string Num(float v) =>
            float.IsNaN(v) || float.IsInfinity(v) ? "0" : v.ToString("0.##", CultureInfo.InvariantCulture);

        /// <summary>Đọc một trường ở cấp ngoài cùng của dòng phẳng do chính mod ghi ra. Không phải bộ parse JSON tổng quát.</summary>
        public static string Field(string line, string key)
        {
            var m = Regex.Match(line, "[{,]" + Regex.Escape(Str(key)) + ":(?:\"((?:\\\\.|[^\"\\\\])*)\"|([-0-9.]+|true|false))");
            if (!m.Success) return "";
            return m.Groups[2].Success ? m.Groups[2].Value
                : Regex.Replace(m.Groups[1].Value, "\\\\(u[0-9a-f]{4}|.)", x => x.Groups[1].Length == 5
                    ? ((char)Convert.ToInt32(x.Groups[1].Value.Substring(1), 16)).ToString() : x.Groups[1].Value);
        }
    }

    /// <summary>Ghi nhật ký JSONL cục bộ. Định dạng mô tả trong docs/DATA_FORMAT.md; đổi định dạng thì tăng SchemaVersion.</summary>
    public sealed class SessionLog
    {
        public const int SchemaVersion = 1;
        readonly string _dir, _file;
        bool _started;

        public SessionLog(string dir, DateTime utcNow)
        {
            _dir = dir;
            _file = Path.Combine(dir, "session-" + utcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".jsonl");
        }

        void Append(string line, DateTime now, string modVersion)
        {
            if (!_started)
            {
                Directory.CreateDirectory(_dir);
                File.AppendAllText(_file, $"{{\"v\":{SchemaVersion},\"t\":\"session\",\"ts\":{Json.Str(Json.Time(now))},\"mod\":{Json.Str(modVersion)}}}\n");
                _started = true;
            }
            File.AppendAllText(_file, line + "\n");
        }

        public void Sample(PlayerSnapshot s, DateTime now, string modVersion) => Append(FormatSample(s, now), now, modVersion);
        public void Death(DeathRecord d, DateTime now, string modVersion) => Append(FormatDeath(d), now, modVersion);
        public void Skills(PlayerSnapshot s, DateTime now, string modVersion)
        {
            if (s.Skills.Count > 0) Append("{\"t\":\"skills\",\"ts\":" + Json.Str(Json.Time(now)) + ",\"skills\":{" +
                string.Join(",", s.Skills.Select(k => Json.Str(k.Key) + ":" + Json.Num(k.Value))) + "}}", now, modVersion);
        }

        public static string FormatSample(PlayerSnapshot s, DateTime now)
        {
            var weapon = s.Items.FirstOrDefault(i => i.Equipped && i.IsWeapon);
            return "{\"t\":\"sample\",\"ts\":" + Json.Str(Json.Time(now)) +
                ",\"hp\":" + Json.Num(s.Health) + ",\"hpMax\":" + Json.Num(s.MaxHealth) +
                ",\"st\":" + Json.Num(s.Stamina) + ",\"stMax\":" + Json.Num(s.MaxStamina) +
                ",\"ei\":" + Json.Num(s.Eitr) + ",\"eiMax\":" + Json.Num(s.MaxEitr) +
                ",\"armor\":" + Json.Num(s.Armor) + ",\"weight\":" + Json.Num(s.Weight) +
                ",\"biome\":" + Json.Str(s.Biome) + ",\"weapon\":" + Json.Str(weapon?.Id ?? "") +
                ",\"skill\":" + Json.Str(weapon?.Skill ?? "") +
                ",\"foods\":" + Json.Str(string.Join("|", s.Foods.Select(f => f.Id))) +
                ",\"rested\":" + (Coach.Has(s, "rested") ? "true" : "false") + "}";
        }

        public static string FormatDeath(DeathRecord d) =>
            "{\"t\":\"death\",\"ts\":" + Json.Str(d.TimeUtc) + ",\"killer\":" + Json.Str(d.KillerId) +
            ",\"killerName\":" + Json.Str(d.KillerName) + ",\"hitType\":" + Json.Str(d.HitType) +
            ",\"biome\":" + Json.Str(d.Biome) + ",\"armor\":" + Json.Num(d.Armor) + ",\"hpMax\":" + Json.Num(d.MaxHealth) +
            ",\"life\":" + Json.Num(d.LifeSeconds) + ",\"foodCount\":" + d.FoodCount +
            ",\"rested\":" + (d.Rested ? "true" : "false") + ",\"foods\":" + Json.Str(d.Foods) + ",\"gear\":" + Json.Str(d.Gear) + "}";

        public static DeathRecord ParseDeath(string line)
        {
            if (Json.Field(line, "t") != "death") return null;
            float F(string k) => float.TryParse(Json.Field(line, k), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0;
            string S(string k) => Json.Field(line, k);
            return new DeathRecord
            {
                TimeUtc = S("ts"), KillerId = S("killer"), KillerName = S("killerName"), HitType = S("hitType"), Biome = S("biome"),
                Armor = F("armor"), MaxHealth = F("hpMax"), LifeSeconds = F("life"), FoodCount = (int)F("foodCount"),
                Rested = S("rested") == "true", Foods = S("foods"), Gear = S("gear")
            };
        }

        static string[] Files(string dir) =>
            Directory.Exists(dir) ? Directory.GetFiles(dir, "session-*.jsonl").OrderBy(f => f, StringComparer.Ordinal).ToArray() : new string[0];

        /// <summary>Các lần chết gần nhất qua nhiều phiên, cũ trước mới sau.</summary>
        public static List<DeathRecord> LoadRecentDeaths(string dir, int count)
        {
            var result = new List<DeathRecord>();
            foreach (var file in Enumerable.Reverse(Files(dir)))
            {
                var found = File.ReadLines(file).Where(l => l.StartsWith("{\"t\":\"death\"")).Select(ParseDeath).Where(d => d != null).ToList();
                result.InsertRange(0, found);
                if (result.Count >= count) break;
            }
            return result.Skip(Math.Max(0, result.Count - count)).ToList();
        }

        /// <summary>Cộng thói quen từ các phiên gần nhất. Khoảng hở dài giữa hai mẫu (đã rời thế giới) không tính.</summary>
        public static void LoadHabits(string dir, int maxFiles, string sinceUtc, Habits all, Habits since)
        {
            var files = Files(dir);
            foreach (var file in files.Skip(Math.Max(0, files.Length - maxFiles)))
            {
                DateTime? last = null;
                foreach (var line in File.ReadLines(file).Where(l => l.StartsWith("{\"t\":\"sample\"")))
                {
                    var ts = Json.Field(line, "ts");
                    if (!DateTime.TryParse(ts, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var t)) continue;
                    var gap = last.HasValue ? (float)(t - last.Value).TotalSeconds : 0;
                    last = t;
                    if (gap <= 0 || gap > 330) continue;
                    float F(string k) => float.TryParse(Json.Field(line, k), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0;
                    var foods = Json.Field(line, "foods");
                    void To(Habits h) => h.Add(Json.Field(line, "skill"), Json.Field(line, "biome"), F("armor"), F("hpMax") > 0 ? F("hp") / F("hpMax") : 1,
                        foods.Length == 0 ? 0 : foods.Split('|').Length, Json.Field(line, "rested") == "true", gap);
                    To(all);
                    if (sinceUtc.Length > 0 && string.CompareOrdinal(ts, sinceUtc) > 0) To(since);
                }
            }
        }

        /// <summary>Giữ lại N phiên mới nhất. N &lt;= 0 nghĩa là không xóa.</summary>
        public static void Prune(string dir, int keep)
        {
            if (keep <= 0) return;
            var files = Files(dir);
            foreach (var f in files.Take(Math.Max(0, files.Length - keep))) File.Delete(f);
        }
    }
}
