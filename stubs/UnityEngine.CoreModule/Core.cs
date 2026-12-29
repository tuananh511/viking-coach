// Bản giả tối giản của Unity, dùng cho hai việc: biên dịch plugin khi không có game, và chạy thử plugin trong tools/sim.
// Lúc chơi, game cung cấp bản thật. KHÔNG cài các DLL sinh ra từ đây.
// Chữ ký công khai phải khớp Unity 6000.0: https://github.com/Unity-Technologies/UnityCsReference
// Thành viên tên bắt đầu bằng "Fake" chỉ có ở bản giả, plugin không được dùng.
using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public class Object
    {
        public string name { get; set; } = "";
        public HideFlags hideFlags { get; set; }
        public static void Destroy(Object obj) { if (obj is Texture2D) Texture2D.FakeAlive--; }
        public static readonly System.Collections.Generic.List<Object> FakeAll = new System.Collections.Generic.List<Object>();
        public static Object[] FindObjectsByType(Type type, FindObjectsSortMode sortMode) => FakeAll.FindAll(o => type.IsInstanceOfType(o)).ToArray();
        public static bool operator ==(Object a, Object b) => ReferenceEquals(a, b);
        public static bool operator !=(Object a, Object b) => !ReferenceEquals(a, b);
        public override bool Equals(object o) => ReferenceEquals(this, o);
        public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
    }
    public class GameObject : Object { public Component FakeComponent; public Component GetComponent(Type type) => type.IsInstanceOfType(FakeComponent) ? FakeComponent : null; }
    public class Application { public static string FakeOpened; public static void OpenURL(string url) => FakeOpened = url; }
    public enum FindObjectsSortMode { None, InstanceID }
    public class Transform : Component { public Vector3 position { get; set; } }
    public class Component : Object
    {
        Transform _transform; public Component FakeParent;
        public Transform transform => this as Transform ?? (_transform = _transform ?? new Transform());
        public Component GetComponentInParent(Type type) => type.IsInstanceOfType(this) ? this : type.IsInstanceOfType(FakeParent) ? FakeParent : null;
    }
    public class Behaviour : Component { }
    public class MonoBehaviour : Behaviour { }
    public class Texture : Object { public FilterMode filterMode { get; set; } public TextureWrapMode wrapMode { get; set; } public virtual int width { get; set; } = 1; public virtual int height { get; set; } = 1; }
    public enum TextureFormat { RGBA32 = 4 }
    public enum FilterMode { Point, Bilinear }
    public enum TextureWrapMode { Repeat, Clamp }
    [Flags] public enum HideFlags { None = 0, HideAndDontSave = 61 }
    public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } }
    public sealed class Texture2D : Texture
    {
        public static int FakeAlive;
        public Color32[] FakePixels;
        public Texture2D(int width, int height) { this.width = width; this.height = height; }
        public Texture2D(int width, int height, TextureFormat textureFormat, bool mipChain) : this(width, height) { FakeAlive++; }
        public static Texture2D whiteTexture { get; } = new Texture2D(1, 1);
        public void SetPixels32(Color32[] colors) { if (colors.Length != width * height) throw new ArgumentException("SetPixels32"); FakePixels = colors; }
        public void Apply(bool updateMipmaps, bool makeNoLongerReadable) { }
    }
    public sealed class Sprite : Object
    {
        public Sprite(string fakeName) { texture = new Texture2D(1, 1) { name = fakeName }; }
        public Texture2D texture { get; }
        public Rect textureRect => new Rect(0, 0, 1, 1);
    }
    public struct Mathf
    {
        public static float Max(float a, float b) => Math.Max(a, b);
        public static float Min(float a, float b) => Math.Min(a, b);
        public static float Clamp01(float v) => Math.Max(0, Math.Min(1, v));
        public static int CeilToInt(float v) => (int)Math.Ceiling(v);
        public static int RoundToInt(float v) => (int)Math.Round(v);
    }
    public struct Vector2 { public float x, y; public Vector2(float x, float y) { this.x = x; this.y = y; } }
    public struct Vector3 { public float x, y, z; }
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1, 1);
    }
    public struct Rect
    {
        float _x, _y, _w, _h;
        public Rect(float x, float y, float width, float height) { _x = x; _y = y; _w = width; _h = height; }
        public float x { get => _x; set => _x = value; }
        public float y { get => _y; set => _y = value; }
        public float width { get => _w; set => _w = value; }
        public float height { get => _h; set => _h = value; }
        public bool Contains(Vector2 p) => p.x >= _x && p.x < _x + _w && p.y >= _y && p.y < _y + _h;
    }
    public sealed class Screen
    {
        public static int FakeWidth = 1920, FakeHeight = 1080;
        public static int width => FakeWidth;
        public static int height => FakeHeight;
    }
    public class Time
    {
        public static float FakeNow, FakeDelta = 0.1f;
        public static float unscaledTime => FakeNow;
        public static float unscaledDeltaTime => FakeDelta;
    }
    public enum ColorSpace { Uninitialized = -1, Gamma = 0, Linear = 1 }
    public sealed class QualitySettings : Object { public static ColorSpace FakeColorSpace; public static ColorSpace activeColorSpace => FakeColorSpace; }
    public enum CursorLockMode { None, Locked, Confined }
    public class Cursor { public static bool visible { get; set; } public static CursorLockMode lockState { get; set; } }
    public enum KeyCode
    {
        None = 0, Return = 13, Escape = 27, Delete = 127, UpArrow = 273, DownArrow = 274, RightArrow = 275, LeftArrow = 276, Home = 278,
        PageUp = 280, PageDown = 281, KeypadEnter = 271, F7 = 288, F8 = 289, F9 = 290, RightShift = 303, LeftShift = 304
    }

    /// <summary>BepInEx đọc phím qua lớp này. Bản thật nằm ở InputLegacyModule; plugin chỉ dùng UnityInput của BepInEx.</summary>
    public class Input
    {
        public static readonly HashSet<KeyCode> FakeDown = new HashSet<KeyCode>(), FakeHeld = new HashSet<KeyCode>();
        public static readonly bool[] FakeMouseDown = new bool[3], FakeMouseHeld = new bool[3];
        public static Vector3 FakeMouse;
        public static bool GetKeyDown(KeyCode k) => FakeDown.Contains(k);
        public static bool GetKey(KeyCode k) => FakeHeld.Contains(k) || FakeDown.Contains(k);
        public static bool GetKeyUp(KeyCode k) => false;
        public static bool GetKeyDown(string k) => false;
        public static bool GetKey(string k) => false;
        public static bool GetKeyUp(string k) => false;
        public static bool GetMouseButtonDown(int i) => FakeMouseDown[i];
        public static bool GetMouseButton(int i) => FakeMouseHeld[i];
        public static bool GetMouseButtonUp(int i) => false;
        public static Vector3 mousePosition => FakeMouse;
        public static Vector2 FakeScroll;
        public static Vector2 mouseScrollDelta => FakeScroll;
        public static bool mousePresent => true;
        public static bool anyKey => false;
        public static bool anyKeyDown => false;
        public static void ResetInputAxes() { }
    }
}
