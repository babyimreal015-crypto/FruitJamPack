using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Pure uGUI dark dim overlay with 2 live-editable rounded-rectangle spotlight cutouts
/// (one around Table_4x4Prefab and one around QueueShelfViewport, matching Coffee Pack's tutorial).
/// Runs in both Edit Mode and Play Mode ([ExecuteAlways]) with zero custom shaders required,
/// and uses ICanvasRaycastFilter so pointer drags pass cleanly through the spotlight windows
/// while dimmed HUD/Boosters stay blocked.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class JamPackSpotlightOverlay : MaskableGraphic, ICanvasRaycastFilter
{
    [Header("Editable Spotlight Hole RectTransforms (Resize directly in Scene View!)")]
    [SerializeField] private RectTransform primaryHole;
    [SerializeField] private float primaryCornerRadius = 42f;
    [SerializeField] private RectTransform secondaryHole;
    [SerializeField] private float secondaryCornerRadius = 34f;

    [Header("Soft Edge & Raycast Blocking")]
    [SerializeField, Range(0f, 16f)] private float innerEdgeFeather = 3f;
    [SerializeField, Range(6, 24)] private int cornerSegments = 14;
    [SerializeField] private bool blockClicksOutsideSpotlights = true;

    private Matrix4x4 cachedPrimaryMatrix;
    private Vector2 cachedPrimarySize;
    private Matrix4x4 cachedSecondaryMatrix;
    private Vector2 cachedSecondarySize;

    public RectTransform PrimaryHole
    {
        get => primaryHole;
        set { primaryHole = value; SetVerticesDirty(); }
    }

    public RectTransform SecondaryHole
    {
        get => secondaryHole;
        set { secondaryHole = value; SetVerticesDirty(); }
    }

    public float PrimaryCornerRadius
    {
        get => primaryCornerRadius;
        set { primaryCornerRadius = value; SetVerticesDirty(); }
    }

    public float SecondaryCornerRadius
    {
        get => secondaryCornerRadius;
        set { secondaryCornerRadius = value; SetVerticesDirty(); }
    }

    public bool BlockClicksOutsideSpotlights
    {
        get => blockClicksOutsideSpotlights;
        set => blockClicksOutsideSpotlights = value;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        SetVerticesDirty();
    }

#if UNITY_EDITOR
    protected override void OnValidate()
    {
        base.OnValidate();
        SetVerticesDirty();
    }
#endif

#if UNITY_EDITOR
    private void LateUpdate()
    {
        // Only poll spotlight RectTransform handles while editing in Unity Editor (0.00ms cost in Android APK!)
        if (Application.isPlaying) return;

        bool changed = false;
        if (primaryHole != null)
        {
            Matrix4x4 m = transform.worldToLocalMatrix * primaryHole.localToWorldMatrix;
            Vector2 sz = primaryHole.rect.size;
            if (m != cachedPrimaryMatrix || sz != cachedPrimarySize)
            {
                cachedPrimaryMatrix = m;
                cachedPrimarySize = sz;
                changed = true;
            }
        }
        if (secondaryHole != null)
        {
            Matrix4x4 m = transform.worldToLocalMatrix * secondaryHole.localToWorldMatrix;
            Vector2 sz = secondaryHole.rect.size;
            if (m != cachedSecondaryMatrix || sz != cachedSecondarySize)
            {
                cachedSecondaryMatrix = m;
                cachedSecondarySize = sz;
                changed = true;
            }
        }
        if (changed)
            SetVerticesDirty();
    }
#endif

    public bool IsRaycastLocationValid(Vector2 sp, Camera eventCamera)
    {
        if (!isActiveAndEnabled || color.a <= 0.02f)
            return false;

        if (IsScreenPointInsideHole(primaryHole, primaryCornerRadius, sp, eventCamera))
            return false; // Let drag/tap pass straight through to Table!

        if (IsScreenPointInsideHole(secondaryHole, secondaryCornerRadius, sp, eventCamera))
            return false; // Let drag/tap pass straight through to Queue Shelf!

        return blockClicksOutsideSpotlights;
    }

    private static bool IsScreenPointInsideHole(RectTransform hole, float radius, Vector2 sp, Camera eventCam)
    {
        if (hole == null || !hole.gameObject.activeInHierarchy) return false;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(hole, sp, eventCam, out Vector2 pt))
            return false;

        Rect r = hole.rect;
        if (!r.Contains(pt)) return false;

        float rad = Mathf.Clamp(radius, 0f, 0.49f * Mathf.Min(r.width, r.height));
        if (rad <= 0.5f) return true;

        Vector2 center = r.center;
        Vector2 half = r.size * 0.5f - new Vector2(rad, rad);
        Vector2 d = new Vector2(Mathf.Abs(pt.x - center.x) - half.x, Mathf.Abs(pt.y - center.y) - half.y);
        Vector2 outside = Vector2.Max(d, Vector2.zero);
        return outside.sqrMagnitude <= rad * rad;
    }

    private struct HoleSpec
    {
        public Rect LocalRect;
        public float Radius;
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect outer = rectTransform.rect;
        if (outer.width <= 1f || outer.height <= 1f || color.a <= 0.001f)
            return;

        Color32 solid = color;
        Color32 clear = new Color32(solid.r, solid.g, solid.b, 0);

        var holes = new List<HoleSpec>(2);
        TryCollectHole(primaryHole, primaryCornerRadius, outer, holes);
        TryCollectHole(secondaryHole, secondaryCornerRadius, outer, holes);

        if (holes.Count == 0)
        {
            AddSolidQuad(vh, outer.xMin, outer.yMin, outer.xMax, outer.yMax, solid);
            return;
        }

        // Sort top-to-bottom by yMax so our horizontal sweep partitions cleanly
        holes.Sort((a, b) => b.LocalRect.yMax.CompareTo(a.LocalRect.yMax));

        // Guard against vertical overlap if someone drags one hole over the other in Scene View
        for (int i = 1; i < holes.Count; i++)
        {
            Rect prev = holes[i - 1].LocalRect;
            Rect cur = holes[i].LocalRect;
            if (cur.yMax > prev.yMin)
            {
                cur.yMax = prev.yMin;
                if (cur.yMax <= cur.yMin + 4f)
                {
                    holes.RemoveAt(i);
                    i--;
                    continue;
                }
                holes[i] = new HoleSpec { LocalRect = cur, Radius = holes[i].Radius };
            }
        }

        float cursorY = outer.yMax;
        int segs = Mathf.Clamp(cornerSegments, 4, 32);

        for (int i = 0; i < holes.Count; i++)
        {
            Rect h = holes[i].LocalRect;
            float r = Mathf.Clamp(holes[i].Radius, 1f, 0.48f * Mathf.Min(h.width, h.height));
            float f = Mathf.Clamp(innerEdgeFeather, 0f, r * 0.65f);

            // 1. Full-width band above this hole
            if (cursorY > h.yMax)
                AddSolidQuad(vh, outer.xMin, h.yMax, outer.xMax, cursorY, solid);

            // 2. Left & right bands beside this hole
            if (h.xMin > outer.xMin)
                AddSolidQuad(vh, outer.xMin, h.yMin, h.xMin, h.yMax, solid);
            if (outer.xMax > h.xMax)
                AddSolidQuad(vh, h.xMax, h.yMin, outer.xMax, h.yMax, solid);

            // 3. Four rounded corner fillets + anti-aliased inner feather arcs
            // Top-Right (0 .. pi/2)
            AddCornerFillet(vh, new Vector2(h.xMax - r, h.yMax - r), new Vector2(h.xMax, h.yMax), r, f, 0f, Mathf.PI * 0.5f, segs, solid, clear);
            // Top-Left (pi/2 .. pi)
            AddCornerFillet(vh, new Vector2(h.xMin + r, h.yMax - r), new Vector2(h.xMin, h.yMax), r, f, Mathf.PI * 0.5f, Mathf.PI, segs, solid, clear);
            // Bottom-Left (pi .. 3pi/2)
            AddCornerFillet(vh, new Vector2(h.xMin + r, h.yMin + r), new Vector2(h.xMin, h.yMin), r, f, Mathf.PI, Mathf.PI * 1.5f, segs, solid, clear);
            // Bottom-Right (3pi/2 .. 2pi)
            AddCornerFillet(vh, new Vector2(h.xMax - r, h.yMin + r), new Vector2(h.xMax, h.yMin), r, f, Mathf.PI * 1.5f, Mathf.PI * 2f, segs, solid, clear);

            // 4. Four straight inner anti-aliasing feather strips connecting the 4 corner arcs
            if (f > 0.1f)
            {
                float xL = h.xMin + r;
                float xR = h.xMax - r;
                float yB = h.yMin + r;
                float yT = h.yMax - r;

                if (xR > xL)
                {
                    // Top straight feather (solid at h.yMax -> clear at h.yMax - f)
                    AddGradientQuad(vh,
                        new Vector2(xL, h.yMax), solid,
                        new Vector2(xR, h.yMax), solid,
                        new Vector2(xR, h.yMax - f), clear,
                        new Vector2(xL, h.yMax - f), clear);

                    // Bottom straight feather (solid at h.yMin -> clear at h.yMin + f)
                    AddGradientQuad(vh,
                        new Vector2(xL, h.yMin + f), clear,
                        new Vector2(xR, h.yMin + f), clear,
                        new Vector2(xR, h.yMin), solid,
                        new Vector2(xL, h.yMin), solid);
                }

                if (yT > yB)
                {
                    // Left straight feather (solid at h.xMin -> clear at h.xMin + f)
                    AddGradientQuad(vh,
                        new Vector2(h.xMin, yT), solid,
                        new Vector2(h.xMin + f, yT), clear,
                        new Vector2(h.xMin + f, yB), clear,
                        new Vector2(h.xMin, yB), solid);

                    // Right straight feather (clear at h.xMax - f -> solid at h.xMax)
                    AddGradientQuad(vh,
                        new Vector2(h.xMax - f, yT), clear,
                        new Vector2(h.xMax, yT), solid,
                        new Vector2(h.xMax, yB), solid,
                        new Vector2(h.xMax - f, yB), clear);
                }
            }

            cursorY = h.yMin;
        }

        // 5. Full-width band below lowest hole
        if (cursorY > outer.yMin)
            AddSolidQuad(vh, outer.xMin, outer.yMin, outer.xMax, cursorY, solid);
    }

    private void TryCollectHole(RectTransform holeRt, float radius, Rect outer, List<HoleSpec> list)
    {
        if (holeRt == null || !holeRt.gameObject.activeInHierarchy) return;

        Vector3[] worldCorners = new Vector3[4];
        holeRt.GetWorldCorners(worldCorners);

        Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
        Vector2 max = new Vector2(float.MinValue, float.MinValue);
        for (int i = 0; i < 4; i++)
        {
            Vector3 local = transform.InverseTransformPoint(worldCorners[i]);
            if (local.x < min.x) min.x = local.x;
            if (local.y < min.y) min.y = local.y;
            if (local.x > max.x) max.x = local.x;
            if (local.y > max.y) max.y = local.y;
        }

        float x0 = Mathf.Clamp(min.x, outer.xMin, outer.xMax);
        float x1 = Mathf.Clamp(max.x, outer.xMin, outer.xMax);
        float y0 = Mathf.Clamp(min.y, outer.yMin, outer.yMax);
        float y1 = Mathf.Clamp(max.y, outer.yMin, outer.yMax);

        if (x1 - x0 > 8f && y1 - y0 > 8f)
        {
            list.Add(new HoleSpec
            {
                LocalRect = Rect.MinMaxRect(x0, y0, x1, y1),
                Radius = radius
            });
        }
    }

    private static void AddSolidQuad(VertexHelper vh, float x0, float y0, float x1, float y1, Color32 col)
    {
        if (x1 <= x0 || y1 <= y0) return;
        int idx = vh.currentVertCount;
        vh.AddVert(new Vector3(x0, y0, 0f), col, Vector4.zero);
        vh.AddVert(new Vector3(x0, y1, 0f), col, Vector4.zero);
        vh.AddVert(new Vector3(x1, y1, 0f), col, Vector4.zero);
        vh.AddVert(new Vector3(x1, y0, 0f), col, Vector4.zero);
        vh.AddTriangle(idx, idx + 1, idx + 2);
        vh.AddTriangle(idx, idx + 2, idx + 3);
    }

    private static void AddGradientQuad(
        VertexHelper vh,
        Vector2 v0, Color32 c0,
        Vector2 v1, Color32 c1,
        Vector2 v2, Color32 c2,
        Vector2 v3, Color32 c3)
    {
        int idx = vh.currentVertCount;
        vh.AddVert(new Vector3(v0.x, v0.y, 0f), c0, Vector4.zero);
        vh.AddVert(new Vector3(v1.x, v1.y, 0f), c1, Vector4.zero);
        vh.AddVert(new Vector3(v2.x, v2.y, 0f), c2, Vector4.zero);
        vh.AddVert(new Vector3(v3.x, v3.y, 0f), c3, Vector4.zero);
        vh.AddTriangle(idx, idx + 1, idx + 2);
        vh.AddTriangle(idx, idx + 2, idx + 3);
    }

    private static void AddCornerFillet(
        VertexHelper vh,
        Vector2 arcCenter,
        Vector2 outerCorner,
        float radius,
        float feather,
        float angleStart,
        float angleEnd,
        int segments,
        Color32 solid,
        Color32 clear)
    {
        int cornerIdx = vh.currentVertCount;
        vh.AddVert(new Vector3(outerCorner.x, outerCorner.y, 0f), solid, Vector4.zero);

        int outerStartIdx = vh.currentVertCount;
        for (int i = 0; i <= segments; i++)
        {
            float a = Mathf.Lerp(angleStart, angleEnd, (float)i / segments);
            Vector2 p = arcCenter + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
            vh.AddVert(new Vector3(p.x, p.y, 0f), solid, Vector4.zero);
        }

        for (int i = 0; i < segments; i++)
        {
            vh.AddTriangle(cornerIdx, outerStartIdx + i, outerStartIdx + i + 1);
        }

        if (feather > 0.1f)
        {
            float innerR = Mathf.Max(0f, radius - feather);
            int innerStartIdx = vh.currentVertCount;
            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.Lerp(angleStart, angleEnd, (float)i / segments);
                Vector2 p = arcCenter + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * innerR;
                vh.AddVert(new Vector3(p.x, p.y, 0f), clear, Vector4.zero);
            }

            for (int i = 0; i < segments; i++)
            {
                int o0 = outerStartIdx + i;
                int o1 = outerStartIdx + i + 1;
                int n0 = innerStartIdx + i;
                int n1 = innerStartIdx + i + 1;
                vh.AddTriangle(o0, o1, n1);
                vh.AddTriangle(o0, n1, n0);
            }
        }
    }
}
