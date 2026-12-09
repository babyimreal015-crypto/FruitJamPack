#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// All-in-one Android APK Optimization, Booster Config, and Build Helper Window for FruitJam Pack.
/// Menu: FruitJam -> APK -> Tối Ưu & Chuẩn Bị Build APK
/// </summary>
public sealed class FruitJamApkOptimizerWindow : EditorWindow
{
    private const string ProductNameTarget = "FruitJam Pack";
    private const string CompanyNameTarget = "FruitJamStudio";
    private const string AndroidPackageTarget = "com.fruitjamstudio.fruitjampack";
    private const string UrpAssetPath = "Assets/Settings/UniversalRP.asset";
    private const string DefaultIconCandidate = "Assets/Image/FruitJamGameplayUI/AppIcon_FruitJam.jpg";

    private static readonly string[] RequiredScenes =
    {
        "Assets/Scenes/LoadingStart.unity",
        "Assets/Scenes/JamPackTutorial.unity",
        "Assets/Scenes/Home.unity",
        "Assets/Scenes/JamPackGameplay.unity"
    };

    private FruitJamBuildConfigData config;
    private Texture2D selectedAppIcon;
    private Vector2 scrollPos;
    private string lastReport = string.Empty;

    [MenuItem("FruitJam/APK/1. Tối Ưu & Chuẩn Bị Build APK", false, 1)]
    public static void ShowWindow()
    {
        var win = GetWindow<FruitJamApkOptimizerWindow>("FruitJam APK Tool");
        win.minSize = new Vector2(540f, 640f);
        win.LoadConfigFromDisk();
        win.Show();
    }

    [MenuItem("FruitJam/APK/2. Chạy Tối Ưu Android 1-Click Ngay", false, 2)]
    public static void RunOneClickOptimizeMenu()
    {
        var win = GetWindow<FruitJamApkOptimizerWindow>("FruitJam APK Tool");
        win.LoadConfigFromDisk();
        win.RunFullAndroidOptimization();
    }

    private void OnEnable()
    {
        LoadConfigFromDisk();
        Texture2D[] existingIcons = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
        if (existingIcons != null && existingIcons.Length > 0 && existingIcons[0] != null)
            selectedAppIcon = existingIcons[0];
        else
            selectedAppIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(DefaultIconCandidate);
    }

    private void LoadConfigFromDisk()
    {
        config = null;
        if (File.Exists(FruitJamBuildConfig.AssetPath))
        {
            try
            {
                string raw = File.ReadAllText(FruitJamBuildConfig.AssetPath);
                config = JsonUtility.FromJson<FruitJamBuildConfigData>(raw);
            }
            catch
            {
                config = null;
            }
        }
        if (config == null) config = new FruitJamBuildConfigData();
        FruitJamBuildConfig.ClampValues(config);
    }

    private void SaveConfigToDisk()
    {
        if (config == null) config = new FruitJamBuildConfigData();
        FruitJamBuildConfig.ClampValues(config);

        string dir = Path.GetDirectoryName(FruitJamBuildConfig.AssetPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        string json = JsonUtility.ToJson(config, true);
        File.WriteAllText(FruitJamBuildConfig.AssetPath, json, System.Text.Encoding.UTF8);
        FruitJamBuildConfig.InvalidateCache();
        AssetDatabase.ImportAsset(FruitJamBuildConfig.AssetPath);
        lastReport = $"Đã lưu cấu hình APK vào {FruitJamBuildConfig.AssetPath}!";
        Debug.Log($"[FruitJam APK] {lastReport}");
    }

    private void OnGUI()
    {
        if (config == null) LoadConfigFromDisk();

        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        EditorGUILayout.LabelField("FruitJam Pack — Tối Ưu & Chuẩn Bị Build Android APK", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Công cụ này giúp: (1) Cấu hình số Booster khởi đầu + Tool nạp thêm Booster ngay trong file APK, " +
            "(2) Tối ưu PlayerSettings, URP 2D, nén Texture ASTC giảm dung lượng APK 60-75%, và (3) Kiểm tra trước khi xuất .apk.",
            MessageType.Info);

        EditorGUILayout.Space(6f);
        DrawBoosterAndToolConfigSection();

        EditorGUILayout.Space(8f);
        DrawAndroidOptimizationSection();

        EditorGUILayout.Space(8f);
        DrawBuildApkSection();

        if (!string.IsNullOrEmpty(lastReport))
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.HelpBox(lastReport, MessageType.None);
        }

        EditorGUILayout.EndScrollView();
    }

