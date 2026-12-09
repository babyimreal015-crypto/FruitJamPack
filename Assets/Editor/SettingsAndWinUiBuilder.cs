#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// On-demand UI Builder (NO [InitializeOnLoad], so Unity Play/Stop stays instant!):
/// - Builds Home Settings Modal (Home.unity — Image 2 cozy bakery card, wired to Settings_button + FMOD)
/// - Builds Gameplay Settings Vertical Dropdown (JamPackGameplay.unity — Image 3 vertical fan-out under top-right Gear)
/// - Builds Upgraded WinPopup (JamPackGameplay.unity — Image 4 "Well Done!" word-by-word + glowing coins + Continue & x2 Coins)
/// All created objects are real static Hierarchy GameObjects so you can freely move/swap sprites/text by mouse!
/// </summary>
public static class SettingsAndWinUiBuilder
{
    private const string HomeScenePath = "Assets/Scenes/Home.unity";
    private const string GameplayScenePath = "Assets/Scenes/JamPackGameplay.unity";
    private const string UiFolder = "Assets/Image/FruitJamGameplayUI";
    private const string GeneratedFolder = UiFolder + "/SettingsWinSprites";
    private const string FontPath = "Assets/Font/BalooBhaina-Regular SDF.asset";

    [MenuItem("FruitJam/UI/Tạo Tất Cả (Home Settings + Gameplay Settings + WinPopup)", false, 40)]
    public static void BuildAllSettingsAndWinPopup()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("FruitJam", "Hãy tắt Play Mode trước khi tạo UI.", "OK");
            return;
        }

        EnsureAllGeneratedSprites();
        BuildHomeSettingsSafe();
        BuildGameplaySettingsAndWinSafe();
        BuildGameplayLoseModalSafe();

        EditorUtility.DisplayDialog(
            "FruitJam UI Builder",
            "Đã tạo xong trọn bộ UI vào 2 Scene:\n" +
            "1. Home.unity -> SettingsModal (gắn vào nút Settings góc trên phải)\n" +
            "2. JamPackGameplay.unity -> GameplaySettingsDropdown (gắn vào bánh răng góc trên phải)\n" +
            "3. JamPackGameplay.unity -> WinModal mới (chữ chạy từng từ + xu phát sáng + Continue / x2 Xu)\n" +
            "4. JamPackGameplay.unity -> LoseModal mới (Out of space! + Trái tim -1 + Play on 20 / Home / Free)\n\n" +
            "Tất cả đều là object thật trên Hierarchy để bạn tự do chỉnh sửa & thay ảnh!",
            "OK");
    }

    [MenuItem("FruitJam/UI/1. Tạo Settings Modal (Home.unity)", false, 41)]
    public static void BuildHomeSettingsMenu()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("FruitJam", "Hãy tắt Play Mode trước khi tạo UI.", "OK");
            return;
        }
        EnsureAllGeneratedSprites();
        BuildHomeSettingsSafe();
        Debug.Log("[FruitJam] Đã tạo xong SettingsModal trong Home.unity!");
    }

    [MenuItem("FruitJam/UI/2. Tạo Settings Dropdown & WinPopup Mới (JamPackGameplay.unity)", false, 42)]
    public static void BuildGameplaySettingsAndWinMenu()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("FruitJam", "Hãy tắt Play Mode trước khi tạo UI.", "OK");
            return;
        }
        EnsureAllGeneratedSprites();
        BuildGameplaySettingsAndWinSafe();
        Debug.Log("[FruitJam] Đã tạo xong GameplaySettingsDropdown & WinModal mới trong JamPackGameplay.unity!");
    }

    [MenuItem("FruitJam/UI/3. Tạo LosePopup Mới (JamPackGameplay.unity)", false, 43)]
    public static void BuildGameplayLoseModalMenu()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("FruitJam", "Hãy tắt Play Mode trước khi tạo UI.", "OK");
            return;
        }
        EnsureAllGeneratedSprites();
        BuildGameplayLoseModalSafe();
        EditorUtility.DisplayDialog(
            "FruitJam UI Builder",
            "Đã tạo xong LoseModal mới trong JamPackGameplay.unity!\n\n" +
            "- Tiêu đề \"Out of space!\" (zoom nhỏ -> to, giữ nguyên alpha)\n" +
            "- Trái tim đỏ + \"-1\" (không hào quang)\n" +
            "- Hàng trên: nút xanh \"Play on [Xu] 20\" + nút xanh \"Home\"\n" +
            "- Hàng dưới giữa: nút vàng \"Free + [Icon Quảng Cáo]\" (chơi free ngay)\n\n" +
            "Chọn LoseModal trên Hierarchy để bấm nút Preview chạy thử ngay trong Edit Mode hoặc Play Mode!",
            "OK");
        Debug.Log("[FruitJam] Đã tạo xong LoseModal mới trong JamPackGameplay.unity!");
    }

    // -------------------------------------------------------------------------
    // Safe Scene Open / Save Helpers (Never closes or discards active scene!)
    // -------------------------------------------------------------------------
    private static void BuildHomeSettingsSafe()
    {
        if (!File.Exists(HomeScenePath)) return;
        Scene active = SceneManager.GetActiveScene();
        if (active.IsValid() && active.isLoaded && active.path == HomeScenePath)
        {
            BuildHomeSettingsInScene(active);
            EditorSceneManager.SaveScene(active);
            return;
        }

        bool alreadyLoaded = false;
        Scene target = SceneManager.GetSceneByPath(HomeScenePath);
        if (target.IsValid() && target.isLoaded) alreadyLoaded = true;
        else target = EditorSceneManager.OpenScene(HomeScenePath, OpenSceneMode.Additive);

        BuildHomeSettingsInScene(target);
        EditorSceneManager.SaveScene(target);

        if (!alreadyLoaded && active.IsValid() && active != target)
        {
            SceneManager.SetActiveScene(active);
            EditorSceneManager.CloseScene(target, true);
        }
    }

    private static void BuildGameplaySettingsAndWinSafe()
    {
        if (!File.Exists(GameplayScenePath)) return;
        Scene active = SceneManager.GetActiveScene();
        if (active.IsValid() && active.isLoaded && active.path == GameplayScenePath)
        {
            BuildGameplaySettingsAndWinInScene(active);
            EditorSceneManager.SaveScene(active);
            return;
        }

        bool alreadyLoaded = false;
        Scene target = SceneManager.GetSceneByPath(GameplayScenePath);
        if (target.IsValid() && target.isLoaded) alreadyLoaded = true;
        else target = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Additive);

        BuildGameplaySettingsAndWinInScene(target);
        EditorSceneManager.SaveScene(target);

        if (!alreadyLoaded && active.IsValid() && active != target)
        {
            SceneManager.SetActiveScene(active);
            EditorSceneManager.CloseScene(target, true);
        }
    }

    // =========================================================================
    // 1. HOME SETTINGS MODAL (Home.unity — 402x874 Canvas Scale)
    // =========================================================================
    private static void BuildHomeSettingsInScene(Scene homeScene)
    {
        Canvas canvas = FindComponentInScene<Canvas>(homeScene);
        if (canvas == null) return;

        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        Sprite cardSpr = LoadSprite(GeneratedFolder + "/ui_rounded_card.png");
        Sprite circleSpr = LoadSprite(GeneratedFolder + "/ui_circle_btn.png");
        Sprite soundSpr = LoadSprite(GeneratedFolder + "/ui_icon_sound.png");
        Sprite musicSpr = LoadSprite(GeneratedFolder + "/ui_icon_music.png");
        Sprite vibSpr = LoadSprite(GeneratedFolder + "/ui_icon_vibrate.png");
        Sprite slashSpr = LoadSprite(GeneratedFolder + "/ui_icon_slash.png");
        Sprite globeSpr = LoadSprite(GeneratedFolder + "/ui_icon_globe.png");
        Sprite supportSpr = LoadSprite(GeneratedFolder + "/ui_icon_support.png");
        Sprite headerWoodSpr = LoadFirstSprite(UiFolder + "/board.png") ?? LoadFirstSprite(UiFolder + "/boarder_level.png");
        Sprite greenBtnSpr = LoadFirstSprite(UiFolder + "/bgquest1.png") ?? cardSpr;
        Sprite goldBtnSpr = LoadFirstSprite(UiFolder + "/bg_quest2.png") ?? cardSpr;

        // Wire trigger on Canvas/Settings_button
        Button gearBtn = null;
        Transform gearTr = canvas.transform.Find("Settings_button");
        if (gearTr != null)
        {
            gearBtn = gearTr.GetComponent<Button>();
            if (gearBtn == null) gearBtn = gearTr.gameObject.AddComponent<Button>();
            Image gImg = gearTr.GetComponent<Image>();
            if (gImg != null) gImg.raycastTarget = true;
        }

        // Remove old SettingsModal if rebuilding
        DestroyChildIfExists(canvas.transform, "SettingsModal");

        // Root Modal
        var modalGo = CreateUiObj("SettingsModal", canvas.transform);
        RectTransform modalRt = modalGo.GetComponent<RectTransform>();
        StretchFull(modalRt);

        // Dim Backdrop
        Image dimImg = CreateImg("DimOverlay", modalRt, null, new Color(0.08f, 0.04f, 0.02f, 0.65f));
        StretchFull(dimImg.rectTransform);
        dimImg.raycastTarget = true;

        // Main Cozy Bakery Card (310x420 on 402x874 Home Canvas)
        var cardRoot = CreateRect("PanelCard", modalRt, new Vector2(0f, -6f), new Vector2(316f, 412f));

        // Outer Honey-Gold Wood Rim
        Image outerRim = CreateImg("OuterFrame", cardRoot, cardSpr, new Color32(238, 178, 72, 255), Image.Type.Sliced);
        StretchFull(outerRim.rectTransform);
        outerRim.pixelsPerUnitMultiplier = 1.15f;
        AddShadow(outerRim.gameObject, new Color32(38, 16, 4, 145), new Vector2(0f, -6f));

        // Inner Cozy Cream Body
        Image innerBody = CreateImg("InnerPanel", cardRoot, cardSpr, new Color32(252, 241, 220, 255), Image.Type.Sliced);
        StretchFull(innerBody.rectTransform, 8f, 8f, 8f, 8f);
        innerBody.pixelsPerUnitMultiplier = 1.25f;

        // Wooden Top Header ("Settings")
        Image headerImg = CreateImg("HeaderBanner", cardRoot, headerWoodSpr ?? cardSpr,
            headerWoodSpr != null ? Color.white : new Color32(182, 108, 48, 255),
            headerWoodSpr != null ? Image.Type.Simple : Image.Type.Sliced);
        headerImg.rectTransform.anchoredPosition = new Vector2(0f, 196f);
        headerImg.rectTransform.sizeDelta = new Vector2(256f, 66f);
        headerImg.preserveAspect = false;

        TMP_Text headerTxt = CreateTmp("HeaderTitle", headerImg.rectTransform, "Settings", 30f, Color.white, font);
        StretchFull(headerTxt.rectTransform);
        headerTxt.outlineWidth = 0.26f;
        headerTxt.outlineColor = new Color32(74, 43, 24, 255);
        AddShadow(headerTxt.gameObject, new Color32(45, 20, 6, 170), new Vector2(0f, -2f));

        // Red Close Button (X) on Top-Right
        Image closeBg = CreateImg("CloseButton", cardRoot, circleSpr, new Color32(226, 68, 56, 255));
        closeBg.rectTransform.anchoredPosition = new Vector2(142f, 198f);
        closeBg.rectTransform.sizeDelta = new Vector2(44f, 44f);
        closeBg.raycastTarget = true;
        Button closeBtn = closeBg.gameObject.AddComponent<Button>();
        TMP_Text xTxt = CreateTmp("X", closeBg.rectTransform, "X", 24f, Color.white, font);
        StretchFull(xTxt.rectTransform);
        xTxt.outlineWidth = 0.26f;
        xTxt.outlineColor = new Color32(74, 43, 24, 255);

        // Top 3 Toggle Buttons Row: Sound | Music | Vibrations
        var soundToggle = CreateLabeledCircleToggle(cardRoot, "SoundToggle", "Sound", new Vector2(-86f, 106f), circleSpr, soundSpr, slashSpr, font);
        var musicToggle = CreateLabeledCircleToggle(cardRoot, "MusicToggle", "Music", new Vector2(0f, 106f), circleSpr, musicSpr, slashSpr, font);
        var vibToggle = CreateLabeledCircleToggle(cardRoot, "VibrationToggle", "Vibrations", new Vector2(86f, 106f), circleSpr, vibSpr, slashSpr, font);

        // Language Pill Button ("English" / "Tiếng Việt")
        Image langBg = CreateImg("LanguageButton", cardRoot, cardSpr, new Color32(142, 86, 46, 255), Image.Type.Sliced);
        langBg.rectTransform.anchoredPosition = new Vector2(0f, 22f);
        langBg.rectTransform.sizeDelta = new Vector2(246f, 46f);
        langBg.pixelsPerUnitMultiplier = 1.4f;
        langBg.raycastTarget = true;
        Button langBtn = langBg.gameObject.AddComponent<Button>();

        Image globeIcon = CreateImg("GlobeIcon", langBg.rectTransform, globeSpr, Color.white);
        globeIcon.rectTransform.anchoredPosition = new Vector2(-88f, 0f);
        globeIcon.rectTransform.sizeDelta = new Vector2(28f, 28f);

        TMP_Text langTxt = CreateTmp("LanguageText", langBg.rectTransform, "English", 20f, Color.white, font);
        langTxt.rectTransform.anchoredPosition = new Vector2(6f, 0f);
        langTxt.rectTransform.sizeDelta = new Vector2(150f, 38f);
        langTxt.alignment = TextAlignmentOptions.MidlineLeft;
        langTxt.outlineWidth = 0.22f;
        langTxt.outlineColor = new Color32(58, 28, 12, 255);

        TMP_Text langArrow = CreateTmp("Arrow", langBg.rectTransform, "▼", 14f, new Color32(255, 232, 186, 255), font);
        langArrow.rectTransform.anchoredPosition = new Vector2(96f, 0f);
        langArrow.rectTransform.sizeDelta = new Vector2(24f, 24f);

        // Replay Tutorial Pill Button (Warm Honey Gold)
        Image tutBg = CreateImg("ReplayTutorialButton", cardRoot, goldBtnSpr, Color.white,
            goldBtnSpr == cardSpr ? Image.Type.Sliced : Image.Type.Simple);
        tutBg.rectTransform.anchoredPosition = new Vector2(0f, -44f);
        tutBg.rectTransform.sizeDelta = new Vector2(246f, 52f);
        tutBg.raycastTarget = true;
        Button tutBtn = tutBg.gameObject.AddComponent<Button>();
        TMP_Text tutTxt = CreateTmp("Label", tutBg.rectTransform, "Replay Tutorial", 21f, Color.white, font);
        StretchFull(tutTxt.rectTransform);
        tutTxt.outlineWidth = 0.25f;
        tutTxt.outlineColor = new Color32(74, 43, 24, 255);

        // Support Pill Button (Bakery Green)
        Image supBg = CreateImg("SupportButton", cardRoot, greenBtnSpr, Color.white,
            greenBtnSpr == cardSpr ? Image.Type.Sliced : Image.Type.Simple);
        supBg.rectTransform.anchoredPosition = new Vector2(0f, -108f);
        supBg.rectTransform.sizeDelta = new Vector2(246f, 52f);
        supBg.raycastTarget = true;
        Button supBtn = supBg.gameObject.AddComponent<Button>();

        Image supIcon = CreateImg("SupportIcon", supBg.rectTransform, supportSpr, Color.white);
        supIcon.rectTransform.anchoredPosition = new Vector2(-72f, 0f);
        supIcon.rectTransform.sizeDelta = new Vector2(26f, 26f);

        TMP_Text supTxt = CreateTmp("Label", supBg.rectTransform, "Support", 22f, Color.white, font);
        supTxt.rectTransform.anchoredPosition = new Vector2(14f, 0f);
        supTxt.rectTransform.sizeDelta = new Vector2(160f, 44f);
        supTxt.outlineWidth = 0.25f;
        supTxt.outlineColor = new Color32(52, 30, 14, 255);

        // Support Toast Label
        TMP_Text toastTxt = CreateTmp("SupportToast", cardRoot, "Contact: fruitjam.studio@ptit.edu.vn", 13f, new Color32(98, 54, 22, 255), font);
        toastTxt.rectTransform.anchoredPosition = new Vector2(0f, -148f);
        toastTxt.rectTransform.sizeDelta = new Vector2(280f, 26f);
        toastTxt.gameObject.SetActive(false);

        // Footer User ID & Version
        TMP_Text footerTxt = CreateTmp("FooterInfo", cardRoot, "User ID : FJ-2026     v1.0.0", 13f, new Color32(126, 82, 46, 255), font);
        footerTxt.rectTransform.anchoredPosition = new Vector2(0f, -176f);
        footerTxt.rectTransform.sizeDelta = new Vector2(276f, 24f);

        // Attach & wire FruitJamSettingsController on Canvas (always active so Settings_button always works!)
        var ctrl = canvas.GetComponent<FruitJamSettingsController>();
        if (ctrl == null) ctrl = canvas.gameObject.AddComponent<FruitJamSettingsController>();

        SerializedObject so = new SerializedObject(ctrl);
        so.FindProperty("mode").enumValueIndex = (int)FruitJamSettingsController.PresentationMode.HomeModal;
        so.FindProperty("panelRoot").objectReferenceValue = modalGo;
        so.FindProperty("animatedCardRoot").objectReferenceValue = cardRoot;
        so.FindProperty("dimBackdropImage").objectReferenceValue = dimImg;
        so.FindProperty("triggerGearButton").objectReferenceValue = gearBtn;
        so.FindProperty("closeButton").objectReferenceValue = closeBtn;
        so.FindProperty("soundButton").objectReferenceValue = soundToggle.btn;
        so.FindProperty("soundBgImage").objectReferenceValue = soundToggle.bg;
        so.FindProperty("soundOffSlash").objectReferenceValue = soundToggle.slash;
        so.FindProperty("musicButton").objectReferenceValue = musicToggle.btn;
        so.FindProperty("musicBgImage").objectReferenceValue = musicToggle.bg;
        so.FindProperty("musicOffSlash").objectReferenceValue = musicToggle.slash;
        so.FindProperty("vibrationButton").objectReferenceValue = vibToggle.btn;
        so.FindProperty("vibrationBgImage").objectReferenceValue = vibToggle.bg;
        so.FindProperty("vibrationOffSlash").objectReferenceValue = vibToggle.slash;
        so.FindProperty("languageButton").objectReferenceValue = langBtn;
        so.FindProperty("languageLabel").objectReferenceValue = langTxt;
        so.FindProperty("supportButton").objectReferenceValue = supBtn;
        so.FindProperty("supportToastLabel").objectReferenceValue = toastTxt;
        so.FindProperty("replayTutorialOrExitButton").objectReferenceValue = tutBtn;
        so.FindProperty("targetSceneForExitOrTutorial").stringValue = "JamPackTutorial";
        so.ApplyModifiedPropertiesWithoutUndo();

        // Keep SettingsModal disabled in Edit Mode so Home looks clean right away!
        modalGo.SetActive(false);
        EditorUtility.SetDirty(ctrl);
        EditorSceneManager.MarkSceneDirty(homeScene);
    }

    // =========================================================================
    // 2. GAMEPLAY SETTINGS DROPDOWN + UPGRADED WINPOPUP (JamPackGameplay.unity)
    // =========================================================================
    private static void BuildGameplaySettingsAndWinInScene(Scene gameplayScene)
    {
        var gpCtrl = FindComponentInScene<JamPackGameplayController>(gameplayScene);
        if (gpCtrl == null) return;

        Canvas canvas = gpCtrl.GetComponentInChildren<Canvas>(true);
        if (canvas == null) return;
        RectTransform safeRoot = canvas.transform.Find("GameplaySafeContainer") as RectTransform ?? canvas.transform as RectTransform;

        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        Sprite circleSpr = LoadSprite(GeneratedFolder + "/ui_circle_btn.png");
        Sprite soundSpr = LoadSprite(GeneratedFolder + "/ui_icon_sound.png");
        Sprite musicSpr = LoadSprite(GeneratedFolder + "/ui_icon_music.png");
        Sprite vibSpr = LoadSprite(GeneratedFolder + "/ui_icon_vibrate.png");
        Sprite exitSpr = LoadSprite(GeneratedFolder + "/ui_icon_exit.png");
        Sprite slashSpr = LoadSprite(GeneratedFolder + "/ui_icon_slash.png");
        Sprite clapperSpr = LoadSprite(GeneratedFolder + "/ui_icon_clapper.png");
        Sprite sunburstSpr = LoadSprite(GeneratedFolder + "/ui_win_sunburst.png");
        Sprite glowSpr = LoadSprite(GeneratedFolder + "/ui_win_glow.png");
        Sprite sparkleSpr = LoadSprite(GeneratedFolder + "/ui_win_sparkle.png");

        Sprite coinSpr = LoadFirstSprite(UiFolder + "/coinapple.png");
        Sprite greenBtnSpr = LoadFirstSprite(UiFolder + "/bgquest1.png") ?? LoadSprite(GeneratedFolder + "/ui_rounded_card.png");
        Sprite goldBtnSpr = LoadFirstSprite(UiFolder + "/bg_quest2.png") ?? LoadSprite(GeneratedFolder + "/ui_rounded_card.png");

        // --- A. GAMEPLAY VERTICAL SETTINGS DROPDOWN (Image 3 style) ---
        Transform topHudTr = safeRoot.Find("TopHudBar");
        Transform gearBtnTr = topHudTr != null ? topHudTr.Find("ReplayButton") : null;
        Button gearBtn = gearBtnTr != null ? gearBtnTr.GetComponent<Button>() : null;

        DestroyChildIfExists(safeRoot, "GameplaySettingsDropdown");

        var dropRootGo = CreateUiObj("GameplaySettingsDropdown", safeRoot);
        RectTransform dropRootRt = dropRootGo.GetComponent<RectTransform>();
        StretchFull(dropRootRt);

        Transform winModalTr = safeRoot.Find("WinModal");
        if (winModalTr != null)
            dropRootRt.SetSiblingIndex(winModalTr.GetSiblingIndex());

        // Subtle click-outside backdrop to dismiss dropdown
        Image dropBackdrop = CreateImg("OutsideBackdrop", dropRootRt, null, new Color(0f, 0f, 0f, 0.18f));
        StretchFull(dropBackdrop.rectTransform);
        dropBackdrop.raycastTarget = true;

        // Vertical column directly under the top-right gear button (4 circular icons stacked downward)
        Vector2 colTopPos = new Vector2(456f, 830f);
        if (gearBtnTr != null && topHudTr != null)
        {
            Vector3 gearWorld = gearBtnTr.position;
            Vector3 localInSafe = safeRoot.InverseTransformPoint(gearWorld);
            colTopPos = new Vector2(localInSafe.x, localInSafe.y - 102f);
        }

        var colRt = CreateRect("DropdownColumn", dropRootRt, colTopPos, new Vector2(104f, 430f));
        colRt.pivot = new Vector2(0.5f, 1f);

        float stepY = -104f;
        var dSound = CreateDropdownCircleBtn(colRt, "SoundBtn", new Vector2(0f, 0f), new Color32(108, 192, 66, 255), circleSpr, soundSpr, slashSpr);
        var dMusic = CreateDropdownCircleBtn(colRt, "MusicBtn", new Vector2(0f, stepY), new Color32(108, 192, 66, 255), circleSpr, musicSpr, slashSpr);
        var dVib   = CreateDropdownCircleBtn(colRt, "VibrationBtn", new Vector2(0f, stepY * 2f), new Color32(108, 192, 66, 255), circleSpr, vibSpr, slashSpr);
        var dExit  = CreateDropdownCircleBtn(colRt, "ExitHomeBtn", new Vector2(0f, stepY * 3f), new Color32(228, 66, 62, 255), circleSpr, exitSpr, null);

        // Attach FruitJamSettingsController on JamPackGameplayRoot
        var settingsCtrl = gpCtrl.GetComponent<FruitJamSettingsController>();
        if (settingsCtrl == null) settingsCtrl = gpCtrl.gameObject.AddComponent<FruitJamSettingsController>();

        SerializedObject sSo = new SerializedObject(settingsCtrl);
        sSo.FindProperty("mode").enumValueIndex = (int)FruitJamSettingsController.PresentationMode.GameplayDropdown;
        sSo.FindProperty("panelRoot").objectReferenceValue = dropRootGo;
        sSo.FindProperty("animatedCardRoot").objectReferenceValue = colRt;
        sSo.FindProperty("dimBackdropImage").objectReferenceValue = dropBackdrop;
        sSo.FindProperty("triggerGearButton").objectReferenceValue = gearBtn;
        sSo.FindProperty("soundButton").objectReferenceValue = dSound.btn;
        sSo.FindProperty("soundBgImage").objectReferenceValue = dSound.bg;
        sSo.FindProperty("soundOffSlash").objectReferenceValue = dSound.slash;
        sSo.FindProperty("musicButton").objectReferenceValue = dMusic.btn;
        sSo.FindProperty("musicBgImage").objectReferenceValue = dMusic.bg;
        sSo.FindProperty("musicOffSlash").objectReferenceValue = dMusic.slash;
        sSo.FindProperty("vibrationButton").objectReferenceValue = dVib.btn;
        sSo.FindProperty("vibrationBgImage").objectReferenceValue = dVib.bg;
        sSo.FindProperty("vibrationOffSlash").objectReferenceValue = dVib.slash;
        sSo.FindProperty("replayTutorialOrExitButton").objectReferenceValue = dExit.btn;
        sSo.FindProperty("targetSceneForExitOrTutorial").stringValue = "Home";

        SerializedProperty itemsProp = sSo.FindProperty("dropdownItemRects");
        itemsProp.arraySize = 4;
        itemsProp.GetArrayElementAtIndex(0).objectReferenceValue = dSound.bg.rectTransform;
        itemsProp.GetArrayElementAtIndex(1).objectReferenceValue = dMusic.bg.rectTransform;
        itemsProp.GetArrayElementAtIndex(2).objectReferenceValue = dVib.bg.rectTransform;
        itemsProp.GetArrayElementAtIndex(3).objectReferenceValue = dExit.bg.rectTransform;
        sSo.ApplyModifiedPropertiesWithoutUndo();

        dropRootGo.SetActive(false);

        // --- B. UPGRADED WINMODAL (Image 4 style: "Well Done!" word-by-word + Glowing Coin Pile + Continue & x2 Coins) ---
        GameObject winGo = winModalTr != null ? winModalTr.gameObject : CreateUiObj("WinModal", safeRoot);
        RectTransform winRt = winGo.GetComponent<RectTransform>();
        StretchFull(winRt);

        // Clear old placeholder children inside WinModal so we build the crisp Image 4 structure cleanly
        for (int i = winRt.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(winRt.GetChild(i).gameObject);

        // Keep/configure dark backdrop Image directly on WinModal
        Image winDim = winGo.GetComponent<Image>();
        if (winDim == null) winDim = winGo.AddComponent<Image>();
        winDim.sprite = null;
        winDim.color = new Color(0.06f, 0.035f, 0.015f, 0.78f);
        winDim.raycastTarget = true;

        // 1. Word-by-word Title Group ("Well" + "Done!")
        var titleGroup = CreateRect("TitleGroup", winRt, new Vector2(0f, 480f), new Vector2(920f, 180f));
        var word0 = CreateWinTitleWord("Word_0", titleGroup, "Well", new Vector2(-180f, 0f), new Vector2(360f, 160f), font);
        var word1 = CreateWinTitleWord("Word_1", titleGroup, "Done!", new Vector2(185f, 0f), new Vector2(400f, 160f), font);

        // 2. Center Coin Showcase (Sunburst Rays + Soft Glow Halo + Coin Pile + Twinkling Sparkles + "+50" Badge)
        var coinShowcase = CreateRect("CoinShowcase", winRt, new Vector2(0f, 45f), new Vector2(680f, 680f));
        CanvasGroup coinCg = coinShowcase.gameObject.AddComponent<CanvasGroup>();
        coinCg.blocksRaycasts = false;

        Image raysImg = CreateImg("SunburstRays", coinShowcase, sunburstSpr, new Color(1f, 0.96f, 0.78f, 0.72f));
        raysImg.rectTransform.sizeDelta = new Vector2(680f, 680f);

        Image glowImg = CreateImg("CenterGlow", coinShowcase, glowSpr, new Color(1f, 0.92f, 0.62f, 0.85f));
        glowImg.rectTransform.sizeDelta = new Vector2(540f, 540f);

        Image coinPileImg = CreateImg("CoinPileImage", coinShowcase, coinSpr, Color.white);
        coinPileImg.rectTransform.anchoredPosition = new Vector2(0f, 10f);
        coinPileImg.rectTransform.sizeDelta = new Vector2(310f, 310f);
        coinPileImg.preserveAspect = true;
        AddShadow(coinPileImg.gameObject, new Color32(42, 18, 4, 160), new Vector2(0f, -14f));

        // 5 Twinkling 4-point Sparkles around the coin pile
        Vector2[] spOffsets =
        {
            new Vector2(168f, 148f),
            new Vector2(-185f, 92f),
            new Vector2(205f, -35f),
            new Vector2(-150f, -125f),
            new Vector2(72f, 185f)
        };
        float[] spSizes = { 62f, 46f, 52f, 44f, 38f };
        RectTransform[] sparkleRts = new RectTransform[spOffsets.Length];
        for (int i = 0; i < spOffsets.Length; i++)
        {
            Image sp = CreateImg($"Sparkle_{i}", coinShowcase, sparkleSpr, new Color32(255, 248, 196, 255));
            sp.rectTransform.anchoredPosition = spOffsets[i];
            sp.rectTransform.sizeDelta = new Vector2(spSizes[i], spSizes[i]);
            sparkleRts[i] = sp.rectTransform;
        }

        TMP_Text rewardBadge = CreateTmp("RewardAmountText", coinShowcase, "+50", 62f, new Color32(255, 232, 92, 255), font);
        rewardBadge.rectTransform.anchoredPosition = new Vector2(0f, -195f);
        rewardBadge.rectTransform.sizeDelta = new Vector2(340f, 88f);
        rewardBadge.outlineWidth = 0.28f;
        rewardBadge.outlineColor = new Color32(74, 43, 24, 255);
        AddShadow(rewardBadge.gameObject, new Color32(30, 12, 2, 195), new Vector2(0f, -6f));

        // 3. Bottom Buttons Row: Green "Continue" (Left) + Golden "x2 [Coin] 100" (Right)
        var btnRow = CreateRect("ButtonsRow", winRt, new Vector2(0f, -490f), new Vector2(960f, 190f));

        // Left: Green Continue Button (uses bgquest1.png!)
        Image contImg = CreateImg("ContinueBtn", btnRow, greenBtnSpr, Color.white, Image.Type.Simple);
        contImg.rectTransform.anchoredPosition = new Vector2(-235f, 0f);
        contImg.rectTransform.sizeDelta = new Vector2(430f, 152f);
        contImg.preserveAspect = false;
        contImg.raycastTarget = true;
        Button contBtn = contImg.gameObject.AddComponent<Button>();
        CanvasGroup contCg = contImg.gameObject.AddComponent<CanvasGroup>();
        AddShadow(contImg.gameObject, new Color32(24, 12, 4, 155), new Vector2(0f, -10f));

        TMP_Text contTxt = CreateTmp("Label", contImg.rectTransform, "Continue", 56f, Color.white, font);
        StretchFull(contTxt.rectTransform);
        contTxt.outlineWidth = 0.26f;
        contTxt.outlineColor = new Color32(42, 74, 20, 255);
        AddShadow(contTxt.gameObject, new Color32(20, 44, 10, 190), new Vector2(0f, -4f));

        // Right: Golden x2 Coin Button (uses bg_quest2.png!)
        Image dblImg = CreateImg("DoubleCoinBtn", btnRow, goldBtnSpr, Color.white, Image.Type.Simple);
        dblImg.rectTransform.anchoredPosition = new Vector2(235f, 0f);
        dblImg.rectTransform.sizeDelta = new Vector2(430f, 152f);
        dblImg.preserveAspect = false;
        dblImg.raycastTarget = true;
        Button dblBtn = dblImg.gameObject.AddComponent<Button>();
        CanvasGroup dblCg = dblImg.gameObject.AddComponent<CanvasGroup>();
        AddShadow(dblImg.gameObject, new Color32(36, 18, 4, 155), new Vector2(0f, -10f));

        TMP_Text x2Txt = CreateTmp("X2Label", dblImg.rectTransform, "x2", 56f, Color.white, font);
        x2Txt.rectTransform.anchoredPosition = new Vector2(-108f, 0f);
        x2Txt.rectTransform.sizeDelta = new Vector2(120f, 100f);
        x2Txt.outlineWidth = 0.28f;
        x2Txt.outlineColor = new Color32(138, 62, 14, 255);
        AddShadow(x2Txt.gameObject, new Color32(82, 34, 6, 180), new Vector2(0f, -4f));

        Image smallCoin = CreateImg("CoinIcon", dblImg.rectTransform, coinSpr, Color.white);
        smallCoin.rectTransform.anchoredPosition = new Vector2(-12f, 2f);
        smallCoin.rectTransform.sizeDelta = new Vector2(72f, 72f);
        smallCoin.preserveAspect = true;

        TMP_Text dblAmtTxt = CreateTmp("AmountLabel", dblImg.rectTransform, "100", 56f, Color.white, font);
        dblAmtTxt.rectTransform.anchoredPosition = new Vector2(96f, 0f);
        dblAmtTxt.rectTransform.sizeDelta = new Vector2(150f, 100f);
        dblAmtTxt.alignment = TextAlignmentOptions.MidlineLeft;
        dblAmtTxt.outlineWidth = 0.28f;
        dblAmtTxt.outlineColor = new Color32(138, 62, 14, 255);
        AddShadow(dblAmtTxt.gameObject, new Color32(82, 34, 6, 180), new Vector2(0f, -4f));

        // Cute video/clapperboard badge on top-right corner of x2 button (matching Image 4!)
        Image clapBadge = CreateImg("VideoBadge", dblImg.rectTransform, clapperSpr, Color.white);
        clapBadge.rectTransform.anchoredPosition = new Vector2(182f, 58f);
        clapBadge.rectTransform.sizeDelta = new Vector2(88f, 88f);
        clapBadge.rectTransform.localEulerAngles = new Vector3(0f, 0f, -12f);

        // Attach & wire JamPackWinModalAnimator directly on WinModal
        var winAnim = winGo.GetComponent<JamPackWinModalAnimator>();
        if (winAnim == null) winAnim = winGo.AddComponent<JamPackWinModalAnimator>();

        SerializedObject wSo = new SerializedObject(winAnim);
        wSo.FindProperty("dimBackdropImage").objectReferenceValue = winDim;

        SerializedProperty wordRectsProp = wSo.FindProperty("titleWordRects");
        wordRectsProp.arraySize = 2;
        wordRectsProp.GetArrayElementAtIndex(0).objectReferenceValue = word0.rt;
        wordRectsProp.GetArrayElementAtIndex(1).objectReferenceValue = word1.rt;

        SerializedProperty wordGroupsProp = wSo.FindProperty("titleWordGroups");
        wordGroupsProp.arraySize = 2;
        wordGroupsProp.GetArrayElementAtIndex(0).objectReferenceValue = word0.cg;
        wordGroupsProp.GetArrayElementAtIndex(1).objectReferenceValue = word1.cg;

        wSo.FindProperty("coinShowcaseRoot").objectReferenceValue = coinShowcase;
        wSo.FindProperty("coinShowcaseGroup").objectReferenceValue = coinCg;
        wSo.FindProperty("sunburstRaysRect").objectReferenceValue = raysImg.rectTransform;
        wSo.FindProperty("centerGlowRect").objectReferenceValue = glowImg.rectTransform;
        wSo.FindProperty("coinPileRect").objectReferenceValue = coinPileImg.rectTransform;

        SerializedProperty spProp = wSo.FindProperty("sparkleRects");
        spProp.arraySize = sparkleRts.Length;
        for (int i = 0; i < sparkleRts.Length; i++)
            spProp.GetArrayElementAtIndex(i).objectReferenceValue = sparkleRts[i];

        wSo.FindProperty("baseRewardBadgeText").objectReferenceValue = rewardBadge;
        wSo.FindProperty("continueBtnRect").objectReferenceValue = contImg.rectTransform;
        wSo.FindProperty("continueBtnGroup").objectReferenceValue = contCg;
        wSo.FindProperty("continueButton").objectReferenceValue = contBtn;
        wSo.FindProperty("doubleCoinBtnRect").objectReferenceValue = dblImg.rectTransform;
        wSo.FindProperty("doubleCoinBtnGroup").objectReferenceValue = dblCg;
        wSo.FindProperty("doubleCoinButton").objectReferenceValue = dblBtn;
        wSo.FindProperty("doubleCoinAmountText").objectReferenceValue = dblAmtTxt;
        wSo.ApplyModifiedPropertiesWithoutUndo();

        // Update JamPackGameplayController serialized WinModal ref cleanly
        SerializedObject gpSo = new SerializedObject(gpCtrl);
        gpSo.FindProperty("winModalObj").objectReferenceValue = winGo;
        gpSo.FindProperty("winRewardText").objectReferenceValue = rewardBadge;
        gpSo.FindProperty("winNextLevelBtn").objectReferenceValue = contBtn;
        gpSo.ApplyModifiedPropertiesWithoutUndo();

        winGo.SetActive(false);
        EditorUtility.SetDirty(gpCtrl);
        EditorUtility.SetDirty(settingsCtrl);
        EditorUtility.SetDirty(winAnim);
        EditorSceneManager.MarkSceneDirty(gameplayScene);
    }

    // =========================================================================
    // 3. UPGRADED LOSEPOPUP (JamPackGameplay.unity)
    //    "Out of space!" (scale small->big, alpha=1) + Heart -1 (no halo)
    //    + Top row: Green "Play on 20" & Green "Home"
    //    + Bottom center: Golden "Free + Ad Icon"
    // =========================================================================
    private static void BuildGameplayLoseModalSafe()
    {
        if (!File.Exists(GameplayScenePath)) return;
        Scene active = SceneManager.GetActiveScene();
        if (active.IsValid() && active.isLoaded && active.path == GameplayScenePath)
        {
            BuildLoseModalInScene(active);
            EditorSceneManager.SaveScene(active);
            return;
        }

        bool alreadyLoaded = false;
        Scene target = SceneManager.GetSceneByPath(GameplayScenePath);
        if (target.IsValid() && target.isLoaded) alreadyLoaded = true;
        else target = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Additive);

        BuildLoseModalInScene(target);
        EditorSceneManager.SaveScene(target);

        if (!alreadyLoaded && active.IsValid() && active != target)
        {
            SceneManager.SetActiveScene(active);
            EditorSceneManager.CloseScene(target, true);
        }
    }

    private static void BuildLoseModalInScene(Scene gameplayScene)
    {
        var gpCtrl = FindComponentInScene<JamPackGameplayController>(gameplayScene);
        if (gpCtrl == null) return;

        Canvas canvas = gpCtrl.GetComponentInChildren<Canvas>(true);
        if (canvas == null) return;
        RectTransform safeRoot = canvas.transform.Find("GameplaySafeContainer") as RectTransform ?? canvas.transform as RectTransform;

        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        Sprite clapperSpr = LoadSprite(GeneratedFolder + "/ui_icon_clapper.png");
        Sprite coinSpr = LoadFirstSprite(UiFolder + "/coinapple.png");
        Sprite heartSpr = LoadNamedSprite(UiFolder + "/heart_icon.png", "heart_icon_1") ?? LoadFirstSprite(UiFolder + "/heart_icon.png");
        Sprite greenBtnSpr = LoadFirstSprite(UiFolder + "/bgquest1.png") ?? LoadSprite(GeneratedFolder + "/ui_rounded_card.png");
        Sprite goldBtnSpr = LoadFirstSprite(UiFolder + "/bg_quest2.png") ?? LoadSprite(GeneratedFolder + "/ui_rounded_card.png");

        Transform loseModalTr = safeRoot.Find("LoseModal");
        GameObject loseGo = loseModalTr != null ? loseModalTr.gameObject : CreateUiObj("LoseModal", safeRoot);
        RectTransform loseRt = loseGo.GetComponent<RectTransform>();
        StretchFull(loseRt);

        for (int i = loseRt.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(loseRt.GetChild(i).gameObject);

        // Dark dim backdrop matching WinModal
        Image loseDim = loseGo.GetComponent<Image>();
        if (loseDim == null) loseDim = loseGo.AddComponent<Image>();
        loseDim.sprite = null;
        loseDim.color = new Color(0.06f, 0.035f, 0.015f, 0.78f);
        loseDim.raycastTarget = true;

        // 1. Title: "Out of space!" (same warm style as "Well Done!", scales small -> full with alpha=1)
        var titleGo = new GameObject("OutOfSpaceTitle", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        titleGo.layer = loseGo.layer;
        RectTransform titleRt = titleGo.GetComponent<RectTransform>();
        titleRt.SetParent(loseRt, false);
        titleRt.anchorMin = titleRt.anchorMax = new Vector2(0.5f, 0.5f);
        titleRt.anchoredPosition = new Vector2(0f, 480f);
        titleRt.sizeDelta = new Vector2(960f, 170f);

        TMP_Text titleTmp = titleGo.GetComponent<TextMeshProUGUI>();
        if (font != null) titleTmp.font = font;
        titleTmp.text = "Out of space!";
        titleTmp.fontSize = 104f;
        titleTmp.fontStyle = FontStyles.Bold;
        titleTmp.alignment = TextAlignmentOptions.Center;
        titleTmp.color = Color.white;
        titleTmp.enableVertexGradient = true;
        titleTmp.colorGradient = new VertexGradient(
            new Color32(255, 252, 236, 255),
            new Color32(255, 252, 236, 255),
            new Color32(255, 198, 128, 255),
            new Color32(255, 178, 108, 255));
        titleTmp.outlineWidth = 0.28f;
        titleTmp.outlineColor = new Color32(142, 60, 14, 255);
        titleTmp.raycastTarget = false;
        AddShadow(titleGo, new Color32(36, 14, 4, 200), new Vector2(0f, -9f));

        // 2. Center Heart Showcase (NO sunburst, NO glow halo, NO sparkles!) + "-1" text below
        var heartShowcase = CreateRect("HeartShowcase", loseRt, new Vector2(0f, 70f), new Vector2(460f, 440f));

        Image heartImg = CreateImg("HeartImage", heartShowcase, heartSpr, Color.white);
        heartImg.rectTransform.anchoredPosition = new Vector2(0f, 34f);
        heartImg.rectTransform.sizeDelta = new Vector2(275f, 245f);
        heartImg.preserveAspect = true;
        AddShadow(heartImg.gameObject, new Color32(42, 14, 10, 165), new Vector2(0f, -14f));

        TMP_Text penaltyTxt = CreateTmp("HeartPenaltyText", heartShowcase, "-1", 68f, new Color32(255, 96, 88, 255), font);
        penaltyTxt.rectTransform.anchoredPosition = new Vector2(0f, -148f);
        penaltyTxt.rectTransform.sizeDelta = new Vector2(260f, 92f);
        penaltyTxt.outlineWidth = 0.28f;
        penaltyTxt.outlineColor = new Color32(74, 43, 24, 255);
        AddShadow(penaltyTxt.gameObject, new Color32(30, 10, 6, 195), new Vector2(0f, -6f));

        // 3. Top Buttons Row: Left Green "Play on [Coin] 20" | Right Green "Home"
        var btnRow = CreateRect("ButtonsRow", loseRt, new Vector2(0f, -385f), new Vector2(960f, 180f));

        // Left: Green "Play on [Coin] 20"
        Image playOnImg = CreateImg("PlayOnBtn", btnRow, greenBtnSpr, Color.white, Image.Type.Simple);
        playOnImg.rectTransform.anchoredPosition = new Vector2(-235f, 0f);
        playOnImg.rectTransform.sizeDelta = new Vector2(430f, 152f);
        playOnImg.preserveAspect = false;
        playOnImg.raycastTarget = true;
        Button playOnBtn = playOnImg.gameObject.AddComponent<Button>();
        playOnBtn.transition = Selectable.Transition.None;
        CanvasGroup playOnCg = playOnImg.gameObject.AddComponent<CanvasGroup>();
        AddShadow(playOnImg.gameObject, new Color32(24, 12, 4, 155), new Vector2(0f, -10f));

        TMP_Text playOnLabel = CreateTmp("PlayOnLabel", playOnImg.rectTransform, "Play on", 46f, Color.white, font);
        playOnLabel.rectTransform.anchoredPosition = new Vector2(-84f, 0f);
        playOnLabel.rectTransform.sizeDelta = new Vector2(220f, 100f);
        playOnLabel.alignment = TextAlignmentOptions.MidlineRight;
        playOnLabel.outlineWidth = 0.26f;
        playOnLabel.outlineColor = new Color32(42, 74, 20, 255);
        AddShadow(playOnLabel.gameObject, new Color32(20, 44, 10, 190), new Vector2(0f, -4f));

        Image playOnCoin = CreateImg("CoinIcon", playOnImg.rectTransform, coinSpr, Color.white);
        playOnCoin.rectTransform.anchoredPosition = new Vector2(62f, 2f);
        playOnCoin.rectTransform.sizeDelta = new Vector2(58f, 58f);
        playOnCoin.preserveAspect = true;

        TMP_Text playOnCost = CreateTmp("CostLabel", playOnImg.rectTransform, "20", 48f, new Color32(255, 244, 170, 255), font);
        playOnCost.rectTransform.anchoredPosition = new Vector2(142f, 0f);
        playOnCost.rectTransform.sizeDelta = new Vector2(100f, 100f);
        playOnCost.alignment = TextAlignmentOptions.MidlineLeft;
        playOnCost.outlineWidth = 0.26f;
        playOnCost.outlineColor = new Color32(42, 74, 20, 255);
        AddShadow(playOnCost.gameObject, new Color32(20, 44, 10, 190), new Vector2(0f, -4f));

        // Right: Green "Home" (identical style to WinPopup "Continue" button)
        Image homeImg = CreateImg("HomeBtn", btnRow, greenBtnSpr, Color.white, Image.Type.Simple);
        homeImg.rectTransform.anchoredPosition = new Vector2(235f, 0f);
        homeImg.rectTransform.sizeDelta = new Vector2(430f, 152f);
        homeImg.preserveAspect = false;
        homeImg.raycastTarget = true;
        Button homeBtn = homeImg.gameObject.AddComponent<Button>();
        homeBtn.transition = Selectable.Transition.None;
        CanvasGroup homeCg = homeImg.gameObject.AddComponent<CanvasGroup>();
        AddShadow(homeImg.gameObject, new Color32(24, 12, 4, 155), new Vector2(0f, -10f));

        TMP_Text homeLabel = CreateTmp("Label", homeImg.rectTransform, "Home", 56f, Color.white, font);
        StretchFull(homeLabel.rectTransform);
        homeLabel.outlineWidth = 0.26f;
        homeLabel.outlineColor = new Color32(42, 74, 20, 255);
        AddShadow(homeLabel.gameObject, new Color32(20, 44, 10, 190), new Vector2(0f, -4f));

        // 4. Bottom-Center Button: Golden "Free" + Ad/Clapperboard Icon
        Image freeImg = CreateImg("FreeReviveBtn", loseRt, goldBtnSpr, Color.white, Image.Type.Simple);
        freeImg.rectTransform.anchoredPosition = new Vector2(0f, -575f);
        freeImg.rectTransform.sizeDelta = new Vector2(440f, 152f);
        freeImg.preserveAspect = false;
        freeImg.raycastTarget = true;
        Button freeBtn = freeImg.gameObject.AddComponent<Button>();
        freeBtn.transition = Selectable.Transition.None;
        CanvasGroup freeCg = freeImg.gameObject.AddComponent<CanvasGroup>();
        AddShadow(freeImg.gameObject, new Color32(36, 18, 4, 155), new Vector2(0f, -10f));

        TMP_Text freeLabel = CreateTmp("FreeLabel", freeImg.rectTransform, "Free", 56f, Color.white, font);
        freeLabel.rectTransform.anchoredPosition = new Vector2(-42f, 0f);
        freeLabel.rectTransform.sizeDelta = new Vector2(200f, 100f);
        freeLabel.alignment = TextAlignmentOptions.Center;
        freeLabel.outlineWidth = 0.28f;
        freeLabel.outlineColor = new Color32(138, 62, 14, 255);
        AddShadow(freeLabel.gameObject, new Color32(82, 34, 6, 180), new Vector2(0f, -4f));

        Image adIcon = CreateImg("AdIcon", freeImg.rectTransform, clapperSpr, Color.white);
        adIcon.rectTransform.anchoredPosition = new Vector2(88f, 2f);
        adIcon.rectTransform.sizeDelta = new Vector2(78f, 78f);
        adIcon.preserveAspect = true;
        adIcon.rectTransform.localEulerAngles = new Vector3(0f, 0f, -8f);

        // Attach & wire JamPackLoseModalAnimator on LoseModal
        var loseAnim = loseGo.GetComponent<JamPackLoseModalAnimator>();
        if (loseAnim == null) loseAnim = loseGo.AddComponent<JamPackLoseModalAnimator>();

        SerializedObject lSo = new SerializedObject(loseAnim);
        lSo.FindProperty("dimBackdropImage").objectReferenceValue = loseDim;
        lSo.FindProperty("titleRect").objectReferenceValue = titleRt;
        lSo.FindProperty("titleText").objectReferenceValue = titleTmp;
        lSo.FindProperty("heartShowcaseRoot").objectReferenceValue = heartShowcase;
        lSo.FindProperty("heartIconRect").objectReferenceValue = heartImg.rectTransform;
        lSo.FindProperty("heartPenaltyText").objectReferenceValue = penaltyTxt;
        lSo.FindProperty("playOnBtnRect").objectReferenceValue = playOnImg.rectTransform;
        lSo.FindProperty("playOnBtnGroup").objectReferenceValue = playOnCg;
        lSo.FindProperty("playOnButton").objectReferenceValue = playOnBtn;
        lSo.FindProperty("playOnCostText").objectReferenceValue = playOnCost;
        lSo.FindProperty("homeBtnRect").objectReferenceValue = homeImg.rectTransform;
        lSo.FindProperty("homeBtnGroup").objectReferenceValue = homeCg;
        lSo.FindProperty("homeButton").objectReferenceValue = homeBtn;
        lSo.FindProperty("freeBtnRect").objectReferenceValue = freeImg.rectTransform;
        lSo.FindProperty("freeBtnGroup").objectReferenceValue = freeCg;
        lSo.FindProperty("freeButton").objectReferenceValue = freeBtn;
        lSo.ApplyModifiedPropertiesWithoutUndo();

        // Update JamPackGameplayController serialized LoseModal ref cleanly
        SerializedObject gpSo = new SerializedObject(gpCtrl);
        gpSo.FindProperty("loseModalObj").objectReferenceValue = loseGo;
        gpSo.FindProperty("loseReviveBtn").objectReferenceValue = playOnBtn;
        gpSo.FindProperty("loseRetryBtn").objectReferenceValue = homeBtn;
        gpSo.ApplyModifiedPropertiesWithoutUndo();

        loseGo.SetActive(false);
        EditorUtility.SetDirty(gpCtrl);
        EditorUtility.SetDirty(loseAnim);
        EditorSceneManager.MarkSceneDirty(gameplayScene);
    }

    // -------------------------------------------------------------------------
    // UI Element Builders
    // -------------------------------------------------------------------------
    private static (Button btn, Image bg, GameObject slash) CreateLabeledCircleToggle(
        Transform parent, string name, string label, Vector2 pos, Sprite circleSpr, Sprite iconSpr, Sprite slashSpr, TMP_FontAsset font)
    {
        var holder = CreateRect(name, parent, pos, new Vector2(76f, 84f));
        TMP_Text cap = CreateTmp("Caption", holder, label, 13.5f, new Color32(94, 52, 22, 255), font);
        cap.rectTransform.anchoredPosition = new Vector2(0f, 34f);
        cap.rectTransform.sizeDelta = new Vector2(88f, 22f);

        Image bg = CreateImg("CircleBtn", holder, circleSpr, new Color32(108, 192, 66, 255));
        bg.rectTransform.anchoredPosition = new Vector2(0f, -8f);
        bg.rectTransform.sizeDelta = new Vector2(58f, 58f);
        bg.raycastTarget = true;
        Button btn = bg.gameObject.AddComponent<Button>();

        Image icon = CreateImg("Icon", bg.rectTransform, iconSpr, Color.white);
        icon.rectTransform.sizeDelta = new Vector2(34f, 34f);

        Image slash = CreateImg("OffSlash", bg.rectTransform, slashSpr, new Color32(236, 56, 48, 255));
        slash.rectTransform.sizeDelta = new Vector2(40f, 40f);
        slash.gameObject.SetActive(false);

        return (btn, bg, slash.gameObject);
    }

    private static (Button btn, Image bg, GameObject slash) CreateDropdownCircleBtn(
        Transform parent, string name, Vector2 pos, Color bgTint, Sprite circleSpr, Sprite iconSpr, Sprite slashSpr)
    {
        Image bg = CreateImg(name, parent, circleSpr, bgTint);
        bg.rectTransform.anchorMin = bg.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        bg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        bg.rectTransform.anchoredPosition = pos - new Vector2(0f, 46f);
        bg.rectTransform.sizeDelta = new Vector2(92f, 92f);
        bg.raycastTarget = true;
        Button btn = bg.gameObject.AddComponent<Button>();
        AddShadow(bg.gameObject, new Color32(24, 12, 4, 150), new Vector2(0f, -6f));

        Image icon = CreateImg("Icon", bg.rectTransform, iconSpr, Color.white);
        icon.rectTransform.sizeDelta = new Vector2(54f, 54f);

        GameObject slashObj = null;
        if (slashSpr != null)
        {
            Image slash = CreateImg("OffSlash", bg.rectTransform, slashSpr, new Color32(236, 56, 48, 255));
            slash.rectTransform.sizeDelta = new Vector2(64f, 64f);
            slash.gameObject.SetActive(false);
            slashObj = slash.gameObject;
        }
        return (btn, bg, slashObj);
    }

    private static (RectTransform rt, CanvasGroup cg) CreateWinTitleWord(
        string name, Transform parent, string word, Vector2 pos, Vector2 size, TMP_FontAsset font)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(CanvasGroup));
        go.layer = parent.gameObject.layer;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        CanvasGroup cg = go.GetComponent<CanvasGroup>();
        cg.blocksRaycasts = false;

        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = word;
        tmp.fontSize = 116f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableVertexGradient = true;
        tmp.colorGradient = new VertexGradient(
            new Color32(255, 252, 236, 255),
            new Color32(255, 252, 236, 255),
            new Color32(255, 224, 146, 255),
            new Color32(255, 224, 146, 255));
        tmp.color = Color.white;
        tmp.outlineWidth = 0.30f;
        tmp.outlineColor = new Color32(198, 92, 18, 255); // Warm orange-gold outer outline like Image 4!
        tmp.raycastTarget = false;

        AddShadow(go, new Color32(74, 34, 8, 220), new Vector2(0f, -10f));
        return (rt, cg);
    }

    // -------------------------------------------------------------------------
    // Programmatic Crisp SDF UI Sprites (Generated once into SettingsWinSprites/)
    // -------------------------------------------------------------------------
    private static void EnsureAllGeneratedSprites()
    {
        if (!Directory.Exists(GeneratedFolder))
            Directory.CreateDirectory(GeneratedFolder);

        bool importedAny = false;
        importedAny |= EnsureRoundedCardSprite(GeneratedFolder + "/ui_rounded_card.png");
        importedAny |= EnsureGlossyCircleSprite(GeneratedFolder + "/ui_circle_btn.png");
        importedAny |= EnsureSoundIconSprite(GeneratedFolder + "/ui_icon_sound.png");
        importedAny |= EnsureMusicIconSprite(GeneratedFolder + "/ui_icon_music.png");
        importedAny |= EnsureVibrateIconSprite(GeneratedFolder + "/ui_icon_vibrate.png");
        importedAny |= EnsureExitIconSprite(GeneratedFolder + "/ui_icon_exit.png");
        importedAny |= EnsureSlashIconSprite(GeneratedFolder + "/ui_icon_slash.png");
        importedAny |= EnsureGlobeIconSprite(GeneratedFolder + "/ui_icon_globe.png");
        importedAny |= EnsureSupportIconSprite(GeneratedFolder + "/ui_icon_support.png");
        importedAny |= EnsureClapperIconSprite(GeneratedFolder + "/ui_icon_clapper.png");
        importedAny |= EnsureSunburstSprite(GeneratedFolder + "/ui_win_sunburst.png");
        importedAny |= EnsureGlowHaloSprite(GeneratedFolder + "/ui_win_glow.png");
        importedAny |= EnsureSparkleSprite(GeneratedFolder + "/ui_win_sparkle.png");

        if (importedAny) AssetDatabase.Refresh();
    }

    private static bool SaveSpriteTex(string path, Texture2D tex, Vector4 border)
    {
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.spriteBorder = border;
            imp.SaveAndReimport();
        }
        return true;
    }

    private static bool EnsureRoundedCardSprite(string path)
    {
        if (File.Exists(path)) return false;
        const int S = 128;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        var px = new Color32[S * S];
        Color outline = new Color32(74, 43, 24, 255);
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            Vector2 d = new Vector2(Mathf.Abs(x + 0.5f - 64f) - 34f, Mathf.Abs(y + 0.5f - 64f) - 34f);
            float dist = Vector2.Max(d, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - 26f;
            float a = Mathf.Clamp01(1.0f - dist);
            Color c = dist > -4.2f ? outline : Color.white;
            c.a = a;
            px[y * S + x] = c;
        }
        tex.SetPixels32(px);
        tex.Apply();
        return SaveSpriteTex(path, tex, new Vector4(36f, 36f, 36f, 36f));
    }

    private static bool EnsureGlossyCircleSprite(string path)
    {
        if (File.Exists(path)) return false;
        const int S = 128;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        var px = new Color32[S * S];
        Color outline = new Color32(74, 43, 24, 255);
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float dx = x + 0.5f - 64f;
            float dy = y + 0.5f - 64f;
            float dist = Mathf.Sqrt(dx * dx + dy * dy) - 58f;
            float a = Mathf.Clamp01(1.0f - dist);
            Color c;
            if (dist > -4.5f) c = outline;
            else
            {
                float shade = Mathf.Lerp(0.84f, 1.0f, Mathf.Clamp01((y - 12f) / 104f));
                // Subtle glossy upper crescent
                float hl = (dy > 16f && dist < -8f && Mathf.Abs(dx) < 38f) ? 0.16f : 0f;
                c = new Color(Mathf.Min(1f, shade + hl), Mathf.Min(1f, shade + hl), Mathf.Min(1f, shade + hl), 1f);
            }
            c.a = a;
            px[y * S + x] = c;
        }
        tex.SetPixels32(px);
        tex.Apply();
        return SaveSpriteTex(path, tex, Vector4.zero);
    }

    private static bool EnsureSoundIconSprite(string path)
    {
        if (File.Exists(path)) return false;
        const int S = 128;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        var px = new Color32[S * S];
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float fx = x + 0.5f, fy = y + 0.5f;
            bool body = fx >= 24f && fx <= 44f && Mathf.Abs(fy - 64f) <= 15f;
            bool cone = fx >= 40f && fx <= 68f && Mathf.Abs(fy - 64f) <= Mathf.Lerp(15f, 34f, (fx - 40f) / 28f);
            float r = Vector2.Distance(new Vector2(fx, fy), new Vector2(68f, 64f));
            bool arc1 = fx > 74f && Mathf.Abs(r - 18f) <= 4.2f && Mathf.Abs(fy - 64f) <= 18f;
            bool arc2 = fx > 78f && Mathf.Abs(r - 32f) <= 4.2f && Mathf.Abs(fy - 64f) <= 28f;
            px[y * S + x] = (body || cone || arc1 || arc2) ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
        }
        tex.SetPixels32(px);
        tex.Apply();
        return SaveSpriteTex(path, tex, Vector4.zero);
    }

    private static bool EnsureMusicIconSprite(string path)
    {
        if (File.Exists(path)) return false;
        const int S = 128;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        var px = new Color32[S * S];
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float fx = x + 0.5f, fy = y + 0.5f;
            bool head1 = Vector2.Distance(new Vector2(fx, fy), new Vector2(40f, 38f)) <= 13f;
            bool head2 = Vector2.Distance(new Vector2(fx, fy), new Vector2(84f, 46f)) <= 13f;
            bool stem1 = fx >= 46f && fx <= 55f && fy >= 38f && fy <= 94f;
            bool stem2 = fx >= 90f && fx <= 99f && fy >= 46f && fy <= 102f;
            float barY = Mathf.Lerp(90f, 99f, (fx - 46f) / 53f);
            bool beam = fx >= 46f && fx <= 99f && Mathf.Abs(fy - barY) <= 7.5f;
            px[y * S + x] = (head1 || head2 || stem1 || stem2 || beam) ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
        }
        tex.SetPixels32(px);
        tex.Apply();
        return SaveSpriteTex(path, tex, Vector4.zero);
    }

    private static bool EnsureVibrateIconSprite(string path)
    {
        if (File.Exists(path)) return false;
        const int S = 128;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        var px = new Color32[S * S];
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float fx = x + 0.5f, fy = y + 0.5f;
            bool outer = fx >= 42f && fx <= 86f && fy >= 24f && fy <= 104f;
            bool inner = fx >= 50f && fx <= 78f && fy >= 36f && fy <= 92f;
            bool phone = outer && !inner;
            float waveX = Mathf.Sin((fy - 30f) * 0.25f) * 3.5f;
            bool waveL = fy >= 34f && fy <= 94f && Mathf.Abs(fx - (28f + waveX)) <= 3.8f;
            bool waveR = fy >= 34f && fy <= 94f && Mathf.Abs(fx - (100f - waveX)) <= 3.8f;
            px[y * S + x] = (phone || waveL || waveR) ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
        }
        tex.SetPixels32(px);
        tex.Apply();
        return SaveSpriteTex(path, tex, Vector4.zero);
    }

    private static bool EnsureExitIconSprite(string path)
    {
        if (File.Exists(path)) return false;
        const int S = 128;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        var px = new Color32[S * S];
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float fx = x + 0.5f, fy = y + 0.5f;
            bool doorFrame = (fx >= 26f && fx <= 74f && fy >= 24f && fy <= 104f)
                          && !(fx >= 36f && fx <= 76f && fy >= 34f && fy <= 94f);
            bool shaft = fx >= 52f && fx <= 90f && Mathf.Abs(fy - 64f) <= 6f;
            bool head = fx >= 82f && fx <= 106f && Mathf.Abs(fy - 64f) <= (106f - fx) * 0.92f;
            px[y * S + x] = (doorFrame || shaft || head) ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
        }
        tex.SetPixels32(px);
        tex.Apply();
        return SaveSpriteTex(path, tex, Vector4.zero);
    }

    private static bool EnsureSlashIconSprite(string path)
    {
        if (File.Exists(path)) return false;
        const int S = 128;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        var px = new Color32[S * S];
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float fx = x + 0.5f, fy = y + 0.5f;
            float dist = Mathf.Abs((fx - 64f) + (fy - 64f)) * 0.7071f;
            bool inBounds = Vector2.Distance(new Vector2(fx, fy), new Vector2(64f, 64f)) <= 46f;
            float a = inBounds ? Mathf.Clamp01(7.5f - dist) : 0f;
            px[y * S + x] = new Color(1f, 1f, 1f, a);
        }
        tex.SetPixels32(px);
        tex.Apply();
        return SaveSpriteTex(path, tex, Vector4.zero);
    }

    private static bool EnsureGlobeIconSprite(string path)
    {
        if (File.Exists(path)) return false;
        const int S = 128;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        var px = new Color32[S * S];
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float dx = x + 0.5f - 64f, dy = y + 0.5f - 64f;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            bool rim = Mathf.Abs(r - 44f) <= 4.5f;
            bool eq = r <= 44f && (Mathf.Abs(dy) <= 3.5f || Mathf.Abs(Mathf.Abs(dy) - 22f) <= 3.2f);
            bool mer = r <= 44f && (Mathf.Abs(dx) <= 3.5f || Mathf.Abs(Mathf.Sqrt((dx * 1.95f) * (dx * 1.95f) + dy * dy) - 44f) <= 3.6f);
            px[y * S + x] = (rim || eq || mer) ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
        }
        tex.SetPixels32(px);
        tex.Apply();
        return SaveSpriteTex(path, tex, Vector4.zero);
    }

    private static bool EnsureSupportIconSprite(string path)
    {
        if (File.Exists(path)) return false;
        const int S = 128;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        var px = new Color32[S * S];
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float fx = x + 0.5f, fy = y + 0.5f;
            Vector2 d = new Vector2(Mathf.Abs(fx - 64f) - 26f, Mathf.Abs(fy - 70f) - 18f);
            float box = Vector2.Max(d, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - 14f;
            bool tail = fx >= 32f && fx <= 56f && fy >= 22f && fy <= 46f && (fy - 22f) >= (fx - 32f) * 0.7f;
            bool inside = box <= 0f || tail;
            // Question mark cutout
            float qTop = Mathf.Abs(Vector2.Distance(new Vector2(fx, fy), new Vector2(64f, 78f)) - 11f);
            bool qArc = qTop <= 4.2f && (fy >= 76f || fx >= 64f);
            bool qStem = fx >= 60f && fx <= 68f && fy >= 60f && fy <= 71f;
            bool qDot = Vector2.Distance(new Vector2(fx, fy), new Vector2(64f, 51f)) <= 4.8f;
            bool qMark = qArc || qStem || qDot;
            px[y * S + x] = (inside && !qMark) ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
        }
        tex.SetPixels32(px);
        tex.Apply();
        return SaveSpriteTex(path, tex, Vector4.zero);
    }

    private static bool EnsureClapperIconSprite(string path)
    {
        if (File.Exists(path)) return false;
        const int S = 128;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        var px = new Color32[S * S];
        Color outline = new Color32(58, 42, 34, 255);
        Color body = new Color32(246, 248, 255, 255);
        Color topBar = new Color32(102, 168, 232, 255);
        Color playTri = new Color32(246, 178, 36, 255);
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float fx = x + 0.5f, fy = y + 0.5f;
            Vector2 d = new Vector2(Mathf.Abs(fx - 64f) - 34f, Mathf.Abs(fy - 64f) - 26f);
            float dist = Vector2.Max(d, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - 10f;
            if (dist > 1f) { px[y * S + x] = new Color32(0, 0, 0, 0); continue; }
            Color c;
            if (dist > -4.5f) c = outline;
            else if (fy > 78f) c = ((int)((fx + fy * 0.6f) / 14f) % 2 == 0) ? topBar : body;
            else
            {
                bool tri = fx >= 54f && fx <= 80f && Mathf.Abs(fy - 52f) <= (80f - fx) * 0.62f;
                c = tri ? playTri : body;
            }
            c.a = Mathf.Clamp01(1f - dist);
            px[y * S + x] = c;
        }
        tex.SetPixels32(px);
        tex.Apply();
        return SaveSpriteTex(path, tex, Vector4.zero);
    }

    private static bool EnsureSunburstSprite(string path)
    {
        if (File.Exists(path)) return false;
        const int S = 256;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        var px = new Color32[S * S];
        float half = S * 0.5f;
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float dx = (x + 0.5f - half) / half;
            float dy = (y + 0.5f - half) / half;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            if (r >= 1f) { px[y * S + x] = new Color32(0, 0, 0, 0); continue; }
            float ang = Mathf.Atan2(dy, dx);
            float ray = 0.5f + 0.5f * Mathf.Cos(ang * 16f);
            ray = Mathf.Pow(ray, 1.5f);
            float radialFade = Mathf.Pow(1f - r, 1.45f) * Mathf.Clamp01(r * 5f + 0.35f);
            float a = Mathf.Clamp01(ray * radialFade * 0.85f);
            px[y * S + x] = new Color(1f, 0.98f, 0.90f, a);
        }
        tex.SetPixels32(px);
        tex.Apply();
        return SaveSpriteTex(path, tex, Vector4.zero);
    }

    private static bool EnsureGlowHaloSprite(string path)
    {
        if (File.Exists(path)) return false;
        const int S = 192;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        var px = new Color32[S * S];
        float half = S * 0.5f;
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float dx = (x + 0.5f - half) / half;
            float dy = (y + 0.5f - half) / half;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            float a = r >= 1f ? 0f : Mathf.Pow(1f - r, 2.2f);
            px[y * S + x] = new Color(1f, 0.97f, 0.82f, a);
        }
        tex.SetPixels32(px);
        tex.Apply();
        return SaveSpriteTex(path, tex, Vector4.zero);
    }

    private static bool EnsureSparkleSprite(string path)
    {
        if (File.Exists(path)) return false;
        const int S = 96;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        var px = new Color32[S * S];
        float half = S * 0.5f;
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float dx = Mathf.Abs(x + 0.5f - half) / half;
            float dy = Mathf.Abs(y + 0.5f - half) / half;
            float star = Mathf.Pow(dx, 0.45f) + Mathf.Pow(dy, 0.45f);
            float a = Mathf.Clamp01((1.05f - star) * 2.6f);
            px[y * S + x] = new Color(1f, 1f, 0.92f, a);
        }
        tex.SetPixels32(px);
        tex.Apply();
        return SaveSpriteTex(path, tex, Vector4.zero);
    }

    // -------------------------------------------------------------------------
    // Generic Hierarchy Helpers
    // -------------------------------------------------------------------------
    private static GameObject CreateUiObj(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return go;
    }

    private static RectTransform CreateRect(string name, Transform parent, Vector2 pos, Vector2 size)
    {
        var go = CreateUiObj(name, parent);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    private static Image CreateImg(string name, Transform parent, Sprite spr, Color col, Image.Type type = Image.Type.Simple)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = spr;
        img.color = col;
        img.type = type;
        img.raycastTarget = false;
        return img;
    }

    private static TMP_Text CreateTmp(string name, Transform parent, string text, float size, Color col, TMP_FontAsset font)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = col;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void AddShadow(GameObject go, Color col, Vector2 dist)
    {
        Shadow s = go.AddComponent<Shadow>();
        s.effectColor = col;
        s.effectDistance = dist;
    }

    private static void StretchFull(RectTransform rt, float l = 0f, float b = 0f, float r = 0f, float t = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(l, b);
        rt.offsetMax = new Vector2(-r, -t);
    }

    private static void DestroyChildIfExists(Transform parent, string name)
    {
        if (parent == null) return;
        Transform t = parent.Find(name);
        if (t != null) Object.DestroyImmediate(t.gameObject);
    }

    private static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

    private static Sprite LoadFirstSprite(string path)
    {
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s != null) return s;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
            if (o is Sprite sp) return sp;
        return null;
    }

    private static Sprite LoadNamedSprite(string path, string spriteName)
    {
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
            if (o is Sprite sp && sp.name == spriteName) return sp;
        return null;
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

[CustomEditor(typeof(JamPackWinModalAnimator))]
public sealed class JamPackWinModalAnimatorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var anim = (JamPackWinModalAnimator)target;

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("WinPopup Preview & Quick Tools", EditorStyles.boldLabel);

        if (Application.isPlaying)
        {
            Color prev = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.56f, 0.94f, 0.54f);
            if (GUILayout.Button("▶ Chạy Thử Animation WinPopup Ngay!", GUILayout.Height(28f)))
                anim.ReplayPreviewInPlayMode();
            GUI.backgroundColor = prev;
        }
        else
        {
            EditorGUILayout.BeginHorizontal();
            Color prev = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.56f, 0.94f, 0.54f);
            if (GUILayout.Button(anim.IsEditModePreviewing ? "↻ Chạy Lại Animation (Edit Mode)" : "▶ Chạy Thử Animation (Edit Mode)", GUILayout.Height(28f)))
            {
                anim.StartEditModePreview();
                Repaint();
            }
            if (anim.IsEditModePreviewing)
            {
                GUI.backgroundColor = new Color(1f, 0.65f, 0.58f);
                if (GUILayout.Button("■ Dừng & Khôi Phục", GUILayout.Height(28f), GUILayout.Width(135f)))
                {
                    anim.StopEditModePreview(true);
                    Repaint();
                }
            }
            GUI.backgroundColor = prev;
            EditorGUILayout.EndHorizontal();

            if (GUILayout.Button(anim.gameObject.activeSelf ? "Ẩn WinModal (Edit Mode)" : "Hiện WinModal Để Chỉnh Tay (Edit Mode)", GUILayout.Height(24f)))
            {
                if (anim.IsEditModePreviewing) anim.StopEditModePreview(true);
                Undo.RecordObject(anim.gameObject, "Toggle WinModal Visibility");
                anim.gameObject.SetActive(!anim.gameObject.activeSelf);
                SceneView.RepaintAll();
            }
        }
        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(6f);
        DrawDefaultInspector();
    }
}

