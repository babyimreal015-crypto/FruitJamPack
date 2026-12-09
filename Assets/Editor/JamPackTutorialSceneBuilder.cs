#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// On-demand Editor tool (FruitJam -> Tutorial menu) to build/open the standalone Tutorial Scene
/// (Assets/Scenes/JamPackTutorial.unity). Does NOT use [InitializeOnLoad] so Play/Stop stays instant!
/// </summary>
public static class JamPackTutorialSceneBuilder
{
    public const string SourceGameplayScenePath = "Assets/Scenes/JamPackGameplay.unity";
    public const string TutorialScenePath = "Assets/Scenes/JamPackTutorial.unity";
    private const string UiFolder = "Assets/Image/FruitJamGameplayUI";
    private const string PadlockPngPath = UiFolder + "/ui_tutorial_padlock.png";
    private const string FingerPngPath = UiFolder + "/finger.png";

    private static bool isBuilding;

    [MenuItem("FruitJam/Tutorial/Mở Scene Hướng Dẫn (JamPackTutorial)", false, 20)]
    public static void OpenTutorialSceneMenu()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("FruitJam", "Hãy tắt Play Mode trước khi chuyển Scene.", "OK");
            return;
        }

        if (!File.Exists(TutorialScenePath))
            BuildStandaloneTutorialSceneAdditive();

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Scene opened = EditorSceneManager.OpenScene(TutorialScenePath, OpenSceneMode.Single);
        PingTutorialObjectsInScene(opened);
    }

    [MenuItem("FruitJam/Tutorial/Đồng Bộ Toàn Bộ Từ JamPackGameplay (JamPackTutorial)", false, 21)]
    public static void RebuildTutorialUiMenu()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("FruitJam", "Hãy tắt Play Mode trước khi đồng bộ Scene Hướng Dẫn.", "OK");
            return;
        }

        if (!File.Exists(SourceGameplayScenePath))
        {
            EditorUtility.DisplayDialog("FruitJam", $"Không tìm thấy {SourceGameplayScenePath}.", "OK");
            return;
        }

        // Preserve any custom Tutorial prompt position from the existing JamPackTutorial scene before syncing
        Vector2? savedPromptPos = null;
        Scene activeBefore = SceneManager.GetActiveScene();
        bool reopenTutorialAfter = activeBefore.IsValid() && activeBefore.path == TutorialScenePath;

        if (reopenTutorialAfter)
        {
            savedPromptPos = TryReadPromptAnchoredPos(activeBefore);
            // Switch temporarily to JamPackGameplay so Unity safely releases JamPackTutorial.unity before overwriting it
            EditorSceneManager.OpenScene(SourceGameplayScenePath, OpenSceneMode.Single);
        }
        else if (activeBefore.IsValid() && activeBefore.path == SourceGameplayScenePath && activeBefore.isDirty)
        {
            EditorSceneManager.SaveScene(activeBefore);
        }

        BuildStandaloneTutorialSceneAdditive(forceRecreateFromGameplay: true, overridePromptPos: savedPromptPos);

        if (reopenTutorialAfter)
        {
            Scene opened = EditorSceneManager.OpenScene(TutorialScenePath, OpenSceneMode.Single);
            PingTutorialObjectsInScene(opened);
        }

        EditorUtility.DisplayDialog(
            "FruitJam Tutorial — Đồng Bộ Hoàn Tất",
            "Đã đồng bộ 100% JamPackTutorial.unity từ bản mới nhất của JamPackGameplay.unity!\n\n" +
            "- Nút Settings góc trên phải + GameplaySettingsDropdown\n" +
            "- Booster 3 Swap Tray mới (thay Magnet cũ) + ổ khóa Tutorial\n" +
            "- WinModal & LoseModal mới + SpriteCatalog đầy đủ\n" +
            "- Giữ nguyên lớp hướng dẫn (bàn tay, spotlight, câu chữ Tutorial)",
            "OK");
    }

    private static Vector2? TryReadPromptAnchoredPos(Scene tutScene)
    {
        if (!tutScene.IsValid() || !tutScene.isLoaded) return null;
        foreach (GameObject root in tutScene.GetRootGameObjects())
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "TutorialPromptText" && t is RectTransform rt)
                    return rt.anchoredPosition;
            }
        }
        return null;
    }

    public static void BuildStandaloneTutorialSceneAdditive(bool forceRecreateFromGameplay = false, Vector2? overridePromptPos = null)
    {
        if (isBuilding || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!File.Exists(SourceGameplayScenePath)) return;

        isBuilding = true;
        try
        {
            Sprite padlockSprite = EnsurePadlockSpriteAsset();

            if (forceRecreateFromGameplay && File.Exists(TutorialScenePath))
                AssetDatabase.DeleteAsset(TutorialScenePath);

            if (!File.Exists(TutorialScenePath))
            {
                if (!AssetDatabase.CopyAsset(SourceGameplayScenePath, TutorialScenePath))
                {
                    Debug.LogError("[FruitJam] Không thể sao chép JamPackGameplay.unity sang JamPackTutorial.unity.");
                    return;
                }
                AssetDatabase.Refresh();
            }

            // Open JamPackTutorial.unity ADDITIVELY so the user's open scene is NEVER lost!
            Scene prevActive = SceneManager.GetActiveScene();
            bool wasAlreadyLoaded = false;
            Scene tutScene = SceneManager.GetSceneByPath(TutorialScenePath);
            if (tutScene.IsValid() && tutScene.isLoaded)
            {
                wasAlreadyLoaded = true;
            }
            else
            {
                tutScene = EditorSceneManager.OpenScene(TutorialScenePath, OpenSceneMode.Additive);
            }

            PopulateTutorialHierarchyInLoadedScene(tutScene, padlockSprite, overridePromptPos);
            EditorSceneManager.SaveScene(tutScene);
            EnsureSceneInBuildSettings(TutorialScenePath);

            if (!wasAlreadyLoaded && prevActive.IsValid() && prevActive != tutScene)
            {
                SceneManager.SetActiveScene(prevActive);
                EditorSceneManager.CloseScene(tutScene, true);
            }

            Debug.Log($"[FruitJam] Đã đồng bộ xong Scene hướng dẫn độc lập: {TutorialScenePath}");
        }
        finally
        {
            isBuilding = false;
        }
    }

    private static void PopulateTutorialHierarchyInLoadedScene(Scene tutScene, Sprite padlockSprite = null, Vector2? overridePromptPos = null)
    {
        if (!tutScene.IsValid() || !tutScene.isLoaded) return;

        if (padlockSprite == null)
            padlockSprite = EnsurePadlockSpriteAsset();

        Sprite fingerSprite = LoadFirstSpriteAtPath(FingerPngPath);
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/BalooBhaina-Regular SDF.asset");

        JamPackGameplayController ctrl = FindComponentInScene<JamPackGameplayController>(tutScene);
        if (ctrl == null)
        {
            Debug.LogError("[FruitJam] Không tìm thấy JamPackGameplayController trong JamPackTutorial.unity.");
            return;
        }

        Canvas canvas = ctrl.GetComponentInChildren<Canvas>(true);
        if (canvas == null) return;

        Transform safeTr = canvas.transform.Find("GameplaySafeContainer");
        RectTransform safeRoot = safeTr != null ? safeTr as RectTransform : canvas.transform as RectTransform;

        // Remove any previous Tutorial layers if rebuilding cleanly
        DestroyChildIfExists(safeRoot, "TutorialDimSpotlight");
        DestroyChildIfExists(safeRoot, "TutorialGuideTop");

        // Locate Table, Shelf, Boosters, FXLayer, and Modals inside GameplaySafeContainer
        JamPackBoardView boardView = ctrl.GetComponentInChildren<JamPackBoardView>(true);
        RectTransform tableRt = boardView != null ? boardView.transform as RectTransform : safeRoot.Find("PackingTable4x4") as RectTransform;

        JamPackShelfView shelfView = ctrl.GetComponentInChildren<JamPackShelfView>(true);
        RectTransform shelfRt = shelfView != null ? shelfView.transform as RectTransform : safeRoot.Find("QueueShelfViewport") as RectTransform;

        RectTransform fxLayerRt = safeRoot.Find("FXAndDragLayer") as RectTransform;
        RectTransform boosterBarRt = safeRoot.Find("BottomBoosterBar") as RectTransform;
        Transform winModalTr = safeRoot.Find("WinModal");

        // Ensure Canvas layout bounds are fresh so spotlight cutouts match Table & Shelf positions accurately
        Canvas.ForceUpdateCanvases();

        // 1. Build TutorialDimSpotlight RIGHT BEFORE FXAndDragLayer
        // (Dims Background, TopHudBar, CustomerOrderCard, and BottomBoosterBar, while keeping FXAndDragLayer above Table_4x4Prefab!)
        var dimGo = new GameObject("TutorialDimSpotlight", typeof(RectTransform), typeof(CanvasRenderer), typeof(JamPackSpotlightOverlay));
        dimGo.layer = safeRoot.gameObject.layer;
        RectTransform dimRt = dimGo.GetComponent<RectTransform>();
        dimRt.SetParent(safeRoot, false);
        StretchFull(dimRt);

        if (fxLayerRt != null)
            dimRt.SetSiblingIndex(fxLayerRt.GetSiblingIndex());

        var spotlight = dimGo.GetComponent<JamPackSpotlightOverlay>();
        spotlight.color = new Color(0.06f, 0.035f, 0.02f, 0.74f); // Warm dark espresso dim matching Coffee Pack
        spotlight.raycastTarget = true;

        // 1a. TableSpotlightHole (Editable RectTransform wrapping tightly around the 4x4 wooden table top, above table feet)
        Vector2 tableHolePos = new Vector2(10f, 70f);
        Vector2 tableHoleSize = new Vector2(936f, 780f);
        if (boardView != null && boardView.CellAnchors != null && TryComputeChildrenBoundsInTarget(safeRoot, boardView.CellAnchors, out Vector2 cCenter, out Vector2 cSize))
        {
            // Wrap tightly around all 16 cells + wooden rim + top jar headroom + front wooden apron (above feet)
            tableHolePos = new Vector2(cCenter.x, cCenter.y - 10f);
            tableHoleSize = new Vector2(cSize.x + 96f, cSize.y + 150f);
        }
        else if (tableRt != null)
        {
            ComputeChildRectInTarget(safeRoot, tableRt, out Vector2 tCenter, out Vector2 tSize);
            tableHolePos = new Vector2(tCenter.x, tCenter.y - tSize.y * 0.015f);
            tableHoleSize = new Vector2(tSize.x * 0.935f, tSize.y * 0.655f);
        }
        RectTransform tableHoleRt = CreateSimpleRect("TableSpotlightHole", dimRt, tableHolePos, tableHoleSize);

        // 1b. ShelfSpotlightHole (Editable RectTransform wrapping tightly around the 3-slot wooden queue shelf)
        Vector2 shelfHolePos = new Vector2(0f, -532f);
        Vector2 shelfHoleSize = new Vector2(905f, 250f);
        if (shelfView != null && shelfView.SlotAnchors != null && TryComputeChildrenBoundsInTarget(safeRoot, shelfView.SlotAnchors, out Vector2 sAnchCenter, out Vector2 sAnchSize))
        {
            shelfHolePos = new Vector2(sAnchCenter.x, sAnchCenter.y - 10f);
            shelfHoleSize = new Vector2(sAnchSize.x + 150f, sAnchSize.y + 92f);
        }
        else if (shelfRt != null)
        {
            ComputeChildRectInTarget(safeRoot, shelfRt, out Vector2 sCenter, out Vector2 sSize);
            shelfHolePos = new Vector2(sCenter.x, sCenter.y + sSize.y * 0.03f);
            shelfHoleSize = new Vector2(sSize.x * 0.955f, sSize.y * 0.72f);
        }
        RectTransform shelfHoleRt = CreateSimpleRect("ShelfSpotlightHole", dimRt, shelfHolePos, shelfHoleSize);

        spotlight.PrimaryHole = tableHoleRt;
        spotlight.PrimaryCornerRadius = 46f;
        spotlight.SecondaryHole = shelfHoleRt;
        spotlight.SecondaryCornerRadius = 36f;

        // 2. Add Golden Padlock Icons onto each Booster button under BottomBoosterBar (and track CountBadges to hide during Tutorial)
        var padlockObjs = new List<GameObject>();
        var hiddenBadges = new List<GameObject>();
        if (boosterBarRt != null)
        {
            for (int i = 0; i < boosterBarRt.childCount; i++)
            {
                RectTransform boosterBtn = boosterBarRt.GetChild(i) as RectTransform;
                if (boosterBtn == null) continue;

                DestroyChildIfExists(boosterBtn, "TutorialPadlock");

                // Find existing CountBadge on booster button so Tutorial hides the "2" badge and shows the Padlock instead
                for (int c = 0; c < boosterBtn.childCount; c++)
                {
                    Transform sub = boosterBtn.GetChild(c);
                    if (sub.name.IndexOf("Badge", System.StringComparison.OrdinalIgnoreCase) >= 0
                        || sub.name.IndexOf("Count", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        sub.gameObject.SetActive(false);
                        hiddenBadges.Add(sub.gameObject);
                    }
                }

                var lockGo = new GameObject("TutorialPadlock", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                lockGo.layer = boosterBtn.gameObject.layer;
                RectTransform lockRt = lockGo.GetComponent<RectTransform>();
                lockRt.SetParent(boosterBtn, false);
                lockRt.anchorMin = lockRt.anchorMax = new Vector2(0.5f, 0.5f);
                lockRt.anchoredPosition = new Vector2(64f, -54f);
                lockRt.sizeDelta = new Vector2(68f, 68f);

                Image lockImg = lockGo.GetComponent<Image>();
                lockImg.sprite = padlockSprite;
                lockImg.preserveAspect = true;
                lockImg.raycastTarget = false;

                padlockObjs.Add(lockGo);
            }
        }

        // 3. Build TutorialGuideTop RIGHT AFTER FXAndDragLayer (and BEFORE GameplaySettingsDropdown / WinModal / LoseModal)
        var guideTopGo = new GameObject("TutorialGuideTop", typeof(RectTransform));
        guideTopGo.layer = safeRoot.gameObject.layer;
        RectTransform guideTopRt = guideTopGo.GetComponent<RectTransform>();
        guideTopRt.SetParent(safeRoot, false);
        StretchFull(guideTopRt);

        Transform settingsDropTr = safeRoot.Find("GameplaySettingsDropdown");
        Transform loseModalTr = safeRoot.Find("LoseModal");
        int insertIdx = safeRoot.childCount - 1;
        if (settingsDropTr != null) insertIdx = Mathf.Min(insertIdx, settingsDropTr.GetSiblingIndex());
        if (winModalTr != null) insertIdx = Mathf.Min(insertIdx, winModalTr.GetSiblingIndex());
        if (loseModalTr != null) insertIdx = Mathf.Min(insertIdx, loseModalTr.GetSiblingIndex());
        guideTopRt.SetSiblingIndex(insertIdx);

        // 3a. Golden Prompt Caption ("Sort 6 jars to\npack a BASKET!") — preserves user's custom position (default y=-268)
        var promptGo = new GameObject("TutorialPromptText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(CanvasGroup));
        promptGo.layer = guideTopRt.gameObject.layer;
        RectTransform promptRt = promptGo.GetComponent<RectTransform>();
        promptRt.SetParent(guideTopRt, false);
        promptRt.anchorMin = promptRt.anchorMax = new Vector2(0.5f, 0.5f);
        promptRt.anchoredPosition = overridePromptPos ?? new Vector2(0f, -268f);
        promptRt.sizeDelta = new Vector2(920f, 190f);

        CanvasGroup promptCg = promptGo.GetComponent<CanvasGroup>();
        promptCg.blocksRaycasts = false;
        promptCg.interactable = false;

        var promptTmp = promptGo.GetComponent<TextMeshProUGUI>();
        if (font != null) promptTmp.font = font;
        promptTmp.text = "Sort 6 jars to\npack a BASKET!";
        promptTmp.fontSize = 62f;
        promptTmp.fontStyle = FontStyles.Bold;
        promptTmp.alignment = TextAlignmentOptions.Center;
        promptTmp.lineSpacing = -14f;
        promptTmp.enableVertexGradient = true;
        promptTmp.colorGradient = new VertexGradient(
            new Color32(255, 226, 82, 255),
            new Color32(255, 226, 82, 255),
            new Color32(248, 162, 26, 255),
            new Color32(248, 162, 26, 255));
        promptTmp.color = Color.white;
        promptTmp.outlineWidth = 0.24f;
        promptTmp.outlineColor = new Color32(58, 28, 10, 255);
        promptTmp.raycastTarget = false;

        Shadow promptShadow = promptGo.AddComponent<Shadow>();
        promptShadow.effectColor = new Color32(20, 8, 2, 210);
        promptShadow.effectDistance = new Vector2(0f, -6f);

        // 3b. Animated Gloved Hand ("TutorialHand" using finger.png)
        var handGo = new GameObject("TutorialHand", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        handGo.layer = guideTopRt.gameObject.layer;
        RectTransform handRt = handGo.GetComponent<RectTransform>();
        handRt.SetParent(guideTopRt, false);
        handRt.anchorMin = handRt.anchorMax = new Vector2(0.5f, 0.5f);
        handRt.sizeDelta = new Vector2(215f, 215f);
        handRt.localEulerAngles = new Vector3(0f, 0f, -38f);

        CanvasGroup handCg = handGo.GetComponent<CanvasGroup>();
        handCg.blocksRaycasts = false;
        handCg.interactable = false;

        Image handImg = handGo.GetComponent<Image>();
        handImg.sprite = fingerSprite;
        handImg.preserveAspect = true;
        handImg.raycastTarget = false;

        Shadow handShadow = handGo.AddComponent<Shadow>();
        handShadow.effectColor = new Color32(28, 14, 4, 130);
        handShadow.effectDistance = new Vector2(6f, -10f);

        // 4. Add Edit-Mode static "PreviewTray" visuals at (1,0) [4 jars], (2,2) [4 jars], and 3 shelf slots [2 jars]
        // (JamPackGameplayController automatically clears "PreviewTray" children on Play and spawns live interactive trays!)
        PopulateEditModePreviewTrays(ctrl, boardView, shelfView);

        // Set Top Header & Order Card Count preview in Edit Mode to match Tutorial ("Tutorial", "4")
        UpdateEditModeHeaderAndGoalPreview(ctrl, safeRoot, "Tutorial", 4);

        // 5. Attach & wire JamPackTutorialDirector on JamPackGameplayRoot
        var director = ctrl.GetComponent<JamPackTutorialDirector>();
        if (director == null)
            director = ctrl.gameObject.AddComponent<JamPackTutorialDirector>();

        SerializedObject so = new SerializedObject(director);
        so.FindProperty("gameplayController").objectReferenceValue = ctrl;
        so.FindProperty("spotlightOverlay").objectReferenceValue = spotlight;
        so.FindProperty("handRect").objectReferenceValue = handRt;
        so.FindProperty("handCanvasGroup").objectReferenceValue = handCg;
        so.FindProperty("promptText").objectReferenceValue = promptTmp;
        so.FindProperty("promptCanvasGroup").objectReferenceValue = promptCg;

        SerializedProperty locksProp = so.FindProperty("boosterPadlockObjects");
        locksProp.arraySize = padlockObjs.Count;
        for (int i = 0; i < padlockObjs.Count; i++)
            locksProp.GetArrayElementAtIndex(i).objectReferenceValue = padlockObjs[i];

        SerializedProperty badgesProp = so.FindProperty("hiddenBoosterCountBadges");
        badgesProp.arraySize = hiddenBadges.Count;
        for (int i = 0; i < hiddenBadges.Count; i++)
            badgesProp.GetArrayElementAtIndex(i).objectReferenceValue = hiddenBadges[i];

        SerializedProperty returnHomeProp = so.FindProperty("returnHomeAfterWin");
        if (returnHomeProp != null) returnHomeProp.boolValue = true;
        SerializedProperty nextSceneProp = so.FindProperty("nextSceneAfterWin");
        if (nextSceneProp != null) nextSceneProp.stringValue = "Home";

        so.ApplyModifiedPropertiesWithoutUndo();

        // Position TutorialHand right on Cell (1, 1) for crisp Edit Mode preview matching the Coffee Pack screenshot!
        director.PreviewPoseAtCellInEditor(new Vector2Int(1, 1));

        EditorUtility.SetDirty(ctrl.gameObject);
        EditorSceneManager.MarkSceneDirty(tutScene);
    }

    private static void PopulateEditModePreviewTrays(
        JamPackGameplayController ctrl,
        JamPackBoardView boardView,
        JamPackShelfView shelfView)
    {
        SerializedObject ctrlSo = new SerializedObject(ctrl);
        var trayPrefab = ctrlSo.FindProperty("jamTrayPrefab")?.objectReferenceValue as JamPackTrayView;
        var strawSprite = ctrlSo.FindProperty("jarStrawberry")?.objectReferenceValue as Sprite;
        if (trayPrefab == null) return;

        // Clear & place Edit Mode PreviewTrays on Board: (1,0) [4 jars] and (2,2) [4 jars]
        if (boardView != null && boardView.CellAnchors != null)
        {
            for (int r = 0; r < 4; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    RectTransform cell = boardView.GetCell(c, r);
                    if (cell == null) continue;
                    DestroyChildIfExists(cell, "PreviewTray");

                    if ((c == 1 && r == 0) || (c == 2 && r == 2))
                    {
                        SpawnStaticPreviewTray(trayPrefab, cell, cell.sizeDelta, 1f, 4, strawSprite);
                    }
                }
            }
        }

        // Clear & place Edit Mode PreviewTrays on Queue Shelf: Slots 0, 1, 2 [2 jars each]
        if (shelfView != null && shelfView.SlotAnchors != null)
        {
            for (int i = 0; i < shelfView.SlotAnchors.Length; i++)
            {
                RectTransform slot = shelfView.SlotAnchors[i];
                if (slot == null) continue;
                DestroyChildIfExists(slot, "PreviewTray");
                SpawnStaticPreviewTray(trayPrefab, slot, trayPrefab.Rect.sizeDelta, 0.92f, 2, strawSprite);
            }
        }
    }

    private static void SpawnStaticPreviewTray(
        JamPackTrayView trayPrefab,
        RectTransform parent,
        Vector2 targetSize,
        float explicitScale,
        int jarCount,
        Sprite jarSprite)
    {
        JamPackTrayView inst = Object.Instantiate(trayPrefab, parent);
        inst.name = "PreviewTray";
        inst.Rect.anchoredPosition = Vector2.zero;

        Vector2 baseSize = trayPrefab.Rect.sizeDelta;
        if (targetSize.x > 20f && targetSize.y > 20f && baseSize.x > 1f && baseSize.y > 1f && explicitScale >= 0.99f)
        {
            float s = Mathf.Min(targetSize.x / baseSize.x, targetSize.y / baseSize.y);
            inst.Rect.localScale = new Vector3(s, s, 1f);
        }
        else
        {
            inst.Rect.localScale = Vector3.one * explicitScale;
        }

        if (inst.HasCoverBox)
            inst.SetCoverLocked(false);

        if (inst.JarImages != null)
        {
            for (int j = 0; j < inst.JarImages.Length; j++)
            {
                Image img = inst.JarImages[j];
                if (img == null) continue;
                bool active = j < jarCount;
                img.gameObject.SetActive(active);
                if (active && jarSprite != null)
                    img.sprite = jarSprite;
            }
        }
        if (inst.CapImages != null)
        {
            for (int j = 0; j < inst.CapImages.Length; j++)
            {
                if (inst.CapImages[j] != null)
                    inst.CapImages[j].gameObject.SetActive(false);
            }
        }
    }

    private static void UpdateEditModeHeaderAndGoalPreview(JamPackGameplayController ctrl, RectTransform safeRoot, string title, int basketCount)
    {
        SerializedObject ctrlSo = new SerializedObject(ctrl);
        var titleTmp = ctrlSo.FindProperty("levelTitleText")?.objectReferenceValue as TMP_Text;
        if (titleTmp != null)
        {
            titleTmp.text = title;
            EditorUtility.SetDirty(titleTmp);
        }

        Transform orderCard = safeRoot.Find("CustomerOrderCard");
        Transform targetsRoot = orderCard != null ? orderCard.Find(JamPackGameplayController.LevelTargetsRootName) : null;
        if (targetsRoot != null)
        {
            for (int i = 0; i < targetsRoot.childCount; i++)
            {
                Transform child = targetsRoot.GetChild(i);
                bool isLv1 = child.name == "LevelTarget_1";
                child.gameObject.SetActive(isLv1);
                if (isLv1)
                {
                    TMP_Text cnt = child.GetComponentInChildren<TMP_Text>(true);
                    if (cnt != null)
                    {
                        cnt.text = basketCount.ToString();
                        EditorUtility.SetDirty(cnt);
                    }
                }
            }
        }
    }

    private static void EnsureSceneInBuildSettings(string scenePath)
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (var s in list)
        {
            if (s.path == scenePath)
                return;
        }
        list.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    private static void PingTutorialObjectsInScene(Scene scene)
    {
        var dir = FindComponentInScene<JamPackTutorialDirector>(scene);
        if (dir != null)
        {
            Selection.activeGameObject = dir.gameObject;
            EditorGUIUtility.PingObject(dir.gameObject);
        }
    }

    private static T FindComponentInScene<T>(Scene scene) where T : Component
    {
        if (!scene.IsValid() || !scene.isLoaded) return null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T found = root.GetComponentInChildren<T>(true);
            if (found != null) return found;
        }
        return null;
    }

    private static bool TryComputeChildrenBoundsInTarget(RectTransform targetSpace, RectTransform[] sources, out Vector2 center, out Vector2 size)
    {
        center = Vector2.zero;
        size = Vector2.zero;
        if (targetSpace == null || sources == null) return false;

        Vector3[] corners = new Vector3[4];
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
        Vector2 max = new Vector2(float.MinValue, float.MinValue);
        int valid = 0;

        for (int s = 0; s < sources.Length; s++)
        {
            RectTransform rt = sources[s];
            if (rt == null) continue;
            valid++;
            rt.GetWorldCorners(corners);
            for (int i = 0; i < 4; i++)
            {
                Vector3 local = targetSpace.InverseTransformPoint(corners[i]);
                if (local.x < min.x) min.x = local.x;
                if (local.y < min.y) min.y = local.y;
                if (local.x > max.x) max.x = local.x;
                if (local.y > max.y) max.y = local.y;
            }
        }

        if (valid == 0 || max.x <= min.x || max.y <= min.y) return false;
        center = (min + max) * 0.5f;
        size = max - min;
        return true;
    }

    private static void ComputeChildRectInTarget(RectTransform targetSpace, RectTransform source, out Vector2 center, out Vector2 size)
    {
        Vector3[] corners = new Vector3[4];
        source.GetWorldCorners(corners);
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
        Vector2 max = new Vector2(float.MinValue, float.MinValue);
        for (int i = 0; i < 4; i++)
        {
            Vector3 local = targetSpace.InverseTransformPoint(corners[i]);
            if (local.x < min.x) min.x = local.x;
            if (local.y < min.y) min.y = local.y;
            if (local.x > max.x) max.x = local.x;
            if (local.y > max.y) max.y = local.y;
        }
        center = (min + max) * 0.5f;
        size = max - min;
    }

    private static RectTransform CreateSimpleRect(string name, Transform parent, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void DestroyChildIfExists(Transform parent, string childName)
    {
        if (parent == null) return;
        Transform t = parent.Find(childName);
        if (t != null) Object.DestroyImmediate(t.gameObject);
    }

    private static Sprite LoadFirstSpriteAtPath(string assetPath)
    {
        Sprite direct = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (direct != null) return direct;
        Object[] all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        foreach (Object o in all)
        {
            if (o is Sprite sp) return sp;
        }
        return null;
    }

    // Generates a crisp 2D warm-golden bakery padlock sprite (with #4A2B18 dark cocoa outline) for locked tutorial boosters
    private static Sprite EnsurePadlockSpriteAsset()
    {
        if (!File.Exists(PadlockPngPath))
        {
            const int S = 128;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            var pixels = new Color32[S * S];

            Color outline = new Color32(74, 43, 24, 255);     // #4A2B18 bakery cocoa outline
            Color bodyTop = new Color32(248, 198, 76, 255);   // Warm golden honey top
            Color bodyBot = new Color32(204, 134, 34, 255);   // Rich amber bottom
            Color highlight = new Color32(255, 236, 152, 255);
            Color shackleCol = new Color32(226, 174, 72, 255);

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;

                    // 1. Shackle (U-arc at top: center (64, 74), radius 24, thickness 8.5)
                    float sx = px - 64f;
                    float sy = Mathf.Max(0f, py - 74f);
                    float shackleRingDist = Mathf.Abs(Mathf.Sqrt(sx * sx + sy * sy) - 23f) - 7.2f;
                    if (py < 74f && py >= 56f)
                    {
                        float legDist = Mathf.Abs(Mathf.Abs(sx) - 23f) - 7.2f;
                        shackleRingDist = legDist;
                    }
                    else if (py < 56f)
                    {
                        shackleRingDist = 999f;
                    }

                    // 2. Rounded rectangular padlock body: center (64, 42), halfSize (35, 27), corner radius 11
                    Vector2 bd = new Vector2(Mathf.Abs(px - 64f) - (35f - 11f), Mathf.Abs(py - 42f) - (27f - 11f));
                    float bodyDist = Vector2.Max(bd, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(bd.x, bd.y), 0f) - 11f;

                    // 3. Keyhole inside body: circle at (64, 46) r=6.5 + slot down to y=30
                    float khCircle = Vector2.Distance(new Vector2(px, py), new Vector2(64f, 46f)) - 6.8f;
                    Vector2 kd = new Vector2(Mathf.Abs(px - 64f) - 3.6f, Mathf.Abs(py - 37f) - 8.5f);
                    float khSlot = Vector2.Max(kd, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(kd.x, kd.y), 0f);
                    float keyholeDist = Mathf.Min(khCircle, khSlot);

                    float unionDist = Mathf.Min(bodyDist, shackleRingDist);
                    if (unionDist > 1.2f)
                    {
                        pixels[y * S + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float alpha = Mathf.Clamp01(1.1f - unionDist);
                    Color col;

                    if (bodyDist <= 1.0f)
                    {
                        if (bodyDist > -4.5f)
                        {
                            col = outline;
                        }
                        else if (keyholeDist <= 0.5f)
                        {
                            col = Color.Lerp(outline, bodyBot, Mathf.Clamp01(keyholeDist + 0.5f));
                        }
                        else
                        {
                            float tY = Mathf.Clamp01((py - 15f) / 54f);
                            col = Color.Lerp(bodyBot, bodyTop, tY);
                            // Soft top bevel highlight
                            if (py > 56f && py < 64f && Mathf.Abs(px - 64f) < 26f)
                                col = Color.Lerp(col, highlight, 0.55f);
                        }
                    }
                    else
                    {
                        col = shackleRingDist > -4.2f ? outline : shackleCol;
                    }

                    col.a = alpha;
                    pixels[y * S + x] = col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);

            string dir = Path.GetDirectoryName(PadlockPngPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            File.WriteAllBytes(PadlockPngPath, png);
            AssetDatabase.ImportAsset(PadlockPngPath, ImportAssetOptions.ForceSynchronousImport);

            var imp = AssetImporter.GetAtPath(PadlockPngPath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }
        }

        return LoadFirstSpriteAtPath(PadlockPngPath);
    }
}

[CustomEditor(typeof(JamPackTutorialDirector))]
public sealed class JamPackTutorialDirectorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var dir = (JamPackTutorialDirector)target;

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("Tutorial Edit Mode Preview & Quick Tools", EditorStyles.boldLabel);
        EditorGUILayout.LabelField(
            "Chỉnh khung sáng trực tiếp bằng chuột tại: TutorialDimSpotlight -> TableSpotlightHole & ShelfSpotlightHole.",
            EditorStyles.wordWrappedMiniLabel);

        EditorGUILayout.Space(3f);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Preview Tay Bước 1 (Ô 1,1)", GUILayout.Height(24f)))
        {
            dir.PreviewPoseAtCellInEditor(new Vector2Int(1, 1));
            SceneView.RepaintAll();
        }
        if (GUILayout.Button("Preview Tay Bước 2 (Ô 2,1)", GUILayout.Height(24f)))
        {
            dir.PreviewPoseAtCellInEditor(new Vector2Int(2, 1));
            SceneView.RepaintAll();
        }
        EditorGUILayout.EndHorizontal();

        if (!Application.isPlaying && GUILayout.Button("Tạo Lại UI Hướng Dẫn Mặc Định", GUILayout.Height(24f)))
        {
            JamPackTutorialSceneBuilder.RebuildTutorialUiMenu();
        }
        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(6f);
        DrawDefaultInspector();
    }
}
#endif
