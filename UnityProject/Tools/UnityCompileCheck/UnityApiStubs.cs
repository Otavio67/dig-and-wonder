// Como no Editor, Random sem qualificação é o da Unity, apesar dos usings implícitos.
global using Random = UnityEngine.Random;
using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine
{
    public class TextAsset : Object { public string text; }
    public class Object { public static void DontDestroyOnLoad(Object target) { } public static void Destroy(Object target) { } public static void Destroy(Object target, float delay) { } public static void DestroyImmediate(Object target) { } public static T FindFirstObjectByType<T>() where T : Object => null; }
    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : ScriptableObject => (T)Activator.CreateInstance(typeof(T));
    }
    public class MonoBehaviour : Component
    {
        public bool isActiveAndEnabled => enabled;
        protected Coroutine StartCoroutine(IEnumerator routine) => new Coroutine();
        protected void StopAllCoroutines() { }
    }
    public sealed class Coroutine { }
    [AttributeUsage(AttributeTargets.Class)] public sealed class DisallowMultipleComponentAttribute : Attribute { }
    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform;
        public bool enabled = true;
        public T GetComponent<T>() where T : class => null;
        public T GetComponentInParent<T>() where T : class => null;
        public T GetComponentInChildren<T>() where T : class => null;
        public T[] GetComponentsInChildren<T>(bool includeInactive) where T : class => System.Array.Empty<T>();
    }
    public class GameObject : Object
    {
        public GameObject(string name, params Type[] components) { }
        public Transform transform;
        public string tag;
        public bool activeSelf, activeInHierarchy;
        public T AddComponent<T>() where T : Component, new() => new T();
        public T GetComponent<T>() where T : class => null;
        public T GetComponentInChildren<T>() where T : class => null;
        public void SetActive(bool active) { }
    }
    public class Transform : Component { public Transform parent; public Vector3 localPosition, localScale; public Quaternion localRotation; public void SetParent(Transform parent, bool worldPositionStays) { } public Transform Find(string path) => null; public void SetAsFirstSibling() { } public void SetAsLastSibling() { } public Vector3 TransformPoint(Vector3 point) => point; public Vector3 InverseTransformPoint(Vector3 point) => point; public int GetSiblingIndex() => 0; public void SetSiblingIndex(int index) { } public int childCount; public Transform GetChild(int index) => null; }
    public class RectTransform : Transform { public Rect rect; public Vector2 anchorMin, anchorMax, offsetMin, offsetMax, anchoredPosition, sizeDelta, pivot; }
    public struct Quaternion { public static Quaternion identity => new Quaternion(); public static Quaternion Euler(float x, float y, float z) => new Quaternion(); }
    public enum SpriteMeshType { FullRect }
    public struct Vector4 { public Vector4(float x,float y,float z,float w) { } }
    public class Sprite : Object
    {
        public string name;
        public Rect rect;
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit) => new Sprite();
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit, uint extrude, SpriteMeshType mesh, Vector4 border) => new Sprite();
    }
    public class Font : Object { }
    public enum TextureFormat { RGBA32 }
    public enum TextureWrapMode { Clamp }
    public struct Color32 { public byte r,g,b,a; public Color32(byte r,byte g,byte b,byte a) { this.r=r;this.g=g;this.b=b;this.a=a; } }
    public class Texture2D : Object { public TextureWrapMode wrapMode; public int width = 1, height = 1; public Texture2D(int w,int h,TextureFormat f,bool mip) {} public Color32[] GetPixels32()=>null; public void SetPixels32(Color32[] p) {} public void Apply() {} public bool Reinitialize(int w,int h)=>true; public byte[] EncodeToPNG()=>null; }
    public static class ImageConversion { public static bool LoadImage(Texture2D t,byte[] b)=>true; }
    public class Material : Object
    {
        public Material() { }
        public Material(Shader shader) { }
        public string name;
        public void SetFloat(string name, float value) { }
        public void SetTexture(string name, Texture2D value) { }
        public void SetColor(string name, Color value) { }
        public void EnableKeyword(string name) { }
    }
    public class Camera : Component { public static Camera main; public bool orthographic; public Color backgroundColor; }
    public class CanvasRenderer : Component { }
    public enum ScreenOrientation { Portrait }
    public enum UIOrientation { Portrait }
    public enum FullScreenMode { ExclusiveFullScreen, FullScreenWindow, MaximizedWindow, Windowed }
    public struct Rect
    {
        public float xMin, yMin, xMax, yMax;
        public float width => xMax - xMin;
        public float height => yMax - yMin;
        public Vector2 center => new Vector2((xMin + xMax) * .5f, (yMin + yMax) * .5f);
        public Rect(float x, float y, float width, float height)
        { xMin = x; yMin = y; xMax = x + width; yMax = y + height; }
    }
    public struct RectInt
    {
        public int x, y, width, height;
        public RectInt(int x, int y, int width, int height)
        {
            this.x = x; this.y = y; this.width = width; this.height = height;
        }
    }
    public sealed class RectOffset
    {
        public RectOffset() { }
        public RectOffset(int left, int right, int top, int bottom) { }
    }
    public enum TextAnchor { UpperCenter }
    public static class Screen { public static ScreenOrientation orientation; public static int width = 1080, height = 1920; public static Rect safeArea; }
    [AttributeUsage(AttributeTargets.Method)] public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType type) { } }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSplashScreen }
    [AttributeUsage(AttributeTargets.Field)] public sealed class SerializeField : Attribute { }
    [AttributeUsage(AttributeTargets.Class)] public sealed class CreateAssetMenuAttribute : Attribute
    {
        public CreateAssetMenuAttribute() { }
        public string menuName { get; set; }
        public string fileName { get; set; }
    }
    [AttributeUsage(AttributeTargets.Field)] public sealed class TextAreaAttribute : Attribute { }
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color magenta => new Color(1f, 0f, 1f, 1f);
        public static Color clear => new Color(0f, 0f, 0f, 0f);
        public static Color white => new Color(1f, 1f, 1f, 1f);
        public static Color Lerp(Color a, Color b, float t) => a;
        public static Color operator *(Color a, Color b) => new Color(a.r * b.r, a.g * b.g, a.b * b.b, a.a * b.a);
        public static bool operator ==(Color left, Color right) => left.r == right.r && left.g == right.g && left.b == right.b && left.a == right.a;
        public static bool operator !=(Color left, Color right) => !(left == right);
        public override bool Equals(object obj) => obj is Color other && this == other;
        public override int GetHashCode() => HashCode.Combine(r, g, b, a);
    }
    public struct Vector2 { public float x, y; public Vector2(float x, float y) { this.x = x; this.y = y; } public static Vector2 zero => new Vector2(); public static Vector2 one => new Vector2(1, 1);
        public float sqrMagnitude => x * x + y * y;
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) => a;
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, float d) => new Vector2(a.x * d, a.y * d);
        public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0);
        public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y); }
    public struct Vector3 { public float x, y, z; public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; } public static Vector3 one => new Vector3(1, 1, 1); public static Vector3 zero => new Vector3(); }
    public static class ColorUtility
    {
        public static string ToHtmlStringRGB(Color color) => string.Empty;
        public static bool TryParseHtmlString(string html, out Color color) { color = default; return !string.IsNullOrEmpty(html); }
    }
    public static class Resources
    {
        public static T Load<T>(string path) where T : Object => null;
        public static ResourceRequest LoadAsync<T>(string path) where T : Object => new ResourceRequest();
        public static T[] LoadAll<T>(string path) where T : Object => Array.Empty<T>();
        public static T[] FindObjectsOfTypeAll<T>() where T : Object => Array.Empty<T>();
    }
    public class ResourceRequest { public bool isDone; public float progress; public Object asset; }
    public static class Application
    {
        public static string version => "0.0.24";
        public static string persistentDataPath => "/tmp";
        public static string dataPath => "/tmp/UnityProject/Assets";
        public static bool isBatchMode => true;
    }
    public sealed class WaitForSecondsRealtime { public WaitForSecondsRealtime(float seconds) { } }
    public static class Time { public static float deltaTime; public static float unscaledDeltaTime; public static float unscaledTime; public static float time; }
    public static class Mathf
    {
        public static float Sin(float value) => (float)Math.Sin(value);
        public const float PI = 3.14159274f;
        public const float Rad2Deg = 57.29578f, Deg2Rad = 0.0174532924f;
        public static float Sqrt(float value) => (float)Math.Sqrt(value);
        public static float Cos(float value) => (float)Math.Cos(value);
        public static float Atan2(float y, float x) => (float)Math.Atan2(y, x);
        public static float Pow(float value, float power) => (float)Math.Pow(value, power);
        public static float Abs(float value) => Math.Abs(value);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static int Clamp(int value, int min, int max) => Math.Max(min, Math.Min(max, value));
        public static int Min(int left, int right) => Math.Min(left, right);
        public static float SmoothDamp(float current, float target, ref float velocity, float smoothTime, float maxSpeed, float deltaTime) => target;
        public static int RoundToInt(float value) => (int)Math.Round(value); public static int CeilToInt(float value) => (int)Math.Ceiling(value);
        public static float Clamp(float value, float min, float max) => Math.Max(min, Math.Min(max, value));
        public static float Clamp01(float value) => Clamp(value, 0f, 1f);
        public static float Repeat(float t, float length) => t - (float)Math.Floor(t / length) * length;
        public static float MoveTowards(float from, float to, float step) => Math.Abs(to - from) <= step ? to : from + Math.Sign(to - from) * step;
        public static float Min(float left, float right) => Math.Min(left, right);
        public static float Max(float left, float right) => Math.Max(left, right);
        public static int Max(int left, int right) => Math.Max(left, right);
        public static int Abs(int value) => Math.Abs(value);
    }
    public static class Random { public static float Range(float min, float max) => min; public static int Range(int min, int max) => min; }
    public sealed class AudioListener : Component { public static float volume; }
    public class AudioClip : Object { public float length; }
    public enum AudioClipLoadType { DecompressOnLoad, CompressedInMemory }
    public enum AudioCompressionFormat { PCM, ADPCM, Vorbis }
    public sealed class AudioSource : Component
    {
        public AudioClip clip; public bool loop, playOnAwake, isPlaying; public float volume, pitch, spatialBlend;
        public void Play() { } public void PlayDelayed(float delay) { } public void Stop() { } public void Pause() { } public void UnPause() { }
    }
    public static class GUIUtility { public static string systemCopyBuffer; }
    public static class PlayerPrefs { public static float GetFloat(string key, float fallback) => fallback; public static string GetString(string key, string fallback) => fallback; public static void SetString(string key, string value) { } public static void SetFloat(string key, float value) { } public static void SetInt(string key, int value) { } public static int GetInt(string key, int fallback = 0) => fallback; public static bool HasKey(string key) => false; public static void Save() { } }
    public class Shader : Object { public static Shader Find(string name) => new Shader(); }
    public static class Debug
    {
        public static void Log(object message) { }
        public static void LogWarning(object message, Object context = null) { }
        public static void LogError(object message, Object context = null) { }
    }
}

