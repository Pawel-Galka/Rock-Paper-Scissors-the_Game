using TheRPS.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TheRPS.UI
{
    public class IntroSplash : MonoBehaviour
    {
        [Header("Wiring (set by the builder)")]
        [Tooltip("The intro canvas; inactive in the scene, switched on when the intro plays.")]
        [SerializeField] private GameObject canvasRoot;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform logo;
        [Tooltip("R, P, S - in the order they pop in.")]
        [SerializeField] private TextMeshProUGUI[] letters;

        [Header("Timing (seconds from the start of game_open)")]
        [Tooltip("When each letter starts to pop in: the start of each hit in game_open.")]
        [SerializeField] private float[] popTimes = { 0.02f, 0.35f, 0.69f };
        [Tooltip("How long a letter takes to grow from nothing to full size.")]
        [SerializeField] private float popDuration = 0.2f;
        [Tooltip("How far a letter overshoots its size while popping in (0 = none, 2 = about 13%).")]
        [SerializeField] private float overshoot = 2f;
        [Tooltip("When the logo starts to darken (game_open fades out around 1.25 s).")]
        [SerializeField] private float darkenAt = 1.3f;
        [SerializeField] private float darkenDuration = 0.5f;
        [Tooltip("How long the black takes to fade away from the menu.")]
        [SerializeField] private float revealDuration = 0.6f;

        [Header("Look")]
        [SerializeField] private Color darkColor = Color.black;
        [Tooltip("Logo size at the end of darkening (a slight step back).")]
        [SerializeField] private float darkenedScale = 0.94f;

        private static bool firstSceneLoading;

        public static bool IsCovering { get; private set; }

        public static bool IsPlaying { get; private set; }

        private const double MaxWaitForSound = 3.0;

        private Color letterColor;
        private EventSystem blockedEventSystem;
        private bool played;
        private double waitStart = double.NaN;
        private double clockStart = double.NaN;
        private bool runningAlone;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void OnGameStart()
        {
            firstSceneLoading = true;
            IsCovering = false;
            IsPlaying = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnFirstSceneLoaded() => firstSceneLoading = false;

        private void Awake()
        {
            if (!firstSceneLoading || canvasRoot == null || group == null || letters == null || letters.Length == 0)
            {
                if (firstSceneLoading) Debug.LogWarning("[IntroSplash] Not wired up - run Tools/RPS/Build Intro Splash.");
                enabled = false;
                Destroy(gameObject);
                return;
            }

            letterColor = letters[0].color;
            foreach (TextMeshProUGUI letter in letters) letter.rectTransform.localScale = Vector3.zero;
            group.alpha = 1f;
            group.blocksRaycasts = true;
            canvasRoot.SetActive(true);
            played = true;
            IsCovering = true;
            IsPlaying = true;
        }

        private void Start()
        {
            blockedEventSystem = EventSystem.current != null ? EventSystem.current : FindAnyObjectByType<EventSystem>();
            if (blockedEventSystem != null) blockedEventSystem.enabled = false;
        }

        private void Update()
        {
            float t = (float)IntroTime();

            for (int i = 0; i < letters.Length; i++)
            {
                float popAt = i < popTimes.Length ? popTimes[i] : popTimes[popTimes.Length - 1];
                float p = Mathf.Clamp01((t - popAt) / popDuration);
                float scale = p <= 0f ? 0f : EaseOutBack(p, overshoot);
                letters[i].rectTransform.localScale = new Vector3(scale, scale, 1f);
            }

            float dark = Smooth(Mathf.Clamp01((t - darkenAt) / darkenDuration));
            Color color = Color.Lerp(letterColor, new Color(darkColor.r, darkColor.g, darkColor.b, 0f), dark);
            foreach (TextMeshProUGUI letter in letters) letter.color = color;
            if (logo != null) logo.localScale = Vector3.one * Mathf.Lerp(1f, darkenedScale, dark);

            float reveal = Mathf.Clamp01((t - (darkenAt + darkenDuration)) / revealDuration);
            group.alpha = 1f - Smooth(reveal);
            IsCovering = reveal <= 0f;
            if (reveal >= 1f)
            {
                Finish();
                Destroy(gameObject);
            }
        }

        private void OnDestroy() => Finish();

        private void Finish()
        {
            if (!played) return;
            played = false;
            IsCovering = false;
            IsPlaying = false;
            if (blockedEventSystem != null) blockedEventSystem.enabled = true;
            blockedEventSystem = null;
        }

        private double IntroTime()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (double.IsNaN(waitStart)) waitStart = now;

            if (!runningAlone)
            {
                double played = GameAudio.IntroPosition;
                if (played > 0)
                {
                    double start = now - played;
                    if (double.IsNaN(clockStart) || start < clockStart) clockStart = start;
                }
                else if (double.IsNaN(clockStart))
                {
                    if (played == 0 && now - waitStart < MaxWaitForSound) return -1;
                    runningAlone = true;
                    clockStart = now;
                }
            }

            return now - clockStart;
        }

        private static float EaseOutBack(float p, float s)
        {
            float q = p - 1f;
            return 1f + (s + 1f) * q * q * q + s * q * q;
        }

        private static float Smooth(float p) => p * p * (3f - 2f * p);
    }
}
