using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FruitJam.JamPack
{
    /// <summary>
    /// Simple 1-Image 4-pose animator for the golden honey bear mascot in CustomerOrderCard.
    /// Supports gentle idle breathing/sway, automatic blinking, and joyful cheer/wave reactions.
    /// </summary>
    public class JamPackMascotAnimator : MonoBehaviour
    {
        [Header("Target UI Image")]
        [SerializeField] private Image mascotImage;

        [Header("4 Bear Poses")]
        [SerializeField] private Sprite idleSprite;
        [SerializeField] private Sprite blinkSprite;
        [SerializeField] private Sprite cheerSprite;
        [SerializeField] private Sprite waveSprite;

        [Header("Idle Motion Tuning")]
        [SerializeField] private float breathSpeed = 2.4f;
        [SerializeField] private float breathScaleY = 0.03f;
        [SerializeField] private float idleTiltSpeed = 1.4f;
        [SerializeField] private float idleTiltAngle = 2.5f;
        [SerializeField] private float idleBobY = 2.0f;

        [Header("Blink Tuning")]
        [SerializeField] private float minBlinkInterval = 2.5f;
        [SerializeField] private float maxBlinkInterval = 4.8f;
        [SerializeField] private float blinkDuration = 0.13f;

        [Header("Cheer Reaction Tuning")]
        [SerializeField] private float cheerDuration = 1.25f;
        [SerializeField] private float cheerJumpY = 0f;
        [SerializeField] private float cheerOffsetY = -6f;
        [SerializeField] private float cheerExtraScale = 1.14f;
        [SerializeField] private float cheerBounceScale = 0.08f;
        [SerializeField] private float cheerPoseSwapInterval = 0.35f;

        private RectTransform targetRect;
        private Vector2 basePos;
        private Vector3 baseScale = Vector3.one;
        private float baseRotZ;

        private bool initialized;
        private bool isCheering;
        private bool isBlinking;
        private float nextBlinkTime;
        private float blinkEndTime;
        private Coroutine cheerRoutine;

        private void Awake()
        {
            InitializeIfNeeded();
        }

        private void OnEnable()
        {
            InitializeIfNeeded();
            SetSprite(idleSprite);
            ScheduleNextBlink();
        }

        private void InitializeIfNeeded()
        {
            if (initialized)
                return;

            if (mascotImage == null)
                mascotImage = GetComponent<Image>();

            targetRect = mascotImage != null ? mascotImage.rectTransform : transform as RectTransform;
            if (targetRect != null)
            {
                basePos = targetRect.anchoredPosition;
                baseScale = targetRect.localScale;
                baseRotZ = targetRect.localEulerAngles.z;
            }

            initialized = true;
        }

        private void Update()
        {
            if (isCheering || targetRect == null)
                return;

            float t = Time.unscaledTime;

            // Gentle idle breathing + subtle sway
            float breath = Mathf.Sin(t * breathSpeed);
            float tilt = Mathf.Sin(t * idleTiltSpeed) * idleTiltAngle;
            float bob = Mathf.Sin(t * breathSpeed - 0.3f) * idleBobY;

            targetRect.anchoredPosition = basePos + new Vector2(0f, bob);
            targetRect.localScale = new Vector3(
                baseScale.x * (1f - breath * breathScaleY * 0.35f),
                baseScale.y * (1f + breath * breathScaleY),
                baseScale.z);
            targetRect.localRotation = Quaternion.Euler(0f, 0f, baseRotZ + tilt);

            // Auto blink
            if (isBlinking)
            {
                if (t >= blinkEndTime)
                {
                    isBlinking = false;
                    SetSprite(idleSprite);
                    ScheduleNextBlink();
                }
            }
            else if (t >= nextBlinkTime && blinkSprite != null)
            {
                isBlinking = true;
                blinkEndTime = t + blinkDuration;
                SetSprite(blinkSprite);
            }
        }

        private void ScheduleNextBlink()
        {
            nextBlinkTime = Time.unscaledTime + Random.Range(minBlinkInterval, maxBlinkInterval);
        }

        /// <summary>
        /// Plays a joyful cheer & wave reaction when a jam basket is delivered or a level is won.
        /// </summary>
        [ContextMenu("Test Cheer")]
        public void PlayCheer()
        {
            if (!gameObject.activeInHierarchy)
                return;

            InitializeIfNeeded();

            if (cheerRoutine != null)
                StopCoroutine(cheerRoutine);

            cheerRoutine = StartCoroutine(CheerCoroutine());
        }

        private IEnumerator CheerCoroutine()
        {
            isCheering = true;
            isBlinking = false;

            SetSprite(cheerSprite != null ? cheerSprite : idleSprite);

            float elapsed = 0f;
            while (elapsed < cheerDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                ApplyCheerPose(elapsed);
                yield return null;
            }

            isCheering = false;
            cheerRoutine = null;
            SetSprite(idleSprite);
            ScheduleNextBlink();
        }

        private void ApplyCheerPose(float elapsed)
        {
            if (targetRect == null)
                return;

            float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, cheerDuration));
            float env = u < 0.12f
                ? Mathf.SmoothStep(0f, 1f, u / 0.12f)
                : (u > 0.85f ? Mathf.SmoothStep(1f, 0f, (u - 0.85f) / 0.15f) : 1f);

            // Simple 3-bounce hop in place (no tilt, no pose swapping)
            float bounce = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 3f)) * env;

            targetRect.anchoredPosition = basePos + new Vector2(0f, cheerOffsetY + bounce * cheerJumpY);
            targetRect.localScale = new Vector3(
                baseScale.x * cheerExtraScale * (1f - bounce * cheerBounceScale * 0.4f),
                baseScale.y * cheerExtraScale * (1f + bounce * cheerBounceScale),
                baseScale.z);
            targetRect.localRotation = Quaternion.Euler(0f, 0f, baseRotZ);
        }

        private void SetSprite(Sprite sprite)
        {
            if (mascotImage != null && sprite != null && mascotImage.sprite != sprite)
                mascotImage.sprite = sprite;
        }

