using BepInEx;
using BepInEx.Configuration;
using UnityEngine;

namespace VikingCoach
{
    /// <summary>Phần vẽ dùng chung cho HUD và cửa sổ chat: tỉ lệ, màu, kiểu chữ, hình cơ bản.</summary>
    public sealed class Ui
    {
        public static readonly Color Gold = new Color(0.89f, 0.74f, 0.47f, 1f), Ink = new Color(0.95f, 0.92f, 0.86f, 1f), Dim = new Color(0.72f, 0.68f, 0.61f, 1f),
            Dark = new Color(0.075f, 0.068f, 0.06f, 1f), Good = new Color(0.58f, 0.76f, 0.42f, 1f), Warn = new Color(0.98f, 0.72f, 0.30f, 1f), Bad = new Color(0.97f, 0.42f, 0.36f, 1f);

        readonly ConfigEntry<float> _scale, _opacity;
        readonly ConfigEntry<string> _font;
        readonly HudFonts _fonts;
        int _fontSize;
        bool _fontsRead;

        public GUIStyle Title, Body, BodyRight, Small, SmallRight, Wrap, Center, Tiny, SmallWrap, SmallCenter, Input;

        public Ui(ConfigFile config, HudFonts fonts)
        {
            _fonts = fonts;
            _scale = config.Bind("Display", "Scale", 1f, new ConfigDescription("HUD size, on top of automatic scaling with screen height.", new AcceptableValueRange<float>(0.5f, 2.5f)));
            _opacity = config.Bind("Display", "Background", 0.72f, new ConfigDescription("Panel background opacity.", new AcceptableValueRange<float>(0f, 1f)));
            _font = config.Bind("Display", "Font", "", "Installed system font to use for text, e.g. Segoe UI. Empty uses the bundled font. Needs a game restart.");
        }

        public float Unit => Mathf.Max(0.5f, Screen.height / 1080f) * _scale.Value;
        public float Opacity => _opacity.Value;
        public int FontSize => _fontSize;
        public static bool CursorFree => Cursor.lockState != CursorLockMode.Locked;

        /// <summary>Tọa độ chuột theo hệ IMGUI (gốc ở góc trên trái).</summary>
        public static Vector2 Mouse
        {
            get { var m = UnityInput.Current.mousePosition; return new Vector2(m.x, Screen.height - m.y); }
        }

        /// <summary>Con trỏ thật bị thứ khác ẩn đi thì tự vẽ một chấm, để vẫn biết chuột đang ở đâu.</summary>
        public static void DrawPointerIfHidden()
        {
            if (Cursor.visible) return;
            var m = Mouse;
            Box(new Rect(Px(m.x - 5), Px(m.y - 5), 10, 10), Dark, 5);
            Box(new Rect(Px(m.x - 3), Px(m.y - 3), 6, 6), Gold, 3);
        }

        /// <summary>Gọi đầu mỗi lần vẽ, bên trong OnGUI.</summary>
        public void Begin()
        {
            if (!_fontsRead) { _fontsRead = true; _painter = _fonts.Painter(_font.Value); }
            _painter?.NextFrame();
            EnsureStyles((int)Mathf.Max(10, Mathf.RoundToInt(14 * Unit)));
        }

        // ---------- vẽ cơ bản ----------

        /// <summary>Chữ đặt lệch nửa pixel sẽ bị nhòe, nên mọi tọa độ đều làm tròn.</summary>
        public static float Px(float v) => Mathf.RoundToInt(v);

        /// <summary>
        /// Valheim dựng hình ở không gian màu Linear. Khi đó Unity đổi màu CHỮ của IMGUI sang linear mà không đổi lại,
        /// nên chữ bị tối và ngả màu (đo từ ảnh chụp: 227,189,120 thành 195,129,47). Hình vẽ bằng DrawTexture thì không bị.
        /// Mã hóa ngược trước để ra đúng màu mong muốn.
        /// </summary>
        public static Color TextColor(Color c) => QualitySettings.activeColorSpace != ColorSpace.Linear ? c : new Color(Encode(c.r), Encode(c.g), Encode(c.b), c.a);

