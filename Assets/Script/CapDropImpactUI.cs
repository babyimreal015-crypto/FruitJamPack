using System.Collections;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(RectTransform))]
public class CapDropImpactUI : MonoBehaviour
{
    [Header("Cap image inside this bottle")]
    [SerializeField] private RectTransform cap = null;
    [SerializeField] private bool playOnEnable = false;

    [Header("Appearance and fall")]
    [SerializeField, Min(0f)] private float startDelay = 0.1f;
    [SerializeField, Min(0f)] private float dropHeight = 90f;
    [SerializeField, Min(0.05f)] private float dropDuration = 0.35f;
    [SerializeField, Min(0f)] private float fadeDuration = 0.1f;
    [SerializeField, Range(-30f, 30f)] private float startTilt = -6f;

    [Header("Impact on the whole bottle")]
    [SerializeField, Min(0f)] private float shakeStrength = 3f;
    [SerializeField, Range(0f, 10f)] private float shakeAngle = 2f;
    [SerializeField, Min(0f)] private float shakeDuration = 0.35f;
    [SerializeField, Range(1f, 15f)] private float shakeFrequency = 8f;
    [SerializeField, Min(0f)] private float capRebound = 3f;

    [Header("Optional events")]
    [SerializeField] private UnityEvent onImpact = new UnityEvent();
    [SerializeField] private UnityEvent onFinished = new UnityEvent();

    private RectTransform bottle;
    private CanvasGroup capVisibility;
    private Vector2 bottlePosition;
    private Quaternion bottleRotation;
    private Vector2 capClosedPosition;
    private Quaternion capClosedRotation;
    private Coroutine routine;
    private bool ready;
    private Vector3 bottleScale;

    private void Awake()
    {
        bottle = (RectTransform)transform;
        if (cap == null || cap == bottle || !cap.IsChildOf(bottle))
        {
            Debug.LogError("CapDropImpactUI: gan Cap la Image nap nam BEN TRONG BottleRoot.", this);
            enabled = false;
            return;
        }

        bottlePosition = bottle.anchoredPosition;
        bottleRotation = bottle.localRotation;
        bottleScale = bottle.localScale;
        capClosedPosition = cap.anchoredPosition;
        capClosedRotation = cap.localRotation;

        capVisibility = cap.GetComponent<CanvasGroup>();
        if (capVisibility == null) capVisibility = cap.gameObject.AddComponent<CanvasGroup>();
        capVisibility.blocksRaycasts = false;
        capVisibility.interactable = false;
        ready = true;
        ResetPose(true);
    }

    private void OnEnable()
    {
        if (!ready) return;
        ResetPose(true);
        if (playOnEnable) Play();
    }

    public void Play()
    {
        if (!ready || !isActiveAndEnabled) return;
        StopSequence();
        ResetPose(true);
        routine = StartCoroutine(Sequence());
    }

    public void ResetAnimation()
    {
        if (!ready) return;
        StopSequence();
        ResetPose(true);
    }

    private IEnumerator Sequence()
    {
        if (startDelay > 0f) yield return new WaitForSecondsRealtime(startDelay);

        float elapsed = 0f;
        float fallTime = Mathf.Max(0.05f, dropDuration);
        Quaternion tilted = capClosedRotation * Quaternion.Euler(0f, 0f, startTilt);

        while (elapsed < fallTime)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fallTime);
            cap.anchoredPosition = capClosedPosition + Vector2.up * dropHeight * (1f - t * t);
            cap.localRotation = Quaternion.Slerp(tilted, capClosedRotation, t);
            capVisibility.alpha = fadeDuration <= 0f ? 1f : Mathf.Clamp01(elapsed / fadeDuration);
            if (t >= 1f) break;
            yield return null;
        }

        cap.anchoredPosition = capClosedPosition;
        cap.localRotation = capClosedRotation;
        capVisibility.alpha = 1f;
        onImpact.Invoke();
        if (!isActiveAndEnabled) yield break;

        elapsed = 0f;
        while (elapsed < shakeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, shakeDuration));
            float decay = (1f - t) * (1f - t);
            float phase = elapsed * Mathf.PI * 2f * shakeFrequency;
            float impactTime = Mathf.Min(0.1f, shakeDuration);
            float punch = Mathf.Sin(Mathf.PI * Mathf.Clamp01(elapsed / Mathf.Max(0.001f, impactTime)));

            float x = Mathf.Sin(phase) * shakeStrength * 0.35f * decay;
            float y = -punch * shakeStrength + Mathf.Sin(phase * 0.75f) * shakeStrength * 0.2f * decay;
            bottle.anchoredPosition = bottlePosition + new Vector2(x, y);
            bottle.localRotation = bottleRotation * Quaternion.Euler(0f, 0f, Mathf.Sin(phase) * shakeAngle * decay);

            float squash = elapsed < 0.48f ? Mathf.Sin(elapsed * 25f) * Mathf.Exp(-elapsed * 11f) * 0.08f : 0f;
            bottle.localScale = Vector3.Scale(bottleScale, new Vector3(1f + squash, 1f - squash, 1f));

            float reboundTime = Mathf.Min(0.18f, shakeDuration);
            float bounceT = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, reboundTime));
            float bounce = Mathf.Sin(Mathf.PI * bounceT) * (1f - bounceT) * capRebound;
            cap.anchoredPosition = capClosedPosition + Vector2.up * bounce;
            yield return null;
        }

        ResetPose(false);
        routine = null;
        onFinished.Invoke();
    }

    private void ResetPose(bool hideCap)
    {
        bottle.anchoredPosition = bottlePosition;
        bottle.localRotation = bottleRotation;
        bottle.localScale = bottleScale;
        cap.anchoredPosition = capClosedPosition;
        cap.localRotation = capClosedRotation;
        capVisibility.alpha = hideCap ? 0f : 1f;
    }

    private void StopSequence()
    {
        if (routine == null) return;
        StopCoroutine(routine);
        routine = null;
    }

    private void OnDisable()
    {
        if (!ready) return;
        StopSequence();
        if (bottle != null && cap != null && capVisibility != null)
            ResetPose(false);
    }
}
