using UnityEngine;
using UnityEngine.InputSystem;

namespace TheRPS.Presentation
{
    [RequireComponent(typeof(Camera))]
    public class TableCamera : MonoBehaviour
    {
        [Header("Orbit")]
        [Tooltip("Point the camera orbits around: the middle of the table, a little above the cloth.")]
        [SerializeField] private Vector3 pivot = new Vector3(14.78f, 2.3f, -7.84f);
        [SerializeField] private float degreesPerPixel = 0.25f;
        [SerializeField] private Vector2 pitchLimits = new Vector2(5f, 80f);
        [SerializeField] private Vector2 distanceLimits = new Vector2(3.5f, 11f);
        [SerializeField] private float zoomPerScrollStep = 0.6f;
        [Tooltip("How quickly the camera catches up with the target view (higher = snappier).")]
        [SerializeField] private float smoothing = 10f;

        [Header("Room")]
        [Tooltip("The camera never leaves this box (the casino walls have no colliders).")]
        [SerializeField] private Vector3 roomMin = new Vector3(3.3f, 0.8f, -17.8f);
        [SerializeField] private Vector3 roomMax = new Vector3(25.9f, 11f, -1.2f);

        private Transform seat;
        private bool orbiting;
        private float yaw;
        private float pitch;
        private float distance;

        private Vector3 currentPosition;
        private Quaternion currentRotation;
        private bool initialised;

        private float shakeStrength;
        private float shakeUntil;
        private float shakeDuration;
        private float shakeSeed;

        public void SetSeat(Transform seatAnchor, bool snap)
        {
            seat = seatAnchor;
            orbiting = false;
            if (snap && seat != null)
            {
                currentPosition = seat.position;
                currentRotation = seat.rotation;
                initialised = true;
                ApplyPose(Vector3.zero, Quaternion.identity);
            }
        }

        public void Shake(float strength, float duration)
        {
            float remaining = Time.time < shakeUntil ? shakeStrength * (shakeUntil - Time.time) / Mathf.Max(shakeDuration, 0.01f) : 0f;
            if (strength < remaining) return;

            shakeStrength = strength;
            shakeDuration = duration;
            shakeUntil = Time.time + duration;
            shakeSeed = Random.value * 100f;
        }

        private void LateUpdate()
        {
            if (seat == null) return;

            if (!initialised)
            {
                currentPosition = transform.position;
                currentRotation = transform.rotation;
                initialised = true;
            }

            HandleInput();

            Vector3 targetPosition;
            Quaternion targetRotation;
            if (orbiting)
            {
                Quaternion orbit = Quaternion.Euler(pitch, yaw, 0f);
                Vector3 direction = orbit * Vector3.back;
                float allowed = Mathf.Min(distance, DistanceInsideRoom(direction));
                targetPosition = pivot + direction * allowed;
                targetRotation = Quaternion.LookRotation(pivot - targetPosition);
            }
            else
            {
                targetPosition = seat.position;
                targetRotation = seat.rotation;
            }

            float t = 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime);
            currentPosition = Vector3.Lerp(currentPosition, targetPosition, t);
            currentRotation = Quaternion.Slerp(currentRotation, targetRotation, t);

            Vector3 shakeOffset = Vector3.zero;
            Quaternion shakeTilt = Quaternion.identity;
            if (Time.time < shakeUntil)
            {
                float k = (shakeUntil - Time.time) / Mathf.Max(shakeDuration, 0.01f);
                float s = shakeStrength * k * k;
                float time = Time.time * 28f;
                shakeOffset = new Vector3(Noise(time, 0f), Noise(time, 1f), 0f) * s;
                shakeTilt = Quaternion.Euler(Noise(time, 2f) * s * 12f, Noise(time, 3f) * s * 12f, Noise(time, 4f) * s * 20f);
            }

            ApplyPose(shakeOffset, shakeTilt);
        }

        private void ApplyPose(Vector3 localShake, Quaternion tilt)
        {
            transform.SetPositionAndRotation(currentPosition + currentRotation * localShake, currentRotation * tilt);
        }

        private float Noise(float time, float channel) => Mathf.PerlinNoise(shakeSeed + channel * 7.3f, time) * 2f - 1f;

        private void HandleInput()
        {
            Mouse mouse = Mouse.current;
            Keyboard keyboard = Keyboard.current;

            if (TheRPS.Networking.ChatService.IsTyping) keyboard = null;

            if ((keyboard != null && keyboard.rKey.wasPressedThisFrame) || (mouse != null && mouse.middleButton.wasPressedThisFrame))
            {
                orbiting = false;
                return;
            }

            if (mouse == null) return;

            if (mouse.rightButton.wasPressedThisFrame && !orbiting)
            {
                Vector3 offset = currentPosition - pivot;
                distance = Mathf.Clamp(offset.magnitude, distanceLimits.x, distanceLimits.y);
                yaw = Mathf.Atan2(-offset.x, -offset.z) * Mathf.Rad2Deg;
                pitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(offset.y / Mathf.Max(offset.magnitude, 0.01f), -1f, 1f)) * Mathf.Rad2Deg, pitchLimits.x, pitchLimits.y);
                orbiting = true;
            }

            if (orbiting && mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();
                yaw += delta.x * degreesPerPixel;
                pitch = Mathf.Clamp(pitch - delta.y * degreesPerPixel, pitchLimits.x, pitchLimits.y);
            }

            float scroll = mouse.scroll.ReadValue().y;
            if (orbiting && Mathf.Abs(scroll) > 0.01f)
            {
                distance = Mathf.Clamp(distance - Mathf.Sign(scroll) * zoomPerScrollStep, distanceLimits.x, distanceLimits.y);
            }
        }

        private float DistanceInsideRoom(Vector3 direction)
        {
            float best = float.MaxValue;
            for (int axis = 0; axis < 3; axis++)
            {
                float d = direction[axis];
                if (Mathf.Abs(d) < 1e-4f) continue;
                float limit = d > 0f ? roomMax[axis] : roomMin[axis];
                float t = (limit - pivot[axis]) / d;
                if (t > 0f) best = Mathf.Min(best, t);
            }
            return best;
        }
    }
}
