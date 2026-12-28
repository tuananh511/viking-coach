using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public enum ScaleMode { StretchToFill, ScaleAndCrop, ScaleToFit }

    /// <summary>Bản giả ghi lại các lệnh vẽ thay vì vẽ.</summary>
    public class GUI
    {
        /// <summary>
        /// ["box", x, y, w, h, r, g, b, a, viền, bo] | ["text", x, y, w, h, r, g, b, a, phông, cỡ, canh, dòng...] | ["icon", x, y, w, h, tên, a]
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

        public static void DrawTexture(Rect p, Texture image, ScaleMode scaleMode, bool alphaBlend, float imageAspect, Color c, float borderWidth, float borderRadius) =>
            FakeCommands.Add(new object[] { "box", p.x, p.y, p.width, p.height, c.r, c.g, c.b, c.a, borderWidth, borderRadius });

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
            var line = "";
            foreach (var word in text.Split(' '))
            {
                var next = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && font.FakeWidth(next, fontSize) > width) { lines.Add(line); line = word; }
                else line = next;
            }
            lines.Add(line);
            return lines;
        }
    }
}
