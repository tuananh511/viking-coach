using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;
using VikingCoach.Core;
using VikingCoach.Core.Ai;
using static VikingCoach.Ui;

namespace VikingCoach
{
    /// <summary>
    /// Cửa sổ chỉnh lối chơi, chỉ mở khi khung gợi ý thấy lệch. Ba màn: chọn AI kèm điều khoản dữ liệu, trò chuyện, và xem khung gợi ý đang theo gì.
    /// </summary>
    public sealed class ChatWindow
    {
        const float W = 480, H = 640, Pad = 14, HeaderH = 30, InputH = 34;
        const string InputName = "vc_input", KeyName = "vc_key", ModelName = "vc_model";

        readonly Ui _ui;
        readonly AiStore _store;
        readonly Func<string, string> _itemName;
        readonly ConfigEntry<int>[] _kitchen;
        readonly Func<int> _people;
        readonly AiClient _client = new AiClient();
        readonly ConfigEntry<string> _provider, _model, _customUrl;
        readonly ConfigEntry<float> _x, _y;
        readonly ConfigEntry<bool> _noRetention;
        readonly List<KeyValuePair<Rect, Action>> _clicks = new List<KeyValuePair<Rect, Action>>();
        readonly Dictionary<string, float> _heights = new Dictionary<string, float>();

        Rect _rect;
        string _draft = "", _keyDraft = "", _modelDraft = "", _notice = "", _focus;
        List<string> _models;
        bool _setup, _showProfile, _loadingModels, _dragging;
        float _scroll, _maxScroll, _heightsKey;
        int _seen, _lines, _modelFirst, _modelPage = 8, _trackSpan;
        bool _dragTrack;
        const float MaxWait = 65;
        float _resumeAt;
        int _waits;
        Rect _track;
        Vector2 _grab;

        public readonly Agent Agent;
        public bool Open { get; private set; }
        /// <summary>Có câu trả lời chưa đọc trong lúc cửa sổ đóng.</summary>
        public bool Unread => !Open && Agent.Answers > _seen;

        public ChatWindow(ConfigFile config, Ui ui, AiStore store, IAgentTools tools, ConfigEntry<int>[] kitchen, Func<int> people, Func<string, string> itemName)
        {
            _itemName = itemName;
            _kitchen = kitchen;
            _people = people;
            _ui = ui;
            _store = store;
            Agent = new Agent(tools);
            _provider = config.Bind("AI", "Provider", "groq", "groq, openrouter, gemini, nvidia, ollama or custom. Easier to change inside the chat window.");
            _model = config.Bind("AI", "Model", "", "Model id. Empty uses the default of the provider.");
            _customUrl = config.Bind("AI", "CustomUrl", "", "Base URL of an OpenAI-compatible API for Provider = custom, e.g. https://example.com/v1. Must be https unless it is on this PC.");
            _noRetention = config.Bind("AI", "NoRetention", false, "OpenRouter only: use only hosts with a zero data retention policy. Fewer free models will be available.");
            var range = new AcceptableValueRange<float>(0f, 1f);
            _x = config.Bind("AI", "WindowX", 0.5f, new ConfigDescription("0 = left edge, 1 = right edge.", range));
            _y = config.Bind("AI", "WindowY", 0.45f, new ConfigDescription("0 = top edge, 1 = bottom edge.", range));
        }

        Provider Current => Provider.Find(_provider.Value);
        string Url => Current.Id == "custom" ? _customUrl.Value.Trim().TrimEnd('/') : Current.BaseUrl;
        string Model => _model.Value.Length > 0 ? _model.Value : Current.Model;
        bool Ready => Provider.IsSafeUrl(Url) && Model.Length > 0 && _store.Agreed(Current, Url) && (!Current.NeedsKey || _store.Key(Current).Length > 0);

        public void Toggle()
        {
            Open = !Open;
            _dragging = false;
            if (!Open) return;
            _seen = Agent.Answers;
            _showProfile = false;
            if (Ready) Focus(InputName); else ShowSetup();
        }

        void ShowSetup() { _setup = true; _showProfile = false; _keyDraft = ""; _modelDraft = Model; _models = null; _notice = ""; }
        void Focus(string control) => _focus = control;

        // ---------- mạng ----------

