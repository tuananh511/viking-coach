using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;
using VikingCoach.Core;

namespace VikingCoach
{
    /// <summary>Vẽ bảng bằng IMGUI và xử lý chế độ chỉnh vị trí. Không biết gì về dữ liệu Valheim.</summary>
    public sealed class Hud
    {
        // Kích thước ở màn hình cao 1080px, nhân với Unit khi vẽ.
        const float Pad = 12, TitleH = 28, LineH = 20, BarH = 5, BarRowH = 32, IconSize = 30, IconRowH = 39, TileSize = 38, TileGap = 6, Margin = 12, AnchorH = 60;

        static readonly Color Gold = new Color(0.89f, 0.74f, 0.47f, 1f), Ink = new Color(0.95f, 0.92f, 0.86f, 1f), Dim = new Color(0.72f, 0.68f, 0.61f, 1f);

        sealed class Slot { public ConfigEntry<float> X, Y; public ConfigEntry<bool> Visible; public Rect Rect; }

        readonly Dictionary<string, Slot> _slots = new Dictionary<string, Slot>();
        readonly ConfigFile _config;
        readonly ConfigEntry<float> _scale, _opacity;
        readonly ConfigEntry<string> _font;
        readonly HudFonts _fonts;
        GUIStyle _title, _body, _bodyRight, _small, _smallRight, _wrap, _center, _tiny;
        int _fontSize;
        string _selected = PanelBuilder.Ids[0], _drag;
        Vector2 _grab;

        public List<Panel> Panels = new List<Panel>();
        public bool Editing { get; private set; }

        public Hud(ConfigFile config, HudFonts fonts)
        {
            _fonts = fonts;
            _config = config;
            _scale = config.Bind("Display", "Scale", 1f, new ConfigDescription("HUD size, on top of automatic scaling with screen height.", new AcceptableValueRange<float>(0.5f, 2.5f)));
            _opacity = config.Bind("Display", "Background", 0.72f, new ConfigDescription("Panel background opacity.", new AcceptableValueRange<float>(0f, 1f)));
            _font = config.Bind("Display", "Font", "", "Installed system font to use for text, e.g. Segoe UI. Empty uses the bundled font. Needs a game restart.");
            foreach (var id in PanelBuilder.Ids)
            {
                var d = PanelLayout.Defaults[id];
                var range = new AcceptableValueRange<float>(0f, 1f);
                _slots[id] = new Slot
                {
                    X = config.Bind("Panel." + id, "X", d[0], new ConfigDescription("0 = left edge, 1 = right edge.", range)),
                    Y = config.Bind("Panel." + id, "Y", d[1], new ConfigDescription("0 = top edge, 1 = bottom edge.", range)),
                    Visible = config.Bind("Panel." + id, "Visible", true, "Show this panel.")
                };
            }
        }

        float Unit => Mathf.Max(0.5f, Screen.height / 1080f) * _scale.Value;
        static bool CursorFree => Cursor.visible && Cursor.lockState != CursorLockMode.Locked;

        /// <summary>Tọa độ chuột theo hệ IMGUI (gốc ở góc trên trái).</summary>
        static Vector2 Mouse
        {
            get { var m = UnityInput.Current.mousePosition; return new Vector2(m.x, Screen.height - m.y); }
        }

        public void ToggleEdit()
        {
            Editing = !Editing;
            _drag = null;
            // Khi kéo, giá trị đổi liên tục: gom lại và chỉ ghi file một lần lúc thoát.
            _config.SaveOnConfigSet = !Editing;
            if (!Editing) _config.Save();
        }