    private void DrawBoosterAndToolConfigSection()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("1. Tool Nạp Booster & Tài Nguyên Khi Build APK", EditorStyles.boldLabel);

        config.startShuffleCount = EditorGUILayout.IntSlider("Booster Shuffle khởi đầu", config.startShuffleCount, 0, 99);
        config.startBroomCount = EditorGUILayout.IntSlider("Booster Broom khởi đầu", config.startBroomCount, 0, 99);
        config.startSwapCount = EditorGUILayout.IntSlider("Booster Swap khởi đầu", config.startSwapCount, 0, 99);
        config.startCoins = EditorGUILayout.IntField("Xu (Coins) khởi đầu", config.startCoins);

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Preset nhanh:", GUILayout.Width(90f));
        if (GUILayout.Button("Chuẩn (2/2/2)")) SetBoosterPreset(2, 120);
        if (GUILayout.Button("Thoải mái (5/5/5)")) SetBoosterPreset(5, 200);
        if (GUILayout.Button("Demo (20/20/20)")) SetBoosterPreset(20, 500);
        if (GUILayout.Button("Max (99/99/99)")) SetBoosterPreset(99, 5000);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(4f);
        config.enableApkDevTool = EditorGUILayout.ToggleLeft(
            "Bật Tool Nạp Booster Trong File APK (Chạm nhanh 5 lần vào biển 'Level X' để mở)",
            config.enableApkDevTool);

        using (new EditorGUI.DisabledScope(!config.enableApkDevTool))
        {
            config.showFloatingDevButton = EditorGUILayout.ToggleLeft(
                "Hiện thêm nút nổi 'TOOL' góc trên trái màn hình (bấm 1 phát mở ngay trên điện thoại)",
                config.showFloatingDevButton);
        }

        config.targetFrameRate = EditorGUILayout.IntPopup(
            "FPS mục tiêu trên Android",
            config.targetFrameRate,
            new[] { "60 FPS (Khuyên dùng - Mượt)", "90 FPS", "120 FPS", "30 FPS (Tiết kiệm pin)" },
            new[] { 60, 90, 120, 30 });

