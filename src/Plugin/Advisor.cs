using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BepInEx.Logging;
using UnityEngine;
using VikingCoach.Core;
using VikingCoach.Core.Ai;

namespace VikingCoach
{
    /// <summary>
    /// Đọc công thức, tiến trình, rương nhà rồi tính đồ nên chế và món nên nấu, sao cho game không khựng:
    /// phần phải đọc từ game chạy trên luồng chính nhưng chia nhỏ, mỗi khung hình chỉ dùng một khoảng thời gian cố định;
    /// phần chỉ tính toán chạy ở luồng nền.
    /// Quy tắc giữ an toàn: luồng nền không đụng vào object của game, và luồng chính không sửa dữ liệu đã giao cho luồng nền.
    /// </summary>
    public sealed class Advisor
    {
        const float PlanInterval = 10f, HomeInterval = 30f, SaveInterval = 300f, NearBed = 20f;
        /// <summary>Mili giây mỗi khung hình. 60 FPS có 16,7 ms cho mọi thứ.</summary>
        const double LoadBudget = 2, PlayBudget = 0.7;

        /// <summary>Những gì người chơi đang chọn, chụp lại lúc bắt đầu tính.</summary>
        public sealed class Input { public PlayerSnapshot Player; public CoachProfile Profile; public PlayStyle Style; public int Team, Rounds, ProfileVersion; public float HomeRadius; }

        readonly GameReader _reader;
        readonly AiStore _store;
        readonly ManualLogSource _log;
        readonly Func<Input> _input;
        readonly Action<string, Func<string>> _export;
        readonly Bridge _unity = new Bridge();

        object _db;
        List<CraftRecipe> _recipes = new List<CraftRecipe>();
        MealPlanner _kitchen;
        IEnumerator<Task> _job;
        Task _task;
        HomeStock _home;
        string _worldId = "", _homeSaved = "";
        float _nextPlan, _nextHome, _nextSave, _homeSince = -1;
        long _done;
        bool _broken;

        public Catalog Catalog { get; private set; }
        public WorldState World { get; private set; }
        public GearPlan Gear { get; private set; }
        public MealPlan Meals { get; private set; }

        /// <param name="export">Ghi file dữ liệu game: tên file và hàm tạo nội dung. Được gọi ở luồng nền.</param>
        public Advisor(GameReader reader, AiStore store, ManualLogSource log, Func<Input> input, Action<string, Func<string>> export) { _reader = reader; _store = store; _log = log; _input = input; _export = export; }

        /// <summary>Tính lại sớm nhất có thể, ví dụ khi lối chơi vừa đổi.</summary>
        public void Refresh() { _nextPlan = 0; _done = 0; }

        /// <summary>Nhân vật biến mất (chết, thoát). Công thức vẫn giữ, vì đọc lại chúng là phần tốn nhất.</summary>
        public void PlayerGone(float now)
        {
            _job = null;
            Gear = null; Meals = null; World = null;
            _done = 0;
            _homeSince = -1;
            _nextHome = 0;
            _nextPlan = now + 3f;
        }

        /// <summary>Gọi mỗi khung hình khi nhân vật đang trong thế giới.</summary>
        public void Tick(object player, float now)
        {
            if (_broken) return;
            if (_job == null)
            {
                // Lượt bị bỏ dở vì nhân vật biến mất có thể còn đang tính ở luồng nền và đọc cùng dữ liệu.
                if (now < _nextPlan || (_task != null && !_task.IsCompleted)) return;
                _nextPlan = now + PlanInterval;
                _job = Cycle(player, now).GetEnumerator();
            }
            Step(Catalog == null ? LoadBudget : PlayBudget);
        }

        /// <summary>Làm tiếp cho tới khi hết phần thời gian của khung hình này, hoặc tới chỗ phải đợi luồng nền.</summary>
        void Step(double budgetMs)
        {
            var watch = Stopwatch.StartNew();
            while (_job != null && (_task == null || _task.IsCompleted) && watch.Elapsed.TotalMilliseconds < budgetMs)
            {
                if (_task != null && _task.IsFaulted)
                {
                    var e = _task.Exception.InnerException ?? _task.Exception;
                    _log.LogError("Suggestions stopped for this run: " + e);
                    _broken = true; _job = null; _task = null;
                    return;
                }
                _task = null;
                if (_job.MoveNext()) _task = _job.Current; else _job = null;
            }
        }

