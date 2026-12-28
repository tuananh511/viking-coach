// BepInEx.dll tham chiếu UnityEngine.dll kiểu cũ; bản thật của Unity cũng chỉ chuyển tiếp sang các module.
using System.Runtime.CompilerServices;
using UnityEngine;

[assembly: TypeForwardedTo(typeof(Object))]
[assembly: TypeForwardedTo(typeof(Component))]
[assembly: TypeForwardedTo(typeof(Behaviour))]
[assembly: TypeForwardedTo(typeof(MonoBehaviour))]
[assembly: TypeForwardedTo(typeof(KeyCode))]
[assembly: TypeForwardedTo(typeof(Vector2))]
[assembly: TypeForwardedTo(typeof(Vector3))]
[assembly: TypeForwardedTo(typeof(Color))]
[assembly: TypeForwardedTo(typeof(Rect))]
[assembly: TypeForwardedTo(typeof(Input))]
[assembly: TypeForwardedTo(typeof(Time))]
