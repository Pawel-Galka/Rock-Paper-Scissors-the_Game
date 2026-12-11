using System.Collections;
using TMPro;
using UnityEngine;

namespace TheRPS.UI
{
    [RequireComponent(typeof(TMP_Text))]
    public class NeonFlicker : MonoBehaviour
    {
        [SerializeField] private Vector2 flickerInterval = new Vector2(4f, 9f);
        [Tooltip("Glow power range of the slow breathing.")]
        [SerializeField] private Vector2 glowPower = new Vector2(0.18f, 0.32f);
        [SerializeField] private float breathSeconds = 3.5f;
        [Range(0f, 1f)] [SerializeField] private float dimAlpha = 0.45f;

        private static readonly int GlowPowerId = Shader.PropertyToID("_GlowPower");

        private TMP_Text text;
        private Material material;
        private float baseAlpha;
        private float dip;

        private void Awake()
        {
            text = GetComponent<TMP_Text>();
            baseAlpha = text.color.a;
            if (text.fontSharedMaterial != null && text.fontSharedMaterial.HasProperty(GlowPowerId))
            {
                material = text.fontMaterial;
            }
        }

        private void OnEnable() => StartCoroutine(Flicker());

        private void Update()
        {
            float breath = (Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / breathSeconds) + 1f) * 0.5f;
            if (material != null) material.SetFloat(GlowPowerId, Mathf.Lerp(glowPower.x, glowPower.y, breath) * (1f - dip * 0.8f));

            Color c = text.color;
            c.a = baseAlpha * Mathf.Lerp(1f, dimAlpha, dip);
            text.color = c;
        }

        private IEnumerator Flicker()
        {
            while (true)
            {
                yield return new WaitForSecondsRealtime(Random.Range(flickerInterval.x, flickerInterval.y));

                int blinks = Random.Range(2, 4);
                for (int i = 0; i < blinks; i++)
                {
                    dip = 1f;
                    yield return new WaitForSecondsRealtime(Random.Range(0.04f, 0.09f));
                    dip = 0f;
                    yield return new WaitForSecondsRealtime(Random.Range(0.05f, 0.14f));
                }
            }
        }

        private void OnDestroy()
        {
            if (material != null) Destroy(material);
        }
    }
}
