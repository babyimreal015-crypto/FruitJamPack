#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// On-demand Editor tool (FruitJam -> Quest menu + Dev Inspector panel) to wire QuestModalController in Home.unity.
/// Does NOT use [InitializeOnLoad] so entering/exiting Play Mode never triggers asset reimports!
/// </summary>
public static class QuestModalHomeWiringEditor
{
    private const string HomeScenePath = "Assets/Scenes/Home.unity";
    private const string UiFolder = "Assets/Image/FruitJamGameplayUI";
    private const string CardSheetPath = UiFolder + "/bgquest1 1.png";
    private const string HoneyPath = UiFolder + "/honey.png";
    private const string FontPath = "Assets/Font/BalooBhaina-Regular SDF.asset";

    private static bool isWiring;

    [MenuItem("FruitJam/Quest/Gắn Logic & Animation QuestModal (Home.unity)", false, 30)]
    public static void WireQuestModalMenu()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("FruitJam", "Hãy tắt Play Mode trước khi gắn logic QuestModal.", "OK");
            return;
        }

        Scene active = SceneManager.GetActiveScene();
        if (active.IsValid() && active.isLoaded && active.path == HomeScenePath)
        {
            WireQuestModalInScene(active);
            EditorSceneManager.SaveScene(active);
            var ctrl = FindComponentInScene<QuestModalController>(active);
            if (ctrl != null)
            {
                Selection.activeGameObject = ctrl.gameObject;
                EditorGUIUtility.PingObject(ctrl.gameObject);
            }
            Debug.Log("[FruitJam] Đã gắn xong toàn bộ logic & animation cho QuestModal trong Home.unity!");
            return;
        }

        WireHomeSceneAdditive();
        EditorUtility.DisplayDialog("FruitJam Quest", "Đã tự động gắn logic & animation cho QuestModal trong Assets/Scenes/Home.unity!", "OK");
    }

    private static void WireHomeSceneAdditive()
    {
        if (isWiring || !File.Exists(HomeScenePath)) return;
        isWiring = true;
        try
        {
            Scene prevActive = SceneManager.GetActiveScene();
            bool alreadyLoaded = false;
            Scene homeScene = SceneManager.GetSceneByPath(HomeScenePath);
            if (homeScene.IsValid() && homeScene.isLoaded)
            {
                alreadyLoaded = true;
            }
            else
            {
                homeScene = EditorSceneManager.OpenScene(HomeScenePath, OpenSceneMode.Additive);
            }

            WireQuestModalInScene(homeScene);
            EditorSceneManager.SaveScene(homeScene);

            if (!alreadyLoaded && prevActive.IsValid() && prevActive != homeScene)
            {
                SceneManager.SetActiveScene(prevActive);
                EditorSceneManager.CloseScene(homeScene, true);
            }
            Debug.Log("[FruitJam] Đã tự động gắn logic & animation cho QuestModal trong Home.unity!");
        }
        finally
        {
            isWiring = false;
        }
    }

    private static void WireQuestModalInScene(Scene homeScene)
    {
        if (!homeScene.IsValid() || !homeScene.isLoaded) return;

        Canvas canvas = FindComponentInScene<Canvas>(homeScene);
        if (canvas == null)
        {
            Debug.LogError("[FruitJam] Không tìm thấy Canvas trong Home.unity.");
            return;
        }

        Transform modalTr = canvas.transform.Find("QuestModal");
        if (modalTr == null)
        {
            Debug.LogError("[FruitJam] Không tìm thấy Canvas/QuestModal trong Home.unity.");
            return;
        }

        // Load sprites & font
        Sprite cardUnclaimed = LoadNamedSprite(CardSheetPath, "bgquest1 1_0");
        Sprite cardClaimedGold = LoadNamedSprite(CardSheetPath, "bgquest1 1_1");
        Sprite checkmarkSprite = LoadNamedSprite(CardSheetPath, "bgquest1 1_2");
        Sprite honeySprite = LoadNamedSprite(HoneyPath, "honey_0");
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

        // Attach QuestModalController to Canvas (always active even when QuestModal is closed!)
        var ctrl = canvas.GetComponent<QuestModalController>();
        if (ctrl == null)
            ctrl = canvas.gameObject.AddComponent<QuestModalController>();

        // 1. Open Task Button (Canvas/Task)
        Button openTaskBtn = null;
        Transform taskBtnTr = canvas.transform.Find("Task");
        if (taskBtnTr != null)
        {
            openTaskBtn = taskBtnTr.GetComponent<Button>();
            if (openTaskBtn == null)
                openTaskBtn = taskBtnTr.gameObject.AddComponent<Button>();

            Image taskImg = taskBtnTr.GetComponent<Image>();
            if (taskImg != null)
            {
                taskImg.raycastTarget = true;
                if (taskImg.sprite == null && taskImg.color.a > 0.5f)
                {
                    // Keep invisible hitbox transparent if user didn't assign sprite on parent Task
                    taskImg.color = new Color(1f, 1f, 1f, 0f);
                }
            }
            Transform taskIconTr = taskBtnTr.Find("Task_icon");
            if (taskIconTr != null)
            {
                Image iconImg = taskIconTr.GetComponent<Image>();
                if (iconImg != null) iconImg.raycastTarget = true;
            }
        }

        // 2. DimOverlay, PanelRoot, CloseButton, RewardMileStone
        Transform dimTr = modalTr.Find("DimOverlay");
        Image dimImg = dimTr != null ? dimTr.GetComponent<Image>() : null;
        if (dimImg != null) dimImg.raycastTarget = true;

        Transform panelRootTr = modalTr.Find("PanelRoot");
        Transform milestoneRootTr = modalTr.Find("RewardMileStone");
        if (milestoneRootTr == null) milestoneRootTr = modalTr.Find("RewardMilestone");

        Transform closeTr = panelRootTr != null ? panelRootTr.Find("CloseButton") : modalTr.Find("CloseButton");
        Button closeBtn = closeTr != null ? closeTr.GetComponent<Button>() : null;
        if (closeTr != null && closeBtn == null)
            closeBtn = closeTr.gameObject.AddComponent<Button>();

        // 2b. Remove any old in-game ResetQuestButton (dev Reset lives in Inspector only!)
        RemoveChildByName(panelRootTr, "ResetQuestButton");
        RemoveChildByName(modalTr, "ResetQuestButton");

        // Attach QuestModalDevInspector directly on QuestModal so clicking QuestModal in Hierarchy shows Dev Test Buttons!
        var devInspector = modalTr.GetComponent<QuestModalDevInspector>();
        if (devInspector == null)
            devInspector = modalTr.gameObject.AddComponent<QuestModalDevInspector>();
        devInspector.controller = ctrl;
        EditorUtility.SetDirty(devInspector);

        // Home Coin text (optional, updates live when claiming Gift Boxes)
        TMP_Text homeCoinTmp = null;
        Transform coinTr = canvas.transform.Find("Coin");
        if (coinTr != null) homeCoinTmp = coinTr.GetComponentInChildren<TMP_Text>(true);

        // 3. Configure 4 Real Tasks under PanelRoot/TaskList/TaskItem_1..4
        string[] taskTitles =
        {
            "Use Shuffle 2 times",
            "Collect 100 Coins",
            "Use Broom 2 times",
            "Use Magnet 2 times"
        };
        string[] taskStatKeys =
        {
            QuestProgressStore.ShuffleKey,
            QuestProgressStore.CoinsEarnedKey,
            QuestProgressStore.BroomKey,
            QuestProgressStore.MagnetKey
        };
        int[] taskTargets = { 2, 100, 2, 2 };
        string[] editModeProgressPreview = { "2/2", "100/100", "2/2", "1/2" };

        Transform taskListTr = panelRootTr != null ? panelRootTr.Find("TaskList") : null;
        SerializedObject so = new SerializedObject(ctrl);

        so.FindProperty("modalRoot").objectReferenceValue = modalTr.gameObject;
        so.FindProperty("dimOverlayImage").objectReferenceValue = dimImg;
        so.FindProperty("openTaskButton").objectReferenceValue = openTaskBtn;
        so.FindProperty("closeButton").objectReferenceValue = closeBtn;
        so.FindProperty("cardUnclaimedSprite").objectReferenceValue = cardUnclaimed;
        so.FindProperty("cardClaimedGoldSprite").objectReferenceValue = cardClaimedGold;
        so.FindProperty("honeyPotSprite").objectReferenceValue = honeySprite;
        so.FindProperty("checkmarkSprite").objectReferenceValue = checkmarkSprite;
        so.FindProperty("mainFont").objectReferenceValue = font;
        so.FindProperty("homeCoinText").objectReferenceValue = homeCoinTmp;

        SerializedProperty animRootsProp = so.FindProperty("animatedRoots");
        int animCount = (panelRootTr != null ? 1 : 0) + (milestoneRootTr != null ? 1 : 0);
        animRootsProp.arraySize = animCount;
        int aIdx = 0;
        if (panelRootTr != null) animRootsProp.GetArrayElementAtIndex(aIdx++).objectReferenceValue = panelRootTr as RectTransform;
        if (milestoneRootTr != null) animRootsProp.GetArrayElementAtIndex(aIdx++).objectReferenceValue = milestoneRootTr as RectTransform;

        // First fix any misplaced "1" text sitting at y=+66 on TaskItem_4/Reward (3) (which visually hovered over TaskItem_3)
        if (taskListTr != null)
        {
            Transform item4 = taskListTr.Find("TaskItem_4");
            Transform reward4 = item4 != null ? FindRewardChild(item4) : null;
            if (reward4 != null)
            {
                for (int c = reward4.childCount - 1; c >= 0; c--)
                {
                    RectTransform ch = reward4.GetChild(c) as RectTransform;
                    if (ch != null && ch.anchoredPosition.y > 20f)
                        ch.anchoredPosition = new Vector2(25f, -14f);
                }
            }
        }

        SerializedProperty tasksProp = so.FindProperty("tasks");
        tasksProp.arraySize = 4;
        for (int i = 0; i < 4; i++)
        {
            SerializedProperty elem = tasksProp.GetArrayElementAtIndex(i);
            elem.FindPropertyRelative("title").stringValue = taskTitles[i];
            elem.FindPropertyRelative("statPrefKey").stringValue = taskStatKeys[i];
            elem.FindPropertyRelative("targetAmount").intValue = taskTargets[i];
            elem.FindPropertyRelative("honeyReward").intValue = 1;

            Transform itemTr = taskListTr != null ? taskListTr.Find($"TaskItem_{i + 1}") : null;
            if (itemTr == null) continue;

            Image cardImg = itemTr.GetComponent<Image>();
            if (cardImg != null) cardImg.raycastTarget = true;

            Button claimBtn = itemTr.GetComponent<Button>();
            if (claimBtn == null)
            {
                claimBtn = itemTr.gameObject.AddComponent<Button>();
                claimBtn.transition = Selectable.Transition.None;
            }

            // Task title TMP: widen to match ProgressBar (211px) & make crisp rich dark cocoa on cream card
            TMP_Text titleTmp = itemTr.Find("TaskText")?.GetComponent<TMP_Text>();
            if (titleTmp != null)
            {
                RectTransform tRt = titleTmp.rectTransform;
                tRt.sizeDelta = new Vector2(211f, Mathf.Max(26f, tRt.sizeDelta.y));
                titleTmp.text = taskTitles[i];
                titleTmp.fontSize = 15.5f;
                titleTmp.fontStyle = FontStyles.Bold;
                titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
                titleTmp.textWrappingMode = TextWrappingModes.NoWrap;
                titleTmp.overflowMode = TextOverflowModes.Overflow;
                titleTmp.color = new Color32(92, 50, 22, 255); // Crisp readable espresso brown on cream card
                titleTmp.outlineWidth = 0f;
                titleTmp.raycastTarget = false;
                if (font != null) titleTmp.font = font;
                EditorUtility.SetDirty(titleTmp);
            }

            // ProgressBar + fix Fill RectTransform offsets so 100% fills edge-to-edge + crisp centered ProgressText
            Transform barTr = itemTr.Find("ProgressBar");
            Slider slider = barTr != null ? barTr.GetComponent<Slider>() : null;
            TMP_Text progressTmp = null;
            if (barTr != null)
            {
                FixSliderFillInEditor(slider, 2f, 2f);
                progressTmp = EnsureProgressTextOnBar(barTr as RectTransform, font, editModeProgressPreview[i]);
            }

            // Right Reward Icon & decoupled "1" Count Text (sibling of Reward under TaskItem so ONLY honey pot animates!)
            Transform rewardTr = FindRewardChild(itemTr);
            Image rewardImg = rewardTr != null ? rewardTr.GetComponent<Image>() : null;
            TMP_Text rewardCntTmp = null;
            if (rewardTr != null)
            {
                // First check if already detached as RewardCountText sibling on TaskItem
                Transform detachedTr = itemTr.Find("RewardCountText");
                if (detachedTr != null)
                    rewardCntTmp = detachedTr.GetComponent<TMP_Text>();

                if (rewardCntTmp == null)
                    rewardCntTmp = rewardTr.GetComponentInChildren<TMP_Text>(true);

                if (rewardCntTmp == null)
                {
                    rewardCntTmp = CreateRewardCountText(rewardTr as RectTransform, font);
                }
                else if (rewardCntTmp.transform.IsChildOf(rewardTr))
                {
                    rewardCntTmp.rectTransform.anchoredPosition = new Vector2(25f, -14f);
                }

                // Detach to sibling on TaskItem preserving exact world position so honey pot pulse/tilt NEVER moves "1"!
                if (rewardCntTmp != null && rewardCntTmp.transform.IsChildOf(rewardTr))
                {
                    rewardCntTmp.name = "RewardCountText";
                    rewardCntTmp.transform.SetParent(itemTr, true);
                    rewardCntTmp.transform.SetSiblingIndex(rewardTr.GetSiblingIndex() + 1);
                    rewardCntTmp.raycastTarget = false;
                }

                // If TaskItem_4 is currently previewed with green checkmark in Edit Mode, keep its "1" hidden in Edit Mode
                if (rewardCntTmp != null && rewardImg != null && rewardImg.sprite == checkmarkSprite)
                    rewardCntTmp.gameObject.SetActive(false);
            }

            elem.FindPropertyRelative("cardBackgroundImage").objectReferenceValue = cardImg;
            elem.FindPropertyRelative("claimButton").objectReferenceValue = claimBtn;
            elem.FindPropertyRelative("titleText").objectReferenceValue = titleTmp;
            elem.FindPropertyRelative("progressSlider").objectReferenceValue = slider;
            elem.FindPropertyRelative("progressText").objectReferenceValue = progressTmp;
            elem.FindPropertyRelative("rewardIconImage").objectReferenceValue = rewardImg;
            elem.FindPropertyRelative("rewardCountText").objectReferenceValue = rewardCntTmp;
        }

        // 4. Wire 3 Top Gift Milestones (RewardMileStone -> Present_1..3 & RewardFill, RewardFill (1), RewardFill (2))
        string[] fillNames = { "RewardFill", "RewardFill (1)", "RewardFill (2)" };
        string[] presentNames = { "Present_1", "Present_2", "Present_3" };
        int[] coinRewards = { 50, 100, 200 };

        SerializedProperty milestonesProp = so.FindProperty("milestones");
        milestonesProp.arraySize = 3;
        for (int i = 0; i < 3; i++)
        {
            SerializedProperty mElem = milestonesProp.GetArrayElementAtIndex(i);
            mElem.FindPropertyRelative("requiredPotsInTier").intValue = 3;
            mElem.FindPropertyRelative("rewardCoins").intValue = coinRewards[i];

            if (milestoneRootTr == null) continue;

            Transform presTr = milestoneRootTr.Find(presentNames[i]);
            Image presImg = presTr != null ? presTr.GetComponent<Image>() : null;
            Button presBtn = null;
            if (presTr != null)
            {
                presBtn = presTr.GetComponent<Button>();
                if (presBtn == null)
                {
                    presBtn = presTr.gameObject.AddComponent<Button>();
                    presBtn.transition = Selectable.Transition.None;
                }
                if (presImg != null) presImg.raycastTarget = true;
            }

            Transform rfTr = milestoneRootTr.Find(fillNames[i]);
            Slider mSlider = rfTr != null ? rfTr.GetComponentInChildren<Slider>(true) : null;
            FixSliderFillInEditor(mSlider, 2f, 2.5f);
            TMP_Text mText = mSlider != null ? mSlider.GetComponentInChildren<TMP_Text>(true) : null;
            Transform mHoneyTr = rfTr != null ? FindRewardChild(rfTr) : null;

            mElem.FindPropertyRelative("presentRect").objectReferenceValue = presTr as RectTransform;
            mElem.FindPropertyRelative("presentImage").objectReferenceValue = presImg;
            mElem.FindPropertyRelative("presentButton").objectReferenceValue = presBtn;
            mElem.FindPropertyRelative("barSlider").objectReferenceValue = mSlider;
            mElem.FindPropertyRelative("barText").objectReferenceValue = mText;
            mElem.FindPropertyRelative("honeyIconRect").objectReferenceValue = mHoneyTr as RectTransform;
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(ctrl);
        EditorSceneManager.MarkSceneDirty(homeScene);
    }

    private static void FixSliderFillInEditor(Slider slider, float padX, float padY)
    {
        if (slider == null || slider.fillRect == null) return;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.interactable = false;

        RectTransform fill = slider.fillRect;
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(Mathf.Clamp01(slider.value), 1f);
        fill.offsetMin = new Vector2(padX, padY);
        fill.offsetMax = new Vector2(-padX, -padY);

        Image fillImg = fill.GetComponent<Image>();
        if (fillImg != null && fillImg.type == Image.Type.Filled)
        {
            fillImg.type = Image.Type.Sliced;
            fillImg.fillAmount = 1f;
        }
        EditorUtility.SetDirty(fill);
        EditorUtility.SetDirty(slider);
    }

    private static void RemoveChildByName(Transform parent, string childName)
    {
        if (parent == null) return;
        Transform t = parent.Find(childName);
        if (t != null) Object.DestroyImmediate(t.gameObject);
    }

    private static Transform FindByNameInScene(Scene scene, string objName)
    {
        if (!scene.IsValid() || !scene.isLoaded) return null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == objName) return t;
            }
        }
        return null;
    }

    private static TMP_Text EnsureProgressTextOnBar(RectTransform barRt, TMP_FontAsset font, string previewText)
    {
        if (barRt == null) return null;
        Transform existing = barRt.Find("ProgressText");
        GameObject go;
        if (existing != null)
        {
            go = existing.gameObject;
        }
        else
        {
            go = new GameObject("ProgressText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.layer = barRt.gameObject.layer;
            go.transform.SetParent(barRt, false);
        }

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.anchoredPosition = new Vector2(0f, 0.5f);
        rt.SetAsLastSibling();

        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = previewText;
        tmp.fontSize = 13f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.color = Color.white;
        tmp.outlineWidth = 0.26f;
        tmp.outlineColor = new Color32(74, 43, 24, 255);
        tmp.raycastTarget = false;

        Shadow sh = go.GetComponent<Shadow>();
        if (sh == null) sh = go.AddComponent<Shadow>();
        sh.effectColor = new Color32(52, 24, 8, 190);
        sh.effectDistance = new Vector2(0f, -1f);

        EditorUtility.SetDirty(tmp);
        return tmp;
    }

    private static TMP_Text CreateRewardCountText(RectTransform rewardRt, TMP_FontAsset font)
    {
        var go = new GameObject("CountText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.layer = rewardRt.gameObject.layer;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(rewardRt, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(25f, -14f);
        rt.sizeDelta = new Vector2(24f, 36f);

        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = "1";
        tmp.fontSize = 26f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.outlineWidth = 0.28f;
        tmp.outlineColor = new Color32(74, 43, 24, 255);
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Transform FindRewardChild(Transform parent)
    {
        if (parent == null) return null;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform c = parent.GetChild(i);
            if (c.name.StartsWith("Reward") && !c.name.StartsWith("RewardIcon") && !c.name.StartsWith("RewardFill"))
                return c;
        }
        return null;
    }

    private static Sprite LoadNamedSprite(string assetPath, string spriteName)
    {
        Object[] all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        Sprite fallback = null;
        foreach (Object o in all)
        {
            if (o is Sprite sp)
            {
                if (fallback == null) fallback = sp;
                if (sp.name == spriteName) return sp;
            }
        }
        return fallback;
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
}

internal static class QuestDevGuiDrawer
{
    public static void DrawDevPanel(QuestModalController ctrl)
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("Dev Quest Test Controls (Inspector Only)", EditorStyles.boldLabel);

        if (ctrl == null)
        {
            EditorGUILayout.HelpBox("Chưa liên kết QuestModalController trên Canvas.", MessageType.Warning);
            if (!Application.isPlaying && GUILayout.Button("Tự Động Gắn Lại Wiring QuestModal", GUILayout.Height(24f)))
                QuestModalHomeWiringEditor.WireQuestModalMenu();
            EditorGUILayout.EndVertical();
            return;
        }

        if (Application.isPlaying)
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Bật / Tắt QuestModal", GUILayout.Height(26f)))
                ctrl.ToggleModal();
            if (GUILayout.Button("Cộng Tiến Độ (+1)", GUILayout.Height(26f)))
                ctrl.DebugAddProgressStep();
            EditorGUILayout.EndHorizontal();

            Color prevBg = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.56f, 0.94f, 0.54f);
            if (GUILayout.Button("Hoàn Thành Hết 4 Nhiệm Vụ + Cả 3 Milestone (3/3)", GUILayout.Height(28f)))
                ctrl.DebugCompleteAllTasksAndMilestones();
            GUI.backgroundColor = prevBg;

            EditorGUILayout.BeginHorizontal();
            Color prevReset = GUI.backgroundColor;
            GUI.backgroundColor = new Color(1f, 0.72f, 0.64f);
            if (GUILayout.Button("Reset Quest (Về 0 Toàn Bộ)", GUILayout.Height(26f)))
                ctrl.DebugResetQuest(false);
            GUI.backgroundColor = prevReset;
            if (GUILayout.Button("Demo (3 Sẵn Sàng)", GUILayout.Height(26f)))
                ctrl.DebugResetQuest(true);
            EditorGUILayout.EndHorizontal();
        }
        else
        {
            Color prevBg = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.56f, 0.94f, 0.54f);
            if (GUILayout.Button("Save: Hoàn Thành Hết 4 Nhiệm Vụ + Cả 3 Milestone", GUILayout.Height(26f)))
            {
                ctrl.DebugCompleteAllTasksAndMilestones();
                Debug.Log("[Quest Dev] Đã set hoàn thành hết 4 nhiệm vụ + 9/9 hũ mật ong cho 3 Milestone!");
            }
            GUI.backgroundColor = prevBg;

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Reset Save (Demo 3 Sẵn Sàng)", GUILayout.Height(24f)))
            {
                QuestProgressStore.ResetAll(true);
                Debug.Log("[Quest Dev] Đã reset về Demo (3 nhiệm vụ sẵn sàng nhận).");
            }
            if (GUILayout.Button("Reset Save (Về 0 Toàn Bộ)", GUILayout.Height(24f)))
            {
                QuestProgressStore.ResetAll(false);
                Debug.Log("[Quest Dev] Đã reset toàn bộ Quest về 0.");
            }
            EditorGUILayout.EndHorizontal();

            if (GUILayout.Button("Gắn Lại Wiring QuestModal (Home.unity)", GUILayout.Height(22f)))
                QuestModalHomeWiringEditor.WireQuestModalMenu();
        }

        EditorGUILayout.EndVertical();
    }
}

[CustomEditor(typeof(QuestModalController))]
public sealed class QuestModalControllerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        QuestDevGuiDrawer.DrawDevPanel((QuestModalController)target);
        EditorGUILayout.Space(6f);
        DrawDefaultInspector();
    }
}

[CustomEditor(typeof(QuestModalDevInspector))]
public sealed class QuestModalDevInspectorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var proxy = (QuestModalDevInspector)target;
        if (proxy.controller == null)
            proxy.controller = Object.FindAnyObjectByType<QuestModalController>();
        QuestDevGuiDrawer.DrawDevPanel(proxy.controller);
    }
}
#endif