        /// <summary>Gọi mỗi khung hình, kể cả khi đóng, để câu trả lời vẫn về trong lúc người chơi chơi tiếp.</summary>
        public void Tick()
        {
            if (_resumeAt > 0 && Time.unscaledTime >= _resumeAt) { _resumeAt = 0; if (Agent.Busy) { Agent.Resume(); Post(); } }
            var r = _client.Poll();
            if (r == null) return;
            if (_loadingModels)
            {
                _loadingModels = false;
                List<string> found = null;
                if (r.Ok) try { found = Current.ParseModels(r.Body); } catch (FormatException) { }
                if (found != null && Current.Id == "openrouter") found.RemoveAll(m => _store.IsBlocked(m, _noRetention.Value));
                if (found != null && found.Count > 0) { ShowModels(found, Core.Text.Get(Current.Id == "custom" ? "ai.models.custom" : "ai.models.pick")); return; }
                // Lỗi thì vẫn cho chọn trong các model đã biết, kèm đúng lý do máy chủ đưa ra.
                var why = r.Ok ? Core.Text.Get("ai.err.format") : ListError(r);
                ShowModels(Current.Sort(Current.Free), why);
                return;
            }
            if (!r.Ok && Current.Id == "openrouter" && Model != Current.Model && Agent.Explain(r.Status, r.Body).key == "ai.err.policy") _store.Block(Model, _noRetention.Value);
            if (r.Ok) _waits = 0;
            // Giới hạn theo phút thì chờ rồi gửi tiếp, giữ lại những gì đã tra. Hết lượt theo ngày thì máy chủ bảo chờ rất lâu, nên báo luôn.
            if (r.Status == 429 && Agent.Busy && r.RetryAfter <= MaxWait && _waits < (r.RetryAfter > 0 ? 2 : 1))
            {
                _waits++;
                _resumeAt = Time.unscaledTime + (r.RetryAfter > 0 ? r.RetryAfter + 1 : 15);
                Agent.Wait();
                return;
            }
            if (r.Ok ? Agent.OnReply(r.Body) : Agent.OnError(r.Status, r.Body)) Post();
            else if (Open) _seen = Agent.Answers;
        }

        void Post() => Call("/chat/completions", _store.Key(Current), Agent.NextRequest(Model, Current.Id == "openrouter", _noRetention.Value));

        void Call(string path, string key, string body)
        {
            var url = Url;
            Provider.Resolve(ref url, ref key);
            _client.Send(url + path, key, body);
        }

        void Send(string text)
        {
            text = text.Trim();
            if (text.Length == 0 || Agent.Busy || _client.Busy) return;
            if (!Ready) { ShowSetup(); return; }
            _waits = 0;
            Agent.Ask(text);
            _draft = "";
            Post();
            Focus(InputName);
        }

        void Stop() { _resumeAt = 0; _client.Cancel(); Agent.Cancel(); }

        static string ListError(AiClient.Result r)
        {
            var key = Agent.Explain(r.Status, r.Body).key;
            return Core.Text.Get(key == "ai.err.key" || key == "ai.err.network" ? key : "ai.err.list", r.Status) + Agent.Detail(r.Body);
        }

        void Fix(string what)
        {
            if (what == "retry") { _waits = 0; if (!_client.Busy && Agent.Retry()) Post(); return; }
            ShowSetup();
            if (what == "key") Focus(KeyName);
            if (what == "model") LoadModels();
        }

        void ShowModels(List<string> models, string notice) { _models = models; _notice = notice; _modelFirst = 0; }

        void LoadModels()
        {
            if (_client.Busy) return;
            if (!Provider.IsSafeUrl(Url)) { _notice = Core.Text.Get("ai.err.url"); return; }
            var key = _keyDraft.Trim().Length > 0 ? _keyDraft.Trim() : _store.Key(Current);
            if (Current.ModelsUrl == "none") { ShowModels(Current.Sort(Current.Free), Core.Text.Get("ai.models.known")); return; }
            // Chưa có key mà cứ gọi thì máy chủ trả lỗi khó hiểu (Google trả 404), nên nói thẳng.
            if (Current.NeedsKey && key.Length == 0) { ShowModels(Current.Sort(Current.Free), Core.Text.Get("ai.models.nokey")); return; }
            _loadingModels = true;
            _notice = Core.Text.Get("ai.models.loading");
            var url = Current.ModelsUrl.Length > 0 ? Current.ModelsUrl : Url + "/models";
            // Danh sách này công khai; gửi key thường vào có thể bị từ chối vì họ đòi key quản lý.
            if (Current.Id == "openrouter" && _noRetention.Value) { url = "https://openrouter.ai/api/v1/endpoints/zdr"; key = ""; }
            Provider.Resolve(ref url, ref key);
            _client.Send(url, key, null, Current.ModelsKeyHeader);
        }

        void Pick(Provider p)
        {
            if (_provider.Value == p.Id) return;
            if (_loadingModels) { _client.Cancel(); _loadingModels = false; }
            Stop();
            _provider.Value = p.Id;
            _model.Value = "";
            ShowSetup();
        }

