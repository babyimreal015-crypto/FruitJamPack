#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class JamPackHierarchyAndJsonAutoSync
{
    private const string SessionSyncedKey = "FruitJam_EditorAutoSyncDone";
    private static bool isSyncing;

    static JamPackHierarchyAndJsonAutoSync()
    {
        // Only run once per Unity Editor session (NEVER re-trigger on every Play/Stop domain reload!)
        if (!SessionState.GetBool(SessionSyncedKey, false))
        {
            EditorApplication.delayCall += RunAutoSync;
        }
        Selection.selectionChanged += SyncSpritesOnly;
    }

    private static void RunAutoSync()
    {
        if (isSyncing || EditorApplication.isPlayingOrWillChangePlaymode) return;
        isSyncing = true;
        try
        {
            SessionState.SetBool(SessionSyncedKey, true);
            // 1. Ensure Assets/Resources/JamPackLevels.json exists so all 50 levels are editable in JSON!
            EnsureJsonDatabaseExists(false);

            // 2. Sync open JamPackGameplay scene Hierarchy non-destructively (skip level preview overwrite in JamPackTutorial scene)
            var ctrl = Object.FindAnyObjectByType<JamPackGameplayController>();
            if (ctrl != null && ctrl.GetComponent<JamPackTutorialDirector>() == null)
            {
                int lv = Mathf.Max(1, PlayerPrefs.GetInt(JamPackGameplayController.LevelPrefKey, 1));
                ctrl.EnsureHierarchyCatalogAndOrderRowInEditor(lv);
            }
        }
        finally
        {
            isSyncing = false;
        }
    }

    private static void SyncSpritesOnly()
    {
        if (isSyncing || EditorApplication.isPlayingOrWillChangePlaymode) return;
        var ctrl = Object.FindFirstObjectByType<JamPackGameplayController>();
        if (ctrl == null) return;
        // ONLY sync sprites from SpriteCatalog_Hierarchy — NEVER overwrite OrderGoalsRow positions/sizes/colors while user is editing!
        ctrl.PullSpritesFromHierarchyCatalog();
    }

    public static void EnsureJsonDatabaseExists(bool forceOverwrite)
    {
        bool needsUpgrade = false;
        if (!forceOverwrite && File.Exists(JamPackCatalog.JsonAssetPath))
        {
            try
            {
                string raw = File.ReadAllText(JamPackCatalog.JsonAssetPath);
                var parsed = JsonUtility.FromJson<JamPackLevelsJsonRoot>(raw);
                if (parsed == null || parsed.schemaVersion < JamPackCatalog.CurrentJsonSchemaVersion)
                    needsUpgrade = true;
            }
            catch
            {
                needsUpgrade = true;
            }
            if (!needsUpgrade) return;
        }

        string dir = Path.GetDirectoryName(JamPackCatalog.JsonAssetPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        string json = JamPackCatalog.ExportLevelsToJsonString(50);
        File.WriteAllText(JamPackCatalog.JsonAssetPath, json, System.Text.Encoding.UTF8);
        JamPackCatalog.InvalidateJsonCache();
        AssetDatabase.ImportAsset(JamPackCatalog.JsonAssetPath);
        Debug.Log($"[JamPack] Đã xuất 50 màn chơi ra file JSON: {JamPackCatalog.JsonAssetPath}");
    }

    [MenuItem("FruitJam/Level/Màn Trước _F7", false, 10)]
    private static void ShortcutPreviousLevel()
    {
        StepLevelShortcut(-1);
    }

    [MenuItem("FruitJam/Level/Màn Tiếp Theo _F8", false, 11)]
    private static void ShortcutNextLevel()
    {
        StepLevelShortcut(1);
    }

    private static void StepLevelShortcut(int delta)
    {
        // During Play Mode, JamPackGameplayController.Update() already handles F7 and F8 directly.
        if (EditorApplication.isPlaying) return;

        var ctrl = Object.FindFirstObjectByType<JamPackGameplayController>();
        if (ctrl == null) return;

        int current = Mathf.Max(1, PlayerPrefs.GetInt(JamPackGameplayController.LevelPrefKey, 1));
        int next = Mathf.Clamp(current + delta, 1, 50);
        PlayerPrefs.SetInt(JamPackGameplayController.LevelPrefKey, next);
        PlayerPrefs.Save();

        ctrl.EnsureHierarchyCatalogAndOrderRowInEditor(next);

        // Automatically jump selection to LevelTarget_{next} so user can edit it immediately!
        Transform lvNode = ctrl.FindActiveLevelTargetNode(next);
        if (lvNode != null)
        {
            Selection.activeGameObject = lvNode.gameObject;
            EditorGUIUtility.PingObject(lvNode.gameObject);
        }

        SceneView.RepaintAll();
        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
    }
}

[CustomEditor(typeof(JamPackGameplayController))]
public sealed class JamPackGameplayControllerEditor : Editor
{
    private int previewLevel = 1;

    private void OnEnable()
    {
        previewLevel = Mathf.Max(1, PlayerPrefs.GetInt(JamPackGameplayController.LevelPrefKey, 1));
    }

    public override void OnInspectorGUI()
    {
        var ctrl = (JamPackGameplayController)target;

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("Quick Level Switcher (50 Levels — JSON Driven)", EditorStyles.boldLabel);

        int activeLv = Application.isPlaying
            ? ctrl.CurrentLevelNumber
            : Mathf.Max(1, PlayerPrefs.GetInt(JamPackGameplayController.LevelPrefKey, previewLevel));

        JamPackLevelDef def = Application.isPlaying && ctrl.CurrentLevel != null
            ? ctrl.CurrentLevel
            : JamPackCatalog.BuildLevel(activeLv);

        if (def != null)
        {
            float di = def.CalculateDifficultyIndex();
            int tier = def.CalculateDifficultyTier();
            int fCount = def.AllowedFlavors != null ? def.AllowedFlavors.Length : 3;
            EditorGUILayout.LabelField(
                $"Lv {def.LevelNumber} [{def.DifficultyTag}]  |  DI: {di:F1}/100 (Tier {tier})",
                EditorStyles.miniBoldLabel);
            EditorGUILayout.LabelField(
                $"Mục tiêu: {def.FormatGoalsSummaryVi()}",
                EditorStyles.miniBoldLabel);
            EditorGUILayout.LabelField(
                $"Vị kệ: {fCount} | Dom: {Mathf.RoundToInt(def.DominoChance * 100f)}% | Hộp: {def.CrateCells.Count} | Lát Quả: {def.StampedCells.Count} | Khóa Nắp: {def.RibbonLockedCells.Count}",
                EditorStyles.wordWrappedMiniLabel);
        }

        EditorGUILayout.Space(4f);

        for (int row = 0; row < 4; row++)
        {
            EditorGUILayout.BeginHorizontal();
            for (int col = 0; col < 5; col++)
            {
                int lv = row * 5 + col + 1;
                Color prevBg = GUI.backgroundColor;
                if (lv == activeLv)
                    GUI.backgroundColor = new Color(0.55f, 0.92f, 0.52f);
                else if (lv == 20)
                    GUI.backgroundColor = new Color(1f, 0.65f, 0.55f);
                else if (lv == 2 || lv == 5 || lv == 8 || lv == 10 || lv == 12 || lv == 15)
                    GUI.backgroundColor = new Color(0.68f, 0.88f, 1f);
                else if (lv % 5 == 0)
                    GUI.backgroundColor = new Color(1f, 0.86f, 0.55f);

                string label = lv == 2  ? "Lv2 Hũ"
                             : lv == 5  ? "Lv5 Hộp"
                             : lv == 8  ? "Lv8 LátQuả"
                             : lv == 10 ? "Lv10 Dom"
                             : lv == 12 ? "Lv12 Nắp"
                             : lv == 15 ? "Lv15 Tường"
                             : lv == 20 ? "Lv20 6Vị"
                             : $"Lv {lv}";

                if (GUILayout.Button(label, GUILayout.Height(24f)))
                {
                    SelectAndApplyLevel(ctrl, lv);
                }
                GUI.backgroundColor = prevBg;
            }
            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.Space(4f);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Chọn Thư Mục Gán Ảnh (Hierarchy)", GUILayout.Height(24f)))
        {
            if (!Application.isPlaying)
                ctrl.EnsureHierarchyCatalogAndOrderRowInEditor(activeLv);
            Transform cat = ctrl.transform.Find(JamPackGameplayController.SpriteCatalogRootName);
            if (cat != null)
            {
                Selection.activeGameObject = cat.gameObject;
                EditorGUIUtility.PingObject(cat.gameObject);
            }
        }
        if (GUILayout.Button("Mở File JamPackLevels.json", GUILayout.Height(24f)))
        {
            JamPackHierarchyAndJsonAutoSync.EnsureJsonDatabaseExists(false);
            TextAsset jsonAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(JamPackCatalog.JsonAssetPath);
            if (jsonAsset != null)
            {
                EditorGUIUtility.PingObject(jsonAsset);
                AssetDatabase.OpenAsset(jsonAsset);
            }
        }
        EditorGUILayout.EndHorizontal();

        if (!Application.isPlaying)
        {
            bool tickOn = ctrl.IsAnyGoalCheckmarkPreviewActive(activeLv);
            Color prevTickBg = GUI.backgroundColor;
            GUI.backgroundColor = tickOn ? new Color(1f, 0.78f, 0.45f) : new Color(0.55f, 0.92f, 0.58f);
            string tickLabel = tickOn
                ? "↺ Ẩn Preview Dấu Tick (Hiện Lại Số Mục Tiêu)"
                : "✓ Xem Thử Dấu Tick Hoàn Thành (Để Chỉnh Rộng/Cao)";
            if (GUILayout.Button(tickLabel, GUILayout.Height(24f)))
            {
                ctrl.PreviewGoalCheckmarkInEditor(activeLv, !tickOn);
                SceneView.RepaintAll();
                UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
            }
            GUI.backgroundColor = new Color(0.68f, 0.88f, 1f);
            if (GUILayout.Button("↻ Đồng Bộ Icon Lát Quả & Số Target 20 Màn (Từ JSON)", GUILayout.Height(24f)))
            {
                JamPackHierarchyAndJsonAutoSync.EnsureJsonDatabaseExists(false);
                ctrl.SyncAllLevelTargetsFromCatalogInEditor(activeLv);
                SceneView.RepaintAll();
                UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
            }
            GUI.backgroundColor = prevTickBg;
        }

        EditorGUILayout.LabelField(
            "Phím tắt mọi lúc (Edit & Play): F7 lùi màn | F8 sang màn tiếp theo.",
            EditorStyles.centeredGreyMiniLabel);

        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(4f);

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        int curReroll = Application.isPlaying
            ? ctrl.FreeRerollsCount
            : PlayerPrefs.GetInt(JamPackGameplayController.BoosterRerollPrefKey, JamPackGameplayController.DefaultBoosterStartCount);
        int curClear = Application.isPlaying
            ? ctrl.FreeClearsCount
            : PlayerPrefs.GetInt(JamPackGameplayController.BoosterClearPrefKey, JamPackGameplayController.DefaultBoosterStartCount);
        int curMagnet = Application.isPlaying
            ? ctrl.FreeMagnetsCount
            : PlayerPrefs.GetInt(JamPackGameplayController.BoosterMagnetPrefKey, JamPackGameplayController.DefaultBoosterStartCount);

        EditorGUILayout.LabelField(
            $"Dev Booster Controls  (Shuffle: {curReroll}  |  Broom: {curClear}  |  Swap: {curMagnet})",
            EditorStyles.boldLabel);

        EditorGUILayout.BeginHorizontal();
        Color prevB = GUI.backgroundColor;
        GUI.backgroundColor = new Color(0.55f, 0.92f, 0.58f);
        if (GUILayout.Button("↻ Hồi Đầy (2/2/2)", GUILayout.Height(24f)))
        {
            ctrl.DevSetAllBoosters(JamPackGameplayController.DefaultBoosterStartCount);
            Repaint();
        }
        GUI.backgroundColor = new Color(0.65f, 0.88f, 1f);
        if (GUILayout.Button("+5 Tất Cả Booster", GUILayout.Height(24f)))
        {
            ctrl.DevAddAllBoosters(5);
            Repaint();
        }
        GUI.backgroundColor = new Color(1f, 0.72f, 0.65f);
        if (GUILayout.Button("Về 0 (Test Hết)", GUILayout.Height(24f)))
        {
            ctrl.DevSetAllBoosters(0);
            Repaint();
        }
        GUI.backgroundColor = prevB;
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(4f);

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("Dev Popup Controls (WinPopup & LosePopup)", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        Color prevP = GUI.backgroundColor;
        if (Application.isPlaying)
        {
            GUI.backgroundColor = new Color(0.56f, 0.94f, 0.54f);
            if (GUILayout.Button("▶ Test WinPopup", GUILayout.Height(26f)))
                ctrl.DevTriggerWinPopup();

            GUI.backgroundColor = new Color(1f, 0.72f, 0.56f);
            if (GUILayout.Button("▶ Test LosePopup", GUILayout.Height(26f)))
                ctrl.DevTriggerLosePopup();
        }
        else
        {
            GUI.backgroundColor = new Color(0.56f, 0.94f, 0.54f);
            if (GUILayout.Button("Chọn WinModal", GUILayout.Height(24f)))
            {
                var win = ctrl.GetComponentInChildren<JamPackWinModalAnimator>(true);
                if (win != null) { Selection.activeGameObject = win.gameObject; EditorGUIUtility.PingObject(win.gameObject); }
            }

            GUI.backgroundColor = new Color(1f, 0.72f, 0.56f);
            var lose = ctrl.GetComponentInChildren<JamPackLoseModalAnimator>(true);
            if (lose != null)
            {
                if (GUILayout.Button("Chọn LoseModal", GUILayout.Height(24f)))
                {
                    Selection.activeGameObject = lose.gameObject;
                    EditorGUIUtility.PingObject(lose.gameObject);
                }
            }
            else
            {
                if (GUILayout.Button("⚙ Tạo LosePopup Mới Ngay", GUILayout.Height(24f)))
                {
                    SettingsAndWinUiBuilder.BuildGameplayLoseModalMenu();
                    var created = ctrl.GetComponentInChildren<JamPackLoseModalAnimator>(true);
                    if (created != null) { Selection.activeGameObject = created.gameObject; EditorGUIUtility.PingObject(created.gameObject); }
                }
            }
        }
        GUI.backgroundColor = prevP;
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(6f);

        DrawDefaultInspector();
    }

    private void SelectAndApplyLevel(JamPackGameplayController ctrl, int lv)
    {
        previewLevel = lv;
        PlayerPrefs.SetInt(JamPackGameplayController.LevelPrefKey, lv);
        PlayerPrefs.Save();
        if (Application.isPlaying)
        {
            ctrl.StartLevel(lv);
        }
        else
        {
            ctrl.EnsureHierarchyCatalogAndOrderRowInEditor(lv);
        }
    }
}
#endif
