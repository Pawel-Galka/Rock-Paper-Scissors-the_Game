using TheRPS.Gameplay;
using UnityEngine;

namespace TheRPS.UI
{
    public class HudEntrance : MonoBehaviour
    {
        [SerializeField] private RectTransform[] items = new RectTransform[0];
        [Tooltip("Where each item starts, relative to its place (canvas units).")]
        [SerializeField] private Vector2[] offsets = new Vector2[0];
        [SerializeField] private float duration = 0.7f;
        [SerializeField] private float stagger = 0.07f;

        private Vector3[] homes;
        private float startedAt = -100f;
        private bool running;
        private GamePhase lastPhase = GamePhase.WaitingForPlayers;

        private void Update()
        {
            GameManager game = GameManager.Instance;
            if (game != null && game.IsSpawned)
            {
                GamePhase phase = game.Phase;
                if (phase == GamePhase.Mulligan && lastPhase != GamePhase.Mulligan) Begin();
                lastPhase = phase;
            }

            if (running) Animate();
        }

        private void Begin()
        {
            if (running) Finish();
            homes = new Vector3[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] != null) homes[i] = items[i].localPosition;
            }

            startedAt = Time.unscaledTime;
            running = true;
            Animate();
        }

        private void Animate()
        {
            float t = Time.unscaledTime - startedAt;
            bool done = true;
            for (int i = 0; i < items.Length; i++)
            {
                RectTransform item = items[i];
                if (item == null) continue;
                float p = Mathf.Clamp01((t - stagger * i) / duration);
                if (p < 1f) done = false;

                float q = p - 1f;
                float k = 1f + 2.2f * q * q * q + 1.2f * q * q;
                Vector2 offset = i < offsets.Length ? offsets[i] : Vector2.zero;
                item.localPosition = homes[i] + (Vector3)(offset * (1f - k));
            }

            if (done) Finish();
        }

        private void Finish()
        {
            running = false;
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] != null) items[i].localPosition = homes[i];
            }
        }
    }
}
