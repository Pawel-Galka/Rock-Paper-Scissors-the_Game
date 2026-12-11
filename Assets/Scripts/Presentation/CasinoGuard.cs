using UnityEngine;

namespace TheRPS.Presentation
{
    [RequireComponent(typeof(Animator))]
    public class CasinoGuard : MonoBehaviour
    {
        private static readonly int IdleState = Animator.StringToHash("Idle");
        private static readonly int RadioState = Animator.StringToHash("Radio");

        [Header("Idle")]
        [Tooltip("Seconds between radio calls (random in this range).")]
        [SerializeField] private Vector2 radioInterval = new Vector2(18f, 40f);
        [SerializeField] private float radioDuration = 9f;

        [Header("Gesture")]
        [SerializeField] private float gestureSeconds = 2.2f;
        [SerializeField] private float blendSeconds = 0.45f;
        [Tooltip("How far the arm reaches towards the target (1 = fully stretched). Lower is more subtle.")]
        [Range(0.3f, 1f)] [SerializeField] private float reach = 0.6f;
        [Range(0f, 1f)] [SerializeField] private float armWeight = 0.75f;
        [Range(0f, 1f)] [SerializeField] private float lookWeight = 0.8f;

        private Animator animator;
        private float nextRadio;
        private float radioEndsAt;

        private Vector3 gestureTarget;
        private float gestureStartedAt = -100f;
        private AvatarIKGoal gestureHand;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            animator.applyRootMotion = false;
        }

        private void Start()
        {
            animator.Play(IdleState, 0, Random.value);
            nextRadio = Time.time + Random.Range(radioInterval.x, radioInterval.y);
        }

        private void Update()
        {
            if (radioEndsAt > 0f && Time.time >= radioEndsAt)
            {
                radioEndsAt = 0f;
                animator.CrossFadeInFixedTime(IdleState, 0.6f);
                nextRadio = Time.time + Random.Range(radioInterval.x, radioInterval.y);
            }
            else if (radioEndsAt <= 0f && Time.time >= nextRadio && !IsGesturing)
            {
                animator.CrossFadeInFixedTime(RadioState, 0.6f);
                radioEndsAt = Time.time + radioDuration;
            }
        }

        private bool IsGesturing => Time.time - gestureStartedAt < gestureSeconds;

        public void GestureAt(Vector3 worldTarget)
        {
            gestureTarget = worldTarget;
            gestureStartedAt = Time.time;

            Vector3 toTarget = worldTarget - transform.position;
            gestureHand = Vector3.Dot(transform.right, toTarget) >= 0f ? AvatarIKGoal.RightHand : AvatarIKGoal.LeftHand;

            if (radioEndsAt > 0f)
            {
                radioEndsAt = 0f;
                animator.CrossFadeInFixedTime(IdleState, 0.3f);
                nextRadio = Time.time + Random.Range(radioInterval.x, radioInterval.y);
            }
        }

        private void OnAnimatorIK(int layerIndex)
        {
            float elapsed = Time.time - gestureStartedAt;
            float blend = Mathf.Clamp01(Mathf.Min(elapsed, gestureSeconds - elapsed) / blendSeconds);
            blend = Mathf.SmoothStep(0f, 1f, blend);

            if (blend <= 0f)
            {
                animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
                animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
                animator.SetLookAtWeight(0f);
                return;
            }

            bool right = gestureHand == AvatarIKGoal.RightHand;
            Transform upperArm = animator.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
            Transform hand = animator.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            Transform lowerArm = animator.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);

            if (upperArm != null && lowerArm != null && hand != null)
            {
                float armLength = Vector3.Distance(upperArm.position, lowerArm.position) +
                                  Vector3.Distance(lowerArm.position, hand.position);
                Vector3 shoulder = upperArm.position;
                Vector3 direction = (gestureTarget - shoulder).normalized;

                Vector3 goal = shoulder + direction * (armLength * reach) + Vector3.down * (armLength * 0.15f);

                animator.SetIKPositionWeight(gestureHand, armWeight * blend);
                animator.SetIKPosition(gestureHand, goal);
            }

            animator.SetLookAtWeight(lookWeight * blend, 0.25f, 0.85f, 1f, 0.6f);
            animator.SetLookAtPosition(gestureTarget);
        }
    }
}
