using System.Collections;
using TheRPS.Cards;
using UnityEngine;

namespace TheRPS.Presentation
{
    [RequireComponent(typeof(Animator))]
    public class HandPuppet : MonoBehaviour
    {
        private static readonly int IdleState = Animator.StringToHash("Idle");
        private static readonly int FistState = Animator.StringToHash("Fist");
        private static readonly int RockState = Animator.StringToHash("Rock");
        private static readonly int PaperState = Animator.StringToHash("Paper");
        private static readonly int ScissorsState = Animator.StringToHash("Scissors");
        private static readonly int GunState = Animator.StringToHash("Gun");

        [Header("Countdown")]
        [SerializeField] private int pumpCount = 3;
        [SerializeField] private float pumpDuration = 1.1f;
        [Tooltip("How high the fist rises on each pump, in world units.")]
        [SerializeField] private float pumpHeight = 0.45f;
        [SerializeField] private float crossFadeSeconds = 0.15f;

        [Header("Reactions")]
        [Tooltip("Optional: material shown for a moment when the hand is hit (a red-tinted copy of the hand material).")]
        [SerializeField] private Material hitFlashMaterial;
        [SerializeField] private float strikeDistance = 0.55f;
        [SerializeField] private float knockbackDistance = 0.7f;
        [SerializeField] private float knockbackSeconds = 0.65f;

        private Animator animator;
        private Renderer[] renderers;
        private Material[] originalMaterials;
        private Vector3 restPosition;
        private Quaternion restRotation;
        private Coroutine routine;
        private Coroutine reaction;
        private Coroutine flash;

        private Vector3 pumpOffset;
        private Vector3 reactionOffset;
        private Quaternion reactionRotation = Quaternion.identity;

        public float ThrowDuration => pumpDuration;

        public Vector3 RestPosition => restPosition;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            restPosition = transform.position;
            restRotation = transform.rotation;
            renderers = GetComponentsInChildren<Renderer>();
            originalMaterials = new Material[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) originalMaterials[i] = renderers[i].sharedMaterial;
        }

        private void LateUpdate()
        {
            transform.SetPositionAndRotation(restPosition + pumpOffset + reactionOffset, restRotation * reactionRotation);
        }

        public void Throw(CardSymbol symbol)
        {
            StopRoutine();
            routine = StartCoroutine(ThrowRoutine(symbol));
        }

        public void Relax()
        {
            StopRoutine();
            animator.CrossFadeInFixedTime(IdleState, 0.35f);
        }

        public void Strike(Vector3 target)
        {
            Vector3 direction = Flat(target - restPosition);
            StartReaction(StrikeRoutine(direction * strikeDistance, 0.07f, 0.3f));
        }

        public void TakeHit(Vector3 from, float power)
        {
            Vector3 away = Flat(restPosition - from);
            float strength = Mathf.Clamp(power, 0.5f, 2.5f);
            StartReaction(KnockbackRoutine(away, strength));
            Flash(0.09f, strength > 1.4f ? 3 : 2);
        }

        public void Bump(Vector3 target)
        {
            Vector3 direction = Flat(target - restPosition);
            StartReaction(StrikeRoutine(direction * strikeDistance * 0.6f, 0.08f, 0.4f, wobble: 6f));
        }

        private IEnumerator ThrowRoutine(CardSymbol symbol)
        {
            animator.CrossFadeInFixedTime(FistState, crossFadeSeconds);

            for (float time = 0f; time < pumpDuration; time += Time.deltaTime)
            {
                float wave = Mathf.Abs(Mathf.Sin(time / pumpDuration * pumpCount * Mathf.PI));
                pumpOffset = Vector3.up * (wave * pumpHeight);
                yield return null;
            }

            pumpOffset = Vector3.zero;

            switch (symbol)
            {
                case CardSymbol.Rock:
                    animator.CrossFade(RockState, crossFadeSeconds, 0, 1f);
                    break;
                case CardSymbol.Paper:
                    animator.CrossFadeInFixedTime(PaperState, crossFadeSeconds);
                    break;
                case CardSymbol.Scissors:
                    animator.CrossFadeInFixedTime(ScissorsState, crossFadeSeconds);
                    break;
                case CardSymbol.Gun:
                    animator.CrossFadeInFixedTime(GunState, crossFadeSeconds);
                    break;
                default:
                    animator.CrossFadeInFixedTime(IdleState, 0.35f);
                    break;
            }

            routine = null;
        }

        private IEnumerator StrikeRoutine(Vector3 lunge, float outSeconds, float backSeconds, float wobble = 0f)
        {
            for (float t = 0f; t < outSeconds; t += Time.deltaTime)
            {
                reactionOffset = lunge * EaseOut(t / outSeconds);
                yield return null;
            }

            for (float t = 0f; t < backSeconds; t += Time.deltaTime)
            {
                float k = t / backSeconds;

                reactionOffset = lunge * (1f - EaseOutBack(k));
                reactionRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(k * Mathf.PI * 4f) * wobble * (1f - k));
                yield return null;
            }

            ClearReaction();
        }

        private IEnumerator KnockbackRoutine(Vector3 away, float strength)
        {
            Vector3 push = away * (knockbackDistance * strength);
            Vector3 axis = Vector3.Cross(Vector3.up, away).normalized;
            if (axis == Vector3.zero) axis = Vector3.right;
            float duration = knockbackSeconds * Mathf.Lerp(0.85f, 1.3f, (strength - 0.5f) / 2f);

            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                float hit = k < 0.12f ? EaseOut(k / 0.12f) : 1f - EaseOutBack((k - 0.12f) / 0.88f);
                float shake = Mathf.Sin(k * Mathf.PI * 9f) * (1f - k);
                reactionOffset = push * hit + Vector3.up * (0.12f * strength * Mathf.Abs(shake));

                reactionRotation = Quaternion.Inverse(restRotation) *
                                   Quaternion.AngleAxis(18f * strength * hit + shake * 9f * strength, axis) *
                                   restRotation;
                yield return null;
            }

            ClearReaction();
        }

        private void Flash(float onSeconds, int blinks)
        {
            if (hitFlashMaterial == null) return;
            if (flash != null) StopCoroutine(flash);
            flash = StartCoroutine(FlashRoutine(onSeconds, blinks));
        }

        private IEnumerator FlashRoutine(float onSeconds, int blinks)
        {
            for (int i = 0; i < blinks; i++)
            {
                SetMaterial(true);
                yield return new WaitForSeconds(onSeconds);
                SetMaterial(false);
                yield return new WaitForSeconds(onSeconds * 0.8f);
            }

            flash = null;
        }

        private void SetMaterial(bool hit)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null) renderers[i].sharedMaterial = hit ? hitFlashMaterial : originalMaterials[i];
            }
        }

        private void StartReaction(IEnumerator motion)
        {
            if (reaction != null) StopCoroutine(reaction);
            ClearReaction();
            reaction = StartCoroutine(motion);
        }

        private void ClearReaction()
        {
            reactionOffset = Vector3.zero;
            reactionRotation = Quaternion.identity;
        }

        private void StopRoutine()
        {
            if (routine == null) return;
            StopCoroutine(routine);
            routine = null;
            pumpOffset = Vector3.zero;
        }

        private void OnDisable()
        {
            SetMaterial(false);
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
        }

        private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            t = Mathf.Clamp01(t);
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }
    }
}
