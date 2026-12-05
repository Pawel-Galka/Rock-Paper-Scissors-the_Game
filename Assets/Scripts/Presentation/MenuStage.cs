using System;
using TheRPS.UI;
using UnityEngine;
using MenuScreen = TheRPS.UI.MainMenuConnectionUI.MenuScreen;

namespace TheRPS.Presentation
{
    public class MenuStage : MonoBehaviour
    {
        [Serializable]
        public class Shot
        {
            public MenuScreen screen;
            [Tooltip("Camera position and direction for this screen.")]
            public Transform anchor;
            public float fieldOfView = 40f;
            [Tooltip("The camera slowly swings this many degrees left and right around what it looks at.")]
            public float swingDegrees = 3f;
            [Tooltip("Distance to what the camera looks at (the centre of the swing).")]
            public float focusDistance = 10f;
        }

        [SerializeField] private MainMenuConnectionUI menu;
        [SerializeField] private Camera stageCamera;
        [SerializeField] private Shot[] shots = new Shot[0];

        [Header("Special shots")]
        [Tooltip("Wide, high view shown behind the intro; the camera cranes down from it to the main shot.")]
        [SerializeField] private Transform openingAnchor;
        [Tooltip("Close above the table: the camera dives here when a match starts and pulls back from here after one.")]
        [SerializeField] private Transform tableAnchor;
        [SerializeField] private float tableFieldOfView = 50f;

        [Header("Menu UI")]
        [Tooltip("Faded out while the camera dives into the table.")]
        [SerializeField] private CanvasGroup menuCanvas;

        [Header("Timing")]
        [SerializeField] private float moveSeconds = 1.6f;
        [SerializeField] private float openingSeconds = 2.8f;
        [SerializeField] private float diveSeconds = 1.1f;
        [SerializeField] private float returnSeconds = 2.2f;
        [Tooltip("How high the camera arcs on the way between two shots (metres per 10 m travelled).")]
        [SerializeField] private float arc = 0.6f;

        [Header("Life")]
        [SerializeField] private float swingPeriod = 26f;
        [SerializeField] private float drift = 0.05f;
        [SerializeField] private float driftSpeed = 0.18f;

        private Vector3 fromPosition;
        private Quaternion fromRotation;
        private float fromFov;
        private Shot target;
        private bool targetIsTable;
        private float moveStart;
        private float moveDuration;
        private bool easeIn;
        private bool waitingForIntro;
        private float shake;
        private float menuAlphaTarget = 1f;

        private void Awake()
        {
            if (stageCamera == null) stageCamera = Camera.main;
        }

        private void OnEnable()
        {
            if (menu != null) menu.ScreenChanged += OnScreenChanged;
        }

        private void OnDisable()
        {
            if (menu != null) menu.ScreenChanged -= OnScreenChanged;
        }

        private void Start()
        {
            Shot first = Find(menu != null ? menu.CurrentScreen : MenuScreen.Main);

            if (IntroSplash.IsPlaying && openingAnchor != null)
            {
                Place(openingAnchor.position, openingAnchor.rotation, first.fieldOfView);
                target = first;
                waitingForIntro = true;
                moveDuration = 0f;
            }
            else if (tableAnchor != null)
            {
                Place(tableAnchor.position, tableAnchor.rotation, tableFieldOfView);
                ScreenFader.SetBlack();
                ScreenFader.FadeIn(0.7f, 0.05f);
                MoveTo(first, returnSeconds);
            }
            else
            {
                Place(Pose(first, Time.time).position, Pose(first, Time.time).rotation, first.fieldOfView);
                target = first;
            }
        }

        public void Shake(float strength) => shake = Mathf.Max(shake, strength);

        private void OnScreenChanged(MenuScreen screen)
        {
            if (screen == MenuScreen.Starting)
            {
                Dive();
                return;
            }

            if (targetIsTable)
            {
                menuAlphaTarget = 1f;
                ScreenFader.FadeIn(0.4f);
            }

            MoveTo(Find(screen), moveSeconds);
        }

        private void Dive()
        {
            if (tableAnchor == null) return;

            BeginMove(diveSeconds, easeIn: true);
            targetIsTable = true;
            menuAlphaTarget = 0f;
            ScreenFader.FadeOut(diveSeconds * 0.9f);
        }

