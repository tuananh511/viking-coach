using System;
using System.IO;
using VikingCoach.Core;
using VikingCoach.Core.Ai;

namespace VikingCoach
{
    /// <summary>
    /// Key, sự đồng ý và hồ sơ lối chơi. Cố ý KHÔNG để trong BepInEx/config, vì r2modman và Gale xuất cả thư mục đó khi chia sẻ profile.
    /// Key lưu dạng chữ thường trong thư mục người dùng của hệ điều hành.
    /// </summary>
    public sealed class AiStore
    {
        readonly string _dir;
        public AiStore(string dir) { _dir = dir; }

        /// <summary>Chỉ để tools/sim không ghi vào thư mục thật của người chạy.</summary>
        public static string DirOverride;
        public static string DefaultDir => DirOverride ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VikingCoach");

        string Read(string file)
        {
            try { var p = Path.Combine(_dir, file); return File.Exists(p) ? File.ReadAllText(p).Trim() : ""; }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return ""; }
        }

        bool Write(string file, string text)
        {
            try { Directory.CreateDirectory(_dir); File.WriteAllText(Path.Combine(_dir, file), text); return true; }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return false; }
        }

        /// <summary>Biến môi trường được ưu tiên, cho người không muốn lưu key ra đĩa.</summary>
        public string Key(Provider p)
        {
            var env = Environment.GetEnvironmentVariable("VIKINGCOACH_" + p.Id.ToUpperInvariant() + "_KEY");
            return string.IsNullOrEmpty(env) ? Read(p.Id + ".key") : env.Trim();
        }

        public bool SaveKey(Provider p, string key) => Write(p.Id + ".key", key.Trim());

        /// <summary>Đồng ý gắn với ngày đọc điều khoản: mod cập nhật điều khoản thì phải hỏi lại.</summary>
        public bool Agreed(Provider p, string url) => Read(p.Id + ".agreed") == p.Checked + " " + url;
        public bool Agree(Provider p, string url) => Write(p.Id + ".agreed", p.Checked + " " + url);

        // ---------- hồ sơ lối chơi ----------

        CoachProfile _profile;
        string _undo;

        public CoachProfile Profile => _profile ?? (_profile = CoachProfile.Parse(Read("profile.json")));
        public bool CanUndo => _undo != null;

        /// <summary>Tăng mỗi khi hồ sơ đổi, để khung gợi ý tính lại ngay.</summary>
        public int ProfileVersion { get; private set; }

        public void Replace(CoachProfile p)
        {
            _undo = Profile.ToJson();
            p.UpdatedUtc = p.IsEmpty ? "" : Json.Time(DateTime.UtcNow);
            Save(p);
        }

        public void Undo()
        {
            if (_undo == null) return;
            var p = CoachProfile.Parse(_undo);
            _undo = null;
            Save(p);
        }

        void Save(CoachProfile p) { _profile = p; ProfileVersion++; Write("profile.json", p.ToJson()); }
    }
}
