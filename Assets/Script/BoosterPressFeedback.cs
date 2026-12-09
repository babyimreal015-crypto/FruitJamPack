using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class BoosterPressFeedback : BaseMeshEffect, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler, ISubmitHandler
{
    private const float PressedScale = 0.91f;
    private const float PressDuration = 0.07f;
    private const float ReleaseDuration = 0.17f;

    private Button button;
    private RectTransform badge;
    private Vector3 badgeRestScale;
    private Vector2 badgeRestPosition;
    private Vector2 badgeOffset;
    private Vector3 restLocalScale = Vector3.one;
    private bool scaleWholeTransform;
    private bool suspendMotion;
    private int? heldPointer;
    private bool animating;
    private float elapsed;
    private float startScale = 1f;
    private float scale = 1f;
    private float hoverScale = 1f;
    private bool hovered;

    /// <summary>
    /// Attaches mesh-only bounce (keeps existing Booster behavior; safely reuses existing component without throwing).
    /// </summary>
    public static BoosterPressFeedback Attach(Button button, RectTransform counter, float hoverScale = 1f)
    {
        if (button == null || button.targetGraphic == null || button.targetGraphic.gameObject != button.gameObject)
            return null;

        var feedback = button.GetComponent<BoosterPressFeedback>();
        if (feedback == null)
            feedback = button.gameObject.AddComponent<BoosterPressFeedback>();

        feedback.button = button;
        feedback.hoverScale = hoverScale;
        feedback.scaleWholeTransform = false;
        var badge = counter != null ? counter.parent as RectTransform : null;
        if (badge != null && badge.parent == button.transform)
            feedback.badge = badge;
        return feedback;
    }

    /// <summary>
    /// Attaches full-Transform bounce so ALL child visuals (Mute OffSlash, X icon, Labels) hover-pop & press-squash together!
    /// </summary>
    public static BoosterPressFeedback AttachTransform(Button button, float hoverScale = 1.07f)
    {
        if (button == null) return null;

        var feedback = button.GetComponent<BoosterPressFeedback>();
        if (feedback == null)
            feedback = button.gameObject.AddComponent<BoosterPressFeedback>();

        feedback.button = button;
        feedback.hoverScale = hoverScale;
        feedback.scaleWholeTransform = true;
        Vector3 cur = button.transform.localScale;
        feedback.restLocalScale = (cur.sqrMagnitude > 0.01f) ? cur : Vector3.one;
        return feedback;
    }

    public void SetSuspended(bool suspended)
    {
        suspendMotion = suspended;
        if (suspended)
        {
            heldPointer = null;
            hovered = false;
            animating = false;
            scale = 1f;
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (suspendMotion || eventData.button != PointerEventData.InputButton.Left || heldPointer.HasValue || !CanPress())
            return;

        heldPointer = eventData.pointerId;
        BeginPress();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && heldPointer == eventData.pointerId)
            heldPointer = null;
    }

    public void OnSubmit(BaseEventData eventData)
    {
        if (!suspendMotion && !heldPointer.HasValue && CanPress()) BeginPress();
    }

    public void OnPointerEnter(PointerEventData eventData) => hovered = true;

    public void OnPointerExit(PointerEventData eventData) => hovered = false;

    private bool CanPress() => button != null && button.isActiveAndEnabled && button.IsInteractable();

    private void BeginPress()
    {
        if (!animating && !scaleWholeTransform && badge != null && graphic != null)
        {
            badgeRestScale = badge.localScale;
            badgeRestPosition = badge.anchoredPosition;
            badgeOffset = (Vector2)badge.localPosition - graphic.rectTransform.rect.center;
        }
        startScale = scale;
        elapsed = 0f;
        animating = true;
    }

    private void Update()
    {
        if (suspendMotion) return;

        float restingScale = hovered && CanPress() ? hoverScale : 1f;
        if (!animating)
        {
            SetScale(Mathf.MoveTowards(scale, restingScale, Time.unscaledDeltaTime * 2.2f));
            return;
        }
        if (heldPointer.HasValue && !CanPress()) heldPointer = null;
        elapsed += Time.unscaledDeltaTime;
        if (heldPointer.HasValue) elapsed = Mathf.Min(elapsed, PressDuration);

        if (elapsed <= PressDuration)
        {
            SetScale(Mathf.SmoothStep(startScale, PressedScale, elapsed / PressDuration));
            return;
        }

        float release = Mathf.Clamp01((elapsed - PressDuration) / ReleaseDuration);
        float tail = release - 1f;
        const float overshoot = 2.1f;
        float eased = 1f + tail * tail * ((overshoot + 1f) * tail + overshoot);
        SetScale(Mathf.LerpUnclamped(PressedScale, restingScale, eased));
        if (release >= 1f) animating = false;
    }

    // Mesh-only scale (used only when scaleWholeTransform == false)
    public override void ModifyMesh(VertexHelper mesh)
    {
        if (scaleWholeTransform || !IsActive() || graphic == null || Mathf.Approximately(scale, 1f)) return;
        Vector3 center = graphic.rectTransform.rect.center;
        UIVertex vertex = default;
        for (int i = 0; i < mesh.currentVertCount; i++)
        {
            mesh.PopulateUIVertex(ref vertex, i);
            vertex.position = center + (vertex.position - center) * scale;
            mesh.SetUIVertex(vertex, i);
        }
    }

    private void SetScale(float value)
    {
        if (Mathf.Approximately(scale, value)) return;
        scale = value;
        if (scaleWholeTransform)
        {
            transform.localScale = restLocalScale * scale;
            return;
        }

        if (graphic != null) graphic.SetVerticesDirty();
        if (badge == null) return;
        badge.localScale = badgeRestScale * scale;
        badge.anchoredPosition = badgeRestPosition + badgeOffset * (scale - 1f);
    }

    private void ResetMotion()
    {
        heldPointer = null;
        hovered = false;
        animating = false;
        scale = 1f;
        if (scaleWholeTransform)
        {
            transform.localScale = restLocalScale;
        }
        else
        {
            if (graphic != null) graphic.SetVerticesDirty();
            if (badge != null)
            {
                badge.localScale = badgeRestScale;
                badge.anchoredPosition = badgeRestPosition;
            }
        }
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) ResetMotion();
    }

    protected override void OnDisable()
    {
        ResetMotion();
        base.OnDisable();
    }
}