        EditorGUILayout.Space(4f);
        Color prev = GUI.backgroundColor;
        GUI.backgroundColor = new Color(0.58f, 0.90f, 0.56f);
        if (GUILayout.Button("💾 Lưu Cấu Hình Booster & Tool (FruitJamBuildConfig.json)", GUILayout.Height(28f)))
        {
            SaveConfigToDisk();
        }
        GUI.backgroundColor = prev;
        EditorGUILayout.EndVertical();
    }

    private void SetBoosterPreset(int boosterCount, int coins)
    {
        config.startShuffleCount = boosterCount;
        config.startBroomCount = boosterCount;
        config.startSwapCount = boosterCount;
        config.startCoins = coins;
        SaveConfigToDisk();
    }

    private void DrawAndroidOptimizationSection()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("2. Kiểm Tra & Tối Ưu Hóa Android APK", EditorStyles.boldLabel);

        string pkg = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
        bool nameOk = PlayerSettings.productName == ProductNameTarget && PlayerSettings.companyName == CompanyNameTarget;
        bool pkgOk = !string.IsNullOrEmpty(pkg) && !pkg.Contains("DefaultCompany") && !pkg.Contains("CloneMagicSort");
        bool orientOk = PlayerSettings.defaultInterfaceOrientation == UIOrientation.Portrait &&
                        !PlayerSettings.allowedAutorotateToLandscapeLeft &&
                        !PlayerSettings.allowedAutorotateToLandscapeRight;
        bool archOk = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) == ScriptingImplementation.IL2CPP &&
                      (PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) != 0;
        bool scenesOk = AreBuildScenesSynced();

        DrawCheckRow("Tên App & Company", nameOk, $"{PlayerSettings.productName} ({PlayerSettings.companyName})");
        DrawCheckRow("Package Name (Android)", pkgOk, string.IsNullOrEmpty(pkg) ? "(Chưa đặt)" : pkg);
        DrawCheckRow("Khóa Màn Hình Dọc (Portrait)", orientOk, PlayerSettings.defaultInterfaceOrientation.ToString());
        DrawCheckRow("IL2CPP + ARM64", archOk, $"{PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android)} / {PlayerSettings.Android.targetArchitectures}");
        DrawCheckRow("Build Scene List (4 Scenes)", scenesOk, scenesOk ? "LoadingStart → Tutorial → Home → Gameplay" : "Cần đồng bộ lại");

        selectedAppIcon = (Texture2D)EditorGUILayout.ObjectField("App Icon (Android)", selectedAppIcon, typeof(Texture2D), false);

        EditorGUILayout.Space(6f);

        Color prev = GUI.backgroundColor;
        GUI.backgroundColor = new Color(0.45f, 0.88f, 0.48f);
        if (GUILayout.Button("⚡ TỐI ƯU TẤT CẢ (1-CLICK ANDROID PREP)", GUILayout.Height(36f)))
        {
            RunFullAndroidOptimization();
        }
        GUI.backgroundColor = prev;

        EditorGUILayout.Space(4f);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Chỉ tối ưu PlayerSettings & URP", GUILayout.Height(24f)))
        {
            OptimizePlayerSettingsAndUrp();
            lastReport = "Đã tối ưu PlayerSettings Android, URP 2D (tắt HDR/Shadow 3D), Quality & Scene List!";
        }
        if (GUILayout.Button("Chỉ nén Texture Android (ASTC)", GUILayout.Height(24f)))
        {
            int count = OptimizeAllTexturesForAndroid();
            lastReport = $"Đã tối ưu {count} texture trong Assets/Image (tắt MipMaps UI + nén ASTC cho Android)!";
        }
        if (GUILayout.Button("↻ Refresh FMOD Banks", GUILayout.Height(24f)))
        {
            EditorApplication.ExecuteMenuItem("FMOD/Refresh Banks");
            lastReport = "Đã gọi FMOD -> Refresh Banks! Kiểm tra Console để chắc chắn 0 lỗi.";
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.EndVertical();
    }

    private void DrawBuildApkSection()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("3. Xuất File APK (Android)", EditorStyles.boldLabel);

        BuildTarget activeTarget = EditorUserBuildSettings.activeBuildTarget;
        bool isAndroid = activeTarget == BuildTarget.Android;
        DrawCheckRow("Active Platform", isAndroid, activeTarget.ToString());

        EditorGUILayout.Space(4f);
        EditorGUILayout.BeginHorizontal();
        if (!isAndroid)
        {
            Color prev = GUI.backgroundColor;
            GUI.backgroundColor = new Color(1f, 0.80f, 0.38f);
            if (GUILayout.Button("🔄 Chuyển Platform sang Android", GUILayout.Height(32f)))
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }
            GUI.backgroundColor = prev;
        }
        else
        {
            Color prev = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.38f, 0.78f, 1f);
            if (GUILayout.Button("📦 Build File FruitJamPack.apk Ngay...", GUILayout.Height(32f)))
            {
                BuildApkNow();
            }
            GUI.backgroundColor = prev;
        }

        if (GUILayout.Button("Mở Build Profiles", GUILayout.Height(32f), GUILayout.Width(150f)))
        {
            EditorApplication.ExecuteMenuItem("File/Build Profiles");
        }
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();
    }

    private static void DrawCheckRow(string label, bool ok, string detail)
    {
        EditorGUILayout.BeginHorizontal();
        Color prev = GUI.contentColor;
        GUI.contentColor = ok ? new Color(0.45f, 0.95f, 0.48f) : new Color(1f, 0.74f, 0.35f);
        GUILayout.Label(ok ? "✔" : "⚠", EditorStyles.boldLabel, GUILayout.Width(18f));
        GUI.contentColor = prev;
        GUILayout.Label(label, GUILayout.Width(190f));
        GUILayout.Label(detail, EditorStyles.miniLabel);
        EditorGUILayout.EndHorizontal();
    }

    private void RunFullAndroidOptimization()
    {
        SaveConfigToDisk();
        OptimizePlayerSettingsAndUrp();
        int texCount = OptimizeAllTexturesForAndroid();
        EditorApplication.ExecuteMenuItem("FMOD/Refresh Banks");
        AssetDatabase.SaveAssets();

        lastReport =
            $"HOÀN TẤT TỐI ƯU 1-CLICK!\n" +
            $"• Đã lưu cấu hình Booster & APK Tool ({FruitJamBuildConfig.AssetPath})\n" +
            $"• Đã cấu hình PlayerSettings Android: {ProductNameTarget}, {AndroidPackageTarget}, Portrait, IL2CPP + ARM64, API 26+\n" +
            $"• Đã tối ưu URP 2D (tắt HDR + Shadow 3D) & Quality Android (VSync=0)\n" +
            $"• Đã tối ưu {texCount} ảnh trong Assets/Image (tắt MipMaps UI + ASTC Android)\n" +
            $"• Đã đồng bộ 4 Scene build chuẩn & Refresh FMOD Banks.";
        Debug.Log($"[FruitJam APK] {lastReport}");
        Repaint();
    }

    private void OptimizePlayerSettingsAndUrp()
    {
        // 1. Identity & Portrait Lock
        PlayerSettings.companyName = CompanyNameTarget;
        PlayerSettings.productName = ProductNameTarget;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AndroidPackageTarget);
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.Android.bundleVersionCode = Mathf.Max(1, PlayerSettings.Android.bundleVersionCode);

        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToPortrait = true;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = false;
        PlayerSettings.allowedAutorotateToLandscapeRight = false;

        // 2. Android Compiler, Architecture, SDK, Stripping
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.stripEngineCode = true;
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
        PlayerSettings.bakeCollisionMeshes = false;
        PlayerSettings.Android.renderOutsideSafeArea = true;

        // 3. App Icon (Default icon inherited by Android)
        if (selectedAppIcon != null)
        {
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { selectedAppIcon }, IconKind.Any);
        }

        // 4. Sync 4 Active Build Scenes
        SyncBuildScenes();

        // 5. Optimize URP 2D Asset (disable unused HDR & 3D Main Light Shadows for 2D mobile performance)
        UnityEngine.Object urpAsset = AssetDatabase.LoadMainAssetAtPath(UrpAssetPath);
        if (urpAsset != null)
        {
            SerializedObject so = new SerializedObject(urpAsset);
            SetBoolIfFound(so, "m_SupportsHDR", false);
            SetBoolIfFound(so, "m_MainLightShadowsSupported", false);
            SetBoolIfFound(so, "m_AnyShadowsSupported", false);
            SetBoolIfFound(so, "m_AdditionalLightShadowsSupported", false);
            SetBoolIfFound(so, "m_SupportsLightCookies", false);
            SetIntIfFound(so, "m_MSAA", 1);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(urpAsset);
        }

        // 6. Ensure Android Quality Level uses VSync=0 (so 60 FPS targetFrameRate works cleanly)
        UnityEngine.Object[] qualityAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset");
        if (qualityAssets != null && qualityAssets.Length > 0)
        {
            SerializedObject qSo = new SerializedObject(qualityAssets[0]);
            SerializedProperty levelsProp = qSo.FindProperty("m_QualitySettings");
            if (levelsProp != null && levelsProp.isArray)
            {
                for (int i = 0; i < levelsProp.arraySize; i++)
                {
                    SerializedProperty item = levelsProp.GetArrayElementAtIndex(i);
                    SerializedProperty vsync = item.FindPropertyRelative("vSyncCount");
                    if (vsync != null) vsync.intValue = 0;
                    SerializedProperty aa = item.FindPropertyRelative("antiAliasing");
                    if (aa != null) aa.intValue = 0;
                }
                qSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }

    private static int OptimizeAllTexturesForAndroid()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Image" });
        int modifiedCount = 0;

        try
        {
            AssetDatabase.StartAssetEditing();
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (string.IsNullOrEmpty(path)) continue;

                EditorUtility.DisplayProgressBar(
                    "Tối Ưu Texture Android (ASTC)",
                    Path.GetFileName(path),
                    (float)i / Mathf.Max(1, guids.Length));

                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool changed = false;

                // Disable MipMaps for 2D UI sprites (saves ~33% RAM & keeps UI crisp)
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    changed = true;
                }

                // Disable Read/Write unless required (keeps copy out of CPU RAM)
                if (importer.isReadable)
                {
                    importer.isReadable = false;
                    changed = true;
                }

                // Keep exact maxTextureSize on multi-sprite sheets so slice rects stay pixel-accurate
                bool isMultiSheet = importer.spriteImportMode == SpriteImportMode.Multiple;
                int targetMaxSize = isMultiSheet
                    ? Mathf.Clamp(importer.maxTextureSize, 1024, 2048)
                    : Mathf.Min(importer.maxTextureSize, 2048);

                // Use ASTC 6x6 for big backgrounds/sheets (great quality + ~70% smaller), ASTC 4x4 for small crisp UI
                TextureImporterFormat targetFormat = (targetMaxSize >= 2048 && !isMultiSheet)
                    ? TextureImporterFormat.ASTC_6x6
                    : TextureImporterFormat.ASTC_4x4;

                TextureImporterPlatformSettings androidSettings = importer.GetPlatformTextureSettings("Android");
                if (!androidSettings.overridden ||
                    androidSettings.format != targetFormat ||
                    androidSettings.maxTextureSize != targetMaxSize)
                {
                    androidSettings.overridden = true;
                    androidSettings.name = "Android";
                    androidSettings.maxTextureSize = targetMaxSize;
                    androidSettings.format = targetFormat;
                    androidSettings.compressionQuality = 50;
                    importer.SetPlatformTextureSettings(androidSettings);
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                    modifiedCount++;
                }
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            EditorUtility.ClearProgressBar();
        }

        return modifiedCount;
    }

    private static bool AreBuildScenesSynced()
    {
        EditorBuildSettingsScene[] current = EditorBuildSettings.scenes;
        List<string> enabled = new List<string>();
        for (int i = 0; i < current.Length; i++)
        {
            if (current[i].enabled) enabled.Add(current[i].path);
        }
        if (enabled.Count != RequiredScenes.Length) return false;
        for (int i = 0; i < RequiredScenes.Length; i++)
        {
            if (!string.Equals(enabled[i], RequiredScenes[i], StringComparison.OrdinalIgnoreCase))
                return false;
        }
        return true;
    }

    private static void SyncBuildScenes()
    {
        var list = new List<EditorBuildSettingsScene>();
        for (int i = 0; i < RequiredScenes.Length; i++)
        {
            if (File.Exists(RequiredScenes[i]))
                list.Add(new EditorBuildSettingsScene(RequiredScenes[i], true));
        }
        EditorBuildSettings.scenes = list.ToArray();
    }

    private void BuildApkNow()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            EditorUtility.DisplayDialog("Chưa chuyển sang Android", "Hãy bấm 'Chuyển Platform sang Android' trước khi Build APK!", "OK");
            return;
        }

        SaveConfigToDisk();
        SyncBuildScenes();

        string defaultDir = Path.Combine(Directory.GetParent(Application.dataPath)?.FullName ?? ".", "Builds");
        if (!Directory.Exists(defaultDir)) Directory.CreateDirectory(defaultDir);

        string savePath = EditorUtility.SaveFilePanel(
            "Lưu File APK FruitJam Pack",
            defaultDir,
            "FruitJamPack.apk",
            "apk");

        if (string.IsNullOrEmpty(savePath)) return;

        EditorUserBuildSettings.buildAppBundle = false; // Export .apk (not .aab)

        var options = new BuildPlayerOptions
        {
            scenes = RequiredScenes,
            locationPathName = savePath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == BuildResult.Succeeded)
        {
            float mb = report.summary.totalSize / (1024f * 1024f);
            lastReport = $"BUILD APK THÀNH CÔNG! Dung lượng: {mb:F2} MB\nFile: {savePath}";
            EditorUtility.DisplayDialog("Build APK Thành Công!", $"Đã xuất file:\n{savePath}\n\nDung lượng: {mb:F2} MB", "Mở Thư Mục");
            EditorUtility.RevealInFinder(savePath);
        }
        else
        {
            lastReport = $"Build APK thất bại ({report.summary.result}) — xem Console để biết lỗi chi tiết.";
            Debug.LogError($"[FruitJam APK] {lastReport}");
        }
    }

    private static void SetBoolIfFound(SerializedObject so, string propName, bool val)
    {
        SerializedProperty p = so.FindProperty(propName);
        if (p != null) p.boolValue = val;
    }

    private static void SetIntIfFound(SerializedObject so, string propName, int val)
    {
        SerializedProperty p = so.FindProperty(propName);
        if (p != null) p.intValue = val;
    }
}
#endif
