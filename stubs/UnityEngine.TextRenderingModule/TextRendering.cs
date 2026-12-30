using System;
using System.IO;

namespace UnityEngine
{
    public struct CharacterInfo { public int advance { get; set; } }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }

    /// <summary>Bản giả đọc bề rộng chữ thật từ file TTF, để xuống dòng và canh lề trong mô phỏng sát với game.</summary>
    public sealed class Font : Object
    {
        readonly byte[] _d;
        readonly int _cmap, _hmtx, _metrics, _em;
        readonly float _line;

        public Font(string name)
        {
            this.name = Path.GetFileNameWithoutExtension(name);
            _d = File.ReadAllBytes(name);
            int hhea = Table("hhea"), cmap = Table("cmap");
            _em = U16(Table("head") + 18);
            _hmtx = Table("hmtx");
            _metrics = U16(hhea + 34);
            _line = (S16(hhea + 4) - S16(hhea + 6) + S16(hhea + 8)) / (float)_em;
            for (var i = 0; i < U16(cmap + 2); i++)
            {
                var off = cmap + (int)U32(cmap + 4 + i * 8 + 4);
                if (U16(off) == 4) _cmap = off;
            }
            if (_cmap == 0) throw new ArgumentException("cmap");
        }

        public static Font CreateDynamicFontFromOSFont(string fontname, int size) => new Font(FakePath);
        /// <summary>File thay cho Segoe UI trong mô phỏng: Open Sans có nét và bề rộng gần giống, và được phép chia sẻ.</summary>
        public static string FakePath = "tools/sim/fonts/OpenSans-Regular.ttf";
        public bool dynamic => true;
        public void RequestCharactersInTexture(string characters, int size) { }
        public bool GetCharacterInfo(char ch, out CharacterInfo info, int size) { info = new CharacterInfo { advance = (int)FakeWidth(ch.ToString(), size) }; return Glyph(ch) != 0; }
        public bool HasCharacter(char c) => Glyph(c) != 0;
        public float FakeWidth(string s, int size) { float w = 0; foreach (var c in s) w += U16(_hmtx + Math.Min(Glyph(c), _metrics - 1) * 4); return w * size / _em; }
        public float FakeLineHeight(int size) => _line * size;

        int U16(int o) => _d[o] << 8 | _d[o + 1];
        int S16(int o) => (short)U16(o);
        uint U32(int o) => (uint)U16(o) << 16 | (uint)U16(o + 2);

        int Table(string tag)
        {
            for (int i = 0, o = 12; i < U16(4); i++, o += 16)
                if (_d[o] == tag[0] && _d[o + 1] == tag[1] && _d[o + 2] == tag[2] && _d[o + 3] == tag[3]) return (int)U32(o + 8);
            throw new ArgumentException(tag);
        }

        int Glyph(int c)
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
    }
}
