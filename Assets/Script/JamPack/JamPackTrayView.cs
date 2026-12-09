using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class JamPackTrayView : MonoBehaviour
{
    [SerializeField] private RectTransform rect;
    [SerializeField] private Image trayImage;
    [SerializeField] private RectTransform[] jarRoots = new RectTransform[JamTrayData.Capacity];
    [SerializeField] private Image[] jarImages = new Image[JamTrayData.Capacity];
    [SerializeField] private Image[] capImages = new Image[JamTrayData.Capacity];

    private RectTransform coverBoxRoot;
    public RectTransform Rect => rect != null ? rect : (rect = GetComponent<RectTransform>());
    public Image TrayImage => trayImage != null ? trayImage : (trayImage = GetComponent<Image>());
    public RectTransform[] JarRoots => jarRoots;
    public Image[] JarImages => jarImages;
    public Image[] CapImages => capImages;

    public RectTransform CoverBoxRoot
    {
        get
        {
            if (coverBoxRoot == null)
            {
                Transform found = transform.Find("CoverBox");
                if (found != null) coverBoxRoot = found as RectTransform;
            }
            return coverBoxRoot;
        }
    }

    public bool HasCoverBox => CoverBoxRoot != null;

    public void SetCoverLocked(bool locked)
    {
        RectTransform cb = CoverBoxRoot;
        if (cb != null && cb.gameObject.activeSelf != locked)
            cb.gameObject.SetActive(locked);
    }

    public void SetTrayTint(Color tint)
    {
        if (TrayImage != null)
            TrayImage.color = tint;
    }

    public void BindPrefabRefs(RectTransform r, Image img, RectTransform[] roots, Image[] jars, Image[] caps)
    {
        rect = r;
        trayImage = img;
        jarRoots = roots;
        jarImages = jars;
        capImages = caps;
    }

    public void BindLookups(Func<JamFlavor, Sprite> getJarSprite, Func<JamFlavor, Sprite> getCapSprite, Func<(Sprite sprite, bool isPlaceholder, TMP_FontAsset font)> getMysteryInfo = null)
    {
        jarLookup = getJarSprite;
        capLookup = getCapSprite;
        mysteryLookup = getMysteryInfo;
    }

    public void FitToSize(Vector2 targetSize)
    {
        RectTransform rt = Rect;
        Vector2 baseSize = rt.sizeDelta;
        if (baseSize.x > 1f && baseSize.y > 1f)
        {
            float sx = targetSize.x / baseSize.x;
            float sy = targetSize.y / baseSize.y;
            float s = Mathf.Min(sx, sy);
            rt.localScale = new Vector3(s, s, 1f);
        }
    }

    // Calibrated 2x3 circular hole centers for JamTray6Slot.png (551x273) in normalized Rect offsets (-0.5..+0.5)
    private static readonly Vector2[] SlotNormalizedOffsets =
    {
        new Vector2(-0.275f,  0.22f),
        new Vector2( 0.000f,  0.22f),
        new Vector2( 0.275f,  0.22f),
        new Vector2(-0.285f, -0.06f),
        new Vector2( 0.000f, -0.06f),
        new Vector2( 0.285f, -0.06f),
    };

    public static JamPackTrayView Create(
        Transform parent,
        string name,
        Sprite traySprite,
        Vector2 traySize,
        Func<JamFlavor, Sprite> getJarSprite,
        Func<JamFlavor, Sprite> getCapSprite)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(JamPackTrayView));
        go.layer = parent.gameObject.layer;
        var view = go.GetComponent<JamPackTrayView>();
        view.rect = go.GetComponent<RectTransform>();
        view.rect.SetParent(parent, false);
        view.rect.sizeDelta = traySize;

        view.trayImage = go.GetComponent<Image>();
        view.trayImage.sprite = traySprite;
        view.trayImage.preserveAspect = true;
        view.trayImage.raycastTarget = false;

        float jarDiameter = traySize.x * 0.34f;
        Vector2 jarSize = new Vector2(jarDiameter, jarDiameter);

        // Create row 0 (back 3 holes) first, then row 1 (front 3 holes) for authentic 3/4 Y-sort depth!
        for (int i = 0; i < JamTrayData.Capacity; i++)
        {
            var jarObj = new GameObject($"JarSlot_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            jarObj.layer = go.layer;
            var jr = jarObj.GetComponent<RectTransform>();
            jr.SetParent(view.Rect, false);
            jr.anchorMin = jr.anchorMax = new Vector2(0.5f, 0.5f);
            jr.pivot = new Vector2(0.5f, 0.30f); // Bottom-belly sits inside recessed tray hole, top rim rises above!
            jr.sizeDelta = jarSize;
            jr.anchoredPosition = new Vector2(
                SlotNormalizedOffsets[i].x * traySize.x,
                SlotNormalizedOffsets[i].y * traySize.y);

            var ji = jarObj.GetComponent<Image>();
            ji.preserveAspect = true;
            ji.raycastTarget = false;
            ji.enabled = false;

            var capObj = new GameObject("ClothCap", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            capObj.layer = go.layer;
            var cr = capObj.GetComponent<RectTransform>();
            cr.SetParent(jr, false);
            cr.anchorMin = Vector2.zero;
            cr.anchorMax = Vector2.one;
            cr.offsetMin = Vector2.zero;
            cr.offsetMax = Vector2.zero;

            var ci = capObj.GetComponent<Image>();
            ci.preserveAspect = true;
            ci.raycastTarget = false;
            ci.enabled = false;

            view.JarRoots[i] = jr;
            view.JarImages[i] = ji;
            view.CapImages[i] = ci;
        }

        view.jarLookup = getJarSprite;
        view.capLookup = getCapSprite;
        return view;
    }

    private Func<JamFlavor, Sprite> jarLookup;
    private Func<JamFlavor, Sprite> capLookup;
    private Func<(Sprite sprite, bool isPlaceholder, TMP_FontAsset font)> mysteryLookup;
    private readonly TMP_Text[] mysteryMarks = new TMP_Text[JamTrayData.Capacity];

    public void Resize(Vector2 traySize)
    {
        Rect.sizeDelta = traySize;
        float jarDiameter = traySize.x * 0.34f;
        Vector2 jarSize = new Vector2(jarDiameter, jarDiameter);
        for (int i = 0; i < JamTrayData.Capacity; i++)
        {
            JarRoots[i].sizeDelta = jarSize;
            JarRoots[i].anchoredPosition = new Vector2(
                SlotNormalizedOffsets[i].x * traySize.x,
                SlotNormalizedOffsets[i].y * traySize.y);
        }
    }

    public void Bind(JamTrayData data, bool showCaps = false)
    {
        if (data == null)
        {
            gameObject.SetActive(false);
            return;
        }
        gameObject.SetActive(true);
        // Always default CoverBox OFF when binding a normal tray (unlocked board tray, shelf tray, or drag proxy).
        // Locked board trays explicitly re-enable CoverBox via SetCoverLocked(true).
        SetCoverLocked(false);
        for (int i = 0; i < JamTrayData.Capacity; i++)
        {
            JamFlavor f = data.Slots[i];
            if (f == JamFlavor.None)
            {
                JarImages[i].enabled = false;
                CapImages[i].enabled = false;
                if (mysteryMarks[i] != null) mysteryMarks[i].gameObject.SetActive(false);
            }
            else if (data.HiddenSlots[i])
            {
                var info = mysteryLookup != null ? mysteryLookup.Invoke() : (null, true, null);
                JarImages[i].sprite = info.sprite;
                JarImages[i].enabled = JarImages[i].sprite != null;
                JarRoots[i].localScale = Vector3.one;
                CapImages[i].enabled = false;

                // Show clean '?' mark on white placeholder when no custom Mystery Jar sprite is assigned yet!
                if (info.isPlaceholder)
                {
                    if (mysteryMarks[i] == null)
                    {
                        var qGo = new GameObject("MysteryMark", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                        qGo.layer = gameObject.layer;
                        var qRt = qGo.GetComponent<RectTransform>();
                        qRt.SetParent(JarRoots[i], false);
                        qRt.anchorMin = Vector2.zero;
                        qRt.anchorMax = Vector2.one;
                        qRt.offsetMin = Vector2.zero;
                        qRt.offsetMax = Vector2.zero;
                        var qTxt = qGo.GetComponent<TextMeshProUGUI>();
                        if (info.font != null) qTxt.font = info.font;
                        qTxt.text = "?";
                        qTxt.enableAutoSizing = true;
                        qTxt.fontSizeMin = 14f;
                        qTxt.fontSizeMax = 44f;
                        qTxt.color = new Color32(74, 43, 24, 255);
                        qTxt.alignment = TextAlignmentOptions.Center;
                        qTxt.raycastTarget = false;
                        mysteryMarks[i] = qTxt;
                    }
                    mysteryMarks[i].gameObject.SetActive(true);
                }
                else if (mysteryMarks[i] != null)
                {
                    mysteryMarks[i].gameObject.SetActive(false);
                }
            }
            else
            {
                if (mysteryMarks[i] != null) mysteryMarks[i].gameObject.SetActive(false);
                JarImages[i].sprite = jarLookup?.Invoke(f);
                JarImages[i].enabled = JarImages[i].sprite != null;
                JarRoots[i].localScale = Vector3.one;
                if (showCaps)
                {
                    CapImages[i].sprite = capLookup?.Invoke(f);
                    CapImages[i].enabled = CapImages[i].sprite != null;
                    CapImages[i].rectTransform.localScale = Vector3.one;
                }
                else
                {
                    CapImages[i].enabled = false;
                }
            }
        }
    }

    public Vector3 GetSlotWorldPosition(int slotIndex)
    {
        int clamped = Mathf.Clamp(slotIndex, 0, JamTrayData.Capacity - 1);
        return JarRoots[clamped].position;
    }
}