        /// <summary>Đọc cho xong danh sách món đồ ngay lập tức. Chỉ dùng khi chat hỏi tới trong vài giây đầu; game sẽ khựng một nhịp.</summary>
        public Catalog LoadNow(object player, float now)
        {
            if (Catalog == null && player != null && !_broken && _job == null) { _nextPlan = 0; Tick(player, now); }
            while (Catalog == null && _job != null) { try { _task?.Wait(); } catch (AggregateException) { } Step(1000); }
            return Catalog ?? new Catalog(new CatalogItem[0]);
        }

        /// <summary>Một lượt: mỗi yield null là một chỗ có thể dừng lại đợi khung hình sau, yield Task là đợi luồng nền.</summary>
        IEnumerable<Task> Cycle(object player, float now)
        {
            var db = _reader.Database();
            if (Catalog == null || !ReferenceEquals(db, _db))
            {
                foreach (var t in Load(db)) yield return t;
                if (Catalog == null) yield break;
            }

            var world = _reader.ReadWorld(player);
            foreach (var i in Catalog.Items) i.Known = world.Known.Contains(i.Id);
            yield return null;

            var id = _reader.WorldId();
            if (id != _worldId)
            {
                // Cả băm mã thế giới lẫn đọc file đều chậm ở lần đầu (đo được gần 200 ms trên Mono).
                HomeStock saved = null;
                yield return Task.Run(() => saved = _store.LoadHome(id));
                _worldId = id; _home = saved; _homeSaved = "";
            }
            if (now >= _nextHome)
            {
                Dictionary<string, int> stock = null;
                foreach (var s in _reader.HomeSteps(player, _unity, NearBed, _input().HomeRadius)) { stock = s; yield return null; }
                if (stock == null) _homeSince = -1;
                else if (_homeSince < 0) { _homeSince = now; _nextPlan = now + 5f; } // rương vừa tải có thể chưa có đồ, đợi lần sau
                else
                {
                    _nextHome = now + HomeInterval;
                    var home = new HomeStock { Items = stock, TimeUtc = Json.Time(DateTime.UtcNow) };
                    // Không đổi thì vẫn thỉnh thoảng ghi, để giờ "nhìn thấy lần cuối" không quá cũ.
                    string old = now >= _nextSave ? null : _homeSaved, content = "";
                    yield return Task.Run(() =>
                    {
                        content = string.Join("|", stock.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => x.Key + x.Value));
                        if (content != old) _store.SaveHome(id, home);
                    });
                    if (content != old) { _homeSaved = content; _nextSave = now + SaveInterval; }
                    _home = home;
                }
            }
            world.Home = _home;
            World = world;

            var input = _input();
            var mark = Fingerprint(input, world);
            if (mark == _done && Gear != null) { Gear.HomeTimeUtc = _home?.TimeUtc ?? ""; yield break; }
            GearPlan gear = null; MealPlan meals = null;
            Catalog catalog = Catalog; var recipes = _recipes; var kitchen = _kitchen;
            yield return Task.Run(() =>
            {
                gear = GearPlanner.Build(input.Player, input.Profile, input.Style, catalog, recipes, world, 3);
                meals = kitchen.Build(input.Player, gear.Style, world, input.Team, input.Rounds);
            });
            _done = mark;
            Gear = gear; Meals = meals;
        }