namespace UnityEngine.SceneManagement { public struct Scene { } }

namespace UnityEngine.EventSystems
{
    public class EventSystem : UnityEngine.Component { }
    public class PointerEventData { }
    public interface IPointerDownHandler { void OnPointerDown(PointerEventData eventData); }
    public interface IPointerUpHandler { void OnPointerUp(PointerEventData eventData); }
    public interface IPointerExitHandler { void OnPointerExit(PointerEventData eventData); }
}

namespace UnityEngine.InputSystem.UI
{
    public class InputSystemUIInputModule : UnityEngine.Component { public void AssignDefaultActions() { } }
}

namespace UnityEngine.UI
{
    using UnityEngine.Events;
    public enum RenderMode { ScreenSpaceOverlay }
    public class Canvas : UnityEngine.Component { public RenderMode renderMode; }
    public class CanvasScaler : UnityEngine.Component
    {
        public enum ScaleMode { ConstantPixelSize, ScaleWithScreenSize }
        public ScaleMode uiScaleMode; public UnityEngine.Vector2 referenceResolution; public float matchWidthOrHeight;
    }
    public class GraphicRaycaster : UnityEngine.Component { }
    public class Graphic : UnityEngine.Component { public UnityEngine.Color color; public bool raycastTarget; public UnityEngine.RectTransform rectTransform; }
    public class Outline : UnityEngine.Component { public UnityEngine.Color effectColor; public UnityEngine.Vector2 effectDistance; }
    public class Image : Graphic { public enum Type { Simple, Sliced, Tiled, Filled } public Type type;
        public enum FillMethod { Horizontal, Vertical, Radial90, Radial180, Radial360 } public FillMethod fillMethod;
        public enum OriginHorizontal { Left, Right } public int fillOrigin; public float fillAmount; public bool fillClockwise; public UnityEngine.Sprite sprite; public bool preserveAspect; public UnityEngine.Material material; }
    public class AspectRatioFitter : UnityEngine.Component
    {
        public enum AspectMode { None, WidthControlsHeight, HeightControlsWidth, FitInParent, EnvelopeParent }
        public AspectMode aspectMode;
        public float aspectRatio;
    }
    public class RectMask2D : UnityEngine.Component { }
    public class Mask : UnityEngine.Component { public bool showMaskGraphic; }
    public class LayoutElement : UnityEngine.Component { public float preferredHeight, minHeight; }
    public class VerticalLayoutGroup : UnityEngine.Component
    {
        public float spacing;
        public UnityEngine.RectOffset padding;
        public UnityEngine.TextAnchor childAlignment;
        public bool childControlWidth, childControlHeight, childForceExpandWidth, childForceExpandHeight;
    }
    public class ContentSizeFitter : UnityEngine.Component
    {
        public enum FitMode { Unconstrained, MinSize, PreferredSize }
        public FitMode horizontalFit, verticalFit;
    }
    public class ScrollRect : UnityEngine.Component
    {
        public enum MovementType { Unrestricted, Elastic, Clamped }
        public UnityEngine.RectTransform viewport, content;
        public bool horizontal, vertical, inertia;
        public MovementType movementType;
        public float scrollSensitivity, verticalNormalizedPosition;
        public void StopMovement() { }
    }
    public class CanvasGroup : UnityEngine.Component { public float alpha; public bool interactable, blocksRaycasts; }
    public struct ColorBlock { public UnityEngine.Color normalColor, highlightedColor, pressedColor, selectedColor, disabledColor; }
    public class Selectable : UnityEngine.Component { public enum Transition { None, ColorTint, SpriteSwap, Animation } public Transition transition; }
    public class Button : Selectable { public Graphic targetGraphic; public bool interactable = true; public ColorBlock colors; public ButtonClickedEvent onClick = new ButtonClickedEvent(); public sealed class ButtonClickedEvent { public void AddListener(UnityAction action) { } } }
}

