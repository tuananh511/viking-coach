using System;
using System.Collections.Generic;
using System.Linq;
using VikingCoach.Core.Ai;

namespace VikingCoach.Core
{
    public sealed class Need
    {
        public string Id = "", Name = "";
        public int Amount, PerLevel;
        /// <summary>Lượng cần để chế (cấp 1) hoặc nâng lên cấp quality, theo cách tính của game.</summary>
        public int At(int quality) => quality <= 1 ? Amount : (quality - 1) * PerLevel;
    }

    public sealed class CraftRecipe
    {
        public string ItemId = "", Station = "", StationName = "";
        public int StationLevel = 1, Amount = 1;
        /// <summary>Bậc 0..7 game tự gắn qua "idol" (từ bản 1.0); -1 nếu không có.</summary>
        public int IdolTier = -1;
        public List<Need> Needs = new List<Need>();

        /// <summary>Bậc cao nhất giữa idol và vật liệu để chế. Lấy cả hai vì vài công thức trong game gắn idol thấp hơn thực tế (ví dụ Nord Axe).</summary>
        public int Stage => _stage ?? (_stage = Needs.Where(n => n.Amount > 0).Select(n => Knowledge.StageOfMaterial(Brief.Token(n.Id))).Concat(new[] { IdolTier }).Max()).Value;
        // Đọc xong thì công thức không đổi nữa, mà bậc được hỏi hàng nghìn lần mỗi lượt chấm điểm.
        int? _stage;
    }

    /// <summary>Đồ trong rương ở nhà, theo lần cuối người chơi đứng gần giường. Không lưu vị trí.</summary>
    public sealed class HomeStock
    {
        public string TimeUtc = "";
        public Dictionary<string, int> Items = new Dictionary<string, int>();
        public int Count(string id) => Items.TryGetValue(id, out var n) ? n : 0;

        public string ToJson() => MiniJson.Write(new Dictionary<string, object> { ["ts"] = TimeUtc, ["items"] = Items.ToDictionary(i => i.Key, i => (object)(double)i.Value) });
        public static HomeStock Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                var o = MiniJson.Parse(json);
                var h = new HomeStock { TimeUtc = MiniJson.Str(o, "ts") };
                foreach (var kv in MiniJson.Obj(MiniJson.Get(o, "items")) ?? new Dictionary<string, object>()) if (kv.Value is double d) h.Items[kv.Key] = (int)d;
                return h.TimeUtc.Length > 0 ? h : null;
            }
            catch (FormatException) { return null; }
        }
    }

    /// <summary>Tiến trình chung của thế giới và những gì nhân vật này đã mở.</summary>
    public sealed class WorldState
    {
        public List<string> Keys = new List<string>();
        /// <summary>Token món đã mở công thức hoặc đã từng nhặt.</summary>
        public HashSet<string> Known = new HashSet<string>();
        /// <summary>Bàn chế tạo -> cấp cao nhất từng thấy.</summary>
        public Dictionary<string, int> Stations = new Dictionary<string, int>();
        public HomeStock Home;
        /// <summary>Ví dụ "1.0.21"; rỗng nếu không đọc được.</summary>
        public string GameVersion = "";
        public bool KnowledgeOutdated => GameVersion.Length > 0 && GameVersion != Knowledge.GameVersion;

        /// <summary>Vùng đang nhắm tới, tính cả người vào server sau hoặc đi xa hơn nhóm.</summary>
        public int Stage => Math.Max(Knowledge.StageOfWorld(Keys), Known.Count == 0 ? 0 : Math.Max(0, Known.Max(k => Knowledge.StageOfMaterial(Brief.Token(k)))));
    }
}
