using System;
using System.Collections.Generic;

namespace VikingCoach.Core
{
    /// <summary>
    /// Đọc file TTF và tô nét chữ thành ảnh xám, không nhờ tới Unity.
    /// Có nó vì Unity 6000.0 không nạp được phông từ file cho IMGUI: new Font(path) trả về phông rỗng (log 0.7.0 trong game thật).
    /// Chỉ hỗ trợ nét glyf (bậc hai) và bảng cmap dạng 4, đủ cho hai phông đi kèm. Không có hinting và kerning.
    /// </summary>
    public sealed class TrueType
    {
        readonly byte[] _d;
        readonly int _cmap, _hmtx, _metrics, _loca, _glyf, _glyphs;
        readonly bool _longLoca;
        public readonly float Em, Ascent, Descent, LineGap;

        public TrueType(byte[] data)
        {
            _d = data;
            int head = Table("head"), hhea = Table("hhea"), cmap = Table("cmap");
            Em = U16(head + 18);
            _longLoca = U16(head + 50) == 1;
            Ascent = S16(hhea + 4); Descent = -S16(hhea + 6); LineGap = S16(hhea + 8);
            _metrics = U16(hhea + 34); _hmtx = Table("hmtx"); _loca = Table("loca"); _glyf = Table("glyf"); _glyphs = U16(Table("maxp") + 4);
            for (var i = 0; i < U16(cmap + 2); i++) { var at = cmap + (int)U32(cmap + 8 + i * 8); if (U16(at) == 4) _cmap = at; }
            if (_cmap == 0) throw new FormatException("cmap");
        }

        int U16(int o) => _d[o] << 8 | _d[o + 1];
        int S16(int o) => (short)U16(o);
        uint U32(int o) => (uint)U16(o) << 16 | (uint)U16(o + 2);
        float F2(int o) => S16(o) / 16384f;

        int Table(string tag)
        {
            for (int i = 0, o = 12; i < U16(4); i++, o += 16)
                if (_d[o] == tag[0] && _d[o + 1] == tag[1] && _d[o + 2] == tag[2] && _d[o + 3] == tag[3]) return (int)U32(o + 8);
            throw new FormatException(tag);
        }

        /// <summary>0 nếu phông không có chữ này. Nhớ lại kết quả vì mỗi khung hình hỏi hàng nghìn chữ.</summary>
        public int Glyph(char c) { var g = _known[c]; if (g == 0) _known[c] = g = Find(c) + 1; return g - 1; }
        readonly int[] _known = new int[65536];

        int Find(int c)
        {
            int n = U16(_cmap + 6) / 2, end = _cmap + 14, start = end + n * 2 + 2, delta = start + n * 2, range = delta + n * 2;
            for (var i = 0; i < n; i++)
            {
                if (U16(end + i * 2) < c) continue;
                if (U16(start + i * 2) > c) return 0;
                var r = U16(range + i * 2);
                if (r == 0) return (c + U16(delta + i * 2)) & 0xFFFF;
                var g = U16(range + i * 2 + r + (c - U16(start + i * 2)) * 2);
                return g == 0 ? 0 : (g + U16(delta + i * 2)) & 0xFFFF;
            }
            return 0;
        }

        public float Advance(int glyph) => U16(_hmtx + Math.Min(glyph, _metrics - 1) * 4);

        // ---------- nét chữ ----------

        struct Point { public float X, Y; public bool On; }