        static float Encode(float v) => v <= 0.0031308f ? v * 12.92f : 1.055f * (float)System.Math.Pow(v, 1 / 2.4) - 0.055f;

        public static Color Fade(Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);

        // Tĩnh vì Label được gọi khắp nơi; mỗi game chỉ có một Ui.
        static TextPainter _painter;
        static GUIStyle _titleStyle;

        static bool Own(string text, GUIStyle style) => _painter != null && _painter.Covers(text, ReferenceEquals(style, _titleStyle));

        /// <summary>Bề rộng một dòng chữ.</summary>
        public static float Width(string text, GUIStyle style) => Own(text, style) ? _painter.Width(text, style.fontSize, ReferenceEquals(style, _titleStyle)) : style.CalcSize(new GUIContent(text)).x;
        /// <summary>Chiều cao khi xuống dòng trong bề rộng cho trước.</summary>
        public static float Height(string text, float width, GUIStyle style) => Own(text, style) ? _painter.Height(text, width, style.fontSize, ReferenceEquals(style, _titleStyle)) : style.CalcHeight(new GUIContent(text), width);

        /// <summary>Chữ không có bóng, cho nút bấm.</summary>
        public static void Plain(Rect r, string text, GUIStyle style, Color c)
        {
            if (text.Length == 0) return;
            if (Own(text, style)) { _painter.Draw(r, text, style.fontSize, style.alignment, style.wordWrap, ReferenceEquals(style, _titleStyle), c); return; }
            GUI.color = TextColor(c);
            GUI.Label(r, text, style);
        }

        public static void Label(Rect r, string text, GUIStyle style, Color c)
        {
            // Bóng mờ để chữ còn đọc được trên nền tuyết hay khi giảm độ đậm của bảng.
            Plain(new Rect(r.x + 1, r.y + 1, r.width, r.height), text, style, new Color(0, 0, 0, 0.55f * c.a));
            Plain(r, text, style, c);
        }

        public static void Box(Rect r, Color c, float radius)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, radius);
        }

        public static void Outline(Rect r, Color c, float thickness, float radius)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, thickness, radius);
        }

        public static void DrawBar(Rect r, float fraction, Color c, float alpha)
        {
            Box(r, new Color(1, 1, 1, 0.13f * alpha), r.height / 2);
            if (fraction > 0) Box(new Rect(r.x, r.y, Mathf.Max(r.height, Px(r.width * fraction)), r.height), c, r.height / 2);
        }

        void EnsureStyles(int size)
        {
            if (Body != null && _fontSize == size) return;
            _fontSize = size;
            _painter?.Clear();
            // Style chỉ tạo được trong OnGUI. Màu chữ để trắng, tô qua GUI.color.
            var body = HudFonts.System(_font.Value, size);
            GUIStyle Style(Font font, float scale, TextAnchor anchor, bool wrap = false)
            {
                var s = new GUIStyle { font = font, fontSize = Mathf.RoundToInt(size * scale), alignment = anchor, wordWrap = wrap, richText = false, clipping = TextClipping.Clip };
                s.normal.textColor = Color.white;
                return s;
            }
            Title = _titleStyle = Style(body, 1.3f, TextAnchor.MiddleLeft);
            Body = Style(body, 1f, TextAnchor.MiddleLeft);
            BodyRight = Style(body, 1f, TextAnchor.MiddleRight);
            Small = Style(body, 0.88f, TextAnchor.MiddleLeft);
            SmallRight = Style(body, 0.88f, TextAnchor.MiddleRight);
            Tiny = Style(body, 0.78f, TextAnchor.MiddleCenter);
            Center = Style(body, 1f, TextAnchor.MiddleCenter);
            Wrap = Style(body, 1f, TextAnchor.UpperLeft, true);
            Wrap.clipping = TextClipping.Overflow;
            SmallWrap = Style(body, 0.88f, TextAnchor.UpperLeft, true);
            SmallWrap.clipping = TextClipping.Overflow;
            SmallCenter = Style(body, 0.88f, TextAnchor.MiddleCenter);
            // Ô nhập không vẽ qua Label nên tự mang màu chữ.
            Input = Style(body, 1f, TextAnchor.MiddleLeft);
            Input.normal.textColor = TextColor(Ink);
        }
    }
}
