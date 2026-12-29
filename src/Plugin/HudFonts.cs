using System;
using System.IO;
using System.Reflection;
using BepInEx.Logging;
using UnityEngine;
using VikingCoach.Core;

namespace VikingCoach
{
    /// <summary>
    /// Hai phông nhúng trong DLL được TextPainter tự vẽ. Unity chỉ cần một phông hệ thống cho ô nhập và cho chữ mà phông đi kèm không có.
    /// </summary>
    public sealed class HudFonts
    {
        readonly ManualLogSource _log;
        public HudFonts(ManualLogSource log) { _log = log; }

        public static Font System(string userFont, int size) => Font.CreateDynamicFontFromOSFont(userFont.Length > 0 ? userFont : "Segoe UI", size);

        /// <summary>null nếu người dùng chọn phông riêng hoặc phông đi kèm hỏng; khi đó mọi chữ do Unity vẽ.</summary>
        public TextPainter Painter(string userFont)
        {
            if (userFont.Length > 0) return null;
            try
            {
                var painter = new TextPainter(Load("BeVietnamPro-Medium.ttf"), Load("AlegreyaSC-Bold.ttf"));
                _log.LogInfo("Bundled fonts ready.");
                return painter;
            }
            catch (Exception e) when (e is IOException || e is FormatException || e is IndexOutOfRangeException)
            {
                _log.LogWarning("Bundled fonts unavailable (" + e.GetType().Name + "), using a system font.");
                return null;
            }
        }

        static TrueType Load(string name)
        {
            using (var src = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            using (var copy = new MemoryStream())
            {
                if (src == null) throw new IOException("missing resource " + name);
                src.CopyTo(copy);
                return new TrueType(copy.ToArray());
            }
        }
    }
}