        void Contours(int glyph, float a, float b, float c, float d, float dx, float dy, List<List<Point>> result, int depth)
        {
            if (glyph >= _glyphs || depth > 5) return;
            int from = _longLoca ? (int)U32(_loca + glyph * 4) : U16(_loca + glyph * 2) * 2, to = _longLoca ? (int)U32(_loca + glyph * 4 + 4) : U16(_loca + glyph * 2 + 2) * 2;
            if (from == to) return;
            int o = _glyf + from, count = S16(o);
            o += 10;
            if (count < 0)
            {
                // Chữ ghép, ví dụ "ế" gồm e, dấu mũ và dấu sắc.
                int flags;
                do
                {
                    flags = U16(o); var part = U16(o + 2); o += 4;
                    float x = 0, y = 0;
                    if ((flags & 1) != 0) { if ((flags & 2) != 0) { x = S16(o); y = S16(o + 2); } o += 4; }
                    else { if ((flags & 2) != 0) { x = (sbyte)_d[o]; y = (sbyte)_d[o + 1]; } o += 2; }
                    float m = 1, n = 0, p = 0, q = 1;
                    if ((flags & 8) != 0) { m = q = F2(o); o += 2; }
                    else if ((flags & 0x40) != 0) { m = F2(o); q = F2(o + 2); o += 4; }
                    else if ((flags & 0x80) != 0) { m = F2(o); n = F2(o + 2); p = F2(o + 4); q = F2(o + 6); o += 8; }
                    Contours(part, a * m + c * n, b * m + d * n, a * p + c * q, b * p + d * q, a * x + c * y + dx, b * x + d * y + dy, result, depth + 1);
                } while ((flags & 0x20) != 0);
                return;
            }
            var ends = new int[count];
            for (var i = 0; i < count; i++, o += 2) ends[i] = U16(o);
            var total = count == 0 ? 0 : ends[count - 1] + 1;
            o += 2 + U16(o);
            var f = new byte[total];
            for (var i = 0; i < total; i++) { var v = _d[o++]; f[i] = v; if ((v & 8) != 0) for (var r = _d[o++]; r > 0; r--) f[++i] = v; }
            float[] xs = new float[total], ys = new float[total];
            void Read(float[] values, int isByte, int same)
            {
                var v = 0;
                for (var i = 0; i < total; i++)
                {
                    if ((f[i] & isByte) != 0) v += (f[i] & same) != 0 ? _d[o++] : -_d[o++];
                    else if ((f[i] & same) == 0) { v += S16(o); o += 2; }
                    values[i] = v;
                }
            }
            Read(xs, 2, 16); Read(ys, 4, 32);
            for (int i = 0, first = 0; i < count; first = ends[i++] + 1)
            {
                var contour = new List<Point>();
                for (var k = first; k <= ends[i]; k++) contour.Add(new Point { X = a * xs[k] + c * ys[k] + dx, Y = b * xs[k] + d * ys[k] + dy, On = (f[k] & 1) != 0 });
                if (contour.Count > 1) result.Add(contour);
            }
        }

        /// <summary>
        /// Cộng nét chữ vào mặt tích lũy (rộng w, cao h, gốc ở trên trái). x có thể lẻ; baseline là hàng pixel của chân chữ.
        /// Mỗi ô giữ phần diện tích thay đổi, cộng dồn theo hàng ở Finish() ra độ phủ chính xác, nên nét mịn mà không cần phóng to rồi thu nhỏ.
        /// </summary>
        public void Draw(int glyph, float size, float x, float baseline, float[] area, int w, int h)
        {
            var contours = new List<List<Point>>();
            Contours(glyph, 1, 0, 0, 1, 0, 0, contours, 0);
            var s = size / Em;
            foreach (var c in contours)
            {
                Point Mid(Point p, Point q) => new Point { X = (p.X + q.X) / 2, Y = (p.Y + q.Y) / 2, On = true };
                var start = c[0].On ? c[0] : c[c.Count - 1].On ? c[c.Count - 1] : Mid(c[0], c[c.Count - 1]);
                var pen = start; Point? control = null;
                void To(Point p) { Line(area, w, h, x + pen.X * s, baseline - pen.Y * s, x + p.X * s, baseline - p.Y * s); pen = p; }
                void Curve(Point q, Point p)
                {
                    var from = pen;
                    var steps = Math.Max(2, Math.Min(12, (int)Math.Ceiling(Math.Sqrt(Math.Abs(from.X - 2 * q.X + p.X) + Math.Abs(from.Y - 2 * q.Y + p.Y)) * Math.Sqrt(s) * 1.5)));
                    for (var i = 1; i <= steps; i++) { float t = (float)i / steps, u = 1 - t; To(new Point { X = u * u * from.X + 2 * u * t * q.X + t * t * p.X, Y = u * u * from.Y + 2 * u * t * q.Y + t * t * p.Y }); }
                }
                for (var i = c[0].On ? 1 : 0; i <= c.Count; i++)
                {
                    var p = i == c.Count ? start : c[i];
                    if (i == c.Count) { if (control.HasValue) Curve(control.Value, p); else To(p); break; }
                    if (p.On) { if (control.HasValue) Curve(control.Value, p); else To(p); control = null; }
                    else { if (control.HasValue) Curve(control.Value, Mid(control.Value, p)); control = p; }
                }
            }
        }