        void Accept()
        {
            if (!Provider.IsSafeUrl(Url)) { _notice = Core.Text.Get("ai.err.url"); return; }
            var key = _keyDraft.Trim();
            if (key.Length > 0) _store.SaveKey(Current, key);
            if (Current.NeedsKey && _store.Key(Current).Length == 0) { _notice = Core.Text.Get("ai.err.nokey", Current.Name); Focus(KeyName); return; }
            _model.Value = _modelDraft.Trim() == Current.Model ? "" : _modelDraft.Trim();
            if (Model.Length == 0) { _notice = Core.Text.Get("ai.model"); Focus(ModelName); return; }
            _store.Agree(Current, Url);
            _keyDraft = "";
            Agent.ResetCapabilities();
            if (_loadingModels) { _client.Cancel(); _loadingModels = false; }
            _setup = false;
            Focus(InputName);
        }

        // ---------- nhập ----------

        public void HandleInput()
        {
            if (!Open) return;
            var input = UnityInput.Current;
            if (input.GetKeyDown(KeyCode.Escape)) { Toggle(); return; }
            if (input.GetKeyDown(KeyCode.Return) || input.GetKeyDown(KeyCode.KeypadEnter)) { if (_setup && _models != null) { _models = null; _notice = ""; } else if (_setup) Accept(); else if (!_showProfile) Send(_draft); }

            var mouse = Mouse;
            var wheel = _rect.Contains(mouse) ? InputBlock.Wheel() : 0;
            var page = (input.GetKeyDown(KeyCode.PageUp) ? 1 : 0) - (input.GetKeyDown(KeyCode.PageDown) ? 1 : 0);
            if (wheel != 0 || page != 0)
            {
                if (_setup) _modelFirst -= wheel * 3 + page * _modelPage;
                else _scroll += (wheel * 60 + page * 300) * _ui.Unit;
            }
            if (_dragTrack || (_setup && _models != null && input.GetMouseButtonDown(0) && _track.Contains(mouse)))
            {
                _dragTrack = input.GetMouseButton(0);
                if (_dragTrack && _track.height > 0) _modelFirst = Mathf.RoundToInt(Mathf.Clamp01((mouse.y - _track.y) / _track.height) * _trackSpan);
                return;
            }

            if (_dragging)
            {
                if (!input.GetMouseButton(0)) { _dragging = false; return; }
                _x.Value = PanelLayout.FromPixel(Mathf.Max(0, mouse.x - _grab.x), _rect.width, Screen.width, _rect.width);
                _y.Value = PanelLayout.FromPixel(Mathf.Max(0, mouse.y - _grab.y), _rect.height, Screen.height, _rect.height);
                return;
            }
            if (!input.GetMouseButtonDown(0)) return;
            for (var i = _clicks.Count - 1; i >= 0; i--)
                if (_clicks[i].Key.Contains(mouse)) { _clicks[i].Value(); return; }
            if (new Rect(_rect.x, _rect.y, _rect.width, (Pad + HeaderH) * _ui.Unit).Contains(mouse))
            {
                _dragging = true;
                _grab = new Vector2(mouse.x - _rect.x, mouse.y - _rect.y);
            }
        }

        // ---------- vẽ ----------

        public void Draw()
        {
            if (!Open) return;
            _ui.Begin();
            _clicks.Clear();
            float u = _ui.Unit, w = Px(Mathf.Min(W * u, Screen.width)), h = Px(Mathf.Min(H * u, Screen.height)), pad = Px(Pad * u);
            if (_heightsKey != w) { _heights.Clear(); _heightsKey = w; }
            _rect = new Rect(PanelLayout.ToPixel(_x.Value, w, Screen.width, w), PanelLayout.ToPixel(_y.Value, h, Screen.height, h), w, h);
            Box(_rect, Fade(Dark, 0.94f), 10 * u);
            Outline(_rect, Fade(Gold, 0.45f), 1, 10 * u);

            float x = _rect.x + pad, y = _rect.y + pad, inner = w - 2 * pad;
            Label(new Rect(x, y - Px(3 * u), inner, Px(24 * u)), Core.Text.Get(_setup ? "ai.setup" : _showProfile ? "prof.title" : "ai.title"), _ui.Title, Gold);
            var right = x + inner;
            right = Button(Core.Text.Get("ai.btn.close"), right, y, Toggle);
            if (_showProfile) Button(Core.Text.Get("ai.btn.back"), right, y, () => { _showProfile = false; if (!Ready) ShowSetup(); });
            else if (_setup) Button(Core.Text.Get("ai.btn.profile"), right, y, () => { _setup = false; _showProfile = true; });
            else
            {
                right = Button(Core.Text.Get("ai.btn.profile"), right, y, () => _showProfile = true);
                right = Button(Core.Text.Get("ai.btn.clear"), right, y, () => { if (Agent.Busy) Stop(); Agent.Clear(); _scroll = 0; });
                Button(Core.Text.Get("ai.btn.settings"), right, y, ShowSetup);
            }
            y += Px(HeaderH * u);
            var bottom = _rect.y + h - pad;
            if (_setup) DrawSetup(x, y, inner, bottom, u);
            else if (_showProfile) DrawProfile(x, y, inner, bottom, u);
            else DrawChat(x, y, inner, bottom, u);

            if (_focus == null) return;
            GUI.FocusControl(_focus);
            _focus = null;
        }

