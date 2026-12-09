using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Touch-friendly in-APK Booster & Demo Tool for Android testing and grading demos.
/// - Zero Update() overhead: uses pure UI Button callbacks only.
/// - Auto-bootstraps across Home, JamPackTutorial, and JamPackGameplay when enabled in FruitJamBuildConfig.json.
/// - Open on phone via 5 rapid taps on the top-center Level plaque (or 1 tap on the optional floating "TOOL" pill).
/// </summary>
[DisallowMultipleComponent]
public sealed class FruitJamApkDevTool : MonoBehaviour
{
    private const int TapsToOpen = 5;
    private const float TapResetWindowSeconds = 2.2f;

    private static FruitJamApkDevTool instance;

    private GameObject triggerRoot;
    private GameObject floatingPillObj;
    private GameObject modalRoot;

    private TMP_Text statusSummaryText;
    private TMP_Text shuffleCountLabel;
    private TMP_Text broomCountLabel;
    private TMP_Text swapCountLabel;
    private TMP_Text coinsCountLabel;
    private TMP_Text levelHeaderLabel;
    private TMP_Text toastLabel;

    private TMP_FontAsset cachedFont;
    private int tapCount;
    private float lastTapTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (!FruitJamBuildConfig.Current.enableApkDevTool)
            return;

        if (instance != null) return;