[CustomEditor(typeof(JamPackLoseModalAnimator))]
public sealed class JamPackLoseModalAnimatorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var anim = (JamPackLoseModalAnimator)target;

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("LosePopup Preview & Quick Tools", EditorStyles.boldLabel);

        if (Application.isPlaying)
        {
            Color prev = GUI.backgroundColor;
            GUI.backgroundColor = new Color(1f, 0.72f, 0.56f);
            if (GUILayout.Button("▶ Chạy Thử Animation LosePopup Ngay!", GUILayout.Height(28f)))
                anim.ReplayPreviewInPlayMode();
            GUI.backgroundColor = prev;
        }
        else
        {
            EditorGUILayout.BeginHorizontal();
            Color prev = GUI.backgroundColor;
            GUI.backgroundColor = new Color(1f, 0.72f, 0.56f);
            if (GUILayout.Button(anim.IsEditModePreviewing ? "↻ Chạy Lại Animation (Edit Mode)" : "▶ Chạy Thử Animation (Edit Mode)", GUILayout.Height(28f)))
            {
                anim.StartEditModePreview();
                Repaint();
            }
            if (anim.IsEditModePreviewing)
            {
                GUI.backgroundColor = new Color(1f, 0.58f, 0.54f);
                if (GUILayout.Button("■ Dừng & Khôi Phục", GUILayout.Height(28f), GUILayout.Width(135f)))
                {
                    anim.StopEditModePreview(true);
                    Repaint();
                }
            }
            GUI.backgroundColor = prev;
            EditorGUILayout.EndHorizontal();

            if (GUILayout.Button(anim.gameObject.activeSelf ? "Ẩn LoseModal (Edit Mode)" : "Hiện LoseModal Để Chỉnh Tay (Edit Mode)", GUILayout.Height(24f)))
            {
                if (anim.IsEditModePreviewing) anim.StopEditModePreview(true);
                Undo.RecordObject(anim.gameObject, "Toggle LoseModal Visibility");
                anim.gameObject.SetActive(!anim.gameObject.activeSelf);
                SceneView.RepaintAll();
            }
        }
        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(6f);
        DrawDefaultInspector();
    }
}
#endif
