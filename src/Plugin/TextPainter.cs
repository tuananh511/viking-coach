using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VikingCoach.Core;

namespace VikingCoach
{
    /// <summary>
    /// Vẽ chữ bằng hai phông đi kèm: dựng mỗi dòng chữ thành một ảnh trắng rồi tô màu lúc vẽ. Ảnh được giữ lại dùng tiếp nên khung hình sau chỉ tốn một lệnh vẽ.
    /// Ảnh vẽ đúng tỉ lệ 1:1 ở tọa độ nguyên nên không bị nhòe.
    /// </summary>
    public sealed class TextPainter
    {
        const int MaxCached = 300, KeepFrames = 240;
        /// <summary>Khóa dạng struct để tra cứu mỗi khung hình không sinh rác bộ nhớ.</summary>
        struct Key : System.IEquatable<Key>
        {
            public string Text; public int Size, Width; public bool Title, Wrap;
            public bool Equals(Key o) => Size == o.Size && Width == o.Width && Title == o.Title && Wrap == o.Wrap && Text == o.Text;
            public override bool Equals(object o) => o is Key k && Equals(k);
            public override int GetHashCode() => ((Text.GetHashCode() * 31 + Size) * 31 + Width) * 4 + (Title ? 2 : 0) + (Wrap ? 1 : 0);
        }
        sealed class Entry { public Texture2D Image; public int W, H, Top, Used; }

        readonly TrueType _body, _title;
        readonly Dictionary<Key, Entry> _cache = new Dictionary<Key, Entry>();
        readonly Dictionary<Key, float> _widths = new Dictionary<Key, float>();
        int _frame;

        public TextPainter(TrueType body, TrueType title) { _body = body; _title = title; }

        TrueType Font(bool title) => title ? _title : _body;
        /// <summary>Tên món đồ có thể bằng tiếng Trung, Nhật, Nga... mà phông đi kèm không có. Khi đó để Unity vẽ bằng phông hệ thống.</summary>
        public bool Covers(string text, bool title) => Font(title).Covers(text);

        public float Width(string text, int size, bool title)
        {
            var key = new Key { Text = text, Size = size, Title = title };
            if (_widths.TryGetValue(key, out var w)) return w;
            if (_widths.Count > 1000) _widths.Clear();
            return _widths[key] = Mathf.CeilToInt(Font(title).Width(text, size));
        }

        public float Height(string text, float width, int size, bool title) => Mathf.CeilToInt(Font(title).Wrap(text, size, width).Count * Font(title).LineHeight(size));

        public void Draw(Rect r, string text, int size, TextAnchor anchor, bool wrap, bool title, Color c)
        {
            var font = Font(title);
            var key = new Key { Text = text, Size = size, Width = (int)r.width, Title = title, Wrap = wrap };
            if (!_cache.TryGetValue(key, out var e))
            {
                var lines = wrap ? font.Wrap(text, size, r.width) : new List<string> { font.Fit(text, size, r.width) };
                _cache[key] = e = Render(font, lines, size, title);
            }
            e.Used = _frame;
            if (e.Image == null) return;
            var right = anchor == TextAnchor.MiddleRight;
            float x = right ? r.x + r.width - e.W + Pad : anchor == TextAnchor.MiddleCenter ? r.x + (r.width - e.W) / 2 : r.x - Pad;
            var y = anchor == TextAnchor.UpperLeft ? r.y : r.y + (r.height - e.H + 2 * e.Top) / 2;
            GUI.color = Color.white;
            // Bo góc rất nhỏ để Unity dùng cùng shader với các khối nền, là shader đã thấy ra đúng màu trong game.
            GUI.DrawTexture(new Rect(Ui.Px(x), Ui.Px(y) - e.Top, e.W, e.H), e.Image, ScaleMode.StretchToFill, true, 0, c, 0, 0.01f);
        }

        /// <summary>Lề hai bên cho nét chữ lấn ra ngoài bề rộng của nó. Phía trên dưới cũng chừa lề (Top), vì chữ hoa hai dấu như Ế cao hơn dòng.</summary>
        const int Pad = 2;

        static Entry Render(TrueType font, List<string> lines, int size, bool title)
        {
            float line = font.LineHeight(size), top = (font.LineGap / 2 + font.Ascent) * size / font.Em;
            int w = Mathf.CeilToInt(lines.Max(l => font.Width(l, size))) + 2 * Pad, pad = Mathf.CeilToInt(size * 0.25f), h = Mathf.CeilToInt(line * lines.Count) + 2 * pad;
            if (lines.All(l => l.Trim().Length == 0)) return new Entry();
            var area = new float[w * h];
            for (var i = 0; i < lines.Count; i++)
            {
                float x = Pad, baseline = pad + Mathf.RoundToInt(i * line + top);
                foreach (var ch in lines[i])
                {
                    var g = font.Glyph(ch);
                    font.Draw(g, size, x, baseline, area, w, h);
                    x += font.Advance(g) * size / font.Em;
                }
            }
            var cover = TrueType.Finish(area, w, h);
            var pixels = new Color32[w * h];
            // Unity xếp hàng pixel từ dưới lên.
            for (var y = 0; y < h; y++) for (var x = 0; x < w; x++) pixels[(h - 1 - y) * w + x] = new Color32(255, 255, 255, cover[y * w + x]);
            var image = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "vc-text|" + (title ? "title" : "body") + "|" + size + "|" + pad + "|" + string.Join("\n", lines), filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            image.SetPixels32(pixels);
            image.Apply(false, true);
            return new Entry { Image = image, W = w, H = h, Top = pad };
        }

        /// <summary>Gọi mỗi khung hình: bỏ ảnh lâu không dùng, để số liệu nhảy liên tục không làm đầy bộ nhớ.</summary>
        public void NextFrame()
        {
            _frame++;
            if (_cache.Count <= MaxCached || _frame % 60 != 0) return;
            foreach (var old in _cache.Where(e => _frame - e.Value.Used > KeepFrames).ToList()) { if (old.Value.Image != null) Object.Destroy(old.Value.Image); _cache.Remove(old.Key); }
        }

        public void Clear() { foreach (var e in _cache.Values) if (e.Image != null) Object.Destroy(e.Image); _cache.Clear(); _widths.Clear(); }
        public int Cached => _cache.Count;
    }
}