        var go = new GameObject("FruitJamApkDevTool");
        instance = go.AddComponent<FruitJamApkDevTool>();
        DontDestroyOnLoad(go);
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        BuildOverlayUi();
        SceneManager.sceneLoaded += OnSceneLoaded;
        SyncTriggerVisibility(SceneManager.GetActiveScene().name);
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            instance = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        tapCount = 0;
        if (modalRoot != null) modalRoot.SetActive(false);
        SyncTriggerVisibility(scene.name);
        TryAdoptSceneFont();
    }

    private void SyncTriggerVisibility(string sceneName)
    {
        bool hideOnSplash = string.Equals(sceneName, "LoadingStart", StringComparison.OrdinalIgnoreCase);
        if (triggerRoot != null) triggerRoot.SetActive(!hideOnSplash);
        if (floatingPillObj != null)
            floatingPillObj.SetActive(!hideOnSplash && FruitJamBuildConfig.Current.showFloatingDevButton);
    }

    private void TryAdoptSceneFont()
    {
        if (cachedFont != null) return;
        TMP_Text existing = FindAnyObjectByType<TMP_Text>();
        if (existing != null && existing.font != null)
        {
            cachedFont = existing.font;
            ApplyFontToChildren(transform, cachedFont);
        }
    }

    private static void ApplyFontToChildren(Transform root, TMP_FontAsset font)
    {
        if (root == null || font == null) return;
        TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i] != null) texts[i].font = font;
        }
    }

    private void BuildOverlayUi()
    {
        cachedFont = TMP_Settings.defaultFontAsset;
        if (cachedFont == null)
        {
            TMP_Text existing = FindAnyObjectByType<TMP_Text>();
            if (existing != null) cachedFont = existing.font;
        }

        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9999;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();

        // 1. Trigger Container (5-tap secret hotspot over top-center Level plaque + optional visible pill)
        triggerRoot = new GameObject("Triggers", typeof(RectTransform));
        RectTransform trigRt = triggerRoot.GetComponent<RectTransform>();
        trigRt.SetParent(transform, false);
        StretchFull(trigRt);

        // Invisible 5-tap trigger right over the non-clickable Level X plaque at top center
        GameObject hotspot = new GameObject("Secret5TapZone", typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform hotRt = hotspot.GetComponent<RectTransform>();
        hotRt.SetParent(trigRt, false);
        hotRt.anchorMin = new Vector2(0.5f, 1f);
        hotRt.anchorMax = new Vector2(0.5f, 1f);
        hotRt.pivot = new Vector2(0.5f, 1f);
        hotRt.anchoredPosition = new Vector2(0f, -18f);
        hotRt.sizeDelta = new Vector2(300f, 110f);
        Image hotImg = hotspot.GetComponent<Image>();
        hotImg.color = new Color(1f, 1f, 1f, 0f);
        hotImg.raycastTarget = true;
        Button hotBtn = hotspot.GetComponent<Button>();
        hotBtn.transition = Selectable.Transition.None;
        hotBtn.onClick.AddListener(OnSecretHotspotTapped);

        // Optional visible 1-tap pill at top-left below Coins bar (toggled in FruitJamBuildConfig)
        floatingPillObj = CreateStyledButton(
            trigRt,
            "FloatingToolBtn",
            "TOOL",
            new Color(0.28f, 0.16f, 0.09f, 0.86f),
            new Color(1f, 0.90f, 0.55f, 1f),
            28f,
            OpenPanel);
        RectTransform pillRt = floatingPillObj.GetComponent<RectTransform>();
        pillRt.anchorMin = new Vector2(0f, 1f);
        pillRt.anchorMax = new Vector2(0f, 1f);
        pillRt.pivot = new Vector2(0f, 1f);
        pillRt.anchoredPosition = new Vector2(22f, -158f);
        pillRt.sizeDelta = new Vector2(138f, 62f);

        // 2. Modal Panel Root
        modalRoot = new GameObject("ToolModalRoot", typeof(RectTransform));
        RectTransform modalRt = modalRoot.GetComponent<RectTransform>();
        modalRt.SetParent(transform, false);
        StretchFull(modalRt);

        // Dim backdrop (tap outside to close)
        GameObject dim = new GameObject("DimBackdrop", typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform dimRt = dim.GetComponent<RectTransform>();
        dimRt.SetParent(modalRt, false);
        StretchFull(dimRt);
        Image dimImg = dim.GetComponent<Image>();
        dimImg.color = new Color(0.08f, 0.05f, 0.03f, 0.72f);
        Button dimBtn = dim.GetComponent<Button>();
        dimBtn.transition = Selectable.Transition.None;
        dimBtn.onClick.AddListener(ClosePanel);

        // Cozy Wooden Frame Card
        GameObject frame = new GameObject("CardFrame", typeof(RectTransform), typeof(Image));
        RectTransform frameRt = frame.GetComponent<RectTransform>();
        frameRt.SetParent(modalRt, false);
        frameRt.anchorMin = new Vector2(0.5f, 0.5f);
        frameRt.anchorMax = new Vector2(0.5f, 0.5f);
        frameRt.pivot = new Vector2(0.5f, 0.5f);
        frameRt.sizeDelta = new Vector2(960f, 1380f);
        Image frameImg = frame.GetComponent<Image>();
        frameImg.color = new Color(0.32f, 0.19f, 0.11f, 1f);

        // Inner Cream Panel
        GameObject inner = new GameObject("CardInner", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        RectTransform innerRt = inner.GetComponent<RectTransform>();
        innerRt.SetParent(frameRt, false);
        innerRt.anchorMin = Vector2.zero;
        innerRt.anchorMax = Vector2.one;
        innerRt.offsetMin = new Vector2(16f, 16f);
        innerRt.offsetMax = new Vector2(-16f, -16f);
        Image innerImg = inner.GetComponent<Image>();
        innerImg.color = new Color(0.98f, 0.94f, 0.85f, 1f);

        VerticalLayoutGroup vlg = inner.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(26, 26, 22, 22);
        vlg.spacing = 14f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        // Header Row
        RectTransform headerRow = CreateRow(innerRt, "HeaderRow", 78f, 12f);
        TMP_Text title = CreateLabel(headerRow, "Title", "FRUITJAM APK TOOL", 40f, new Color(0.30f, 0.16f, 0.08f, 1f), TextAlignmentOptions.Left, true);
        AddLayoutFlex(title.gameObject, 1f, 78f);
        GameObject closeBtn = CreateStyledButton(headerRow, "CloseBtn", "X", new Color(0.84f, 0.27f, 0.24f, 1f), Color.white, 36f, ClosePanel);
        AddLayoutFixed(closeBtn, 86f, 74f);

        // Status Banner
        GameObject statusBox = new GameObject("StatusBox", typeof(RectTransform), typeof(Image));
        statusBox.transform.SetParent(innerRt, false);
        statusBox.GetComponent<Image>().color = new Color(0.92f, 0.85f, 0.71f, 1f);
        AddLayoutHeight(statusBox, 64f);
        statusSummaryText = CreateLabel(statusBox.GetComponent<RectTransform>(), "StatusText", "Lv 1 | Coins: 120", 29f, new Color(0.28f, 0.15f, 0.08f, 1f), TextAlignmentOptions.Center, true);
        StretchFull(statusSummaryText.rectTransform);

        // Section 1: Boosters
        CreateSectionHeader(innerRt, "BOOSTERS (ADD MORE ANYTIME)");

        shuffleCountLabel = CreateBoosterRow(innerRt, "Shuffle", 0, new Color(0.94f, 0.62f, 0.16f, 1f));
        broomCountLabel   = CreateBoosterRow(innerRt, "Broom",   1, new Color(0.85f, 0.45f, 0.20f, 1f));
        swapCountLabel    = CreateBoosterRow(innerRt, "Swap",    2, new Color(0.25f, 0.62f, 0.84f, 1f));

        RectTransform bulkRow = CreateRow(innerRt, "BulkBoosterRow", 74f, 12f);
        AddFlexButton(bulkRow, "+10 ALL", new Color(0.33f, 0.66f, 0.27f, 1f), Color.white, 30f, () => ModifyAllBoosters(10, false));
        AddFlexButton(bulkRow, "SET 99 ALL", new Color(0.88f, 0.56f, 0.14f, 1f), Color.white, 30f, () => ModifyAllBoosters(99, true));
        AddFlexButton(bulkRow, "RESET 2", new Color(0.55f, 0.46f, 0.40f, 1f), Color.white, 28f, () => ModifyAllBoosters(2, true));

        // Section 2: Coins
        CreateSectionHeader(innerRt, "COINS");
        RectTransform coinRow = CreateRow(innerRt, "CoinRow", 74f, 12f);
        coinsCountLabel = CreateLabel(coinRow, "CoinVal", "Coins: 120", 30f, new Color(0.32f, 0.18f, 0.08f, 1f), TextAlignmentOptions.Left, true);
        AddLayoutFlex(coinsCountLabel.gameObject, 1.2f, 74f);
        AddFlexButton(coinRow, "+100", new Color(0.90f, 0.66f, 0.14f, 1f), Color.white, 30f, () => AddCoins(100));
        AddFlexButton(coinRow, "+500", new Color(0.86f, 0.54f, 0.12f, 1f), Color.white, 30f, () => AddCoins(500));
        AddFlexButton(coinRow, "+2000", new Color(0.78f, 0.42f, 0.10f, 1f), Color.white, 28f, () => AddCoins(2000));

        // Section 3: Level Jump (1-50)
        CreateSectionHeader(innerRt, "LEVEL JUMP (1 - 50)");
        RectTransform lvStepRow = CreateRow(innerRt, "LevelStepRow", 74f, 10f);
        AddFlexButton(lvStepRow, "-5", new Color(0.47f, 0.34f, 0.24f, 1f), Color.white, 30f, () => StepLevel(-5));
        AddFlexButton(lvStepRow, "-1", new Color(0.58f, 0.42f, 0.28f, 1f), Color.white, 30f, () => StepLevel(-1));
        levelHeaderLabel = CreateLabel(lvStepRow, "LvNow", "Lv 1", 34f, new Color(0.28f, 0.15f, 0.08f, 1f), TextAlignmentOptions.Center, true);
        AddLayoutFlex(levelHeaderLabel.gameObject, 1.3f, 74f);
        AddFlexButton(lvStepRow, "+1", new Color(0.34f, 0.65f, 0.28f, 1f), Color.white, 30f, () => StepLevel(1));
        AddFlexButton(lvStepRow, "+5", new Color(0.24f, 0.55f, 0.24f, 1f), Color.white, 30f, () => StepLevel(5));

        RectTransform milestoneRow = CreateRow(innerRt, "MilestoneRow", 68f, 8f);
        int[] milestones = { 1, 5, 8, 10, 12, 20, 50 };
        for (int i = 0; i < milestones.Length; i++)
        {
            int targetLv = milestones[i];
            AddFlexButton(milestoneRow, $"L{targetLv}", new Color(0.30f, 0.52f, 0.72f, 1f), Color.white, 26f, () => JumpToLevel(targetLv));
        }

        // Section 4: Quick Demo / Test
        CreateSectionHeader(innerRt, "DEMO & TEST");
        RectTransform testRow = CreateRow(innerRt, "TestRow", 76f, 10f);
        AddFlexButton(testRow, "WIN POPUP", new Color(0.30f, 0.67f, 0.28f, 1f), Color.white, 26f, TriggerWin);
        AddFlexButton(testRow, "LOSE POPUP", new Color(0.84f, 0.34f, 0.24f, 1f), Color.white, 26f, TriggerLose);
        AddFlexButton(testRow, "TUTORIAL", new Color(0.76f, 0.52f, 0.16f, 1f), Color.white, 26f, OpenTutorialScene);
        AddFlexButton(testRow, "RESET SAVE", new Color(0.45f, 0.36f, 0.32f, 1f), Color.white, 24f, ResetAllSave);

        // Footer Toast / Tip
        toastLabel = CreateLabel(innerRt, "ToastLabel", "Tip: Tap top-center Level sign 5x anytime to open this tool.", 25f, new Color(0.44f, 0.30f, 0.20f, 1f), TextAlignmentOptions.Center, false);
        AddLayoutHeight(toastLabel.gameObject, 52f);

        modalRoot.SetActive(false);
    }

    private TMP_Text CreateBoosterRow(RectTransform parent, string displayName, int slotIndex, Color badgeColor)
    {
        RectTransform row = CreateRow(parent, $"BoosterRow_{displayName}", 74f, 10f);

        GameObject tag = new GameObject("Tag", typeof(RectTransform), typeof(Image));
        tag.transform.SetParent(row, false);
        tag.GetComponent<Image>().color = badgeColor;
        AddLayoutFlex(tag, 1.45f, 74f);

        TMP_Text label = CreateLabel(tag.GetComponent<RectTransform>(), "Count", $"{displayName}: 0", 30f, Color.white, TextAlignmentOptions.Center, true);
        StretchFull(label.rectTransform);

        AddFlexButton(row, "+1", new Color(0.36f, 0.67f, 0.30f, 1f), Color.white, 30f, () => AddSingleBooster(slotIndex, 1));
        AddFlexButton(row, "+5", new Color(0.28f, 0.59f, 0.26f, 1f), Color.white, 30f, () => AddSingleBooster(slotIndex, 5));
        AddFlexButton(row, "+20", new Color(0.20f, 0.50f, 0.22f, 1f), Color.white, 30f, () => AddSingleBooster(slotIndex, 20));
        return label;
    }

    private void CreateSectionHeader(RectTransform parent, string text)
    {
        TMP_Text lbl = CreateLabel(parent, $"Header_{text}", text, 26f, new Color(0.48f, 0.28f, 0.14f, 1f), TextAlignmentOptions.Left, true);
        AddLayoutHeight(lbl.gameObject, 38f);
    }

    private void OnSecretHotspotTapped()
    {
        float now = Time.unscaledTime;
        if (now - lastTapTime > TapResetWindowSeconds)
            tapCount = 0;

        lastTapTime = now;
        tapCount++;

        if (tapCount >= TapsToOpen)
        {
            tapCount = 0;
            OpenPanel();
        }
    }

    public void OpenPanel()
    {
        TryAdoptSceneFont();
        FruitJamAudioManager.PlayUiClick();
        if (modalRoot != null)
        {
            modalRoot.SetActive(true);
            modalRoot.transform.SetAsLastSibling();
        }
        RefreshReadout();
    }

    public void ClosePanel()
    {
        FruitJamAudioManager.PlayUiClick();
        if (modalRoot != null) modalRoot.SetActive(false);
    }

    private void RefreshReadout()
    {
        FruitJamBuildConfigData cfg = FruitJamBuildConfig.Current;
        JamPackGameplayController ctrl = JamPackGameplayController.Instance;

        int lv = ctrl != null
            ? ctrl.CurrentLevelNumber
            : Mathf.Max(1, PlayerPrefs.GetInt(JamPackGameplayController.LevelPrefKey, 1));
        int coins = ctrl != null
            ? ctrl.CurrentCoins
            : PlayerPrefs.GetInt(JamPackGameplayController.CoinsPrefKey, cfg.startCoins);
        int sh = ctrl != null
            ? ctrl.FreeRerollsCount
            : PlayerPrefs.GetInt(JamPackGameplayController.BoosterRerollPrefKey, cfg.startShuffleCount);
        int br = ctrl != null
            ? ctrl.FreeClearsCount
            : PlayerPrefs.GetInt(JamPackGameplayController.BoosterClearPrefKey, cfg.startBroomCount);
        int sw = ctrl != null
            ? ctrl.FreeMagnetsCount
            : PlayerPrefs.GetInt(JamPackGameplayController.BoosterMagnetPrefKey, cfg.startSwapCount);

        if (statusSummaryText != null)
            statusSummaryText.text = $"Lv {lv}/50  |  Coins: {coins}  |  Boosters: {sh} / {br} / {sw}";
        if (shuffleCountLabel != null) shuffleCountLabel.text = $"Shuffle: {sh}";
        if (broomCountLabel != null) broomCountLabel.text = $"Broom: {br}";
        if (swapCountLabel != null) swapCountLabel.text = $"Swap: {sw}";
        if (coinsCountLabel != null) coinsCountLabel.text = $"Coins: {coins}";
        if (levelHeaderLabel != null) levelHeaderLabel.text = $"Lv {lv}";
    }

    private void ShowToast(string message)
    {
        if (toastLabel != null) toastLabel.text = message;
    }

    private void AddSingleBooster(int slotIndex, int delta)
    {
        FruitJamAudioManager.PlayUiClick();
        JamPackGameplayController ctrl = JamPackGameplayController.Instance;
        if (ctrl != null)
        {
            ctrl.DevAddSingleBooster(slotIndex, delta);
        }
        else
        {
            FruitJamBuildConfigData cfg = FruitJamBuildConfig.Current;
            string key = slotIndex == 0
                ? JamPackGameplayController.BoosterRerollPrefKey
                : slotIndex == 1
                    ? JamPackGameplayController.BoosterClearPrefKey
                    : JamPackGameplayController.BoosterMagnetPrefKey;
            int defVal = slotIndex == 0 ? cfg.startShuffleCount : slotIndex == 1 ? cfg.startBroomCount : cfg.startSwapCount;
            int next = Mathf.Clamp(PlayerPrefs.GetInt(key, defVal) + delta, 0, 999);
            PlayerPrefs.SetInt(key, next);
            PlayerPrefs.Save();
        }
        RefreshReadout();
        ShowToast($"Added +{delta} booster!");
    }

    private void ModifyAllBoosters(int value, bool isSet)
    {
        FruitJamAudioManager.PlayUiClick();
        JamPackGameplayController ctrl = JamPackGameplayController.Instance;
        if (ctrl != null)
        {
            if (isSet) ctrl.DevSetAllBoosters(value);
            else ctrl.DevAddAllBoosters(value);
        }
        else
        {
            FruitJamBuildConfigData cfg = FruitJamBuildConfig.Current;
            int sh = isSet ? value : Mathf.Clamp(PlayerPrefs.GetInt(JamPackGameplayController.BoosterRerollPrefKey, cfg.startShuffleCount) + value, 0, 999);
            int br = isSet ? value : Mathf.Clamp(PlayerPrefs.GetInt(JamPackGameplayController.BoosterClearPrefKey, cfg.startBroomCount) + value, 0, 999);
            int sw = isSet ? value : Mathf.Clamp(PlayerPrefs.GetInt(JamPackGameplayController.BoosterMagnetPrefKey, cfg.startSwapCount) + value, 0, 999);
            PlayerPrefs.SetInt(JamPackGameplayController.BoosterRerollPrefKey, sh);
            PlayerPrefs.SetInt(JamPackGameplayController.BoosterClearPrefKey, br);
            PlayerPrefs.SetInt(JamPackGameplayController.BoosterMagnetPrefKey, sw);
            PlayerPrefs.Save();
        }
        RefreshReadout();
        ShowToast(isSet ? $"All boosters set to {value}." : $"Added +{value} to all 3 boosters!");
    }

    private void AddCoins(int delta)
    {
        FruitJamAudioManager.PlayUiClick();
        JamPackGameplayController ctrl = JamPackGameplayController.Instance;
        if (ctrl != null)
        {
            ctrl.DevAddCoins(delta);
        }
        else
        {
            int cur = PlayerPrefs.GetInt(JamPackGameplayController.CoinsPrefKey, FruitJamBuildConfig.Current.startCoins);
            PlayerPrefs.SetInt(JamPackGameplayController.CoinsPrefKey, Mathf.Clamp(cur + delta, 0, 999999));
            PlayerPrefs.Save();
        }
        RefreshReadout();
        ShowToast($"Added +{delta} coins!");
    }

    private void StepLevel(int delta)
    {
        int cur = JamPackGameplayController.Instance != null
            ? JamPackGameplayController.Instance.CurrentLevelNumber
            : Mathf.Max(1, PlayerPrefs.GetInt(JamPackGameplayController.LevelPrefKey, 1));
        JumpToLevel(Mathf.Clamp(cur + delta, 1, 50));
    }

    private void JumpToLevel(int targetLevel)
    {
        FruitJamAudioManager.PlayUiClick();
        int lv = Mathf.Clamp(targetLevel, 1, 50);
        PlayerPrefs.SetInt(JamPackGameplayController.LevelPrefKey, lv);
        PlayerPrefs.SetInt(JamPackTutorialDirector.TutorialDonePrefKey, 1);
        PlayerPrefs.Save();

        JamPackGameplayController ctrl = JamPackGameplayController.Instance;
        if (ctrl != null && ctrl.GetComponent<JamPackTutorialDirector>() == null)
        {
            ClosePanel();
            ctrl.StartLevel(lv);
        }
        else if (Application.CanStreamedLevelBeLoaded(JamPackGameplayController.SceneName))
        {
            ClosePanel();
            SceneManager.LoadScene(JamPackGameplayController.SceneName);
        }
        else
        {
            RefreshReadout();
            ShowToast($"Saved Level {lv}.");
        }
    }

    private void TriggerWin()
    {
        JamPackGameplayController ctrl = JamPackGameplayController.Instance;
        if (ctrl == null)
        {
            ShowToast("Open Gameplay scene to test WinPopup.");
            return;
        }
        ClosePanel();
        ctrl.DevTriggerWinPopup();
    }

    private void TriggerLose()
    {
        JamPackGameplayController ctrl = JamPackGameplayController.Instance;
        if (ctrl == null)
        {
            ShowToast("Open Gameplay scene to test LosePopup.");
            return;
        }
        ClosePanel();
        ctrl.DevTriggerLosePopup();
    }

    private void OpenTutorialScene()
    {
        FruitJamAudioManager.PlayUiClick();
        if (Application.CanStreamedLevelBeLoaded("JamPackTutorial"))
        {
            ClosePanel();
            SceneManager.LoadScene("JamPackTutorial");
        }
        else
        {
            ShowToast("Scene JamPackTutorial not in Build Profiles.");
        }
    }

    private void ResetAllSave()
    {
        FruitJamAudioManager.PlayUiClick();
        FruitJamBuildConfigData cfg = FruitJamBuildConfig.Current;
        PlayerPrefs.DeleteKey(JamPackGameplayController.CoinsPrefKey);
        PlayerPrefs.DeleteKey(JamPackGameplayController.LevelPrefKey);
        PlayerPrefs.DeleteKey(JamPackGameplayController.BoosterRerollPrefKey);
        PlayerPrefs.DeleteKey(JamPackGameplayController.BoosterClearPrefKey);
        PlayerPrefs.DeleteKey(JamPackGameplayController.BoosterMagnetPrefKey);
        PlayerPrefs.DeleteKey(JamPackTutorialDirector.TutorialDonePrefKey);
        QuestProgressStore.ResetAll(false);
        PlayerPrefs.Save();

        JamPackGameplayController ctrl = JamPackGameplayController.Instance;
        if (ctrl != null)
        {
            ctrl.DevSetAllBoosters(cfg.startShuffleCount);
            ctrl.DevAddCoins(cfg.startCoins - ctrl.CurrentCoins);
        }
        RefreshReadout();
        ShowToast($"Save reset! Defaults: Lv1, {cfg.startCoins} coins, {cfg.startShuffleCount} boosters.");
    }

    // -------------------------------------------------------------------------
    // Compact UI Factory Helpers
    // -------------------------------------------------------------------------
    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static RectTransform CreateRow(RectTransform parent, string name, float height, float spacing)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        HorizontalLayoutGroup hlg = go.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = spacing;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;
        AddLayoutHeight(go, height);
        return rt;
    }

    private TMP_Text CreateLabel(RectTransform parent, string name, string text, float fontSize, Color color, TextAlignmentOptions align, bool bold)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (cachedFont != null) tmp.font = cachedFont;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = align;
        tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 16f;
        tmp.fontSizeMax = fontSize;
        tmp.raycastTarget = false;
        return tmp;
    }

    private GameObject CreateStyledButton(RectTransform parent, string name, string caption, Color bgColor, Color textColor, float fontSize, Action onClick)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.color = bgColor;

        Button btn = go.GetComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1f, 1f, 1f, 1f);
        cb.pressedColor = new Color(0.76f, 0.76f, 0.76f, 1f);
        cb.selectedColor = Color.white;
        btn.colors = cb;
        if (onClick != null) btn.onClick.AddListener(() => onClick());

        TMP_Text lbl = CreateLabel(rt, "Label", caption, fontSize, textColor, TextAlignmentOptions.Center, true);
        StretchFull(lbl.rectTransform);
        return go;
    }

    private void AddFlexButton(RectTransform row, string caption, Color bgColor, Color textColor, float fontSize, Action onClick)
    {
        GameObject btn = CreateStyledButton(row, $"Btn_{caption}", caption, bgColor, textColor, fontSize, onClick);
        AddLayoutFlex(btn, 1f, 68f);
    }

    private static void AddLayoutHeight(GameObject go, float height)
    {
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.minHeight = height;
    }

    private static void AddLayoutFlex(GameObject go, float flexWidth, float preferredHeight)
    {
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.flexibleWidth = flexWidth;
        le.preferredHeight = preferredHeight;
    }

    private static void AddLayoutFixed(GameObject go, float width, float height)
    {
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredWidth = width;
        le.minWidth = width;
        le.preferredHeight = height;
        le.minHeight = height;
    }
}
