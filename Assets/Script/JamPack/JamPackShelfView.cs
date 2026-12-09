using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Attached to QueueShelfPrefab.
/// Drag and resize Slot_0..2 RectTransforms directly in the Prefab to fit any shelf art with zero distortion.
/// </summary>
public sealed class JamPackShelfView : MonoBehaviour
{
    [Header("Visuals & Hand-Placed 3 Tray Slots")]
    public Image ShelfImage;
    public RectTransform[] SlotAnchors = new RectTransform[3];
}