namespace UnityEngine.Events { public delegate void UnityAction(); }

namespace TMPro
{
    using UnityEngine.UI;
    public enum TextAlignmentOptions { Left, Right, Center }
    public enum TextWrappingModes { Normal, NoWrap }
    public enum FontStyles { Normal, Bold }
    public class TMP_FontAsset : UnityEngine.ScriptableObject
    {
        public UnityEngine.Material material;
        public UnityEngine.Texture2D[] atlasTextures;
        public float boldStyle, boldSpacing;
        public bool TryAddCharacters(string characters) => true;
        public static TMP_FontAsset CreateFontAsset(UnityEngine.Font font, int size, int padding, UnityEngine.TextCore.LowLevel.GlyphRenderMode renderMode, int atlasWidth, int atlasHeight) => null;
    }
    public class TMP_InputField : UnityEngine.Component { public UnityEngine.RectTransform textViewport; public TextMeshProUGUI textComponent; public int characterLimit; public string text; public EndEditEvent onEndEdit = new EndEditEvent(); public class EndEditEvent { public void AddListener(System.Action<string> action) { } } }
    public class TextMeshProUGUI : Graphic
    {
        public TMP_FontAsset font;
        public string text; public float fontSize; public bool enableAutoSizing; public float fontSizeMin, fontSizeMax; public TextAlignmentOptions alignment; public TextWrappingModes textWrappingMode; public FontStyles fontStyle;
        public float preferredWidth; public void ForceMeshUpdate(bool ignoreActiveState = false) { } public UnityEngine.Vector2 GetRenderedValues(bool onlyVisibleCharacters) => default; public UnityEngine.Vector2 GetPreferredValues(string value) => default; public UnityEngine.Vector2 GetPreferredValues(string value, float width, float height) => default; public float outlineWidth; public UnityEngine.Color outlineColor; public UnityEngine.Vector4 margin;
    }
}