        public void HandleInput()
        {
            if (!Editing) return;
            var input = UnityInput.Current;

            if (input.GetKeyDown(KeyCode.PageDown)) Select(1);
            if (input.GetKeyDown(KeyCode.PageUp)) Select(-1);
            var slot = _slots[_selected];
            if (input.GetKeyDown(KeyCode.Delete)) slot.Visible.Value = !slot.Visible.Value;
            if (input.GetKeyDown(KeyCode.Home))
                foreach (var s in _slots.Values)
                {
                    s.X.Value = (float)s.X.DefaultValue; s.Y.Value = (float)s.Y.DefaultValue; s.Visible.Value = true;
                }

            var step = (input.GetKey(KeyCode.LeftShift) || input.GetKey(KeyCode.RightShift) ? 600f : 120f) * Time.unscaledDeltaTime;
            var dx = (input.GetKey(KeyCode.RightArrow) ? step : 0) - (input.GetKey(KeyCode.LeftArrow) ? step : 0);
            var dy = (input.GetKey(KeyCode.DownArrow) ? step : 0) - (input.GetKey(KeyCode.UpArrow) ? step : 0);
            if (dx != 0) slot.X.Value = Nudge(slot.X.Value, dx, slot.Rect.width, Screen.width, slot.Rect.width);
            if (dy != 0) slot.Y.Value = Nudge(slot.Y.Value, dy, slot.Rect.height, Screen.height, AnchorH * Unit);

            if (!CursorFree) { _drag = null; return; }
            var mouse = Mouse;
            if (input.GetMouseButtonDown(0) || input.GetMouseButtonDown(1))
            {
                var hit = Panels.LastOrDefault(p => _slots[p.Id].Rect.Contains(mouse));
                if (hit != null)
                {
                    _selected = hit.Id;
                    slot = _slots[hit.Id];
                    if (input.GetMouseButtonDown(1)) slot.Visible.Value = !slot.Visible.Value;
                    else { _drag = hit.Id; _grab = new Vector2(mouse.x - slot.Rect.x, mouse.y - slot.Rect.y); }
                }
            }
            if (_drag == null) return;
            if (!input.GetMouseButton(0)) { _drag = null; return; }
            slot = _slots[_drag];
            Drop(slot, mouse.x - _grab.x, mouse.y - _grab.y);
        }

        /// <summary>Đặt bảng tại vị trí chuột, hút vào lề màn hình và thẳng hàng với các bảng đang hiện.</summary>
        void Drop(Slot slot, float x, float y)
        {
            float w = slot.Rect.width, h = slot.Rect.height, margin = Px(Margin * Unit);
            var others = Panels.Select(p => _slots[p.Id]).Where(o => o != slot && o.Visible.Value).Select(o => o.Rect).ToList();
            var xs = others.SelectMany(o => new[] { o.x, o.x + o.width - w }).Concat(new[] { margin, Screen.width - w - margin });
            var ys = others.SelectMany(o => new[] { o.y, o.y + o.height + margin, o.y - h - margin }).Concat(new[] { margin, Screen.height - h - margin });
            slot.X.Value = PanelLayout.FromPixel(PanelLayout.Snap(x, 8 * Unit, xs), w, Screen.width, w);
            slot.Y.Value = PanelLayout.FromPixel(PanelLayout.Snap(y, 8 * Unit, ys), h, Screen.height, AnchorH * Unit);
        }

        void Select(int dir)
        {
            var i = System.Array.IndexOf(PanelBuilder.Ids, _selected) + dir;
            _selected = PanelBuilder.Ids[(i + PanelBuilder.Ids.Length) % PanelBuilder.Ids.Length];
        }

        /// <summary>Cộng dồn trên giá trị tỉ lệ, không làm tròn pixel, để bước nhỏ ở FPS cao không bị mất.</summary>
        static float Nudge(float norm, float px, float size, float screen, float anchor)
        {
            var room = screen - anchor;
            // Bắt đầu từ chỗ bảng thật sự đang nằm, tránh quãng bấm mà không thấy nhúc nhích ở sát đáy.
            return room <= 0 ? 0 : Mathf.Clamp01(Mathf.Min(norm, (screen - size) / room) + px / room);
        }

        public void Draw(string editKey)
        {
            var u = Unit;
            EnsureStyles((int)Mathf.Max(10, Mathf.RoundToInt(14 * u)));
            var saved = GUI.color;
            foreach (var p in Panels)
            {
                var slot = _slots[p.Id];
                if (!slot.Visible.Value && !Editing) continue;
                DrawPanel(p, slot, u, slot.Visible.Value ? 1f : 0.35f);
            }
            if (Editing) DrawBanner(u, editKey);
            GUI.color = saved;
        }