#if UNITY_EDITOR
        public float CheerDuration => cheerDuration;

        public void EditorBeginPreview()
        {
            initialized = false;
            InitializeIfNeeded();
            isCheering = false;
            isBlinking = false;
            SetSprite(idleSprite);
        }

        public void EditorTickIdle(float t)
        {
            if (targetRect == null) return;

            float breath = Mathf.Sin(t * breathSpeed);
            float tilt = Mathf.Sin(t * idleTiltSpeed) * idleTiltAngle;
            float bob = Mathf.Sin(t * breathSpeed - 0.3f) * idleBobY;

            targetRect.anchoredPosition = basePos + new Vector2(0f, bob);
            targetRect.localScale = new Vector3(
                baseScale.x * (1f - breath * breathScaleY * 0.35f),
                baseScale.y * (1f + breath * breathScaleY),
                baseScale.z);
            targetRect.localRotation = Quaternion.Euler(0f, 0f, baseRotZ + tilt);

            // Periodic blink every ~2.8s in preview
            float cycle = t % 2.8f;
            SetSprite((cycle > 2.65f && blinkSprite != null) ? blinkSprite : idleSprite);
        }

        public void EditorTickCheer(float elapsed)
        {
            SetSprite(cheerSprite != null ? cheerSprite : idleSprite);
            ApplyCheerPose(elapsed);
        }

        public void EditorStopPreview()
        {
            if (targetRect != null && initialized)
            {
                targetRect.anchoredPosition = basePos;
                targetRect.localScale = baseScale;
                targetRect.localRotation = Quaternion.Euler(0f, 0f, baseRotZ);
            }
            SetSprite(idleSprite);
            initialized = false;
        }
#endif
    }
}
