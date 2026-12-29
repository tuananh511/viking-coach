using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public enum ScaleMode { StretchToFill, ScaleAndCrop, ScaleToFit }

    /// <summary>Bản giả ghi lại các lệnh vẽ thay vì vẽ.</summary>
    public class GUI
    {
        /// <summary>
        /// ["box", x, y, w, h, r, g, b, a, viền, bo] | ["text", x, y, w, h, r, g, b, a, phông, cỡ, canh, dòng...] | ["icon", x, y, w, h, tên, a] | ["group", x, y, w, h] | ["end"]
        /// </summary>
        public static readonly List<object[]> FakeCommands = new List<object[]>();

        public static Color color { get; set; }

        public static void Label(Rect p, string text, GUIStyle s)
        {
            var c = new List<object> { "text", p.x, p.y, p.width, p.height, color.r, color.g, color.b, color.a, s.font.name, s.fontSize, s.alignment.ToString() };
            if (s.wordWrap) c.AddRange(s.FakeWrap(text, p.width));
            else
            {
                if (s.clipping == TextClipping.Clip) while (text.Length > 0 && s.font.FakeWidth(text, s.fontSize) > p.width + 0.5f) text = text.Substring(0, text.Length - 1);
                c.Add(text);
            }
            FakeCommands.Add(c.ToArray());
        }

        /// <summary>Ô nhập: chữ người dùng gõ được đặt vào FakeTyped theo tên ô, ô nào vẽ tới sẽ nhận.</summary>
        public static readonly Dictionary<string, string> FakeTyped = new Dictionary<string, string>();
        public static string FakeFocus = "";
        static string _next = "";
        public static void SetNextControlName(string name) => _next = name;
        public static void FocusControl(string name) => FakeFocus = name;

        public static string TextField(Rect p, string text, int maxLength, GUIStyle s)
        {
            if (FakeTyped.TryGetValue(_next, out var typed)) { FakeTyped.Remove(_next); text = typed.Length > maxLength ? typed.Substring(0, maxLength) : typed; }
            var c = s.normal.textColor;
            var shown = text;
            // Ô thật tự cuộn ngang; ở đây chỉ cần hiện phần cuối đang gõ.
            while (shown.Length > 0 && s.font.FakeWidth(shown, s.fontSize) > p.width) shown = shown.Substring(1);
            FakeCommands.Add(new object[] { "text", p.x, p.y, p.width, p.height, c.r, c.g, c.b, c.a, s.font.name, s.fontSize, s.alignment.ToString(), shown + (FakeFocus == _next ? "|" : "") });
            return text;
        }

        public static string PasswordField(Rect p, string password, char maskChar, int maxLength, GUIStyle s)
        {
            if (FakeTyped.TryGetValue(_next, out var typed)) { FakeTyped.Remove(_next); password = typed; }
            var c = s.normal.textColor;
            FakeCommands.Add(new object[] { "text", p.x, p.y, p.width, p.height, c.r, c.g, c.b, c.a, s.font.name, s.fontSize, s.alignment.ToString(), new string(maskChar, Math.Min(40, password.Length)) + (FakeFocus == _next ? "|" : "") });
            return password;
        }

        public static void BeginGroup(Rect p) => FakeCommands.Add(new object[] { "group", p.x, p.y, p.width, p.height });
        public static void EndGroup() => FakeCommands.Add(new object[] { "end" });

        public static void DrawTexture(Rect p, Texture image, ScaleMode scaleMode, bool alphaBlend, float imageAspect, Color c, float borderWidth, float borderRadius)
        {
            // Ảnh chữ do TextPainter dựng: ghi lại như lệnh chữ, để phép thử đọc được nội dung.
            var tag = image.name.Split(new[] { '|' }, 5);
            if (tag.Length == 5 && tag[0] == "vc-text")
            {
                var cmd = new List<object> { "text", p.x + 2, p.y + int.Parse(tag[3]), p.width - 4, p.height - 2 * int.Parse(tag[3]), c.r, c.g, c.b, c.a, tag[1] == "title" ? "AlegreyaSC-Bold" : "BeVietnamPro-Medium", int.Parse(tag[2]), "UpperLeft" };
                cmd.AddRange(tag[4].Split('\n'));
                FakeCommands.Add(cmd.ToArray());
                return;
            }
            FakeCommands.Add(new object[] { "box", p.x, p.y, p.width, p.height, c.r, c.g, c.b, c.a, borderWidth, borderRadius });
        }

        public static void DrawTextureWithTexCoords(Rect p, Texture image, Rect texCoords) =>
            FakeCommands.Add(new object[] { "icon", p.x, p.y, p.width, p.height, image.name, color.a });
    }

    public class GUIContent { public readonly string FakeText; public GUIContent(string text) { FakeText = text; } }
    public enum TextClipping { Overflow, Clip, Ellipsis }
    public sealed class GUIStyleState { public Color textColor { get; set; } }

    public sealed class GUIStyle
    {
        public GUIStyleState normal { get; set; } = new GUIStyleState();
        public Font font { get; set; }
        public TextAnchor alignment { get; set; }
        public bool wordWrap { get; set; }
        public bool richText { get; set; }
        public int fontSize { get; set; }
        public TextClipping clipping { get; set; }

        public Vector2 CalcSize(GUIContent content) => new Vector2((float)Math.Ceiling(font.FakeWidth(content.FakeText, fontSize)), font.FakeLineHeight(fontSize));
        public float CalcHeight(GUIContent content, float width) => FakeWrap(content.FakeText, width).Count * font.FakeLineHeight(fontSize);

        public List<string> FakeWrap(string text, float width)
        {
            var lines = new List<string>();
            foreach (var paragraph in text.Split('\n'))
            {
                var line = "";
                foreach (var word in paragraph.Split(' '))
                {
                    var next = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && font.FakeWidth(next, fontSize) > width) { lines.Add(line); line = word; }
                    else line = next;
                }
                lines.Add(line);
            }
            return lines;
        }
    }
}
