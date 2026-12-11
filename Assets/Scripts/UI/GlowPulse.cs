using UnityEngine;
using UnityEngine.UI;

namespace TheRPS.UI
{
    public class GlowPulse : MonoBehaviour
    {
        [SerializeField] private Graphic glow;
        [SerializeField] private Selectable target;
        [SerializeField] private float minAlpha = 0.18f;
        [SerializeField] private float maxAlpha = 0.6f;
        [SerializeField] private float period = 1.6f;
        [SerializeField] private float scaleAmount = 0.04f;

        private float shown;

        private void OnEnable()
        {
            shown = 0f;
            Apply(0f);
        }

        private void Update()
        {
            bool live = target == null || target.IsInteractable();
            shown = Mathf.MoveTowards(shown, live ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            Apply(shown);
        }

        private void Apply(float strength)
        {
            if (glow == null) return;
            float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / period);
            Color c = glow.color;
            c.a = Mathf.Lerp(minAlpha, maxAlpha, wave) * strength;
            glow.color = c;
            glow.rectTransform.localScale = Vector3.one * (1f + scaleAmount * wave * strength);
        }
    }
}
