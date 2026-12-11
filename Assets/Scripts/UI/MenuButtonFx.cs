using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheRPS.UI
{
    public class MenuButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform label;
        [Tooltip("Orange bar on the left edge (its width grows on hover).")]
        [SerializeField] private RectTransform accent;
        [Tooltip("Soft fill that fades in on hover.")]
        [SerializeField] private Graphic glow;

        [SerializeField] private float labelShift = 16f;
        [SerializeField] private float accentWidth = 8f;
        [SerializeField] private float glowAlpha = 0.25f;
        [SerializeField] private float pressScale = 0.97f;
        [SerializeField] private float speed = 14f;

        private Selectable selectable;
        private Vector2 labelMin;
        private Vector2 labelMax;
        private bool inside;
        private bool pressed;
        private float hover;
        private float press;

        private void Awake()
        {
            selectable = GetComponent<Selectable>();
            if (label != null)
            {
                labelMin = label.offsetMin;
                labelMax = label.offsetMax;
            }

            Apply();
        }

        private void OnDisable()
        {
            inside = pressed = false;
            hover = press = 0f;
            Apply();
        }

        public void OnPointerEnter(PointerEventData eventData) => inside = true;

        public void OnPointerExit(PointerEventData eventData)
        {
            inside = false;
            pressed = false;
        }

        public void OnPointerDown(PointerEventData eventData) => pressed = eventData.button == PointerEventData.InputButton.Left;

        public void OnPointerUp(PointerEventData eventData) => pressed = false;

        private void Update()
        {
            bool live = selectable == null || selectable.IsInteractable();
            float hoverTarget = live && inside ? 1f : 0f;
            float pressTarget = live && pressed ? 1f : 0f;
            if (Mathf.Approximately(hover, hoverTarget) && Mathf.Approximately(press, pressTarget)) return;

            float step = Time.unscaledDeltaTime * speed;
            hover = Mathf.MoveTowards(hover, hoverTarget, step);
            press = Mathf.MoveTowards(press, pressTarget, step * 2f);
            Apply();
        }

        private void Apply()
        {
            float h = hover * hover * (3f - 2f * hover);

            if (label != null)
            {
                Vector2 shift = new Vector2(labelShift * h, 0f);
                label.offsetMin = labelMin + shift;
                label.offsetMax = labelMax + shift;
            }

            if (accent != null) accent.sizeDelta = new Vector2(accentWidth * h, accent.sizeDelta.y);

            if (glow != null)
            {
                Color c = glow.color;
                c.a = glowAlpha * h;
                glow.color = c;
            }

            transform.localScale = Vector3.one * Mathf.Lerp(1f, pressScale, press);
        }
    }
}
