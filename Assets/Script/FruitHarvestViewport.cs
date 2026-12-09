using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public sealed class FruitHarvestViewport : MonoBehaviour
{
    [SerializeField] private RectTransform orchardFrame, orchardEdge;
    private RectTransform view, canvasRect;
    private Rect lastSafeArea;
    private Vector2 lastCanvasSize;

    private void OnEnable()
    {
        view = (RectTransform)transform;
        canvasRect = (RectTransform)transform.parent;
        lastCanvasSize = Vector2.zero;
        Fit();
    }

    private void LateUpdate() => Fit();

    private void Fit()
    {
        Rect safe = Screen.safeArea;
        Vector2 canvasSize = canvasRect.rect.size;
        if (safe == lastSafeArea && canvasSize == lastCanvasSize) return;
        lastSafeArea = safe;
        lastCanvasSize = canvasSize;
        if (safe.width <= 0f || safe.height <= 0f) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, safe.min, null, out Vector2 min);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, safe.max, null, out Vector2 max);
        Vector2 size = max - min;
        float scale = Mathf.Min(size.x / view.rect.width, size.y / view.rect.height);
        view.anchoredPosition = (min + max) * .5f - canvasRect.rect.center;
        view.localScale = Vector3.one * scale;

        Rect canvas = canvasRect.rect;
        float bottom = canvasRect.InverseTransformPoint(
            orchardEdge.TransformPoint(new Vector3(0f, orchardEdge.rect.yMin, 0f))).y;
        orchardFrame.anchorMin = new Vector2(0f, Mathf.InverseLerp(canvas.yMin, canvas.yMax, bottom));
    }
}