        void DrawPanel(Panel p, Slot slot, float u, float alpha)
        {
            float w = Px(p.Width * u), pad = Px(Pad * u), inner = w - 2 * pad, h = 2 * pad + Px(TitleH * u);
            var perLine = (int)Mathf.Max(1, ((p.Width - 2 * Pad + TileGap) / (TileSize + TileGap)));
            foreach (var r in p.Rows) h += RowHeight(r, inner, u);
            if (p.Tiles.Count > 0) h += Px(((p.Tiles.Count + perLine - 1) / perLine * (TileSize + TileGap) - TileGap) * u);
            // Dòng có thanh hay có dấu đã chừa khoảng trống dưới; trừ bớt cho lề trên dưới cân nhau.
            if (p.Rows.Count > 0) h -= Px(5 * u);

            slot.Rect = new Rect(PanelLayout.ToPixel(slot.X.Value, w, Screen.width, w), PanelLayout.ToPixel(slot.Y.Value, h, Screen.height, AnchorH * u), w, h);
            float x = slot.Rect.x + pad, y = slot.Rect.y + pad;
            var selected = Editing && p.Id == _selected;

            Box(slot.Rect, new Color(0.075f, 0.068f, 0.06f, Mathf.Max(_opacity.Value, Editing ? 0.8f : 0f) * alpha), 8 * u);
            Outline(slot.Rect, Fade(Gold, selected ? 1f : 0.22f * alpha), selected ? 2 : 1, 8 * u);

            // Trừ 4 để chữ hoa của phông tiêu đề nằm sát lề trên như lề trái.
            var title = new Rect(x, y - Px(4 * u), inner, Px(24 * u));
            Label(title, p.Title, _title, Fade(Gold, alpha));
            Label(title, slot.Visible.Value ? p.Aside : VikingCoach.Core.Text.Get("edit.hidden"), _smallRight, Fade(Dim, alpha));
            y += Px(TitleH * u);

            foreach (var r in p.Rows)
            {
                DrawRow(r, x, y, inner, u, alpha);
                y += RowHeight(r, inner, u);
            }
            for (var i = 0; i < p.Tiles.Count; i++)
            {
                float step = (TileSize + TileGap) * u;
                DrawTile(p.Tiles[i], new Rect(Px(x + i % perLine * step), Px(y + i / perLine * step), Px(TileSize * u), Px(TileSize * u)), u, alpha);
            }
        }

        void DrawRow(Row r, float x, float y, float inner, float u, float alpha)
        {
            var tone = Fade(Tint(r.Tone), alpha);
            if (r.Tip)
            {
                float mark = Px(3 * u), indent = Px(12 * u), th = RowHeight(r, inner, u) - Px(7 * u);
                Box(new Rect(x, y + Px(2 * u), mark, th - Px(4 * u)), tone, mark / 2);
                Label(new Rect(x + indent, y, inner - indent, th), r.Left, _wrap, Fade(r.Tone == Tone.Critical ? new Color(1f, 0.78f, 0.74f, 1f) : Ink, alpha));
                return;
            }

            if (r.HasIcon)
            {
                var icon = new Rect(x, y, Px(IconSize * u), Px(IconSize * u));
                Box(icon, new Color(1, 1, 1, 0.07f * alpha), 5 * u);
                DrawIcon(r.Icon, icon, 2 * u, alpha);
                x += Px((IconSize + 9) * u); inner -= Px((IconSize + 9) * u);
            }

            // Chừa đúng bề rộng chữ bên phải để tên món dài bị cắt thay vì đè lên số.
            var rightW = r.Right.Length > 0 ? _bodyRight.CalcSize(new GUIContent(r.Right)).x + 8 * u : 0;
            var urgent = r.Tone == Tone.Critical || r.Tone == Tone.Warning;
            Label(new Rect(x, y, inner - rightW, Px(LineH * u)), r.Left, _body, Fade(r.HasIcon && r.Right.Length > 0 ? Ink : Dim, alpha));
            if (rightW > 0) Label(new Rect(x, y, inner, Px(LineH * u)), r.Right, _bodyRight, urgent ? tone : Fade(Ink, alpha));
            if (r.Bar >= 0) DrawBar(new Rect(x, y + Px((LineH + 2) * u), inner, Px(BarH * u)), r.Bar, tone, alpha);
        }

