#if UNITY_STANDALONE || UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;

namespace DigAndWonder
{
    /// <summary>Desktop/Editor: mantém a interface em retrato 9:16 quando a janela é alargada, com faixas escuras nas laterais.</summary>
    public sealed class WindowAspectGuard : MonoBehaviour
    {
        private const float MaximumAspect = 9f / 16f;
        private const float DefaultMatch = 0.5f;

        private CanvasScaler scaler;
        private RectTransform frame, leftBar, rightBar;
        private int width, height;

        /// <summary>Cria a moldura onde toda a UI deve ficar. As faixas são desenhadas depois dela e cobrem o que transbordar.</summary>
        public static Transform Install(GameObject canvasObject, CanvasScaler canvasScaler)
        {
            var guard = canvasObject.AddComponent<WindowAspectGuard>();
            guard.scaler = canvasScaler;
            guard.frame = Stretch("Portrait frame", canvasObject.transform);
            guard.leftBar = Bar("Left side bar", canvasObject.transform);
            guard.rightBar = Bar("Right side bar", canvasObject.transform);
            guard.Apply();
            return guard.frame;
        }

        private static RectTransform Stretch(string name, Transform parent)
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            var rect = (RectTransform)child.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(1f, 1f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static RectTransform Bar(string name, Transform parent)
        {
            RectTransform rect = Stretch(name, parent);
            rect.gameObject.AddComponent<Image>().color = new Color(0.015f, 0.025f, 0.035f, 1f);
            return rect;
        }

        private void Update()
        {
            if (Screen.width != width || Screen.height != height) Apply();
        }

        private void Apply()
        {
            if (Screen.width <= 0 || Screen.height <= 0) return;
            width = Screen.width;
            height = Screen.height;
            float aspect = (float)width / height;
            bool wide = aspect > MaximumAspect;
            float margin = wide ? (1f - MaximumAspect / aspect) * 0.5f : 0f;
            // Em janela larga a escala segue só a altura; a largura sobrando não encolhe a UI.
            scaler.matchWidthOrHeight = wide ? 1f : DefaultMatch;
            frame.anchorMin = new Vector2(margin, 0f);
            frame.anchorMax = new Vector2(1f - margin, 1f);
            leftBar.anchorMax = new Vector2(margin, 1f);
            rightBar.anchorMin = new Vector2(1f - margin, 0f);
        }
    }
}
#endif
