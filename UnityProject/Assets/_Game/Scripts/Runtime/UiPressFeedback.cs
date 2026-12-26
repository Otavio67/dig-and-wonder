using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DigAndWonder
{
    /// <summary>
    /// Resposta imediata ao toque (guia, seção 9/10: pressão em 80–120 ms): o botão afunda levemente e volta.
    /// A área de toque e o layout não mudam; só a escala visual do próprio botão.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UiPressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private Button button;
        private bool pressed;
        private float holdTimer;

        /// <summary>Instante (tempo não escalado) do último toque registrado por este componente.</summary>
        public static float LastPressTime { get; private set; }
        /// <summary>Só registra o toque, sem afundar (fundo de painel).</summary>
        public bool Silent;
        /// <summary>Repetição ao segurar: começa após 400 ms e segue a cada 90 ms.</summary>
        public System.Action HoldRepeat;
        /// <summary>O toque atual já repetiu; o clique ao soltar deve ser ignorado.</summary>
        public bool HeldRepeat { get; private set; }

        private void Awake() => button = GetComponent<Button>();

        public void OnPointerDown(PointerEventData eventData)
        {
            LastPressTime = Time.unscaledTime;
            HeldRepeat = false;
            if (Silent || button != null && !button.interactable) return;
            pressed = true;
            GameAudio.Play(GameSound.Botao);
            holdTimer = .4f;
            transform.DOKill(false);
            transform.DOScale(.93f, .08f).SetEase(Ease.OutCubic).SetUpdate(true);
        }

        private void Update()
        {
            if (!pressed || HoldRepeat == null) return;
            holdTimer -= Time.unscaledDeltaTime;
            if (holdTimer > 0f) return;
            holdTimer = .09f;
            HeldRepeat = true;
            HoldRepeat();
        }

        public void OnPointerUp(PointerEventData eventData) => Release();
        public void OnPointerExit(PointerEventData eventData) => Release();

        private void Release()
        {
            if (!pressed) return;
            pressed = false;
            transform.DOKill(false);
            transform.DOScale(1f, .14f).SetEase(Ease.OutBack).SetUpdate(true);
        }

        private void OnDisable()
        {
            pressed = false;
            if (Silent) return;
            transform.DOKill(false);
            transform.localScale = Vector3.one;
        }

        /// <summary>Adiciona o retorno de toque a todos os botões sob <paramref name="scope"/> que ainda não têm um.</summary>
        public static void AttachAll(Transform scope)
        {
            if (scope == null) return;
            foreach (Button target in scope.GetComponentsInChildren<Button>(true))
            {
                if (target == null) continue;
                if (target.GetComponent<UiPressFeedback>() != null || target.GetComponent<WorkshopButtonFeedback>() != null) continue;
                target.gameObject.AddComponent<UiPressFeedback>();
            }
        }
    }
}