        /// <summary>Nút canh phải, trả về mép trái để đặt nút kế tiếp.</summary>
        float Button(string text, float right, float y, Action click)
        {
            float u = _ui.Unit, w = Px(_ui.Small.CalcSize(new GUIContent(text)).x + 16 * u);
            Button(new Rect(right - w, y, w, Px(22 * u)), text, click, false);
            return right - w - Px(6 * u);
        }

        void Button(Rect r, string text, Action click, bool primary)
        {
            var hot = r.Contains(Mouse);
            Box(r, primary ? Fade(Gold, hot ? 1f : 0.88f) : new Color(1, 1, 1, hot ? 0.18f : 0.09f), 5 * _ui.Unit);
            GUI.color = TextColor(primary ? Dark : Ink);
            GUI.Label(r, text, primary ? _ui.Center : _ui.SmallCenter);
            _clicks.Add(new KeyValuePair<Rect, Action>(r, click));
        }

        void Field(Rect r, string name, ref string value, string hint, bool secret, int max)
        {
            var u = _ui.Unit;
            Box(r, new Color(1, 1, 1, 0.08f), 6 * u);
            Outline(r, Fade(Gold, 0.35f), 1, 6 * u);
            var t = new Rect(r.x + Px(10 * u), r.y, r.width - Px(20 * u), r.height);
            if (value.Length == 0) Label(t, hint, _ui.Body, Fade(Dim, 0.8f));
            GUI.color = Color.white;
            GUI.SetNextControlName(name);
            value = secret ? GUI.PasswordField(t, value, '*', max, _ui.Input) : GUI.TextField(t, value, max, _ui.Input);
        }

        static Color TrainingColor(Training t) => t == Training.Yes ? Warn : t == Training.Unknown ? Dim : Good;

        float Badge(Training t, string label, float right, float y)
        {
            float u = _ui.Unit, w = Px(_ui.Small.CalcSize(new GUIContent(label)).x + 14 * u);
            var r = new Rect(right - w, y, w, Px(20 * u));
            Box(r, Fade(TrainingColor(t), 0.18f), 5 * u);
            Label(r, label, _ui.SmallCenter, TrainingColor(t));
            return r.x;
        }

        float Paragraph(string text, float x, float y, float w, GUIStyle style, Color c)
        {
            var h = Height(text, w, style);
            Label(new Rect(x, y, w, h), text, style, c);
            return y + h;
        }

        /// <summary>CalcHeight chậm với đoạn dài, nên nhớ lại kết quả.</summary>
        float Height(string text, float w, GUIStyle style)
        {
            var key = style.fontSize + "|" + w + "|" + text;
            if (!_heights.TryGetValue(key, out var h))
            {
                if (_heights.Count > 300) _heights.Clear();
                _heights[key] = h = Px(style.CalcHeight(new GUIContent(text), w) + 1);
            }
            return h;
        }

