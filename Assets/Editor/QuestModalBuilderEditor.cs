#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public static class QuestModalBuilderEditor
{
    private const string UiFolder = "Assets/Image/FruitJamGameplayUI";
    private const string RoundedRectPath = UiFolder + "/ui_quest_rounded_rect.png";
    private const string PillPath = UiFolder + "/ui_quest_pill.png";
    private const string MilestoneCardPath = UiFolder + "/ui_quest_milestone_card.png";
    private const string TaskCardPath = UiFolder + "/ui_quest_item_card.png";
    private const string CirclePath = UiFolder + "/ui_quest_circle.png";
    private const string PatternJpgPath = UiFolder + "/quest_pattern.jpg";
    private const string PatternPngPath = UiFolder + "/quest_pattern.png";

    [MenuItem("FruitJam/Build Quest Modal UI (Current Scene)")]
    public static void BuildQuestModalInCurrentScene()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("FruitJam", "Hãy tắt Play Mode trước khi tạo Quest Modal UI.", "OK");
            return;
        }

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("FruitJam", "Không tìm thấy Canvas nào trong Scene hiện tại!", "OK");
            return;
        }

        Transform existing = canvas.transform.Find("QuestModal");
        if (existing != null)
        {
            bool replace = EditorUtility.DisplayDialog(
                "QuestModal đã tồn tại",
                "Trong Canvas đã có sẵn 'QuestModal'. Bạn có muốn tạo lại mới (ghi đè cái cũ) không?",
                "Tạo lại mới",
                "Giữ nguyên");
            if (!replace)
            {
                Selection.activeGameObject = existing.gameObject;
                return;
            }
            Undo.DestroyObjectImmediate(existing.gameObject);
        }

        EnsureGeneratedUiSprites(
            out Sprite roundedRectSprite,
            out Sprite pillSprite,
            out Sprite milestoneSprite,
            out Sprite taskCardSprite,
            out Sprite circleSprite,
            out Sprite patternSprite);

        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/BalooBhaina-Regular SDF.asset");
        Sprite taskIconSprite = LoadLargestSpriteAtPath(UiFolder + "/icon_task.png");
        Sprite basketSprite = LoadLargestSpriteAtPath(UiFolder + "/basket.png");
        Sprite coinSprite = LoadLargestSpriteAtPath(UiFolder + "/coinapple.png");
        Sprite headerBoardSprite = LoadLargestSpriteAtPath(UiFolder + "/boarder_level.png");

        // Auto-detect Canvas scale (Home.unity uses 402x874; Gameplay uses 1080x1920)
        float s = 1f;
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler != null && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize && scaler.referenceResolution.x > 550f)
        {
            s = scaler.referenceResolution.x / 402f;
        }

        // 1. Root Modal (Full screen)
        GameObject modalGo = CreateUiObject("QuestModal", canvas.transform);
        Undo.RegisterCreatedObjectUndo(modalGo, "Build QuestModal UI");
        RectTransform modalRt = modalGo.GetComponent<RectTransform>();
        StretchFull(modalRt, 0f, 0f, 0f, 0f);
        modalRt.SetAsLastSibling();

        // 2. Dim Overlay
        GameObject dimGo = CreateImageObject("DimOverlay", modalRt, null, new Color32(0, 0, 0, 145), Image.Type.Simple);
        StretchFull(dimGo.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
        dimGo.GetComponent<Image>().raycastTarget = true;

        // 3. Main Panel Root
        GameObject panelRootGo = CreateUiObject("PanelRoot", modalRt);
        RectTransform panelRootRt = panelRootGo.GetComponent<RectTransform>();
        panelRootRt.anchorMin = panelRootRt.anchorMax = new Vector2(0.5f, 0.5f);
        panelRootRt.pivot = new Vector2(0.5f, 0.5f);
        panelRootRt.anchoredPosition = new Vector2(0f, -6f * s);
        panelRootRt.sizeDelta = new Vector2(326f * s, 492f * s);

        // 3a. Outer Wooden Border
        GameObject borderGo = CreateImageObject("PanelBorder", panelRootRt, roundedRectSprite, new Color32(186, 110, 54, 255), Image.Type.Sliced);
        StretchFull(borderGo.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
        SetPpuMultiplier(borderGo.GetComponent<Image>(), 1.2f / s);
        AddShadow(borderGo, new Color32(45, 20, 5, 95), new Vector2(0f, -4f * s));
        Outline borderOutline = borderGo.AddComponent<Outline>();
        borderOutline.effectColor = new Color32(110, 58, 22, 220);
        borderOutline.effectDistance = new Vector2(1.5f * s, -1.5f * s);

        // 3b. Inner Cream PanelBg + Mask (clips Pattern cleanly inside rounded corners)
        GameObject panelBgGo = CreateImageObject("PanelBg", panelRootRt, roundedRectSprite, new Color32(252, 242, 223, 255), Image.Type.Sliced);
        float borderInset = 6.5f * s;
        StretchFull(panelBgGo.GetComponent<RectTransform>(), borderInset, borderInset, borderInset, borderInset);
        SetPpuMultiplier(panelBgGo.GetComponent<Image>(), 1.3f / s);
        Mask bgMask = panelBgGo.AddComponent<Mask>();
        bgMask.showMaskGraphic = true;

        // 3c. Tiled Pattern inside PanelBg
        GameObject patternGo = CreateImageObject("Pattern", panelBgGo.GetComponent<RectTransform>(), patternSprite, new Color32(255, 255, 255, 95), Image.Type.Tiled);
        StretchFull(patternGo.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
        Image patternImg = patternGo.GetComponent<Image>();
        patternImg.raycastTarget = false;
        SetPpuMultiplier(patternImg, 3.2f / s);

        // 4. Top Milestone Card (with Picnic Basket)
        GameObject milestoneGo = CreateImageObject("MilestoneCard", panelRootRt, milestoneSprite, Color.white, Image.Type.Sliced);
        RectTransform milestoneRt = milestoneGo.GetComponent<RectTransform>();
        milestoneRt.anchorMin = new Vector2(0f, 1f);
        milestoneRt.anchorMax = new Vector2(1f, 1f);
        milestoneRt.pivot = new Vector2(0.5f, 1f);
        milestoneRt.offsetMin = new Vector2(18f * s, -118f * s);
        milestoneRt.offsetMax = new Vector2(-18f * s, -42f * s);
        SetPpuMultiplier(milestoneGo.GetComponent<Image>(), 1.2f / s);
        AddShadow(milestoneGo, new Color32(85, 65, 35, 65), new Vector2(0f, -3f * s));

        CreateProgressBar(
            "MilestoneProgressBar",
            milestoneRt,
            pillSprite,
            new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f),
            new Vector2(14f * s, -13f * s),
            new Vector2(198f * s, 16f * s),
            0.36f,
            s);

        GameObject basketIconGo = CreateImageObject("MilestoneRewardIcon", milestoneRt, basketSprite, Color.white, Image.Type.Simple);
        RectTransform basketRt = basketIconGo.GetComponent<RectTransform>();
        basketRt.anchorMin = basketRt.anchorMax = new Vector2(1f, 0.5f);
        basketRt.pivot = new Vector2(0.5f, 0.5f);
        basketRt.anchoredPosition = new Vector2(-38f * s, 3f * s);
        basketRt.sizeDelta = new Vector2(68f * s, 68f * s);
        basketIconGo.GetComponent<Image>().preserveAspect = true;
        basketIconGo.GetComponent<Image>().raycastTarget = false;

        // 5. Task List (VerticalLayoutGroup with 4 TaskItems)
        GameObject taskListGo = CreateUiObject("TaskList", panelRootRt);
        RectTransform taskListRt = taskListGo.GetComponent<RectTransform>();
        StretchFull(taskListRt, 18f * s, 20f * s, 18f * s, 140f * s);
        VerticalLayoutGroup vlg = taskListGo.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 12f * s;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childForceExpandWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandHeight = false;

        for (int i = 0; i < 4; i++)
        {
            BuildTaskItemRow(
                i + 1,
                taskListRt,
                taskCardSprite,
                roundedRectSprite,
                pillSprite,
                coinSprite,
                basketSprite,
                font,
                s);
        }

        // 6. Header Board ("Quest"), Top-Left Clipboard Icon & Top-Right Close Button (rendered on top)
        Color headerTint = headerBoardSprite != null ? Color.white : new Color32(168, 94, 42, 255);
        Sprite headerSpr = headerBoardSprite != null ? headerBoardSprite : roundedRectSprite;
        Image.Type headerImgType = headerBoardSprite != null ? Image.Type.Simple : Image.Type.Sliced;

        GameObject headerGo = CreateImageObject("HeaderBoard", panelRootRt, headerSpr, headerTint, headerImgType);
        RectTransform headerRt = headerGo.GetComponent<RectTransform>();
        headerRt.anchorMin = headerRt.anchorMax = new Vector2(0.5f, 1f);
        headerRt.pivot = new Vector2(0.5f, 0.5f);
        headerRt.anchoredPosition = new Vector2(0f, 3f * s);
        headerRt.sizeDelta = new Vector2(174f * s, 52f * s);
        if (headerBoardSprite == null)
        {
            SetPpuMultiplier(headerGo.GetComponent<Image>(), 1.3f / s);
            AddShadow(headerGo, new Color32(45, 20, 5, 95), new Vector2(0f, -2.5f * s));
        }

        GameObject titleTmpGo = CreateTmpText("HeaderTitleText", headerRt, "Quest", font, 27f * s, TextAlignmentOptions.Center);
        StretchFull(titleTmpGo.GetComponent<RectTransform>(), 4f * s, 2f * s, 4f * s, 2f * s);

        // Top-Left Task Clipboard Icon
        GameObject topLeftIconGo = CreateImageObject("TopLeftTaskIcon", panelRootRt, taskIconSprite, Color.white, Image.Type.Simple);
        RectTransform topLeftRt = topLeftIconGo.GetComponent<RectTransform>();
        topLeftRt.anchorMin = topLeftRt.anchorMax = new Vector2(0f, 1f);
        topLeftRt.pivot = new Vector2(0.5f, 0.5f);
        topLeftRt.anchoredPosition = new Vector2(14f * s, -4f * s);
        topLeftRt.sizeDelta = new Vector2(54f * s, 58f * s);
        topLeftRt.localRotation = Quaternion.Euler(0f, 0f, 7f);
        topLeftIconGo.GetComponent<Image>().preserveAspect = true;
        topLeftIconGo.GetComponent<Image>().raycastTarget = false;

        // Top-Right Red Close Button
        GameObject closeBtnGo = CreateImageObject("CloseButton", panelRootRt, circleSprite, new Color32(246, 222, 178, 255), Image.Type.Simple);
        RectTransform closeRt = closeBtnGo.GetComponent<RectTransform>();
        closeRt.anchorMin = closeRt.anchorMax = new Vector2(1f, 1f);
        closeRt.pivot = new Vector2(0.5f, 0.5f);
        closeRt.anchoredPosition = new Vector2(-6f * s, -4f * s);
        closeRt.sizeDelta = new Vector2(40f * s, 40f * s);
        AddShadow(closeBtnGo, new Color32(60, 25, 10, 90), new Vector2(0f, -2f * s));

        GameObject closeInnerGo = CreateImageObject("RedCircle", closeRt, circleSprite, new Color32(228, 62, 54, 255), Image.Type.Simple);
        StretchFull(closeInnerGo.GetComponent<RectTransform>(), 3.5f * s, 3.5f * s, 3.5f * s, 3.5f * s);
        closeInnerGo.GetComponent<Image>().raycastTarget = false;

        GameObject closeLabelGo = CreateTmpText("XText", closeRt, "X", font, 20f * s, TextAlignmentOptions.Center);
        StretchFull(closeLabelGo.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);

        Button closeBtn = closeBtnGo.AddComponent<Button>();
        closeBtn.targetGraphic = closeBtnGo.GetComponent<Image>();
        UnityEventTools.AddBoolPersistentListener(closeBtn.onClick, new UnityAction<bool>(modalGo.SetActive), false);

        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        Selection.activeGameObject = modalGo;
        EditorGUIUtility.PingObject(modalGo);

        Debug.Log("[FruitJam] Đã tạo sẵn Hierarchy 'QuestModal' trong Canvas! Bạn có thể bấm chọn từng object con để thay Source Image tùy ý.");
    }

    private static void BuildTaskItemRow(
        int index,
        RectTransform parent,
        Sprite taskCardSprite,
        Sprite roundedRectSprite,
        Sprite pillSprite,
        Sprite coinSprite,
        Sprite basketSprite,
        TMP_FontAsset font,
        float s)
    {
        GameObject rowGo = CreateImageObject($"TaskItem_{index}", parent, taskCardSprite, Color.white, Image.Type.Sliced);
        RectTransform rowRt = rowGo.GetComponent<RectTransform>();
        rowRt.sizeDelta = new Vector2(0f, 70f * s);
        SetPpuMultiplier(rowGo.GetComponent<Image>(), 1.2f / s);
        AddShadow(rowGo, new Color32(85, 65, 35, 65), new Vector2(0f, -3f * s));

        LayoutElement le = rowGo.AddComponent<LayoutElement>();
        le.preferredHeight = 70f * s;

        // Left Reward Icon(s)
        if (index == 1)
        {
            GameObject r1 = CreateImageObject("RewardIcon_1", rowRt, coinSprite, Color.white, Image.Type.Simple);
            RectTransform r1Rt = r1.GetComponent<RectTransform>();
            r1Rt.anchorMin = r1Rt.anchorMax = new Vector2(0f, 0.5f);
            r1Rt.pivot = new Vector2(0.5f, 0.5f);
            r1Rt.anchoredPosition = new Vector2(21f * s, 0f);
            r1Rt.sizeDelta = new Vector2(26f * s, 26f * s);
            r1.GetComponent<Image>().preserveAspect = true;

            GameObject r2 = CreateImageObject("RewardIcon_2", rowRt, roundedRectSprite, new Color32(196, 188, 160, 255), Image.Type.Sliced);
            RectTransform r2Rt = r2.GetComponent<RectTransform>();
            r2Rt.anchorMin = r2Rt.anchorMax = new Vector2(0f, 0.5f);
            r2Rt.pivot = new Vector2(0.5f, 0.5f);
            r2Rt.anchoredPosition = new Vector2(49f * s, 0f);
            r2Rt.sizeDelta = new Vector2(26f * s, 26f * s);
            SetPpuMultiplier(r2.GetComponent<Image>(), 2.4f / s);
        }
        else
        {
            bool useCoin = index == 2 && coinSprite != null;
            Sprite iconSpr = useCoin ? coinSprite : roundedRectSprite;
            Color iconCol = useCoin ? Color.white : new Color32(196, 188, 160, 255);
            Image.Type iconType = useCoin ? Image.Type.Simple : Image.Type.Sliced;

            GameObject r1 = CreateImageObject("RewardIcon", rowRt, iconSpr, iconCol, iconType);
            RectTransform r1Rt = r1.GetComponent<RectTransform>();
            r1Rt.anchorMin = r1Rt.anchorMax = new Vector2(0f, 0.5f);
            r1Rt.pivot = new Vector2(0.5f, 0.5f);
            r1Rt.anchoredPosition = new Vector2(34f * s, 0f);
            r1Rt.sizeDelta = new Vector2(34f * s, 34f * s);
            r1.GetComponent<Image>().preserveAspect = true;
            if (!useCoin) SetPpuMultiplier(r1.GetComponent<Image>(), 2.0f / s);
        }

        // Title Text ("Text")
        GameObject titleGo = CreateTmpText("TaskText", rowRt, "Text", font, 17f * s, TextAlignmentOptions.MidlineLeft);
        RectTransform titleRt = titleGo.GetComponent<RectTransform>();
        titleRt.anchorMin = titleRt.anchorMax = new Vector2(0f, 0.5f);
        titleRt.pivot = new Vector2(0f, 0.5f);
        titleRt.anchoredPosition = new Vector2(72f * s, 12f * s);
        titleRt.sizeDelta = new Vector2(138f * s, 26f * s);

        // Progress Bar under Text
        CreateProgressBar(
            "ProgressBar",
            rowRt,
            pillSprite,
            new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f),
            new Vector2(72f * s, -13f * s),
            new Vector2(132f * s, 13f * s),
            0.35f,
            s);

        // Right Action Button (Blue on Row 1, Green "Claim" on Rows 2..4)
        bool isBlueGoButton = index == 1;
        Color32 btnCol = isBlueGoButton ? new Color32(30, 164, 248, 255) : new Color32(68, 194, 36, 255);
        string btnName = isBlueGoButton ? "GoButton" : "ClaimButton";

        GameObject btnGo = CreateImageObject(btnName, rowRt, roundedRectSprite, btnCol, Image.Type.Sliced);
        RectTransform btnRt = btnGo.GetComponent<RectTransform>();
        btnRt.anchorMin = btnRt.anchorMax = new Vector2(1f, 0.5f);
        btnRt.pivot = new Vector2(1f, 0.5f);
        btnRt.anchoredPosition = new Vector2(-10f * s, -2f * s);
        btnRt.sizeDelta = new Vector2(60f * s, 32f * s);
        SetPpuMultiplier(btnGo.GetComponent<Image>(), 2.1f / s);
        AddShadow(btnGo, new Color32(20, 75, 15, 110), new Vector2(0f, -2f * s));

        Button btn = btnGo.AddComponent<Button>();
        btn.targetGraphic = btnGo.GetComponent<Image>();

        if (isBlueGoButton)
        {
            GameObject iconChild = CreateImageObject("ButtonIcon", btnRt, basketSprite, Color.white, Image.Type.Simple);
            RectTransform icRt = iconChild.GetComponent<RectTransform>();
            icRt.anchorMin = icRt.anchorMax = new Vector2(0.5f, 0.5f);
            icRt.sizeDelta = new Vector2(22f * s, 22f * s);
            iconChild.GetComponent<Image>().preserveAspect = true;
            iconChild.GetComponent<Image>().raycastTarget = false;
        }
        else
        {
            GameObject claimTxt = CreateTmpText("ClaimText", btnRt, "Claim", font, 13.5f * s, TextAlignmentOptions.Center);
            StretchFull(claimTxt.GetComponent<RectTransform>(), 2f * s, 1f * s, 2f * s, 1f * s);
        }
    }

    private static Slider CreateProgressBar(
        string name,
        RectTransform parent,
        Sprite pillSprite,
        Vector2 anchor,
        Vector2 pivot,
        Vector2 anchoredPos,
        Vector2 size,
        float initialValue,
        float s)
    {
        GameObject barBgGo = CreateImageObject(name, parent, pillSprite, new Color32(89, 95, 76, 255), Image.Type.Sliced);
        RectTransform barBgRt = barBgGo.GetComponent<RectTransform>();
        barBgRt.anchorMin = barBgRt.anchorMax = anchor;
        barBgRt.pivot = pivot;
        barBgRt.anchoredPosition = anchoredPos;
        barBgRt.sizeDelta = size;
        barBgGo.GetComponent<Image>().raycastTarget = false;
        SetPpuMultiplier(barBgGo.GetComponent<Image>(), (32f / Mathf.Max(8f, size.y)));

        GameObject fillAreaGo = CreateUiObject("Fill Area", barBgRt);
        RectTransform fillAreaRt = fillAreaGo.GetComponent<RectTransform>();
        StretchFull(fillAreaRt, 0f, 0f, 0f, 0f);

        GameObject fillGo = CreateImageObject("Fill", fillAreaRt, pillSprite, new Color32(66, 234, 38, 255), Image.Type.Sliced);
        RectTransform fillRt = fillGo.GetComponent<RectTransform>();
        StretchFull(fillRt, 0f, 0f, 0f, 0f);
        fillGo.GetComponent<Image>().raycastTarget = false;
        SetPpuMultiplier(fillGo.GetComponent<Image>(), (32f / Mathf.Max(8f, size.y)));

        Slider slider = barBgGo.AddComponent<Slider>();
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;
        slider.fillRect = fillRt;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = initialValue;
        return slider;
    }

    private static GameObject CreateUiObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = 5; // UI
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.localScale = Vector3.one;
        return go;
    }

    private static GameObject CreateImageObject(string name, Transform parent, Sprite sprite, Color color, Image.Type type)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.layer = 5;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.localScale = Vector3.one;

        Image img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.type = sprite != null ? type : Image.Type.Simple;
        return go;
    }

    private static GameObject CreateTmpText(string name, Transform parent, string text, TMP_FontAsset font, float fontSize, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.layer = 5;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.localScale = Vector3.one;

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = Color.white;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        return go;
    }

    private static void StretchFull(RectTransform rt, float left, float bottom, float right, float top)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    private static void SetPpuMultiplier(Image img, float ppu)
    {
        if (img != null) img.pixelsPerUnitMultiplier = Mathf.Max(0.1f, ppu);
    }

    private static void AddShadow(GameObject go, Color32 color, Vector2 distance)
    {
        Shadow sh = go.AddComponent<Shadow>();
        sh.effectColor = color;
        sh.effectDistance = distance;
    }

    private static Sprite LoadLargestSpriteAtPath(string assetPath)
    {
        if (!File.Exists(assetPath)) return null;
        Object[] all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        Sprite best = null;
        float bestArea = -1f;
        foreach (Object obj in all)
        {
            if (obj is Sprite sp)
            {
                float area = sp.rect.width * sp.rect.height;
                if (area > bestArea)
                {
                    bestArea = area;
                    best = sp;
                }
            }
        }
        return best;
    }

    private static void EnsureGeneratedUiSprites(
        out Sprite roundedRect,
        out Sprite pill,
        out Sprite milestoneCard,
        out Sprite taskCard,
        out Sprite circle,
        out Sprite pattern)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Image"))
            AssetDatabase.CreateFolder("Assets", "Image");
        if (!AssetDatabase.IsValidFolder(UiFolder))
            AssetDatabase.CreateFolder("Assets/Image", "FruitJamGameplayUI");

        bool needRefresh = false;

        if (!File.Exists(RoundedRectPath))
        {
            WriteRoundedGradientPng(RoundedRectPath, 128, 128, 26f, Color.white, Color.white, false);
            needRefresh = true;
        }
        if (!File.Exists(PillPath))
        {
            WriteRoundedGradientPng(PillPath, 96, 32, 15.5f, Color.white, Color.white, false);
            needRefresh = true;
        }
        if (!File.Exists(MilestoneCardPath))
        {
            WriteRoundedGradientPng(
                MilestoneCardPath,
                256,
                96,
                20f,
                new Color32(204, 244, 124, 255),
                new Color32(244, 250, 214, 255),
                true);
            needRefresh = true;
        }
        if (!File.Exists(TaskCardPath))
        {
            WriteRoundedGradientPng(
                TaskCardPath,
                256,
                96,
                20f,
                new Color32(148, 224, 36, 255),
                new Color32(236, 247, 198, 255),
                true);
            needRefresh = true;
        }
        if (!File.Exists(CirclePath))
        {
            WriteRoundedGradientPng(CirclePath, 96, 96, 47f, Color.white, Color.white, false);
            needRefresh = true;
        }

        if (needRefresh)
        {
            AssetDatabase.Refresh();
        }

        ConfigureSlicedSprite(RoundedRectPath, new Vector4(28, 28, 28, 28), TextureWrapMode.Clamp);
        ConfigureSlicedSprite(PillPath, new Vector4(16, 0, 16, 0), TextureWrapMode.Clamp);
        ConfigureSlicedSprite(MilestoneCardPath, new Vector4(24, 24, 24, 24), TextureWrapMode.Clamp);
        ConfigureSlicedSprite(TaskCardPath, new Vector4(24, 24, 24, 24), TextureWrapMode.Clamp);
        ConfigureSlicedSprite(CirclePath, Vector4.zero, TextureWrapMode.Clamp);

        string foundPatternPath = File.Exists(PatternJpgPath) ? PatternJpgPath : (File.Exists(PatternPngPath) ? PatternPngPath : null);
        if (!string.IsNullOrEmpty(foundPatternPath))
        {
            AssetDatabase.ImportAsset(foundPatternPath, ImportAssetOptions.ForceUpdate);
            ConfigureSlicedSprite(foundPatternPath, Vector4.zero, TextureWrapMode.Repeat);
            pattern = AssetDatabase.LoadAssetAtPath<Sprite>(foundPatternPath);
        }
        else
        {
            pattern = null;
        }

        roundedRect = AssetDatabase.LoadAssetAtPath<Sprite>(RoundedRectPath);
        pill = AssetDatabase.LoadAssetAtPath<Sprite>(PillPath);
        milestoneCard = AssetDatabase.LoadAssetAtPath<Sprite>(MilestoneCardPath);
        taskCard = AssetDatabase.LoadAssetAtPath<Sprite>(TaskCardPath);
        circle = AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath);
    }

    private static void ConfigureSlicedSprite(string assetPath, Vector4 border, TextureWrapMode wrapMode)
    {
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp == null) return;

        bool changed = false;
        if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; changed = true; }
        if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; changed = true; }
        if (imp.wrapMode != wrapMode) { imp.wrapMode = wrapMode; changed = true; }
        if (imp.spriteBorder != border) { imp.spriteBorder = border; changed = true; }
        if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; changed = true; }
        if (imp.mipmapEnabled) { imp.mipmapEnabled = false; changed = true; }

        if (changed)
        {
            imp.SaveAndReimport();
        }
    }

    private static void WriteRoundedGradientPng(string path, int width, int height, float radius, Color leftCol, Color rightCol, bool addTopHighlight)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[width * height];

        float halfW = width * 0.5f;
        float halfH = height * 0.5f;
        float innerW = Mathf.Max(0f, halfW - radius - 0.5f);
        float innerH = Mathf.Max(0f, halfH - radius - 0.5f);

        for (int y = 0; y < height; y++)
        {
            float ny = y / Mathf.Max(1f, height - 1f);
            for (int x = 0; x < width; x++)
            {
                float nx = x / Mathf.Max(1f, width - 1f);
                float dx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - halfW) - innerW);
                float dy = Mathf.Max(0f, Mathf.Abs(y + 0.5f - halfH) - innerH);
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(radius + 0.5f - dist);

                Color c = Color.Lerp(leftCol, rightCol, Mathf.SmoothStep(0f, 1f, nx));
                if (addTopHighlight && ny > 0.82f)
                {
                    float hl = Mathf.InverseLerp(0.82f, 0.98f, ny) * 0.16f;
                    c = Color.Lerp(c, Color.white, hl);
                }
                c.a *= alpha;
                pixels[y * width + x] = c;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }
}
#endif
