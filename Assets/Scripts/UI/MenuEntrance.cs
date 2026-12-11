using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TheRPS.UI
{
    public class MenuEntrance : MonoBehaviour
    {
        [Tooltip("Slide in from the left, in this order.")]
        [SerializeField] private RectTransform[] items = new RectTransform[0];
        [Tooltip("Created at runtime by other scripts (found by name); slide in from the right without fading.")]
        [SerializeField] private string[] rightItemNames = { "Panel_Records" };

        [SerializeField] private float slide = 80f;
        [SerializeField] private float duration = 0.6f;
        [SerializeField] private float stagger = 0.06f;
        [SerializeField] private float firstDelay = 0.2f;

        private readonly List<CanvasGroup> groups = new List<CanvasGroup>();

        private void Start()
        {
            foreach (RectTransform item in items)
            {
                if (item == null)
                {
                    groups.Add(null);
                    continue;
                }

                CanvasGroup group = item.GetComponent<CanvasGroup>();
                if (group == null) group = item.gameObject.AddComponent<CanvasGroup>();
                group.alpha = 0f;
                groups.Add(group);
            }

            StartCoroutine(Play());
        }

        private IEnumerator Play()
        {
            while (IntroSplash.IsCovering) yield return null;

            yield return null;
            Canvas.ForceUpdateCanvases();

            var homes = new Dictionary<RectTransform, Vector3>();
            foreach (RectTransform item in items)
            {
                if (item != null) homes[item] = item.localPosition;
            }

            var rights = new List<RectTransform>();
            foreach (string name in rightItemNames)
            {
                Transform found = transform.Find(name);
                if (found is RectTransform rect)
                {
                    rights.Add(rect);
                    homes[rect] = rect.localPosition;
                }
            }

            int count = items.Length;
            float total = firstDelay + stagger * count + duration;
            for (float t = 0f; t <= total; t += Time.unscaledDeltaTime)
            {
                for (int i = 0; i < count; i++)
                {
                    RectTransform item = items[i];
                    if (item == null) continue;
                    float k = Progress(t - firstDelay - stagger * i);
                    item.localPosition = homes[item] + Vector3.left * (slide * (1f - k));
                    groups[i].alpha = Mathf.Clamp01(k * 1.4f);
                }

                float r = Progress(t - firstDelay - stagger * 2f);
                foreach (RectTransform rect in rights)
                {
                    if (rect != null) rect.localPosition = homes[rect] + Vector3.right * (slide * 2f * (1f - r));
                }

                yield return null;
            }

            foreach (KeyValuePair<RectTransform, Vector3> home in homes)
            {
                if (home.Key != null) home.Key.localPosition = home.Value;
            }

            foreach (CanvasGroup group in groups)
            {
                if (group != null) group.alpha = 1f;
            }
        }

        private float Progress(float elapsed)
        {
            float p = Mathf.Clamp01(elapsed / duration);
            float q = 1f - p;
            return 1f - q * q * q;
        }
    }
}
