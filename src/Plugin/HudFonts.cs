using System;
using System.IO;
using System.Reflection;
using BepInEx.Logging;
using UnityEngine;

namespace VikingCoach
{
    /// <summary>
    /// Phông đi kèm DLL. Unity chỉ nạp phông từ đường dẫn nên phải chép ra thư mục cache trước.
    /// Thứ tự dự phòng: phông người dùng chọn, phông đi kèm, Segoe UI, phông mặc định của Unity.
    /// </summary>
    public sealed class HudFonts
    {
        readonly string _dir;
        readonly ManualLogSource _log;
        Font _body, _title;

        public HudFonts(string cacheDir, ManualLogSource log) { _dir = cacheDir; _log = log; }

        public Font Body(string userFont, int size) =>
            _body ?? (_body = userFont.Length > 0 ? Font.CreateDynamicFontFromOSFont(userFont, size) : Bundled("BeVietnamPro-Medium.ttf", size));

        public Font Title(string userFont, int size) =>
            _title ?? (_title = userFont.Length > 0 ? Font.CreateDynamicFontFromOSFont(userFont, size) : Bundled("AlegreyaSC-Bold.ttf", size));

        Font Bundled(string name, int size)
        {
            try
            {
                // Giấy phép OFL yêu cầu đi kèm phông.
                Extract("OFL-BeVietnamPro.txt");
                Extract("OFL-Alegreya.txt");
                var font = new Font(Extract(name));
                // Nạp hỏng thì Unity trả về phông rỗng chứ không báo lỗi. HasCharacter có thể sai với phông nạp từ file,
                // nên thử dựng thật một chữ có dấu rồi xem nó có bề rộng không.
                const char probe = '\u1ebf';
                font.RequestCharactersInTexture(probe.ToString(), size);
                var drawn = font.GetCharacterInfo(probe, out var info, size) && info.advance > 0;
                _log.LogInfo("Bundled font " + name + ": has " + font.HasCharacter(probe) + ", advance " + (drawn ? info.advance : 0) + ", dynamic " + font.dynamic);
                if (drawn) return font;
                _log.LogWarning("Bundled font " + name + " did not load, using a system font.");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            {
                _log.LogWarning("Bundled font " + name + " unavailable (" + e.GetType().Name + "), using a system font.");
            }
            return Font.CreateDynamicFontFromOSFont("Segoe UI", size);
        }

        string Extract(string name)
        {
            var path = Path.Combine(_dir, name);
            using (var src = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                if (src == null) throw new IOException("missing resource " + name);
                if (File.Exists(path) && new FileInfo(path).Length == src.Length) return path;
                Directory.CreateDirectory(_dir);
                using (var dst = File.Create(path)) src.CopyTo(dst);
            }
            return path;
        }
    }
}