namespace UnityEngine.TextCore.LowLevel { public enum GlyphRenderMode { SDFAA } }

namespace DG.Tweening
{
    public enum Ease { InOutSine, Linear, OutCubic, OutBack, InBack, InQuad, OutQuad, OutBounce, InCubic }
    public enum LoopType { Yoyo, Restart }
    public class Tween { public Tween SetEase(Ease ease) => this; public Tween SetLoops(int loops, LoopType type = LoopType.Yoyo) => this; public Tween SetDelay(float delay) => this; public Tween SetUpdate(bool independent) => this; public Tween SetLink(UnityEngine.GameObject target) => this; public Tween OnUpdate(Action action) => this; public Tween OnComplete(Action action) => this; public void Kill(bool complete = false) { } }
    public class Sequence : Tween { public Sequence Append(Tween tween) => this; public Sequence Join(Tween tween) => this; public Sequence AppendInterval(float interval) => this; public Sequence AppendCallback(Action action) => this; }
    public static class DOTween { public static void Kill(UnityEngine.Object target, bool complete = false) { } public static Sequence Sequence() => new Sequence(); }
    public static class DOVirtual
    {
        public static Tween DelayedCall(float delay, Action callback, bool ignoreTimeScale = true) => new Tween();
        public static Tween Float(float from, float to, float duration, Action<float> onUpdate) => new Tween();
    }
    public static class TweenExtensions
    {
        public static int DOKill(this UnityEngine.Transform target, bool complete = false) => 0;
        public static Tween DOAnchorPosX(this UnityEngine.RectTransform target, float x, float duration) => new Tween();
        public static Tween DOAnchorPos(this UnityEngine.RectTransform target, UnityEngine.Vector2 pos, float duration) => new Tween();
        public static Tween DOAnchorPosY(this UnityEngine.RectTransform target, float y, float duration) => new Tween();
        public static Tween DOLocalMoveX(this UnityEngine.Transform target, float x, float duration) => new Tween();
        public static Tween DOLocalMoveY(this UnityEngine.Transform target, float y, float duration) => new Tween();
        public static Tween DOScale(this UnityEngine.Transform target, float scale, float duration) => new Tween();
        public static Tween DOScale(this UnityEngine.Transform target, UnityEngine.Vector3 scale, float duration) => new Tween();
        public static Tween DOPunchScale(this UnityEngine.Transform target, UnityEngine.Vector3 punch, float duration, int vibrato, float elasticity) => new Tween();
        public static Tween DOFade(this UnityEngine.UI.CanvasGroup target, float value, float duration) => new Tween();
        public static Tween DOFade(this UnityEngine.UI.Graphic target, float value, float duration) => new Tween();
        public static Tween DOColor(this UnityEngine.UI.Graphic target, UnityEngine.Color value, float duration) => new Tween();
        public static Tween DOPunchRotation(this UnityEngine.Transform target, UnityEngine.Vector3 punch, float duration, int vibrato, float elasticity) => new Tween();
    }
}