        IEnumerable<Task> Load(object db)
        {
            if (db == null) yield break;
            double work = 0, longest = 0;
            var started = Time.unscaledTime;
            var watch = new Stopwatch();
            var items = new List<CatalogItem>(); var recipes = new List<CraftRecipe>(); var conversions = new List<Conversion>();
            IEnumerable<int> Steps()
            {
                foreach (var x in _reader.CatalogSteps(null)) { if (x != null) items.Add(x); yield return 0; }
                foreach (var x in _reader.RecipeSteps()) { if (x != null) recipes.Add(x); yield return 0; }
                foreach (var x in _reader.ConversionSteps()) { if (x != null) conversions.Add(x); yield return 0; }
            }
            using (var steps = Steps().GetEnumerator())
                while (true)
                {
                    watch.Restart();
                    var more = steps.MoveNext();
                    var ms = watch.Elapsed.TotalMilliseconds;
                    work += ms; longest = Math.Max(longest, ms);
                    if (!more) break;
                    yield return null;
                }
            if (items.Count == 0) yield break;

            Catalog catalog = null; MealPlanner kitchen = null;
            yield return Task.Run(() => { catalog = new Catalog(items); kitchen = new MealPlanner(catalog, recipes, conversions); });
            _recipes = recipes; _kitchen = kitchen; _db = db; _done = 0;
            Catalog = catalog;
            _log.LogInfo(FormattableString.Invariant($"Item catalog: {catalog.Count} items, {recipes.Count} recipes, {conversions.Count} cooking steps. Ready after {Time.unscaledTime - started:0.0} s, {work:0} ms of work, longest step {longest:0.0} ms."));

            var version = _reader.GameVersion();
            if (version.Length > 0 && version != Knowledge.GameVersion) _log.LogWarning("Game version " + version + " differs from the version this mod is based on (" + Knowledge.GameVersion + "). Item stats and recipes are read live, but biome order and material sources may be off. See docs/KNOWLEDGE.md to update them.");
            // Đợi xong rồi mới đi tiếp, vì bước sau sẽ sửa cờ Known của từng món.
            yield return Task.Run(() =>
            {
                foreach (var gap in GameData.Check(catalog, recipes, conversions)) _log.LogInfo("Knowledge gap: " + gap);
                if (version.Length > 0) _export(GameData.FileName(version), () => GameData.Write(version, catalog, recipes, conversions));
            });
        }

        /// <summary>Tóm mọi thứ có thể làm đổi kết quả thành một số. Không đổi thì khỏi tính lại.</summary>
        static long Fingerprint(Input i, WorldState w)
        {
            long h = 17;
            void Add(int v) { unchecked { h = h * 1000003 + v; } }
            void Text(string s) => Add(s == null ? 0 : s.GetHashCode());
            foreach (var x in i.Player.Items) { Text(x.Id); Add(x.Stack); Add(x.Quality * 2 + (x.Equipped ? 1 : 0)); }
            foreach (var e in i.Player.Effects) Text(e.Id);
            Add(i.ProfileVersion); Add((int)i.Style); Add(i.Team); Add(i.Rounds);
            Add(w.Known.Count);
            foreach (var k in w.Keys) Text(k);
            foreach (var s in w.Stations) { Text(s.Key); Add(s.Value); }
            if (w.Home != null) { Text(w.Home.TimeUtc.Length > 0 ? "home" : ""); foreach (var x in w.Home.Items) { Text(x.Key); Add(x.Value); } }
            return h == 0 ? 1 : h;
        }

        /// <summary>Phương án thử của AI. Chạy ngay trên luồng chính, vài mili giây.</summary>
        public string Describe(Input input)
        {
            if (World == null || Catalog == null || input.Player == null) return "Recipes are still loading, try again in a few seconds.";
            var gear = GearPlanner.Build(input.Player, input.Profile, input.Style, Catalog, _recipes, World, 5);
            return GearPlanner.Describe(gear) + "\n" + MealPlanner.Describe(_kitchen.Build(input.Player, gear.Style, World, input.Team, input.Rounds));
        }

        sealed class Bridge : IUnity
        {
            public IEnumerable<object> All(Type type) => UnityEngine.Object.FindObjectsByType(type, FindObjectsSortMode.None);
            public object InParent(object component, Type type) { var c = component is Component x ? x.GetComponentInParent(type) : null; return c != null ? c : null; }
            public object Position(object component) => component is Component c ? (object)c.transform.position : null;
        }
    }
}
