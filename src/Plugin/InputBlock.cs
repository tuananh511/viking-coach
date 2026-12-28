using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace VikingCoach
{
    /// <summary>
    /// Khi mở cửa sổ F9 hoặc chỉnh vị trí F8: thả con trỏ chuột, và không để game nhận phím di chuyển, đánh, mở túi đồ.
    /// Đây là chỗ DUY NHẤT dùng Harmony. Cách làm theo Jotunn (GUIManager.BlockInput).
    ///
    /// PHẢI gọi Install() trong Awake. Mono nhúng thẳng các hàm ngắn như IsVisible() vào nơi gọi khi biên dịch,
    /// nên vá sau khi game đã chạy qua đó thì bản vá không bao giờ có tác dụng (lỗi của bản 0.4.0).
    /// </summary>
    public static class InputBlock
    {
        const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        static PropertyInfo _zLockProperty;
        static FieldInfo _zLockField;
        static MethodInfo _zShow, _zWheel;

        public static bool Active;
        public static int Patched { get; private set; }

        public static void Install(Func<string, Type> findType, ManualLogSource log)
        {
            var harmony = new Lazy<Harmony>(() => new Harmony(Plugin.Guid));
            void Patch(string typeName, string methodName, string postfix)
            {
                try
                {
                    var methods = findType(typeName)?.GetMethods(Any).Where(m => m.Name == methodName).ToList() ?? new List<MethodInfo>();
                    if (methods.Count == 0) log.LogWarning("Input block: " + typeName + "." + methodName + " not found.");
                    foreach (var m in methods)
                    {
                        harmony.Value.Patch(m, postfix: new HarmonyMethod(typeof(InputBlock).GetMethod(postfix, Any)) { priority = Priority.Last });
                        Patched++;
                    }
                }
                catch (Exception e) { log.LogWarning("Input block: " + typeName + "." + methodName + " failed (" + e.GetType().Name + ")."); }
            }

            Patch("GameCamera", "UpdateMouseCapture", nameof(AfterMouseCapture));
            Patch("PlayerController", "TakeInput", nameof(ForceFalse));
            Patch("Player", "TakeInput", nameof(ForceFalse));
            // Game tưởng đang có ô nhập chữ, nên không mở túi đồ, bản đồ, chat hay menu bằng phím tắt.
            Patch("TextInput", "IsVisible", nameof(ForceTrue));

            _zWheel = findType("ZInput")?.GetMethods(Any).FirstOrDefault(m => m.Name == "GetMouseScrollWheel" && m.IsStatic && m.GetParameters().Length == 0);

            // Từ 1.0 game quản lý con trỏ qua ZCursor.
            var z = findType("ZCursor");
            _zLockProperty = z?.GetProperty("LockState", Any);
            _zLockField = z?.GetField("LockState", Any);
            _zShow = z?.GetMethods(Any).FirstOrDefault(m => m.Name == "Show" && m.GetParameters().Length == 0);
        }

        /// <summary>Số nấc lăn chuột khung hình này: 1, 0 hoặc -1. Mỗi hệ thống nhập trả một độ lớn khác nhau nên chỉ lấy dấu.</summary>
        public static int Wheel()
        {
            var y = UnityInput.Current.mouseScrollDelta.y;
            if (y == 0 && _zWheel != null)
                try { y = Convert.ToSingle(_zWheel.Invoke(null, null)); } catch (Exception) { _zWheel = null; }
            return y > 0 ? 1 : y < 0 ? -1 : 0;
        }

        static void AfterMouseCapture() { if (Active) FreeCursor(); }
        static void ForceFalse(ref bool __result) { if (Active) __result = false; }
        static void ForceTrue(ref bool __result) { if (Active) __result = true; }

        /// <summary>Gọi cả từ LateUpdate của plugin, để con trỏ vẫn hiện khi không vá được GameCamera.</summary>
        public static void FreeCursor()
        {
            try
            {
                _zLockProperty?.SetValue(null, CursorLockMode.None, null);
                _zLockField?.SetValue(null, CursorLockMode.None);
                _zShow?.Invoke(null, null);
            }
            catch (Exception) { _zLockProperty = null; _zLockField = null; _zShow = null; }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
