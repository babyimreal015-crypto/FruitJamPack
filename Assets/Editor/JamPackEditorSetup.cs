#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public sealed class JamPackSpritePostprocessor : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/JamPack/")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = 2048;
    }
}

public static class JamPackEditorSetup
{
    private const string ScenePath = "Assets/Scenes/JamPackGameplay.unity";

    [MenuItem("FruitJam/Open JamPack Gameplay Scene")]
    public static void OpenGameplayScene()
    {
        EnsureSpritesImportedAndWired();
        if (File.Exists(ScenePath))
        {
            EditorSceneManager.OpenScene(ScenePath);
            BindSceneInspectorReferences();
        }
    }

    [MenuItem("FruitJam/Generate 3 Visual Prefabs & Wire Scene")]
    public static void GenerateThreeVisualPrefabsAndWireScene()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("[JamPack] Stop Play Mode before generating Prefabs.");
            return;
        }

        EnsureSpritesImportedAndWired();
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/JamPack"))
            AssetDatabase.CreateFolder("Assets/Prefabs", "JamPack");

        var traySprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/JamPack/JamTray6Slot.png");
        var previewJar = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/JamPack/Jar_Strawberry.png");
        var previewCap = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/JamPack/ClothCap_Strawberry.png");
        var shelfSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/JamPack/QueueShelf3Slot.png");
        var tableSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/JamPack/PackingTable4x4.png");

        // 1. JamTrayPrefab
        var trayGo = new GameObject("JamTrayPrefab", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(JamPackTrayView));
        var trayRt = trayGo.GetComponent<RectTransform>();
        trayRt.sizeDelta = new Vector2(220f, 110f);
        var trayImg = trayGo.GetComponent<Image>();
        trayImg.sprite = traySprite;
        trayImg.preserveAspect = true;
        trayImg.raycastTarget = false;

        Vector2[] slotNorm =
        {
            new Vector2(-0.275f,  0.22f), new Vector2(0.000f,  0.22f), new Vector2(0.275f,  0.22f),
            new Vector2(-0.285f, -0.06f), new Vector2(0.000f, -0.06f), new Vector2(0.285f, -0.06f),
        };
        var jarRoots = new RectTransform[6];
        var jarImgs = new Image[6];
        var capImgs = new Image[6];
        for (int i = 0; i < 6; i++)
        {
            var jGo = new GameObject($"JarSlot_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var jRt = jGo.GetComponent<RectTransform>();
            jRt.SetParent(trayRt, false);
            jRt.anchorMin = jRt.anchorMax = new Vector2(0.5f, 0.5f);
            jRt.pivot = new Vector2(0.5f, 0.30f);
            jRt.sizeDelta = new Vector2(76f, 76f);
            jRt.anchoredPosition = new Vector2(slotNorm[i].x * 220f, slotNorm[i].y * 110f);
            var jImg = jGo.GetComponent<Image>();
            jImg.sprite = previewJar;
            jImg.preserveAspect = true;
            jImg.raycastTarget = false;

            var cGo = new GameObject("ClothCap", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var cRt = cGo.GetComponent<RectTransform>();
            cRt.SetParent(jRt, false);
            cRt.anchorMin = Vector2.zero; cRt.anchorMax = Vector2.one;
            cRt.offsetMin = Vector2.zero; cRt.offsetMax = Vector2.zero;
            var cImg = cGo.GetComponent<Image>();
            cImg.sprite = previewCap;
            cImg.preserveAspect = true;
            cImg.raycastTarget = false;
            cImg.enabled = false;

            jarRoots[i] = jRt; jarImgs[i] = jImg; capImgs[i] = cImg;
        }
        trayGo.GetComponent<JamPackTrayView>().BindPrefabRefs(trayRt, trayImg, jarRoots, jarImgs, capImgs);
        var trayPrefab = PrefabUtility.SaveAsPrefabAsset(trayGo, "Assets/Prefabs/JamPack/JamTrayPrefab.prefab").GetComponent<JamPackTrayView>();
        Object.DestroyImmediate(trayGo);

        // 2. QueueShelfPrefab
        var shelfGo = new GameObject("QueueShelfPrefab", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(JamPackShelfView));
        var shelfRt = shelfGo.GetComponent<RectTransform>();
        shelfRt.sizeDelta = new Vector2(940f, 240f);
        var shelfImg = shelfGo.GetComponent<Image>();
        shelfImg.sprite = shelfSprite;
        shelfImg.preserveAspect = true;
        shelfImg.raycastTarget = false;
        var shelfView = shelfGo.GetComponent<JamPackShelfView>();
        shelfView.ShelfImage = shelfImg;
        shelfView.SlotAnchors = new RectTransform[3];
        float[] slotXs = { -250f, 0f, 250f };
        for (int i = 0; i < 3; i++)
        {
            var sGo = new GameObject($"ShelfSlot_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var sRt = sGo.GetComponent<RectTransform>();
            sRt.SetParent(shelfRt, false);
            sRt.anchorMin = sRt.anchorMax = new Vector2(0.5f, 0.5f);
            sRt.sizeDelta = new Vector2(220f, 110f);
            sRt.anchoredPosition = new Vector2(slotXs[i], 12f);
            var sImg = sGo.GetComponent<Image>();
            sImg.color = new Color(1f, 1f, 1f, 0f);
            sImg.raycastTarget = true;
            shelfView.SlotAnchors[i] = sRt;
        }
        var shelfPrefab = PrefabUtility.SaveAsPrefabAsset(shelfGo, "Assets/Prefabs/JamPack/QueueShelfPrefab.prefab").GetComponent<JamPackShelfView>();
        Object.DestroyImmediate(shelfGo);

        // 3. Table_4x4Prefab
        var tableGo = new GameObject("Table_4x4Prefab", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(JamPackBoardView));
        var tableRt = tableGo.GetComponent<RectTransform>();
        tableRt.sizeDelta = new Vector2(940f, 880f);
        var tableImg = tableGo.GetComponent<Image>();
        tableImg.sprite = tableSprite;
        tableImg.preserveAspect = true;
        tableImg.raycastTarget = true;
        var boardView = tableGo.GetComponent<JamPackBoardView>();
        boardView.Columns = 4; boardView.Rows = 4;
        boardView.TableImage = tableImg;
        boardView.CellAnchors = new RectTransform[16];
        for (int r = 0; r < 4; r++)
        {
            float tRow = (r + 0.5f) / 4f;
            float yFromTop = Mathf.Lerp(0.114f, 0.610f, tRow) * 880f;
            float localY = 440f - yFromTop;
            float leftX = Mathf.Lerp(0.171f, 0.133f, tRow) * 940f;
            float rightX = Mathf.Lerp(0.831f, 0.871f, tRow) * 940f;
            float cellW = ((rightX - leftX) / 4f) * 0.95f;
            float cellH = cellW * (273f / 551f);
            for (int c = 0; c < 4; c++)
            {
                float xFromLeft = Mathf.Lerp(leftX, rightX, (c + 0.5f) / 4f);
                var cGo = new GameObject($"Cell_{c}_{r}", typeof(RectTransform));
                var cRt = cGo.GetComponent<RectTransform>();
                cRt.SetParent(tableRt, false);
                cRt.anchorMin = cRt.anchorMax = new Vector2(0.5f, 0.5f);
                cRt.anchoredPosition = new Vector2(xFromLeft - 470f, localY);
                cRt.sizeDelta = new Vector2(cellW, cellH);
                boardView.CellAnchors[r * 4 + c] = cRt;
            }
        }
        var tablePrefab = PrefabUtility.SaveAsPrefabAsset(tableGo, "Assets/Prefabs/JamPack/Table_4x4Prefab.prefab").GetComponent<JamPackBoardView>();
        Object.DestroyImmediate(tableGo);

        // Wire into open JamPackGameplay scene
        var ctrl = Object.FindFirstObjectByType<JamPackGameplayController>();
        if (ctrl != null)
        {
            var so = new SerializedObject(ctrl);
            so.FindProperty("jamTrayPrefab").objectReferenceValue = trayPrefab;
            so.FindProperty("tableBoardPrefab").objectReferenceValue = tablePrefab;
            so.FindProperty("queueShelfPrefab").objectReferenceValue = shelfPrefab;

            var oldTable = so.FindProperty("tableRect").objectReferenceValue as RectTransform;
            if (oldTable != null)
            {
                Transform parent = oldTable.parent;
                int sibling = oldTable.GetSiblingIndex();
                Vector2 pos = oldTable.anchoredPosition;
                Vector2 size = oldTable.sizeDelta;
                var inst = (JamPackBoardView)PrefabUtility.InstantiatePrefab(tablePrefab, parent);
                inst.name = "PackingTable4x4";
                var rt = inst.GetComponent<RectTransform>();
                rt.SetSiblingIndex(sibling);
                rt.anchoredPosition = pos;
                rt.sizeDelta = size;
                Object.DestroyImmediate(oldTable.gameObject);
                so.FindProperty("tableRect").objectReferenceValue = rt;
            }

            var oldShelf = so.FindProperty("shelfCrateRect").objectReferenceValue as RectTransform;
            if (oldShelf != null)
            {
                Transform parent = oldShelf.parent;
                int sibling = oldShelf.GetSiblingIndex();
                Vector2 pos = oldShelf.anchoredPosition;
                Vector2 size = oldShelf.sizeDelta;
                var inst = (JamPackShelfView)PrefabUtility.InstantiatePrefab(shelfPrefab, parent);
                inst.name = "WoodenCrateShelf";
                var rt = inst.GetComponent<RectTransform>();
                rt.SetSiblingIndex(sibling);
                rt.anchoredPosition = pos;
                rt.sizeDelta = size;
                Object.DestroyImmediate(oldShelf.gameObject);
                so.FindProperty("shelfCrateRect").objectReferenceValue = rt;
                var slotsProp = so.FindProperty("shelfSlotRoots");
                slotsProp.arraySize = 3;
                for (int i = 0; i < 3; i++)
                    slotsProp.GetArrayElementAtIndex(i).objectReferenceValue = inst.SlotAnchors[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(ctrl.gameObject.scene);
            EditorSceneManager.SaveOpenScenes();
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[JamPack] Generated 3 Visual Prefabs in Assets/Prefabs/JamPack/ and wired into JamPackGameplay scene!");
    }

    [MenuItem("FruitJam/Bake JamPack UI Into Scene (Editable in Edit Mode)")]
    public static void BakeGameplayUiIntoScene()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("[JamPack] Stop Play Mode before baking UI into the scene.");
            return;
        }

        EnsureSpritesImportedAndWired();
        var ctrl = Object.FindFirstObjectByType<JamPackGameplayController>();
        if (ctrl == null && File.Exists(ScenePath))
        {
            EditorSceneManager.OpenScene(ScenePath);
            ctrl = Object.FindFirstObjectByType<JamPackGameplayController>();
        }

        if (ctrl == null)
        {
            Debug.LogError("[JamPack] Could not find JamPackGameplayController in the scene.");
            return;
        }

        BindSceneInspectorReferences();
        ctrl.BakeSceneUiInEditor();
        EditorSceneManager.SaveOpenScenes();
        Selection.activeGameObject = ctrl.gameObject;
    }

    [MenuItem("FruitJam/Re-import JamPack Sprites & Sync Build Settings")]
    public static void EnsureSpritesImportedAndWired()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/JamPack" });
        foreach (string g in guids)
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            if (AssetImporter.GetAtPath(p) is TextureImporter ti && ti.textureType != TextureImporterType.Sprite)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.SaveAndReimport();
            }
        }

        string[] validScenes =
        {
            "Assets/Scenes/LoadingStart.unity",
            "Assets/Scenes/Home.unity",
            "Assets/Scenes/LoadingGamePlay.unity",
            ScenePath,
            "Assets/Scenes/FruitHarvest.unity"
        };
        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>();
        foreach (string sp in validScenes)
        {
            if (File.Exists(sp))
                list.Add(new EditorBuildSettingsScene(sp, true));
        }
        EditorBuildSettings.scenes = list.ToArray();
        AssetDatabase.SaveAssets();
    }

    private static void BindSceneInspectorReferences()
    {
        var ctrl = Object.FindFirstObjectByType<JamPackGameplayController>();
        if (ctrl == null) return;

        SerializedObject so = new SerializedObject(ctrl);
        AssignSprite(so, "marketBackgroundSprite", "Assets/Resources/JamPack/MarketBackground.png");
        AssignSprite(so, "packingTableSprite", "Assets/Resources/JamPack/PackingTable4x4.png");
        AssignSprite(so, "queueShelfSprite", "Assets/Resources/JamPack/QueueShelf3Slot.png");
        AssignSprite(so, "jamTraySprite", "Assets/Resources/JamPack/JamTray6Slot.png");
        AssignSprite(so, "picnicBasketOpenSprite", "Assets/Resources/JamPack/PicnicBasketOpen.png");
        AssignSprite(so, "picnicBasketClosedSprite", "Assets/Resources/JamPack/PicnicBasketClosed.png");
        AssignSprite(so, "crateBlockerSprite", "Assets/Resources/JamPack/CrateBlocker.png");

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/BalooBhaina-Regular SDF.asset");
        if (font != null) so.FindProperty("mainFont").objectReferenceValue = font;

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(ctrl.gameObject.scene);
        EditorSceneManager.SaveOpenScenes();
    }

    private static void AssignSprite(SerializedObject so, string propName, string path)
    {
        Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sp != null) so.FindProperty(propName).objectReferenceValue = sp;
    }
}
#endif
