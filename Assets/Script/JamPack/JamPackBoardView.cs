using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Attached to Table_4x4Prefab (or future Table_4x5Prefab, etc.).
/// Drag and resize Cell_c_r RectTransforms directly in the Prefab to match any table art with zero distortion.
/// </summary>
public sealed class JamPackBoardView : MonoBehaviour
{
    [Header("Grid Dimensions")]
    public int Columns = 4;
    public int Rows = 4;

    [Header("Visuals & Hand-Placed Cell Anchors (Row-major: r * Columns + c)")]
    public Image TableImage;
    public RectTransform[] CellAnchors;

    public RectTransform GetCell(int c, int r)
    {
        if (CellAnchors == null || c < 0 || r < 0 || c >= Columns || r >= Rows)
            return null;
        int idx = r * Columns + c;
        return idx >= 0 && idx < CellAnchors.Length ? CellAnchors[idx] : null;
    }
}