        private void MoveTo(Shot shot, float seconds)
        {
            BeginMove(seconds, easeIn: false);
            target = shot;
            targetIsTable = false;
            waitingForIntro = false;
        }

        private void BeginMove(float seconds, bool easeIn)
        {
            Transform cam = stageCamera.transform;
            fromPosition = cam.position;
            fromRotation = cam.rotation;
            fromFov = stageCamera.fieldOfView;
            moveStart = Time.time;
            moveDuration = seconds;
            this.easeIn = easeIn;
        }

        private void LateUpdate()
        {
            if (stageCamera == null) return;

            if (waitingForIntro)
            {
                if (IntroSplash.IsCovering) return;
                MoveTo(target, openingSeconds);
            }

            Pose goal;
            float goalFov;
            if (targetIsTable)
            {
                goal = new Pose(tableAnchor.position, tableAnchor.rotation);
                goalFov = tableFieldOfView;
            }
            else
            {
                goal = Pose(target, Time.time);
                goalFov = target.fieldOfView;
            }

            Vector3 position = goal.position;
            Quaternion rotation = goal.rotation;
            float fov = goalFov;

            float p = moveDuration > 0f ? Mathf.Clamp01((Time.time - moveStart) / moveDuration) : 1f;
            if (p < 1f)
            {
                float k = easeIn ? p * p * p : SmootherStep(p);
                float travelled = Vector3.Distance(fromPosition, goal.position);
                position = Vector3.Lerp(fromPosition, goal.position, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * arc * travelled / 10f);
                rotation = Quaternion.Slerp(fromRotation, goal.rotation, k);
                fov = Mathf.Lerp(fromFov, goalFov, k);
            }

            if (shake > 0.001f)
            {
                float t = Time.time * 40f;
                position += rotation * new Vector3(Mathf.PerlinNoise(t, 0f) - 0.5f, Mathf.PerlinNoise(0f, t) - 0.5f, 0f) * shake;
                shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 0.8f);
            }

            Place(position, rotation, fov);

            if (menuCanvas != null && !Mathf.Approximately(menuCanvas.alpha, menuAlphaTarget))
            {
                menuCanvas.alpha = Mathf.MoveTowards(menuCanvas.alpha, menuAlphaTarget, Time.unscaledDeltaTime * 3f);
                menuCanvas.blocksRaycasts = menuAlphaTarget > 0.5f;
            }
        }

        private Pose Pose(Shot shot, float time)
        {
            Transform anchor = shot.anchor;
            Vector3 focus = anchor.position + anchor.forward * shot.focusDistance;

            float swing = Mathf.Sin(time * Mathf.PI * 2f / swingPeriod) * shot.swingDegrees;
            Quaternion turn = Quaternion.AngleAxis(swing, Vector3.up);
            Vector3 position = focus + turn * (anchor.position - focus);
            Quaternion rotation = turn * anchor.rotation;

            float t = time * driftSpeed;
            position += new Vector3(Mathf.PerlinNoise(t, 3.1f) - 0.5f, Mathf.PerlinNoise(7.7f, t) - 0.5f, 0f) * (drift * 2f);
            rotation *= Quaternion.Euler((Mathf.PerlinNoise(t, 11.3f) - 0.5f) * 0.6f, (Mathf.PerlinNoise(5.9f, t) - 0.5f) * 0.6f, 0f);
            return new Pose(position, rotation);
        }

        private Shot Find(MenuScreen screen)
        {
            foreach (Shot shot in shots)
            {
                if (shot.screen == screen && shot.anchor != null) return shot;
            }

            foreach (Shot shot in shots)
            {
                if (shot.screen == MenuScreen.Main && shot.anchor != null) return shot;
            }

            return shots[0];
        }

        private void Place(Vector3 position, Quaternion rotation, float fov)
        {
            stageCamera.transform.SetPositionAndRotation(position, rotation);
            stageCamera.fieldOfView = fov;
        }

        private static float SmootherStep(float x) => x * x * x * (x * (x * 6f - 15f) + 10f);
    }
}