namespace UnityEngine.Pool
{
    public class ObjectPool<T> where T : class
    {
        private readonly Func<T> create;
        public ObjectPool(Func<T> createFunc, Action<T> actionOnGet = null, Action<T> actionOnRelease = null,
            Action<T> actionOnDestroy = null, bool collectionCheck = true, int defaultCapacity = 10, int maxSize = 100) { create = createFunc; }
        public T Get() => create(); public void Release(T item) { }
    }
}

namespace UnityEditor
{
    public class AssetImporter { public static AssetImporter GetAtPath(string path)=>null; }
    public class AssetPostprocessor { protected string assetPath; protected AssetImporter assetImporter; }
    public struct AudioImporterSampleSettings { public UnityEngine.AudioClipLoadType loadType; public UnityEngine.AudioCompressionFormat compressionFormat; public bool preloadAudioData; public float quality; }
    public class AudioImporter : AssetImporter { public bool forceToMono; public AudioImporterSampleSettings defaultSampleSettings; }
    public enum TextureImporterCompression { Uncompressed }
    public enum TextureImporterNPOTScale { None }
    public class TextureImporter : AssetImporter { public bool sRGBTexture,mipmapEnabled; public TextureImporterCompression textureCompression; public TextureImporterNPOTScale npotScale; public UnityEngine.TextureWrapMode wrapMode; public void SaveAndReimport() {} }
    [AttributeUsage(AttributeTargets.Class)] public sealed class InitializeOnLoadAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Method)] public sealed class MenuItemAttribute : Attribute
    {
        public MenuItemAttribute(string path) { }
    }
    public static class EditorApplication
    {
        public static Action delayCall;
        public static Action update;
        public static double timeSinceStartup => 0;
        public static bool isCompiling, isUpdating;
        public static void Exit(int exitCode) { }
    }
    public sealed class PlayerSettings : UnityEngine.Object
    {
        public static UnityEngine.UIOrientation defaultInterfaceOrientation;
        public static string companyName, productName;
        public static UnityEngine.FullScreenMode fullScreenMode;
        public static int defaultScreenWidth, defaultScreenHeight;
        public static bool resizableWindow, runInBackground;
    }
    public sealed class SerializedObject : IDisposable
    {
        public SerializedObject(UnityEngine.Object target) { }
        public SerializedProperty FindProperty(string path) => new SerializedProperty();
        public bool ApplyModifiedPropertiesWithoutUndo() => true;
        public void Dispose() { }
    }
    public sealed class SerializedProperty { public int intValue; }
    public sealed class EditorBuildSettingsScene
    {
        public string path;
        public bool enabled;
        public EditorBuildSettingsScene(string path, bool enabled) { }
    }
    public static class EditorBuildSettings { public static EditorBuildSettingsScene[] scenes; }
    public enum BuildTarget { Android, StandaloneWindows64 }
    public enum BuildTargetGroup { Standalone, Android }
    public sealed class BuildPlayerOptions
    {
        public string[] scenes, extraScriptingDefines;
        public string locationPathName;
        public BuildTarget target;
        public BuildTargetGroup targetGroup;
    }
    public enum BuildOptions { None }
    public static class BuildPipeline
    {
        public static UnityEditor.Build.Reporting.BuildReport BuildPlayer(string[] scenes, string locationPathName,
            BuildTarget target, BuildOptions options) => new UnityEditor.Build.Reporting.BuildReport();
        public static UnityEditor.Build.Reporting.BuildReport BuildPlayer(BuildPlayerOptions options) => new UnityEditor.Build.Reporting.BuildReport();
    }
    public static class AssetDatabase
    {
        public static T LoadAssetAtPath<T>(string path) where T : UnityEngine.Object => null;
        public static bool IsValidFolder(string path) => true;
        public static string CreateFolder(string parent, string name) => string.Empty;
        public static void CreateAsset(UnityEngine.Object asset, string path) { }
        public static void SaveAssets() { }
        public static void Refresh() { }
        public static void ImportPackage(string packagePath, bool interactive) { }
    }
    public static class EditorUtility { public static void SetDirty(UnityEngine.Object asset) { } }
}

namespace UnityEditor.Build.Reporting
{
    public enum BuildResult { Succeeded, Failed }
    public struct BuildSummary { public BuildResult result; public ulong totalSize; }
    public sealed class BuildReport { public BuildSummary summary; }
}

namespace UnityEditor.PackageManager
{
    public sealed class PackageInfo
    {
        public string name { get; set; }
        public string resolvedPath { get; set; }
        public static PackageInfo[] GetAllRegisteredPackages() => Array.Empty<PackageInfo>();
    }
}

namespace UnityEditor.SceneManagement
{
    using UnityEngine.SceneManagement;
    public enum NewSceneSetup { EmptyScene }
    public enum NewSceneMode { Single }
    public static class EditorSceneManager
    {
        public static Scene NewScene(NewSceneSetup setup, NewSceneMode mode) => new Scene();
        public static bool SaveScene(Scene scene, string path) => true;
    }
}