        void DrawSetup(float x, float y, float w, float bottom, float u)
        {
            foreach (var p in Provider.All)
            {
                var row = new Rect(x, y, w, Px(25 * u));
                var chosen = p == Current;
                if (chosen || row.Contains(Mouse)) Box(row, chosen ? Fade(Gold, 0.16f) : new Color(1, 1, 1, 0.06f), 5 * u);
                Label(new Rect(x + Px(10 * u), y, w, row.height), p.Name, _ui.Body, chosen ? Gold : Ink);
                Badge(p.Training, p.TrainingLabel, x + w - Px(6 * u), y + Px(2 * u));
                var target = p;
                _clicks.Add(new KeyValuePair<Rect, Action>(row, () => Pick(target)));
                y += Px(26 * u);
            }
            y += Px(8 * u);

            var buttons = bottom - Px(InputH * u);
            if (_models != null)
            {
                y = Paragraph(_notice, x, y, w, _ui.SmallWrap, Ink) + Px(6 * u);
                Field(new Rect(x, y, w, Px(InputH * u)), ModelName, ref _modelDraft, Core.Text.Get("ai.model"), false, 120);
                y += Px((InputH + 6) * u);
                // Đang để nguyên một model có sẵn thì hiện hết; gõ dở thì lọc theo chữ đang gõ.
                var filter = _models.Contains(_modelDraft) || _modelDraft == Current.Model ? "" : _modelDraft.Trim();
                var shown = _models.Where(m => m.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
                float rowH = Px(25 * u), nav = bottom - Px(24 * u), listH = nav - Px(6 * u) - y;
                var visible = (int)Mathf.Max(1, listH / rowH);
                _modelPage = visible;
                _modelFirst = (int)Mathf.Max(0, Mathf.Min(_modelFirst, shown.Count - visible));
                if (shown.Count == 0) Label(new Rect(x + Px(10 * u), y, w, rowH), Core.Text.Get("ai.models.none"), _ui.Small, Dim);
                for (var i = _modelFirst; i < shown.Count && i < _modelFirst + visible; i++)
                {
                    var m = shown[i];
                    var row = new Rect(x, y + (i - _modelFirst) * rowH, w - Px(18 * u), Px(24 * u));
                    if (m == _modelDraft || row.Contains(Mouse)) Box(row, new Color(1, 1, 1, 0.08f), 5 * u);
                    Label(new Rect(x + Px(10 * u), row.y, row.width - Px(20 * u), row.height), m, _ui.Small, m == _modelDraft ? Gold : Ink);
                    _clicks.Add(new KeyValuePair<Rect, Action>(row, () => { _modelDraft = m; _models = null; _notice = ""; }));
                }
                _track = new Rect(0, 0, 0, 0);
                _trackSpan = shown.Count - visible;
                if (_trackSpan > 0)
                {
                    // Bốn cách cuộn: lăn chuột, kéo thanh, nút Trước/Sau, PgUp/PgDn. Lăn chuột có thể không tới được mod tùy cách game đọc chuột.
                    _track = new Rect(x + w - Px(12 * u), y, Px(12 * u), visible * rowH);
                    float bar = Mathf.Max(Px(24 * u), _track.height * visible / shown.Count);
                    Box(_track, new Color(1, 1, 1, _track.Contains(Mouse) ? 0.1f : 0.05f), 6 * u);
                    Box(new Rect(_track.x + Px(2 * u), _track.y + (_track.height - bar) * _modelFirst / _trackSpan, _track.width - Px(4 * u), bar), _dragTrack ? Gold : new Color(1, 1, 1, 0.4f), 4 * u);
                    var left = Button(Core.Text.Get("ai.btn.next"), x + w, nav, () => _modelFirst += _modelPage);
                    left = Button(Core.Text.Get("ai.btn.prev"), left, nav, () => _modelFirst -= _modelPage);
                    Label(new Rect(x, nav, left - x - Px(4 * u), Px(22 * u)), Core.Text.Get("ai.models.range", _modelFirst + 1, Math.Min(shown.Count, _modelFirst + visible), shown.Count), _ui.SmallRight, Dim);
                }
                var back = Core.Text.Get("ai.btn.back");
                Button(back, x + Px(_ui.Small.CalcSize(new GUIContent(back)).x + 16 * u), nav, () => { _models = null; _notice = ""; });
            }
            else
            {
                y = Paragraph(Current.PolicyText, x, y, w, _ui.SmallWrap, Ink) + Px(4 * u);
                y = Paragraph(Core.Text.Get("ai.sent"), x, y, w, _ui.SmallWrap, Dim) + Px(8 * u);
                if (Current.NeedsKey || Current.Id == "custom")
                {
                    Field(new Rect(x, y, w, Px(InputH * u)), KeyName, ref _keyDraft, Core.Text.Get(_store.Key(Current).Length > 0 ? "ai.key.saved" : "ai.key.hint") + (Current.KeyHint.Length > 0 ? ": " + Current.KeyHint : ""), true, 400);
                    y += Px((InputH + 6) * u);
                }
                Field(new Rect(x, y, w, Px(InputH * u)), ModelName, ref _modelDraft, Core.Text.Get("ai.model"), false, 120);
                y += Px((InputH + 8) * u);
                var right = x + w;
                right = Button(Core.Text.Get("ai.btn.models"), right, y, LoadModels);
                if (Current.PolicyUrl.Length > 0) right = Button(Core.Text.Get("ai.btn.policy"), right, y, () => Application.OpenURL(Current.PolicyUrl));
                if (Current.KeyUrl.Length > 0) Button(Core.Text.Get("ai.btn.getkey"), right, y, () => Application.OpenURL(Current.KeyUrl));
                y += Px(28 * u);
                if (Current.Id == "openrouter")
                {
                    var text = Core.Text.Get(_noRetention.Value ? "ai.zdr.on" : "ai.zdr.off");
                    Button(text, x + Px(_ui.Small.CalcSize(new GUIContent(text)).x + 16 * u), y, () => _noRetention.Value = !_noRetention.Value);
                    y += Px(28 * u);
                }
                var note = _notice.Length > 0 ? _notice : Current.MayCost(_modelDraft.Trim()) ? Core.Text.Get("ai.models.paid") : Current.PolicyUrl.Length > 0 && Current.Training != Training.Local ? Core.Text.Get("ai.checked", Current.Checked) : "";
                Paragraph(note, x, y, w, _ui.SmallWrap, _notice.Length > 0 || Current.MayCost(_modelDraft.Trim()) ? Warn : Dim);
            }
            // Đang xem danh sách thì điều khoản bị che, nên không cho đồng ý ở đây.
            if (_models == null) Button(new Rect(x, buttons, w, Px(InputH * u)), Core.Text.Get("ai.btn.agree", Current.Name), Accept, true);
        }

        void DrawChat(float x, float y, float w, float bottom, float u)
        {
            var left = Badge(Current.Training, Current.Name + ": " + Current.TrainingLabel.ToLowerInvariant(), x + w, y);
            var profile = _store.Profile;
            var follow = profile.IsEmpty ? Core.Text.Get("ai.following.none") : Core.Text.Get("ai.following", profile.Name.Length > 0 ? profile.Name : profile.Goal);
            var line = new Rect(x, y, left - x - Px(8 * u), Px(20 * u));
            Label(line, follow, _ui.Small, line.Contains(Mouse) ? Gold : Dim);
            _clicks.Add(new KeyValuePair<Rect, Action>(line, () => _showProfile = true));
            y += Px(28 * u);

            var inputY = bottom - Px((InputH + 20) * u);
            var sendW = Px(64 * u);
            Field(new Rect(x, inputY, w - sendW - Px(8 * u), Px(InputH * u)), InputName, ref _draft, Core.Text.Get("ai.input"), false, 500);
            var busy = Agent.Busy;
            Button(new Rect(x + w - sendW, inputY, sendW, Px(InputH * u)), Core.Text.Get(busy ? "ai.btn.stop" : "ai.btn.send"), busy ? (Action)Stop : () => Send(_draft), !busy);
            Label(new Rect(x, bottom - Px(16 * u), w, Px(18 * u)), Core.Text.Get("ai.disclaimer"), _ui.Small, Fade(Dim, 0.8f));

            var view = new Rect(x, y, w, inputY - y - Px(10 * u));
            if (Agent.Lines.Count == 0) { DrawWelcome(view, u); return; }

            // Đo trước để biết cuộn tới đâu; _scroll là khoảng cách tính từ đáy, nên tin mới luôn hiện ra.
            float gap = Px(10 * u), padX = Px(12 * u), padY = Px(8 * u), total = busy ? Px(26 * u) : 0;
            foreach (var l in Agent.Lines) total += LineHeight(l, w, padX, padY) + gap;
            if (_lines != Agent.Lines.Count) { _lines = Agent.Lines.Count; _scroll = 0; }
            _maxScroll = Mathf.Max(0, total - view.height);
            _scroll = Mathf.Max(0, Mathf.Min(_scroll, _maxScroll));

            var lastChange = Agent.Lines.LastOrDefault(l => l.IsChange);
            GUI.BeginGroup(view);
            var cy = Px(_maxScroll > 0 ? view.height - total + _scroll : 0);
            foreach (var l in Agent.Lines)
            {
                var h = LineHeight(l, w, padX, padY);
                if (cy + h > 0 && cy < view.height)
                {
                    if (l.IsChange)
                    {
                        Box(new Rect(0, cy, w - Px(4 * u), h), Fade(Good, 0.12f), 7 * u);
                        Outline(new Rect(0, cy, w - Px(4 * u), h), Fade(Good, 0.35f), 1, 7 * u);
                        Label(new Rect(padX, cy + Px(5 * u), w, Px(22 * u)), Core.Text.Get("ai.changed"), _ui.Small, Good);
                        Label(new Rect(padX, cy + Px(28 * u), w - 2 * padX - Px(4 * u), h), l.Message, _ui.SmallWrap, Ink);
                        // Chỉ thay đổi mới nhất hoàn tác được.
                        if (l == lastChange && _store.CanUndo)
                        {
                            var label = Core.Text.Get("ai.btn.undo");
                            var bw = Px(_ui.Small.CalcSize(new GUIContent(label)).x + 16 * u);
                            InnerButton(view, new Rect(w - bw - Px(10 * u), cy + Px(5 * u), bw, Px(21 * u)), label, () => { _store.Undo(); Agent.Lines.Add(new ChatLine { IsChange = true, Message = Core.Text.Get("ai.undone") }); }, false);
                        }
                    }
                    else if (l.FromUser)
                    {
                        var bw = Mathf.Min(BubbleWidth(w), Px(_ui.Body.CalcSize(new GUIContent(l.Message)).x + 2 * padX + 2));
                        Box(new Rect(w - bw, cy, bw, h), Fade(Gold, 0.17f), 8 * u);
                        Label(new Rect(w - bw + padX, cy + padY, bw - 2 * padX, h - 2 * padY), l.Message, _ui.Wrap, Ink);
                    }
                    else
                    {
                        Box(new Rect(0, cy + Px(3 * u), Px(3 * u), h - Px(6 * u)), l.IsError ? Bad : Fade(Gold, 0.7f), 2 * u);
                        var fixes = HasFixes(l);
                        if (fixes)
                        {
                            var fx = padX;
                            foreach (var what in l.Fixes)
                            {
                                var label = Core.Text.Get("fix." + what);
                                var local = new Rect(fx, cy + h - Px(30 * u), Px(_ui.Small.CalcSize(new GUIContent(label)).x + 20 * u), Px(24 * u));
                                InnerButton(view, local, label, () => Fix(what), what == l.Fixes[0]);
                                fx += local.width + Px(8 * u);
                            }
                        }
                        Label(new Rect(padX, cy + padY / 2, w - padX - Px(4 * u), h - padY), l.Message, _ui.Wrap, l.IsError ? new Color(1f, 0.78f, 0.74f, 1f) : Ink);
                    }
                }
                cy += h + gap;
            }
            if (busy) Label(new Rect(padX, cy, w, Px(22 * u)), Core.Text.Get(Agent.Status), _ui.Small, Dim);
            GUI.EndGroup();

            if (_maxScroll <= 0) return;
            float barH = Mathf.Max(Px(24 * u), view.height * view.height / total), pos = (view.height - barH) * (1 - _scroll / _maxScroll);
            Box(new Rect(x + w + Px(5 * u), y + pos, Px(3 * u), barH), new Color(1, 1, 1, 0.25f), 2 * u);
        }

        /// <summary>Cho thấy khung gợi ý đang chạy theo gì, sửa được mà không cần AI.</summary>
        void DrawProfile(float x, float y, float w, float bottom, float u)
        {
            var p = _store.Profile;
            y = Paragraph(Core.Text.Get("prof.pick"), x, y, w, _ui.SmallWrap, Dim) + Px(4 * u);
            var pickX = Button(Core.Text.Get("pick.Farmer"), x + w, y, () => _store.Replace(_store.Profile.AsFarmer()));
            foreach (var style in new[] { PlayStyle.Mage, PlayStyle.Stamina, PlayStyle.Balanced, PlayStyle.Tank, PlayStyle.Auto })
            {
                var target = style;
                pickX = Button(Core.Text.Get("pick." + style), pickX, y, () => _store.Replace(_store.Profile.WithStyle(target)));
            }
            y += Px(30 * u);
            ConfigEntry<int> team = _kitchen[0], meals = _kitchen[1];
            pickX = Button(Core.Text.Get("prof.meals", meals.Value), x + w, y, () => meals.Value = meals.Value % 10 + 1);
            Button(Core.Text.Get("prof.team", team.Value == 0 ? Core.Text.Get("prof.team.auto", _people()) : Core.Text.Get("prof.team.n", team.Value)), pickX, y, () => team.Value = (team.Value + 1) % 11);
            y += Px(36 * u);
            if (p.IsEmpty) { Paragraph(Core.Text.Get("prof.empty"), x, y, w, _ui.Wrap, Ink); return; }
            void Line(string text) => y = Paragraph(text, x, y, w, _ui.Wrap, Ink) + Px(6 * u);
            if (p.Name.Length > 0) { Label(new Rect(x, y, w, Px(26 * u)), p.Name, _ui.Title, Ink); y += Px(30 * u); }
            if (p.Goal.Length > 0) Line(Core.Text.Get("chg.goal", p.Goal));
            if (p.FoodStyle != PlayStyle.Auto) Line(Core.Text.Get("chg.food", Core.Text.Get("style." + p.FoodStyle)));
            if (p.Skills.Count > 0) Line(Core.Text.Get("chg.skills", string.Join(", ", p.Skills.Select(Core.Text.Skill))));
            if (p.Items.Count > 0) Line(Core.Text.Get("chg.items", string.Join(", ", p.Items.Select(_itemName))));
            if (p.HpWarn != 30) Line(Core.Text.Get("chg.hp", Core.Text.Num(p.HpWarn)));
            if (p.Muted.Count > 0) Line(Core.Text.Get("chg.mute", string.Join(", ", p.Muted.Select(m => Core.Text.Get("mute." + m)))));
            y += Px(4 * u);
            foreach (var rem in p.Reminders)
            {
                var text = Core.Text.Get("prof.reminder", rem.Message, rem.When());
                var h = Height(text, w - Px(24 * u), _ui.SmallWrap) + Px(12 * u);
                if (y + h > bottom - Px((InputH + 46) * u)) break;
                var row = new Rect(x, y, w, h);
                Box(row, row.Contains(Mouse) ? Fade(Bad, 0.18f) : new Color(1, 1, 1, 0.06f), 6 * u);
                Label(new Rect(x + Px(12 * u), y + Px(6 * u), w - Px(24 * u), h), text, _ui.SmallWrap, Ink);
                var target = rem;
                _clicks.Add(new KeyValuePair<Rect, Action>(row, () => { var next = _store.Profile.Clone(); next.Reminders.RemoveAll(q => q.Message == target.Message); _store.Replace(next); }));
                y += h + Px(6 * u);
            }
            Paragraph(Core.Text.Get("prof.note"), x, bottom - Px((InputH + 40) * u), w, _ui.SmallWrap, Dim);
            Button(new Rect(x, bottom - Px(InputH * u), w, Px(InputH * u)), Core.Text.Get("ai.btn.reset"), () => _store.Replace(new CoachProfile()), false);
        }

        /// <summary>Nút xử lý chỉ hiện ở lỗi mới nhất.</summary>
        bool HasFixes(ChatLine l) => l.Fixes.Length > 0 && !Agent.Busy && l == Agent.Lines[Agent.Lines.Count - 1];

        /// <summary>Nút nằm trong vùng cuộn: vẽ theo tọa độ trong vùng, bắt chuột theo tọa độ màn hình.</summary>
        void InnerButton(Rect view, Rect local, string label, Action click, bool primary)
        {
            var onScreen = new Rect(view.x + local.x, view.y + local.y, local.width, local.height);
            var hot = onScreen.Contains(Mouse);
            Box(local, primary ? Fade(Gold, hot ? 1f : 0.88f) : new Color(1, 1, 1, hot ? 0.2f : 0.1f), 5 * _ui.Unit);
            GUI.color = TextColor(primary ? Dark : Ink);
            GUI.Label(local, label, _ui.SmallCenter);
            if (view.Contains(new Vector2(onScreen.x, onScreen.y))) _clicks.Add(new KeyValuePair<Rect, Action>(onScreen, click));
        }

        static float BubbleWidth(float w) => Px(w * 0.82f);

        float LineHeight(ChatLine l, float w, float padX, float padY)
        {
            var u = _ui.Unit;
            if (l.IsChange) return Px(28 * u) + Height(l.Message, w - 2 * padX - Px(4 * u), _ui.SmallWrap) + Px(9 * u);
            if (!l.FromUser) return Height(l.Message, w - padX - Px(4 * u), _ui.Wrap) + padY + (HasFixes(l) ? Px(36 * u) : 0);
            var bw = Mathf.Min(BubbleWidth(w), Px(_ui.Body.CalcSize(new GUIContent(l.Message)).x + 2 * padX + 2));
            return Height(l.Message, bw - 2 * padX, _ui.Wrap) + 2 * padY;
        }

        void DrawWelcome(Rect view, float u)
        {
            var y = Paragraph(Core.Text.Get("ai.intro"), view.x, view.y + Px(6 * u), view.width, _ui.Wrap, Ink) + Px(14 * u);
            for (var i = 1; i <= 4; i++)
            {
                var q = Core.Text.Get("ai.ask." + i);
                var r = new Rect(view.x, y, view.width, Px(34 * u));
                Box(r, new Color(1, 1, 1, r.Contains(Mouse) ? 0.13f : 0.06f), 7 * u);
                Label(new Rect(r.x + Px(12 * u), r.y, r.width - Px(24 * u), r.height), q, _ui.Body, Ink);
                _clicks.Add(new KeyValuePair<Rect, Action>(r, () => Send(q)));
                y += Px(41 * u);
            }
        }
    }
}
