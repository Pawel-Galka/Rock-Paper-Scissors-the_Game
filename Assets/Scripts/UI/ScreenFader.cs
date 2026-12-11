using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TheRPS.UI
{
    public class ScreenFader : MonoBehaviour
    {
        private const int SortingOrder = 900;

        private static ScreenFader instance;

        private CanvasGroup group;
        private Coroutine routine;

        public static void FadeOut(float seconds) => Instance.Fade(1f, seconds, 0f);

        public static void FadeIn(float seconds, float delay = 0f)
        {
            if (instance != null) instance.Fade(0f, seconds, delay);
        }

        public static void SetBlack()
        {
            ScreenFader fader = Instance;
            if (fader.routine != null) fader.StopCoroutine(fader.routine);
            fader.routine = null;
            fader.Apply(1f);
        }

        private static ScreenFader Instance
        {
            get
            {
                if (instance != null) return instance;

                var go = new GameObject("ScreenFader", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
                DontDestroyOnLoad(go);
                var canvas = go.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = SortingOrder;

                var black = new GameObject("Black", typeof(RectTransform), typeof(Image));
                black.transform.SetParent(go.transform, false);
                var rect = (RectTransform)black.transform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                black.GetComponent<Image>().color = Color.black;

                instance = go.AddComponent<ScreenFader>();
                instance.group = go.GetComponent<CanvasGroup>();
                instance.Apply(0f);
                return instance;
            }
        }

        private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;

        private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (group.alpha > 0.5f) Fade(0f, 0.6f, 0.1f);
        }

        private void Fade(float to, float seconds, float delay)
        {
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(FadeRoutine(to, seconds, delay));
        }

        private IEnumerator FadeRoutine(float to, float seconds, float delay)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);

            float from = group.alpha;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = t / seconds;
                Apply(Mathf.Lerp(from, to, k * k * (3f - 2f * k)));
                yield return null;
            }

            Apply(to);
            routine = null;
        }

        private void Apply(float alpha)
        {
            group.alpha = alpha;
            group.blocksRaycasts = alpha > 0.5f;
            group.interactable = false;
        }
    }
}