        static void Line(float[] area, int w, int h, float x0, float y0, float x1, float y1)
        {
            if (y0 == y1) return;
            var dir = 1f;
            if (y0 > y1) { dir = -1; var t = x0; x0 = x1; x1 = t; t = y0; y0 = y1; y1 = t; }
            var slope = (x1 - x0) / (y1 - y0);
            if (y0 < 0) { x0 -= y0 * slope; y0 = 0; }
            var x = x0;
            for (var row = (int)y0; row < Math.Min(h, (int)Math.Ceiling(y1)); row++)
            {
                float dy = Math.Min(row + 1, y1) - Math.Max(row, y0), next = x + slope * dy, d = dy * dir;
                float left = Math.Max(0, Math.Min(x, next)), right = Math.Max(0, Math.Max(x, next));
                int from = (int)left, to = (int)Math.Ceiling(right), line = row * w;
                void Add(int col, float v) { if (col < w) area[line + col] += v; }
                if (to <= from + 1) { var mid = (left + right) / 2 - from; Add(from, d * (1 - mid)); Add(from + 1, d * mid); }
                else
                {
                    float inv = 1 / (right - left), first = 1 - (left - from), a0 = 0.5f * inv * first * first, last = right - to + 1, am = 0.5f * inv * last * last;
                    Add(from, d * a0);
                    if (to == from + 2) Add(from + 1, d * (1 - a0 - am));
                    else
                    {
                        var a1 = inv * (first + 0.5f);
                        Add(from + 1, d * (a1 - a0));
                        for (var c = from + 2; c < to - 1; c++) Add(c, d * inv);
                        Add(to - 1, d * (1 - (a1 + (to - from - 3) * inv) - am));
                    }
                    Add(to, d * am);
                }
                x = next;
            }
        }

        /// <summary>Đổi mặt tích lũy thành độ phủ 0..255.</summary>
        public static byte[] Finish(float[] area, int w, int h)
        {
            var result = new byte[w * h];
            for (var y = 0; y < h; y++)
            {
                float sum = 0;
                for (var x = 0; x < w; x++) { sum += area[y * w + x]; result[y * w + x] = (byte)Math.Min(255, Math.Abs(sum) * 255 + 0.5f); }
            }
            return result;
        }

        // ---------- đo và xuống dòng ----------

        public bool Covers(string text) { foreach (var c in text) if (c != '\n' && Glyph(c) == 0) return false; return true; }
        public float Width(string text, float size) { float w = 0; foreach (var c in text) w += Advance(Glyph(c)); return w * size / Em; }
        public float LineHeight(float size) => (Ascent + Descent + LineGap) * size / Em;

        /// <summary>Xuống dòng ở khoảng trắng; từ dài hơn cả dòng (địa chỉ web, tên model) thì cắt giữa từ.</summary>
        public List<string> Wrap(string text, float size, float width)
        {
            var lines = new List<string>();
            foreach (var paragraph in text.Split('\n'))
            {
                var line = "";
                foreach (var w in paragraph.Split(' '))
                {
                    var word = w;
                    if (line.Length > 0) { if (Width(line + " " + word, size) <= width) { line += " " + word; continue; } lines.Add(line); }
                    while (word.Length > 1 && Width(word, size) > width)
                    {
                        var n = word.Length - 1;
                        while (n > 1 && Width(word.Substring(0, n), size) > width) n--;
                        lines.Add(word.Substring(0, n)); word = word.Substring(n);
                    }
                    line = word;
                }
                lines.Add(line);
            }
            return lines;
        }

        /// <summary>Cắt bớt cho vừa một dòng, thêm dấu ba chấm.</summary>
        public string Fit(string text, float size, float width)
        {
            if (Width(text, size) <= width + 0.5f) return text;
            var n = text.Length;
            while (n > 0 && Width(text.Substring(0, n) + "\u2026", size) > width) n--;
            return n == 0 ? "" : text.Substring(0, n).TrimEnd() + "\u2026";
        }
    }
}