        void DrawTile(Tile t, Rect r, float u, float alpha)
        {
            var urgent = t.Tone == Tone.Critical || t.Tone == Tone.Warning;
            Box(r, new Color(1, 1, 1, 0.07f * alpha), 6 * u);
            if (urgent) Outline(r, Fade(Tint(t.Tone), alpha), 1, 6 * u);
            // Không có icon thì dùng hai chữ đầu của tên để vẫn nhận ra món đồ.
            if (!DrawIcon(t.Icon, new Rect(r.x, r.y - Px(2 * u), r.width, r.height), 4 * u, alpha))
                Label(new Rect(r.x, r.y - Px(2 * u), r.width, r.height), t.Name.Length > 2 ? t.Name.Substring(0, 2) : t.Name, _center, Fade(Ink, alpha));
            if (t.Quality > 1)
            {
                var chip = new Rect(r.x + r.width - Px(13 * u), r.y, Px(13 * u), Px(15 * u));
                Box(chip, new Color(0.075f, 0.068f, 0.06f, 0.85f * alpha), 4 * u);
                Label(chip, t.Quality.ToString(), _tiny, Fade(Gold, alpha));
            }
            if (t.Bar >= 0) DrawBar(new Rect(r.x + Px(4 * u), r.y + r.height - Px(6 * u), r.width - 2 * Px(4 * u), Px(3 * u)), t.Bar, Fade(Tint(t.Tone), alpha), alpha);
        }

        float RowHeight(Row r, float inner, float u)
        {
            if (r.Tip) return Px(Mathf.Max(LineH * u, _wrap.CalcHeight(new GUIContent(r.Left), inner - Px(12 * u))) + 7 * u);
            return Px((r.HasIcon ? IconRowH : r.Bar >= 0 ? BarRowH : LineH + 3) * u);
        }

        void DrawBanner(float u, string editKey)
        {
            float w = Px(Mathf.Min(Screen.width - 20 * u, 640 * u)), pad = Px(14 * u), line = Px(22 * u);
            var box = new Rect(Px((Screen.width - w) / 2), Px(14 * u), w, 2 * pad + Px(26 * u) + 2 * line);
            Box(box, new Color(0.075f, 0.068f, 0.06f, 0.94f), 8 * u);
            Outline(box, Fade(Gold, 0.5f), 1, 8 * u);
            var r = new Rect(box.x + pad, box.y + pad - Px(3 * u), w - 2 * pad, Px(24 * u));
            Label(r, VikingCoach.Core.Text.Get("edit.title", VikingCoach.Core.Text.Get("panel." + _selected)), _title, Gold);
            Label(new Rect(r.x, box.y + pad + Px(26 * u), r.width, line), VikingCoach.Core.Text.Get(CursorFree ? "edit.mouse" : "edit.nomouse"), _body, Ink);
            Label(new Rect(r.x, box.y + pad + Px(26 * u) + line, r.width, line), VikingCoach.Core.Text.Get("edit.keys", editKey), _small, Dim);
        }

        static Color Tint(Tone t)
        {
            switch (t)
            {
                case Tone.Muted: return Dim;
                case Tone.Good: return new Color(0.58f, 0.76f, 0.42f, 1f);
                case Tone.Warning: return new Color(0.98f, 0.72f, 0.30f, 1f);
                case Tone.Critical: return new Color(0.97f, 0.42f, 0.36f, 1f);
                case Tone.Health: return new Color(0.84f, 0.30f, 0.26f, 1f);
                case Tone.Stamina: return new Color(0.93f, 0.76f, 0.30f, 1f);
                case Tone.Eitr: return new Color(0.62f, 0.52f, 0.95f, 1f);
                default: return Ink;
            }
        }

        // ---------- vẽ cơ bản ----------

        /// <summary>Chữ đặt lệch nửa pixel sẽ bị nhòe, nên mọi tọa độ đều làm tròn.</summary>
        static float Px(float v) => Mathf.RoundToInt(v);

        static Color Fade(Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);

        static void Label(Rect r, string text, GUIStyle style, Color c)
        {
            if (text.Length == 0) return;
            // Bóng mờ để chữ còn đọc được trên nền tuyết hay khi giảm độ đậm của bảng.
            GUI.color = new Color(0, 0, 0, 0.55f * c.a);
            GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), text, style);
            GUI.color = c;
            GUI.Label(r, text, style);
        }

        static void Box(Rect r, Color c, float radius)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, radius);
        }

        static void Outline(Rect r, Color c, float thickness, float radius)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, thickness, radius);
        }

        static void DrawBar(Rect r, float fraction, Color c, float alpha)
        {
            Box(r, new Color(1, 1, 1, 0.13f * alpha), r.height / 2);
            if (fraction > 0) Box(new Rect(r.x, r.y, Mathf.Max(r.height, Px(r.width * fraction)), r.height), c, r.height / 2);
        }

        static readonly Dictionary<Sprite, Rect> IconUv = new Dictionary<Sprite, Rect>();

        /// <summary>Icon nằm chung một ảnh lớn nên phải vẽ theo vùng. Trả về false nếu không vẽ được.</summary>
        static bool DrawIcon(object icon, Rect r, float inset, float alpha)
        {
            var sprite = icon as Sprite;
            if (sprite == null || sprite.texture == null) return false;
            if (!IconUv.TryGetValue(sprite, out var uv))
            {
                float tw = sprite.texture.width, th = sprite.texture.height;
                // textureRect văng lỗi với sprite đóng gói kiểu khít. Nhớ kết quả để không văng lại mỗi khung hình.
                try { var src = sprite.textureRect; uv = new Rect(src.x / tw, src.y / th, src.width / tw, src.height / th); }
                catch (System.Exception) { uv = new Rect(0, 0, 0, 0); }
                IconUv[sprite] = uv;
            }
            if (uv.width <= 0) return false;
            var size = r.width - 2 * inset;
            GUI.color = new Color(1, 1, 1, alpha);
            GUI.DrawTextureWithTexCoords(new Rect(Px(r.x + inset), Px(r.y + inset), Px(size), Px(size)), sprite.texture, uv);
            return true;
        }

        void EnsureStyles(int size)
        {
            if (_body != null && _fontSize == size) return;
            _fontSize = size;
            // Style chỉ tạo được trong OnGUI. Màu chữ để trắng, tô qua GUI.color.
            var body = _fonts.Body(_font.Value, size);
            GUIStyle Style(Font font, float scale, TextAnchor anchor, bool wrap = false)
            {
                var s = new GUIStyle { font = font, fontSize = Mathf.RoundToInt(size * scale), alignment = anchor, wordWrap = wrap, richText = false, clipping = TextClipping.Clip };
                s.normal.textColor = Color.white;
                return s;
            }
            _title = Style(_fonts.Title(_font.Value, size), 1.3f, TextAnchor.MiddleLeft);
            _body = Style(body, 1f, TextAnchor.MiddleLeft);
            _bodyRight = Style(body, 1f, TextAnchor.MiddleRight);
            _small = Style(body, 0.88f, TextAnchor.MiddleLeft);
            _smallRight = Style(body, 0.88f, TextAnchor.MiddleRight);
            _tiny = Style(body, 0.78f, TextAnchor.MiddleCenter);
            _center = Style(body, 1f, TextAnchor.MiddleCenter);
            _wrap = Style(body, 1f, TextAnchor.UpperLeft, true);
            _wrap.clipping = TextClipping.Overflow;
        }
    }
}
