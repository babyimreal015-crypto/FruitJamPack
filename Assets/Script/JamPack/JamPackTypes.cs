using System;
using System.Collections.Generic;
using UnityEngine;

public enum JamFlavor
{
    None = -1,
    Strawberry = 0,
    Orange = 1,
    Kiwi = 2,
    Blueberry = 3,
    Grape = 4,
    Pineapple = 5
}

public enum JamTrayShape
{
    Single1x1 = 0,
    DominoH1x2 = 1,
    DominoV2x1 = 2
}

[Serializable]
public sealed class JamTrayData
{
    public const int Capacity = 6;
    public readonly JamFlavor[] Slots = new JamFlavor[Capacity];
    public readonly bool[] HiddenSlots = new bool[Capacity];

    public JamTrayData()
    {
        for (int i = 0; i < Capacity; i++)
        {
            Slots[i] = JamFlavor.None;
            HiddenSlots[i] = false;
        }
    }

    public JamTrayData(params JamFlavor[] initial) : this()
    {
        if (initial == null) return;
        int n = Mathf.Min(Capacity, initial.Length);
        for (int i = 0; i < n; i++) Slots[i] = initial[i];
        CompactAndGroup();
    }

    public int Count
    {
        get
        {
            int c = 0;
            for (int i = 0; i < Capacity; i++)
                if (Slots[i] != JamFlavor.None) c++;
            return c;
        }
    }

    public bool IsEmpty => Count == 0;

    public bool IsFullSingleFlavor(out JamFlavor flavor)
    {
        flavor = Slots[0];
        if (flavor == JamFlavor.None) return false;
        for (int i = 1; i < Capacity; i++)
            if (Slots[i] != flavor) return false;
        return true;
    }

    public int CountFlavor(JamFlavor f)
    {
        int c = 0;
        for (int i = 0; i < Capacity; i++)
            if (Slots[i] == f) c++;
        return c;
    }

    public bool HasSharedFlavorWith(JamTrayData other)
    {
        if (other == null) return false;
        for (int i = 0; i < Capacity; i++)
        {
            JamFlavor f = Slots[i];
            if (f != JamFlavor.None && other.CountFlavor(f) > 0) return true;
        }
        return false;
    }

    // Convex Lyapunov purity score: sum_c (count_c ^ 2).
    // Any consolidation step that strictly increases total purity across the board guarantees finite termination.
    public int PurityScore()
    {
        Span<int> counts = stackalloc int[6];
        for (int i = 0; i < Capacity; i++)
        {
            int idx = (int)Slots[i];
            if (idx >= 0 && idx < 6) counts[idx]++;
        }
        int score = 0;
        for (int c = 0; c < 6; c++) score += counts[c] * counts[c];
        return score;
    }

    public void CompactAndGroup()
    {
        int[] counts = new int[6];
        int[] firstSeen = new int[6];
        for (int c = 0; c < 6; c++) firstSeen[c] = 99;

        for (int i = 0; i < Capacity; i++)
        {
            int f = (int)Slots[i];
            if (f >= 0 && f < 6)
            {
                counts[f]++;
                if (firstSeen[f] == 99) firstSeen[f] = i;
            }
        }

        // Order groups by largest count first, then earliest slot appearance
        List<int> order = new List<int>(6);
        for (int c = 0; c < 6; c++)
            if (counts[c] > 0) order.Add(c);

        order.Sort((a, b) =>
        {
            int cmp = counts[b].CompareTo(counts[a]);
            return cmp != 0 ? cmp : firstSeen[a].CompareTo(firstSeen[b]);
        });

        int write = 0;
        foreach (int f in order)
        {
            for (int k = 0; k < counts[f] && write < Capacity; k++)
                Slots[write++] = (JamFlavor)f;
        }
        while (write < Capacity)
            Slots[write++] = JamFlavor.None;
    }

    public JamTrayData Clone()
    {
        var copy = new JamTrayData();
        Array.Copy(Slots, copy.Slots, Capacity);
        Array.Copy(HiddenSlots, copy.HiddenSlots, Capacity);
        return copy;
    }

    public bool HasAnyHiddenSlot()
    {
        for (int i = 0; i < Capacity; i++)
            if (Slots[i] != JamFlavor.None && HiddenSlots[i]) return true;
        return false;
    }

    public bool RevealAllHidden()
    {
        bool revealed = false;
        for (int i = 0; i < Capacity; i++)
        {
            if (HiddenSlots[i])
            {
                HiddenSlots[i] = false;
                revealed = true;
            }
        }
        return revealed;
    }

    public void MaskRandomSlots(System.Random rng, int maskCount = 1)
    {
        int filled = Count;
        if (filled <= 0 || maskCount <= 0) return;
        maskCount = Mathf.Min(maskCount, filled);
        // Prefer masking the last filled slots so player sees partial info + '?' mystery jar!
        for (int m = 0; m < maskCount; m++)
        {
            int idx = filled - 1 - m;
            if (idx >= 0 && idx < Capacity && Slots[idx] != JamFlavor.None)
                HiddenSlots[idx] = true;
        }
    }
}

public sealed class JamSpawnPiece
{
    public JamTrayShape Shape;
    public JamTrayData Primary;
    public JamTrayData Secondary; // Non-null only for DominoH1x2 / DominoV2x1

    public bool IsDomino => Shape != JamTrayShape.Single1x1 && Secondary != null;
}

public struct JamHopMove
{
    public Vector2Int FromCell;
    public int FromSlot;
    public Vector2Int ToCell;
    public int ToSlot;
    public JamFlavor Flavor;
}

public enum JamDifficultyTag
{
    Normal = 0,
    Breather = 1,
    Medium = 2,
    Hard = 3,
    SuperHard = 4
}

public enum JamGoalKind
{
    PicnicBaskets = 0, // Countdown N Picnic Baskets (any 6/6 flavor -> -1 per completed basket)
    FlavorJars = 1,    // Countdown N completed 6/6 packs of a specific JamFlavor (shows flavor Jar icon -> -1 per completed basket!)
    StampedTiles = 2   // Countdown N Flavor-Stamped Tiles cleared on the board (-1 per cleared tile)
}

[Serializable]
public struct JamStampedTileDef
{
    public Vector2Int Cell;
    public JamFlavor RequiredFlavor;

    public JamStampedTileDef(int x, int y, JamFlavor flavor)
    {
        Cell = new Vector2Int(x, y);
        RequiredFlavor = flavor;
    }
}

[Serializable]
public sealed class JamOrderGoal
{
    public JamGoalKind Kind;
    public JamFlavor Flavor;
    public int TargetCount;

    public static JamOrderGoal Baskets(int count) =>
        new JamOrderGoal { Kind = JamGoalKind.PicnicBaskets, Flavor = JamFlavor.None, TargetCount = count };

    public static JamOrderGoal Jars(JamFlavor flavor, int count) =>
        new JamOrderGoal { Kind = JamGoalKind.FlavorJars, Flavor = flavor, TargetCount = count };

    public static JamOrderGoal Stamps(int count, JamFlavor flavor = JamFlavor.None) =>
        new JamOrderGoal { Kind = JamGoalKind.StampedTiles, Flavor = flavor, TargetCount = count };
}

[Serializable]
public sealed class JamPackLevelDef
{
    public int LevelNumber;
    public string TitleVi;
    public JamDifficultyTag DifficultyTag = JamDifficultyTag.Normal;
    public int TargetBaskets;
    public int RewardCoins;
    public JamFlavor[] AllowedFlavors;
    public float DominoChance;
    public float MixChaos = 0.25f;
    public List<JamOrderGoal> OrderGoals = new List<JamOrderGoal>();
    public List<Vector2Int> CrateCells = new List<Vector2Int>();           // Mechanic 2: 1-HP Gift Box Crates (Lv 5+)
    public List<JamStampedTileDef> StampedCells = new List<JamStampedTileDef>(); // Mechanic 3: Fruit Slice Tiles (Lv 8+)
    public List<Vector2Int> RibbonLockedCells = new List<Vector2Int>();    // Mechanic 4: Covered Ribbon-Locked Trays (Lv 12+)
    public List<(Vector2Int cell, JamTrayData tray)> PresetTrays = new List<(Vector2Int, JamTrayData)>();
    public List<JamSpawnPiece> ScriptedOpeningQueue = new List<JamSpawnPiece>();

    public bool UsesSpecificFlavorGoals()
    {
        if (OrderGoals == null) return false;
        foreach (var g in OrderGoals)
            if (g.Kind == JamGoalKind.FlavorJars) return true;
        return false;
    }

    public int EquivalentBasketTarget()
    {
        if (OrderGoals == null || OrderGoals.Count == 0) return Mathf.Max(1, TargetBaskets);
        int baskets = 0;
        foreach (var g in OrderGoals)
        {
            if (g.Kind == JamGoalKind.PicnicBaskets || g.Kind == JamGoalKind.FlavorJars)
                baskets += g.TargetCount;
        }
        return Mathf.Max(1, baskets);
    }

    // Normalized 0..100 Difficulty Index formula (without 2-HP Crate):
    // DI(L) = 8.5*(F - 3) + 1.4*(Beq - 4) + Gspec + 24*D + 3.6*C + 3.0*S + 2.8*R + 6.0*M
    public float CalculateDifficultyIndex()
    {
        int f = AllowedFlavors != null ? AllowedFlavors.Length : 3;
        int beq = EquivalentBasketTarget();
        float gSpec = UsesSpecificFlavorGoals() ? 2.5f : 0f;
        float di = 8.5f * Mathf.Max(0, f - 3)
                 + 1.4f * Mathf.Max(0, beq - 4)
                 + gSpec
                 + 24.0f * Mathf.Clamp01(DominoChance)
                 + 3.6f * (CrateCells != null ? CrateCells.Count : 0)
                 + 3.0f * (StampedCells != null ? StampedCells.Count : 0)
                 + 2.8f * (RibbonLockedCells != null ? RibbonLockedCells.Count : 0)
                 + 6.0f * Mathf.Clamp01(MixChaos);
        return Mathf.Round(Mathf.Min(100f, di) * 10f) * 0.1f;
    }

    public int CalculateDifficultyTier()
    {
        float di = CalculateDifficultyIndex();
        if (di < 18f) return 1;
        if (di < 38f) return 2;
        if (di < 58f) return 3;
        if (di < 78f) return 4;
        return 5;
    }

    public string FormatGoalsSummaryVi()
    {
        if (OrderGoals == null || OrderGoals.Count == 0) return $"Giỏ: {TargetBaskets}";
        var parts = new List<string>(OrderGoals.Count);
        foreach (var g in OrderGoals)
        {
            if (g.Kind == JamGoalKind.PicnicBaskets)
                parts.Add($"Giỏ:{g.TargetCount}");
            else if (g.Kind == JamGoalKind.StampedTiles)
                parts.Add(g.Flavor != JamFlavor.None
                    ? $"Lát {JamPackCatalog.FlavorNameVi(g.Flavor)}:{g.TargetCount}"
                    : $"Lát Quả:{g.TargetCount}");
            else
                parts.Add($"{JamPackCatalog.FlavorNameVi(g.Flavor)}:{g.TargetCount}");
        }
        return string.Join(" + ", parts);
    }
}

[Serializable]
public sealed class JamPackLevelsJsonRoot
{
    public int schemaVersion = JamPackCatalog.CurrentJsonSchemaVersion;
    public string note = "Moi muc tieu (PicnicBaskets, FlavorJars, StampedTiles) deu tinh -1 cho moi lan dong du 1 gio 6 hu. Anh Sprite lay tu dong tu SpriteCatalog_Hierarchy trong Scene.";
    public List<JamLevelJsonDto> levels = new List<JamLevelJsonDto>();
}

[Serializable]
public sealed class JamLevelJsonDto
{
    public int levelNumber;
    public string titleVi;
    public string difficultyTag;
    public int rewardCoins;
    public string[] allowedFlavors;
    public float dominoChance;
    public float mixChaos;
    public List<JamOrderGoalJsonDto> orderGoals = new List<JamOrderGoalJsonDto>();
    public List<JamCellJsonDto> crateCells = new List<JamCellJsonDto>();
    public List<JamStampedCellJsonDto> stampedCells = new List<JamStampedCellJsonDto>();
    public List<JamCellJsonDto> ribbonLockedCells = new List<JamCellJsonDto>();
    public List<JamPresetTrayJsonDto> presetTrays = new List<JamPresetTrayJsonDto>();
    public List<JamSpawnPieceJsonDto> scriptedOpeningQueue = new List<JamSpawnPieceJsonDto>();
}

[Serializable]
public sealed class JamOrderGoalJsonDto
{
    public string kind;   // "PicnicBaskets" | "FlavorJars" | "StampedTiles"
    public string flavor; // "None" | "Strawberry" | "Orange" | "Kiwi" | "Blueberry" | "Grape" | "Pineapple"
    public int targetCount;
}

[Serializable]
public sealed class JamCellJsonDto
{
    public int col;
    public int row;
}

[Serializable]
public sealed class JamStampedCellJsonDto
{
    public int col;
    public int row;
    public string requiredFlavor;
}

[Serializable]
public sealed class JamPresetTrayJsonDto
{
    public int col;
    public int row;
    public string[] jars;
}

[Serializable]
public sealed class JamSpawnPieceJsonDto
{
    public string shape; // "Single1x1" | "DominoH1x2" | "DominoV2x1"
    public string[] primaryJars;
    public string[] secondaryJars;
}

public static class JamPackCatalog
{
    public const int CurrentJsonSchemaVersion = 8;
    public const string JsonResourceName = "JamPackLevels";
    public const string JsonAssetPath = "Assets/Resources/JamPackLevels.json";

    private static Dictionary<int, JamLevelJsonDto> cachedJsonLevels;
    private static long cachedJsonTicks = -1;

    public static void InvalidateJsonCache()
    {
        cachedJsonLevels = null;
        cachedJsonTicks = -1;
    }

    private static Dictionary<int, JamLevelJsonDto> GetJsonLevelMap()
    {
#if UNITY_EDITOR
        if (System.IO.File.Exists(JsonAssetPath))
        {
            long ticks = System.IO.File.GetLastWriteTimeUtc(JsonAssetPath).Ticks;
            if (cachedJsonLevels != null && ticks == cachedJsonTicks)
                return cachedJsonLevels;

            try
            {
                string raw = System.IO.File.ReadAllText(JsonAssetPath);
                var parsed = JsonUtility.FromJson<JamPackLevelsJsonRoot>(raw);
                if (parsed != null && parsed.schemaVersion >= CurrentJsonSchemaVersion && parsed.levels != null && parsed.levels.Count > 0)
                {
                    var map = new Dictionary<int, JamLevelJsonDto>(parsed.levels.Count);
                    foreach (var item in parsed.levels)
                    {
                        if (item != null && item.levelNumber > 0)
                            map[item.levelNumber] = item;
                    }
                    cachedJsonLevels = map;
                    cachedJsonTicks = ticks;
                    return cachedJsonLevels;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[JamPack] Loi doc {JsonAssetPath}, dung du lieu mac dinh: {ex.Message}");
            }
        }
#endif
        if (cachedJsonLevels != null) return cachedJsonLevels;

        TextAsset ta = Resources.Load<TextAsset>(JsonResourceName);
        if (ta != null && !string.IsNullOrWhiteSpace(ta.text))
        {
            try
            {
                var parsed = JsonUtility.FromJson<JamPackLevelsJsonRoot>(ta.text);
                if (parsed != null && parsed.schemaVersion >= CurrentJsonSchemaVersion && parsed.levels != null && parsed.levels.Count > 0)
                {
                    var map = new Dictionary<int, JamLevelJsonDto>(parsed.levels.Count);
                    foreach (var item in parsed.levels)
                    {
                        if (item != null && item.levelNumber > 0)
                            map[item.levelNumber] = item;
                    }
                    cachedJsonLevels = map;
                    return cachedJsonLevels;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[JamPack] Loi parse Resources/{JsonResourceName}: {ex.Message}");
            }
        }
        return null;
    }

    public static string ExportLevelsToJsonString(int maxLevel = 50)
    {
        var root = new JamPackLevelsJsonRoot();
        for (int lv = 1; lv <= maxLevel; lv++)
        {
            JamPackLevelDef def = BuildDefaultLevel(lv);
            root.levels.Add(ToDto(def));
        }
        return JsonUtility.ToJson(root, true);
    }

    private static JamLevelJsonDto ToDto(JamPackLevelDef def)
    {
        var dto = new JamLevelJsonDto
        {
            levelNumber = def.LevelNumber,
            titleVi = def.TitleVi,
            difficultyTag = def.DifficultyTag.ToString(),
            rewardCoins = def.RewardCoins,
            dominoChance = Mathf.Round(def.DominoChance * 1000f) / 1000f,
            mixChaos = Mathf.Round(def.MixChaos * 1000f) / 1000f
        };

        if (def.AllowedFlavors != null)
        {
            dto.allowedFlavors = new string[def.AllowedFlavors.Length];
            for (int i = 0; i < def.AllowedFlavors.Length; i++)
                dto.allowedFlavors[i] = def.AllowedFlavors[i].ToString();
        }

        if (def.OrderGoals != null)
        {
            foreach (var g in def.OrderGoals)
            {
                dto.orderGoals.Add(new JamOrderGoalJsonDto
                {
                    kind = g.Kind.ToString(),
                    flavor = g.Flavor.ToString(),
                    targetCount = g.TargetCount
                });
            }
        }

        foreach (var c in def.CrateCells)
            dto.crateCells.Add(new JamCellJsonDto { col = c.x, row = c.y });
        foreach (var st in def.StampedCells)
            dto.stampedCells.Add(new JamStampedCellJsonDto { col = st.Cell.x, row = st.Cell.y, requiredFlavor = st.RequiredFlavor.ToString() });
        foreach (var r in def.RibbonLockedCells)
            dto.ribbonLockedCells.Add(new JamCellJsonDto { col = r.x, row = r.y });

        foreach (var pt in def.PresetTrays)
        {
            dto.presetTrays.Add(new JamPresetTrayJsonDto
            {
                col = pt.cell.x,
                row = pt.cell.y,
                jars = TrayToFlavorNames(pt.tray)
            });
        }

        foreach (var sp in def.ScriptedOpeningQueue)
        {
            dto.scriptedOpeningQueue.Add(new JamSpawnPieceJsonDto
            {
                shape = sp.Shape.ToString(),
                primaryJars = TrayToFlavorNames(sp.Primary),
                secondaryJars = TrayToFlavorNames(sp.Secondary)
            });
        }

        return dto;
    }

    private static string[] TrayToFlavorNames(JamTrayData tray)
    {
        if (tray == null) return Array.Empty<string>();
        var list = new List<string>(JamTrayData.Capacity);
        for (int i = 0; i < JamTrayData.Capacity; i++)
        {
            if (tray.Slots[i] != JamFlavor.None)
                list.Add(tray.Slots[i].ToString());
        }
        return list.ToArray();
    }

    private static JamTrayData FlavorNamesToTray(string[] names)
    {
        if (names == null || names.Length == 0) return new JamTrayData();
        var list = new List<JamFlavor>(names.Length);
        for (int i = 0; i < names.Length && list.Count < JamTrayData.Capacity; i++)
        {
            if (Enum.TryParse(names[i], true, out JamFlavor fl) && fl != JamFlavor.None)
                list.Add(fl);
        }
        return new JamTrayData(list.ToArray());
    }

    private static JamPackLevelDef FromDto(JamLevelJsonDto dto)
    {
        var def = new JamPackLevelDef
        {
            LevelNumber = dto.levelNumber,
            TitleVi = string.IsNullOrEmpty(dto.titleVi) ? $"Màn {dto.levelNumber}" : dto.titleVi,
            DifficultyTag = Enum.TryParse(dto.difficultyTag, true, out JamDifficultyTag tag) ? tag : JamDifficultyTag.Normal,
            RewardCoins = dto.rewardCoins > 0 ? dto.rewardCoins : 50,
            DominoChance = dto.levelNumber < 10 ? 0f : Mathf.Clamp01(dto.dominoChance),
            MixChaos = Mathf.Clamp01(dto.mixChaos)
        };

        if (dto.allowedFlavors != null && dto.allowedFlavors.Length > 0)
        {
            var flList = new List<JamFlavor>(dto.allowedFlavors.Length);
            foreach (string s in dto.allowedFlavors)
            {
                if (Enum.TryParse(s, true, out JamFlavor fl) && fl != JamFlavor.None && !flList.Contains(fl))
                    flList.Add(fl);
            }
            def.AllowedFlavors = flList.Count > 0 ? flList.ToArray() : Flavors(3);
        }
        else
        {
            def.AllowedFlavors = Flavors(3);
        }

        if (dto.orderGoals != null)
        {
            foreach (var g in dto.orderGoals)
            {
                if (g == null || g.targetCount <= 0) continue;
                JamGoalKind kind = Enum.TryParse(g.kind, true, out JamGoalKind k) ? k : JamGoalKind.PicnicBaskets;
                JamFlavor fl = Enum.TryParse(g.flavor, true, out JamFlavor f) ? f : JamFlavor.None;
                def.OrderGoals.Add(new JamOrderGoal { Kind = kind, Flavor = fl, TargetCount = g.targetCount });
            }
        }

        if (dto.crateCells != null)
            foreach (var c in dto.crateCells) def.CrateCells.Add(new Vector2Int(c.col, c.row));
        if (dto.stampedCells != null)
        {
            foreach (var st in dto.stampedCells)
            {
                JamFlavor req = Enum.TryParse(st.requiredFlavor, true, out JamFlavor rf) && rf != JamFlavor.None ? rf : def.AllowedFlavors[0];
                if (Array.IndexOf(def.AllowedFlavors, req) < 0) req = def.AllowedFlavors[0];
                def.StampedCells.Add(new JamStampedTileDef(st.col, st.row, req));
            }
        }
        if (def.StampedCells.Count > 0)
        {
            JamFlavor inferredSlice = def.StampedCells[0].RequiredFlavor;
            for (int i = 0; i < def.OrderGoals.Count; i++)
            {
                if (def.OrderGoals[i].Kind == JamGoalKind.StampedTiles && def.OrderGoals[i].Flavor == JamFlavor.None)
                    def.OrderGoals[i].Flavor = inferredSlice;
            }
        }
        if (dto.ribbonLockedCells != null)
            foreach (var r in dto.ribbonLockedCells) def.RibbonLockedCells.Add(new Vector2Int(r.col, r.row));

        if (dto.presetTrays != null)
        {
            foreach (var pt in dto.presetTrays)
                def.PresetTrays.Add((new Vector2Int(pt.col, pt.row), FlavorNamesToTray(pt.jars)));
        }

        if (dto.scriptedOpeningQueue != null)
        {
            foreach (var sp in dto.scriptedOpeningQueue)
            {
                JamTrayShape shape = Enum.TryParse(sp.shape, true, out JamTrayShape sh) ? sh : JamTrayShape.Single1x1;
                if (shape == JamTrayShape.DominoH1x2) shape = JamTrayShape.DominoV2x1;
                if (dto.levelNumber < 10 && shape != JamTrayShape.Single1x1) shape = JamTrayShape.Single1x1;
                var piece = new JamSpawnPiece
                {
                    Shape = shape,
                    Primary = ClampShelfTrayMax3(FlavorNamesToTray(sp.primaryJars)),
                    Secondary = shape != JamTrayShape.Single1x1 ? ClampShelfTrayMax3(FlavorNamesToTray(sp.secondaryJars)) : null
                };
                def.ScriptedOpeningQueue.Add(piece);
            }
        }

        if (def.OrderGoals.Count == 0)
            def.OrderGoals.Add(JamOrderGoal.Baskets(4));

        def.TargetBaskets = def.EquivalentBasketTarget();
        return def;
    }
    private static JamTrayData ClampShelfTrayMax3(JamTrayData tray)
    {
        if (tray == null) return new JamTrayData();
        var list = new List<JamFlavor>(3);
        for (int i = 0; i < JamTrayData.Capacity && list.Count < 3; i++)
        {
            if (tray.Slots[i] != JamFlavor.None)
                list.Add(tray.Slots[i]);
        }
        return new JamTrayData(list.ToArray());
    }

    private static readonly JamFlavor[] AllSixFlavors =
    {
        JamFlavor.Strawberry,
        JamFlavor.Orange,
        JamFlavor.Kiwi,
        JamFlavor.Blueberry,
        JamFlavor.Grape,
        JamFlavor.Pineapple
    };

    private static JamFlavor[] Flavors(int count)
    {
        count = Mathf.Clamp(count, 1, AllSixFlavors.Length);
        JamFlavor[] arr = new JamFlavor[count];
        Array.Copy(AllSixFlavors, arr, count);
        return arr;
    }

    public static string SpriteId(JamFlavor flavor)
    {
        return flavor switch
        {
            JamFlavor.Strawberry => "Strawberry",
            JamFlavor.Orange => "Orange",
            JamFlavor.Kiwi => "Kiwi",
            JamFlavor.Blueberry => "Blueberry",
            JamFlavor.Grape => "Grape",
            JamFlavor.Pineapple => "Pineapple",
            _ => "Strawberry"
        };
    }

    public static string FlavorNameVi(JamFlavor flavor)
    {
        return flavor switch
        {
            JamFlavor.Strawberry => "Dâu",
            JamFlavor.Orange => "Cam",
            JamFlavor.Kiwi => "Kiwi",
            JamFlavor.Blueberry => "Việt Quất",
            JamFlavor.Grape => "Nho",
            JamFlavor.Pineapple => "Dứa",
            _ => "Mứt"
        };
    }

    public static Color FlavorTint(JamFlavor flavor)
    {
        return flavor switch
        {
            JamFlavor.Strawberry => new Color32(232, 64, 78, 255),
            JamFlavor.Orange => new Color32(245, 148, 42, 255),
            JamFlavor.Kiwi => new Color32(126, 188, 54, 255),
            JamFlavor.Blueberry => new Color32(82, 118, 216, 255),
            JamFlavor.Grape => new Color32(156, 78, 192, 255),
            JamFlavor.Pineapple => new Color32(242, 196, 46, 255),
            _ => Color.white
        };
    }

    private static JamPackLevelDef MakeAuthoredLevel(
        int lv, string titleVi, JamDifficultyTag tag,
        int flavorCount, float dominoChance, float mixChaos, int rewardCoins,
        JamOrderGoal[] primaryGoals,
        Vector2Int[] crates = null,
        JamStampedTileDef[] stamps = null,
        (Vector2Int cell, JamTrayData tray)[] lockedTrays = null)
    {
        var def = new JamPackLevelDef
        {
            LevelNumber = lv,
            TitleVi = titleVi,
            DifficultyTag = tag,
            AllowedFlavors = Flavors(flavorCount),
            DominoChance = dominoChance,
            MixChaos = mixChaos,
            RewardCoins = rewardCoins
        };
        if (primaryGoals != null) def.OrderGoals.AddRange(primaryGoals);
        if (crates != null) def.CrateCells.AddRange(crates);
        if (stamps != null && stamps.Length > 0)
        {
            foreach (var st in stamps)
            {
                if (def.CrateCells.Contains(st.Cell)) continue;
                JamFlavor req = Array.IndexOf(def.AllowedFlavors, st.RequiredFlavor) >= 0
                    ? st.RequiredFlavor
                    : def.AllowedFlavors[0];
                def.StampedCells.Add(new JamStampedTileDef(st.Cell.x, st.Cell.y, req));
            }
            if (def.StampedCells.Count > 0)
                def.OrderGoals.Add(JamOrderGoal.Stamps(def.StampedCells.Count, def.StampedCells[0].RequiredFlavor));
        }
        if (lockedTrays != null)
        {
            foreach (var lt in lockedTrays)
            {
                if (def.CrateCells.Contains(lt.cell)) continue;
                bool onStamp = false;
                foreach (var st in def.StampedCells) if (st.Cell == lt.cell) { onStamp = true; break; }
                if (onStamp) continue;
                def.RibbonLockedCells.Add(lt.cell);
                def.PresetTrays.Add((lt.cell, lt.tray));
            }
        }
        def.TargetBaskets = def.EquivalentBasketTarget();
        return def;
    }

    private static bool IsNotOrthogonallyAdjacent(Vector2Int a, Vector2Int b)
    {
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y) >= 2;
    }

    private static void PopulateStarterTrays(JamPackLevelDef def, int additionalCount, int seedOffset = 0)
    {
        System.Random rng = new System.Random(def.LevelNumber * 6151 + 97 + seedOffset);
        JamFlavor[] active = def.AllowedFlavors;
        Vector2Int[] preferredSpots =
        {
            new Vector2Int(1, 2), new Vector2Int(2, 2),
            new Vector2Int(0, 2), new Vector2Int(3, 2),
            new Vector2Int(1, 0), new Vector2Int(2, 0),
            new Vector2Int(0, 1), new Vector2Int(3, 1),
            new Vector2Int(1, 3), new Vector2Int(2, 3),
            new Vector2Int(1, 1), new Vector2Int(2, 1)
        };
        int added = 0;
        for (int i = 0; i < preferredSpots.Length && added < additionalCount; i++)
        {
            Vector2Int pos = preferredSpots[(i + def.LevelNumber) % preferredSpots.Length];
            if (def.CrateCells.Contains(pos)) continue;
            bool onStamp = false;
            foreach (var st in def.StampedCells) if (st.Cell == pos) { onStamp = true; break; }
            if (onStamp) continue;
            bool occupied = false;
            foreach (var p in def.PresetTrays) if (p.cell == pos) { occupied = true; break; }
            if (occupied) continue;

            JamFlavor f1 = active[rng.Next(active.Length)];
            JamFlavor f2 = active[(Array.IndexOf(active, f1) + 1) % active.Length];
            def.PresetTrays.Add((pos, new JamTrayData(f1, f1, f2)));
            added++;
        }
    }

    public static JamPackLevelDef BuildLevel(int levelNumber)
    {
        levelNumber = Mathf.Max(1, levelNumber);
        var map = GetJsonLevelMap();
        if (map != null && map.TryGetValue(levelNumber, out JamLevelJsonDto dto) && dto != null)
            return FromDto(dto);
        return BuildDefaultLevel(levelNumber);
    }

    public static JamPackLevelDef BuildDefaultLevel(int levelNumber)
    {
        levelNumber = Mathf.Max(1, levelNumber);

        // =====================================================================
        // Handcrafted Levels 1–20 (Calibrated for 1–3 Jars/Shelf Tray!)
        // + 4 Signature Mechanics: Crate (Lv5), Single-Flavor Fruit Slice Target (Lv8), Vertical Domino 2x1 (Lv10), Ribbon Lock (Lv12)
        // =====================================================================
        switch (levelNumber)
        {
            case 1: // Target: 3 Picnic Baskets — Clean 3-flavor intro, 1-3 jars/tray
            {
                var lv = MakeAuthoredLevel(1, "Màn 1 · Tiệm Mứt Nắng Mai", JamDifficultyTag.Normal,
                    flavorCount: 3, dominoChance: 0.00f, mixChaos: 0.10f, rewardCoins: 50,
                    primaryGoals: new[] { JamOrderGoal.Baskets(3) });

                lv.PresetTrays.Add((new Vector2Int(1, 1), new JamTrayData(JamFlavor.Strawberry, JamFlavor.Strawberry, JamFlavor.Strawberry)));
                lv.PresetTrays.Add((new Vector2Int(2, 1), new JamTrayData(JamFlavor.Orange, JamFlavor.Orange, JamFlavor.Orange)));
                lv.PresetTrays.Add((new Vector2Int(2, 2), new JamTrayData(JamFlavor.Kiwi, JamFlavor.Kiwi)));

                lv.ScriptedOpeningQueue.Add(new JamSpawnPiece
                {
                    Shape = JamTrayShape.Single1x1,
                    Primary = new JamTrayData(JamFlavor.Strawberry, JamFlavor.Strawberry, JamFlavor.Strawberry)
                });
                lv.ScriptedOpeningQueue.Add(new JamSpawnPiece
                {
                    Shape = JamTrayShape.Single1x1,
                    Primary = new JamTrayData(JamFlavor.Orange, JamFlavor.Orange, JamFlavor.Orange)
                });
                lv.ScriptedOpeningQueue.Add(new JamSpawnPiece
                {
                    Shape = JamTrayShape.Single1x1,
                    Primary = new JamTrayData(JamFlavor.Kiwi, JamFlavor.Kiwi, JamFlavor.Strawberry)
                });
                return lv;
            }

            case 2: // Unlock 4th Flavor (Blueberry) & Specific Flavor Jar Goals
            {
                var lv = MakeAuthoredLevel(2, "Màn 2 · Mùa Việt Quất Chín", JamDifficultyTag.Normal,
                    flavorCount: 4, dominoChance: 0.00f, mixChaos: 0.15f, rewardCoins: 50,
                    primaryGoals: new[] { JamOrderGoal.Jars(JamFlavor.Strawberry, 2), JamOrderGoal.Jars(JamFlavor.Blueberry, 2) });

                lv.PresetTrays.Add((new Vector2Int(1, 1), new JamTrayData(JamFlavor.Blueberry, JamFlavor.Blueberry, JamFlavor.Blueberry)));
                lv.PresetTrays.Add((new Vector2Int(2, 2), new JamTrayData(JamFlavor.Strawberry, JamFlavor.Strawberry, JamFlavor.Strawberry)));
                lv.ScriptedOpeningQueue.Add(new JamSpawnPiece
                {
                    Shape = JamTrayShape.Single1x1,
                    Primary = new JamTrayData(JamFlavor.Blueberry, JamFlavor.Blueberry, JamFlavor.Blueberry)
                });
                lv.ScriptedOpeningQueue.Add(new JamSpawnPiece
                {
                    Shape = JamTrayShape.Single1x1,
                    Primary = new JamTrayData(JamFlavor.Strawberry, JamFlavor.Strawberry, JamFlavor.Strawberry)
                });
                lv.ScriptedOpeningQueue.Add(new JamSpawnPiece
                {
                    Shape = JamTrayShape.Single1x1,
                    Primary = new JamTrayData(JamFlavor.Orange, JamFlavor.Orange, JamFlavor.Kiwi)
                });
                return lv;
            }

            case 3: // 4 Flavors Rhythm + Basket Goal (No Domino before Lv10)
            {
                var lv = MakeAuthoredLevel(3, "Màn 3 · Nhịp Đóng Giỏ Nhanh", JamDifficultyTag.Normal,
                    flavorCount: 4, dominoChance: 0.00f, mixChaos: 0.20f, rewardCoins: 55,
                    primaryGoals: new[] { JamOrderGoal.Baskets(4) });

                lv.PresetTrays.Add((new Vector2Int(1, 2), new JamTrayData(JamFlavor.Strawberry, JamFlavor.Strawberry, JamFlavor.Strawberry)));
                lv.PresetTrays.Add((new Vector2Int(2, 2), new JamTrayData(JamFlavor.Orange, JamFlavor.Orange, JamFlavor.Kiwi)));
                lv.ScriptedOpeningQueue.Add(new JamSpawnPiece
                {
                    Shape = JamTrayShape.Single1x1,
                    Primary = new JamTrayData(JamFlavor.Strawberry, JamFlavor.Strawberry, JamFlavor.Strawberry)
                });
                lv.ScriptedOpeningQueue.Add(new JamSpawnPiece
                {
                    Shape = JamTrayShape.Single1x1,
                    Primary = new JamTrayData(JamFlavor.Orange, JamFlavor.Orange, JamFlavor.Orange)
                });
                lv.ScriptedOpeningQueue.Add(new JamSpawnPiece
                {
                    Shape = JamTrayShape.Single1x1,
                    Primary = new JamTrayData(JamFlavor.Blueberry, JamFlavor.Blueberry, JamFlavor.Kiwi)
                });
                return lv;
            }

            case 4: // 3 Specific Flavor Goals (No Domino before Lv10)
            {
                var lv = MakeAuthoredLevel(4, "Màn 4 · Nhịp Quầy Bận Rộn", JamDifficultyTag.Medium,
                    flavorCount: 4, dominoChance: 0.00f, mixChaos: 0.28f, rewardCoins: 55,
                    primaryGoals: new[] { JamOrderGoal.Jars(JamFlavor.Orange, 2), JamOrderGoal.Jars(JamFlavor.Kiwi, 2), JamOrderGoal.Jars(JamFlavor.Blueberry, 1) });
                PopulateStarterTrays(lv, 3);
                return lv;
            }

            case 5: // Hard — Mechanic 1: Diagonal Gift Box Crate Blockers (1-HP, diagonal allowed!) + 3 Flavor Goals
            {
                var lv = MakeAuthoredLevel(5, "Màn 5 · Hộp Quà Chắn Bàn", JamDifficultyTag.Hard,
                    flavorCount: 4, dominoChance: 0.00f, mixChaos: 0.42f, rewardCoins: 75,
                    primaryGoals: new[] { JamOrderGoal.Jars(JamFlavor.Strawberry, 2), JamOrderGoal.Jars(JamFlavor.Orange, 2), JamOrderGoal.Jars(JamFlavor.Kiwi, 2) },
                    crates: new[] { new Vector2Int(1, 1), new Vector2Int(2, 2) });
                lv.PresetTrays.Add((new Vector2Int(1, 2), new JamTrayData(JamFlavor.Strawberry, JamFlavor.Strawberry, JamFlavor.Strawberry)));
                lv.PresetTrays.Add((new Vector2Int(2, 1), new JamTrayData(JamFlavor.Orange, JamFlavor.Orange, JamFlavor.Kiwi)));
                lv.ScriptedOpeningQueue.Add(new JamSpawnPiece
                {
                    Shape = JamTrayShape.Single1x1,
                    Primary = new JamTrayData(JamFlavor.Strawberry, JamFlavor.Strawberry, JamFlavor.Strawberry)
                });
                lv.ScriptedOpeningQueue.Add(new JamSpawnPiece
                {
                    Shape = JamTrayShape.Single1x1,
                    Primary = new JamTrayData(JamFlavor.Orange, JamFlavor.Orange, JamFlavor.Kiwi)
                });
                lv.ScriptedOpeningQueue.Add(new JamSpawnPiece
                {
                    Shape = JamTrayShape.Single1x1,
                    Primary = new JamTrayData(JamFlavor.Kiwi, JamFlavor.Kiwi, JamFlavor.Orange)
                });
                return lv;
            }

            case 6: // Breather — Basket Goal Relief + 1 Crate
            {
                var lv = MakeAuthoredLevel(6, "Màn 6 · Góc Bàn Thong Thả", JamDifficultyTag.Breather,
                    flavorCount: 4, dominoChance: 0.00f, mixChaos: 0.15f, rewardCoins: 55,
                    primaryGoals: new[] { JamOrderGoal.Baskets(4) },
                    crates: new[] { new Vector2Int(1, 1) });
                PopulateStarterTrays(lv, 2);
                return lv;
            }

            case 7: // Normal — Corner Crates (spaced >= 1 cell apart) + 2 Flavor Goals
            {
                var lv = MakeAuthoredLevel(7, "Màn 7 · Hai Góc Khăn Caro", JamDifficultyTag.Normal,
                    flavorCount: 4, dominoChance: 0.00f, mixChaos: 0.28f, rewardCoins: 60,
                    primaryGoals: new[] { JamOrderGoal.Jars(JamFlavor.Orange, 2), JamOrderGoal.Jars(JamFlavor.Blueberry, 2) },
                    crates: new[] { new Vector2Int(0, 0), new Vector2Int(3, 3) });
                PopulateStarterTrays(lv, 2);
                return lv;
            }

            case 8: // Medium — Mechanic 2: Dedicated Strawberry Slice Tile Target (2x OPEN Strawberry Slices — NO preset tray covering them!)
            {
                var lv = MakeAuthoredLevel(8, "Màn 8 · Lát Dâu Chỉ Định", JamDifficultyTag.Medium,
                    flavorCount: 4, dominoChance: 0.00f, mixChaos: 0.28f, rewardCoins: 65,
                    primaryGoals: new[] { JamOrderGoal.Baskets(4) },
                    stamps: new[]
                    {
                        new JamStampedTileDef(1, 1, JamFlavor.Strawberry),
                        new JamStampedTileDef(2, 1, JamFlavor.Strawberry)
                    });
                // Preset trays sit ADJACENT to the open Strawberry Slice tiles (never covering them!)
                lv.PresetTrays.Add((new Vector2Int(1, 2), new JamTrayData(JamFlavor.Strawberry, JamFlavor.Strawberry, JamFlavor.Strawberry)));
                lv.PresetTrays.Add((new Vector2Int(2, 2), new JamTrayData(JamFlavor.Orange, JamFlavor.Orange, JamFlavor.Kiwi)));
                lv.ScriptedOpeningQueue.Add(new JamSpawnPiece
                {
                    Shape = JamTrayShape.Single1x1,
                    Primary = new JamTrayData(JamFlavor.Strawberry, JamFlavor.Strawberry, JamFlavor.Strawberry)
                });
                lv.ScriptedOpeningQueue.Add(new JamSpawnPiece
                {
                    Shape = JamTrayShape.Single1x1,
                    Primary = new JamTrayData(JamFlavor.Strawberry, JamFlavor.Strawberry, JamFlavor.Strawberry)
                });
                lv.ScriptedOpeningQueue.Add(new JamSpawnPiece
                {
                    Shape = JamTrayShape.Single1x1,
                    Primary = new JamTrayData(JamFlavor.Orange, JamFlavor.Orange, JamFlavor.Kiwi)
                });
                return lv;
            }

            case 9: // Medium — Flavor Goals + 2 adjacent OPEN Kiwi Slices + 1 Crate
            {
                var lv = MakeAuthoredLevel(9, "Màn 9 · Lát Kiwi Quanh Hộp", JamDifficultyTag.Medium,
                    flavorCount: 4, dominoChance: 0.00f, mixChaos: 0.38f, rewardCoins: 70,
                    primaryGoals: new[] { JamOrderGoal.Jars(JamFlavor.Kiwi, 2), JamOrderGoal.Jars(JamFlavor.Blueberry, 2) },
                    crates: new[] { new Vector2Int(0, 1) },
                    stamps: new[]
                    {
                        new JamStampedTileDef(2, 1, JamFlavor.Kiwi),
                        new JamStampedTileDef(2, 2, JamFlavor.Kiwi)
                    });
                lv.PresetTrays.Add((new Vector2Int(1, 2), new JamTrayData(JamFlavor.Kiwi, JamFlavor.Kiwi, JamFlavor.Kiwi)));
                lv.PresetTrays.Add((new Vector2Int(1, 1), new JamTrayData(JamFlavor.Blueberry, JamFlavor.Blueberry, JamFlavor.Kiwi)));
                lv.ScriptedOpeningQueue.Add(new JamSpawnPiece
                {
                    Shape = JamTrayShape.Single1x1,
                    Primary = new JamTrayData(JamFlavor.Kiwi, JamFlavor.Kiwi, JamFlavor.Kiwi)
                });
                lv.ScriptedOpeningQueue.Add(new JamSpawnPiece
                {
                    Shape = JamTrayShape.Single1x1,
                    Primary = new JamTrayData(JamFlavor.Blueberry, JamFlavor.Blueberry, JamFlavor.Kiwi)
                });
                return lv;
            }

            case 10: // Hard Milestone — Mechanic 3: Vertical Domino (2x1) + 5th Flavor (Grape) + 3 adjacent OPEN Grape Slices + 2 Diagonal Crates
            {
                var lv = MakeAuthoredLevel(10, "Màn 10 · Khay Đôi Dọc & Hương Nho", JamDifficultyTag.Hard,
                    flavorCount: 5, dominoChance: 0.20f, mixChaos: 0.50f, rewardCoins: 100,
                    primaryGoals: new[] { JamOrderGoal.Jars(JamFlavor.Strawberry, 2), JamOrderGoal.Jars(JamFlavor.Grape, 3) },
                    crates: new[] { new Vector2Int(1, 1), new Vector2Int(2, 2) },
                    stamps: new[]
                    {
                        new JamStampedTileDef(2, 1, JamFlavor.Grape),
                        new JamStampedTileDef(3, 1, JamFlavor.Grape),
                        new JamStampedTileDef(3, 2, JamFlavor.Grape)
                    });
                lv.PresetTrays.Add((new Vector2Int(1, 2), new JamTrayData(JamFlavor.Grape, JamFlavor.Grape, JamFlavor.Grape)));
                lv.PresetTrays.Add((new Vector2Int(0, 2), new JamTrayData(JamFlavor.Strawberry, JamFlavor.Strawberry, JamFlavor.Grape)));
                lv.ScriptedOpeningQueue.Add(new JamSpawnPiece
                {
                    Shape = JamTrayShape.Single1x1,
                    Primary = new JamTrayData(JamFlavor.Grape, JamFlavor.Grape, JamFlavor.Grape)
                });
                lv.ScriptedOpeningQueue.Add(new JamSpawnPiece
                {
                    Shape = JamTrayShape.DominoV2x1,
                    Primary = new JamTrayData(JamFlavor.Strawberry, JamFlavor.Strawberry, JamFlavor.Orange),
                    Secondary = new JamTrayData(JamFlavor.Grape, JamFlavor.Grape, JamFlavor.Strawberry)
                });
                return lv;
            }

            case 11: // Breather — Basket + 2 adjacent OPEN Orange Slices + 1 Crate
            {
                var lv = MakeAuthoredLevel(11, "Màn 11 · Buổi Sáng Hương Cam", JamDifficultyTag.Breather,
                    flavorCount: 4, dominoChance: 0.10f, mixChaos: 0.20f, rewardCoins: 60,
                    primaryGoals: new[] { JamOrderGoal.Baskets(4) },
                    crates: new[] { new Vector2Int(0, 0) },
                    stamps: new[]
                    {
                        new JamStampedTileDef(2, 1, JamFlavor.Orange),
                        new JamStampedTileDef(2, 2, JamFlavor.Orange)
                    });
                lv.PresetTrays.Add((new Vector2Int(1, 1), new JamTrayData(JamFlavor.Orange, JamFlavor.Orange, JamFlavor.Orange)));
                lv.PresetTrays.Add((new Vector2Int(1, 2), new JamTrayData(JamFlavor.Orange, JamFlavor.Orange, JamFlavor.Strawberry)));
                return lv;
            }

            case 12: // Normal — Mechanic 4: Diagonal Covered Ribbon-Locked Trays (diagonal allowed!)
            {
                var lv = MakeAuthoredLevel(12, "Màn 12 · Khay Đậy Nắp Buộc Nơ", JamDifficultyTag.Normal,
                    flavorCount: 5, dominoChance: 0.14f, mixChaos: 0.28f, rewardCoins: 65,
                    primaryGoals: new[] { JamOrderGoal.Baskets(5) },
                    lockedTrays: new[]
                    {
                        (new Vector2Int(1, 1), new JamTrayData(JamFlavor.Strawberry, JamFlavor.Strawberry, JamFlavor.Strawberry)),
                        (new Vector2Int(2, 2), new JamTrayData(JamFlavor.Grape, JamFlavor.Grape, JamFlavor.Grape))
                    });
                // Unlocked starter tray at (1,2) touches BOTH diagonal ribbon locks — 1 quick pack unlocks both!
                lv.PresetTrays.Add((new Vector2Int(1, 2), new JamTrayData(JamFlavor.Orange, JamFlavor.Orange, JamFlavor.Orange)));
                lv.ScriptedOpeningQueue.Add(new JamSpawnPiece
                {
                    Shape = JamTrayShape.Single1x1,
                    Primary = new JamTrayData(JamFlavor.Orange, JamFlavor.Orange, JamFlavor.Orange)
                });
                lv.ScriptedOpeningQueue.Add(new JamSpawnPiece
                {
                    Shape = JamTrayShape.Single1x1,
                    Primary = new JamTrayData(JamFlavor.Strawberry, JamFlavor.Strawberry, JamFlavor.Grape)
                });
                return lv;
            }

            case 13: // Medium — Covered Ribbon Lock + 2 adjacent OPEN Strawberry Slices + 1 Crate
            {
                var lv = MakeAuthoredLevel(13, "Màn 13 · Mở Nắp Vào Lát Dâu", JamDifficultyTag.Medium,
                    flavorCount: 5, dominoChance: 0.16f, mixChaos: 0.38f, rewardCoins: 70,
                    primaryGoals: new[] { JamOrderGoal.Jars(JamFlavor.Strawberry, 2), JamOrderGoal.Jars(JamFlavor.Grape, 2) },
                    crates: new[] { new Vector2Int(0, 0) },
                    stamps: new[]
                    {
                        new JamStampedTileDef(2, 1, JamFlavor.Strawberry),
                        new JamStampedTileDef(3, 1, JamFlavor.Strawberry)
                    },
                    lockedTrays: new[]
                    {
                        (new Vector2Int(1, 1), new JamTrayData(JamFlavor.Strawberry, JamFlavor.Strawberry, JamFlavor.Strawberry))
                    });
                lv.PresetTrays.Add((new Vector2Int(2, 2), new JamTrayData(JamFlavor.Strawberry, JamFlavor.Strawberry, JamFlavor.Grape)));
                return lv;
            }

            case 14: // Medium — Basket + 3 adjacent OPEN Blueberry Slices + 2 Spaced Crates + 1 Ribbon Lock
            {
                var lv = MakeAuthoredLevel(14, "Màn 14 · Góc Quầy Việt Quất", JamDifficultyTag.Medium,
                    flavorCount: 5, dominoChance: 0.18f, mixChaos: 0.42f, rewardCoins: 75,
                    primaryGoals: new[] { JamOrderGoal.Baskets(5) },
                    crates: new[] { new Vector2Int(0, 0), new Vector2Int(3, 3) },
                    stamps: new[]
                    {
                        new JamStampedTileDef(2, 1, JamFlavor.Blueberry),
                        new JamStampedTileDef(3, 1, JamFlavor.Blueberry),
                        new JamStampedTileDef(2, 2, JamFlavor.Blueberry)
                    },
                    lockedTrays: new[]
                    {
                        (new Vector2Int(1, 1), new JamTrayData(JamFlavor.Blueberry, JamFlavor.Blueberry, JamFlavor.Blueberry))
                    });
                lv.PresetTrays.Add((new Vector2Int(1, 2), new JamTrayData(JamFlavor.Blueberry, JamFlavor.Blueberry, JamFlavor.Orange)));
                return lv;
            }

            case 15: // Hard (SPECIAL EXEMPTION!) — Horizontal Wall of 4 Gift Boxes + 1 Ribbon Lock + 3 Flavor Goals
            {
                var lv = MakeAuthoredLevel(15, "Màn 15 · Bức Tường Hộp Quà", JamDifficultyTag.Hard,
                    flavorCount: 5, dominoChance: 0.20f, mixChaos: 0.52f, rewardCoins: 100,
                    primaryGoals: new[] { JamOrderGoal.Jars(JamFlavor.Strawberry, 2), JamOrderGoal.Jars(JamFlavor.Kiwi, 2), JamOrderGoal.Jars(JamFlavor.Grape, 2) },
                    crates: new[] { new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1), new Vector2Int(3, 1) },
                    lockedTrays: new[]
                    {
                        (new Vector2Int(1, 2), new JamTrayData(JamFlavor.Kiwi, JamFlavor.Kiwi, JamFlavor.Kiwi))
                    });
                lv.PresetTrays.Add((new Vector2Int(2, 2), new JamTrayData(JamFlavor.Strawberry, JamFlavor.Strawberry, JamFlavor.Strawberry)));
                return lv;
            }

            case 16: // Breather — Basket Goal + 2 Diagonal Crates + 1 Ribbon Lock
            {
                var lv = MakeAuthoredLevel(16, "Màn 16 · Thư Thả Giữa Phiên", JamDifficultyTag.Breather,
                    flavorCount: 4, dominoChance: 0.10f, mixChaos: 0.20f, rewardCoins: 60,
                    primaryGoals: new[] { JamOrderGoal.Baskets(5) },
                    crates: new[] { new Vector2Int(0, 0), new Vector2Int(2, 2) },
                    lockedTrays: new[]
                    {
                        (new Vector2Int(1, 1), new JamTrayData(JamFlavor.Strawberry, JamFlavor.Strawberry, JamFlavor.Blueberry))
                    });
                PopulateStarterTrays(lv, 1);
                return lv;
            }

            case 17: // Normal — Flavor Goals + 3 adjacent OPEN Orange Slices + 2 Diagonal Crates + 1 Lock
            {
                var lv = MakeAuthoredLevel(17, "Màn 17 · Tam Giác Vườn Cam", JamDifficultyTag.Normal,
                    flavorCount: 5, dominoChance: 0.15f, mixChaos: 0.35f, rewardCoins: 65,
                    primaryGoals: new[] { JamOrderGoal.Jars(JamFlavor.Orange, 3), JamOrderGoal.Jars(JamFlavor.Grape, 2) },
                    crates: new[] { new Vector2Int(0, 0), new Vector2Int(1, 1) },
                    stamps: new[]
                    {
                        new JamStampedTileDef(2, 1, JamFlavor.Orange),
                        new JamStampedTileDef(3, 1, JamFlavor.Orange),
                        new JamStampedTileDef(3, 2, JamFlavor.Orange)
                    },
                    lockedTrays: new[]
                    {
                        (new Vector2Int(2, 2), new JamTrayData(JamFlavor.Orange, JamFlavor.Orange, JamFlavor.Orange))
                    });
                lv.PresetTrays.Add((new Vector2Int(1, 2), new JamTrayData(JamFlavor.Orange, JamFlavor.Orange, JamFlavor.Grape)));
                return lv;
            }

            case 18: // Medium — Basket + 3 adjacent OPEN Kiwi Slices (top row strip!) + 2 Diagonal Crates + 1 Lock
            {
                var lv = MakeAuthoredLevel(18, "Màn 18 · Hàng Chéo Lát Kiwi", JamDifficultyTag.Medium,
                    flavorCount: 5, dominoChance: 0.20f, mixChaos: 0.45f, rewardCoins: 70,
                    primaryGoals: new[] { JamOrderGoal.Baskets(6) },
                    crates: new[] { new Vector2Int(0, 0), new Vector2Int(3, 3) },
                    stamps: new[]
                    {
                        new JamStampedTileDef(1, 0, JamFlavor.Kiwi),
                        new JamStampedTileDef(2, 0, JamFlavor.Kiwi),
                        new JamStampedTileDef(3, 0, JamFlavor.Kiwi)
                    },
                    lockedTrays: new[]
                    {
                        (new Vector2Int(1, 2), new JamTrayData(JamFlavor.Kiwi, JamFlavor.Kiwi, JamFlavor.Kiwi))
                    });
                lv.PresetTrays.Add((new Vector2Int(2, 1), new JamTrayData(JamFlavor.Kiwi, JamFlavor.Kiwi, JamFlavor.Blueberry)));
                return lv;
            }

            case 19: // Hard — Flavor Goals + 3 adjacent OPEN Blueberry Slices + 2 Diagonal Crates + 2 Diagonal Locks
            {
                var lv = MakeAuthoredLevel(19, "Màn 19 · Ngã Tư Việt Quất", JamDifficultyTag.Hard,
                    flavorCount: 5, dominoChance: 0.22f, mixChaos: 0.55f, rewardCoins: 80,
                    primaryGoals: new[] { JamOrderGoal.Jars(JamFlavor.Strawberry, 3), JamOrderGoal.Jars(JamFlavor.Blueberry, 3) },
                    crates: new[] { new Vector2Int(0, 1), new Vector2Int(1, 2) },
                    stamps: new[]
                    {
                        new JamStampedTileDef(1, 3, JamFlavor.Blueberry),
                        new JamStampedTileDef(2, 3, JamFlavor.Blueberry),
                        new JamStampedTileDef(3, 3, JamFlavor.Blueberry)
                    },
                    lockedTrays: new[]
                    {
                        (new Vector2Int(2, 1), new JamTrayData(JamFlavor.Strawberry, JamFlavor.Strawberry, JamFlavor.Strawberry)),
                        (new Vector2Int(3, 2), new JamTrayData(JamFlavor.Blueberry, JamFlavor.Blueberry, JamFlavor.Blueberry))
                    });
                lv.PresetTrays.Add((new Vector2Int(1, 1), new JamTrayData(JamFlavor.Blueberry, JamFlavor.Blueberry, JamFlavor.Strawberry)));
                return lv;
            }

            case 20: // SuperHard! — Unlock 6th Flavor (Pineapple) + Central 2x2 Checkerboard (Diagonal Crates + Diagonal Locks) + 4 OPEN Pineapple Slices!
            {
                var lv = MakeAuthoredLevel(20, "Màn 20 · Đại Tiệc Mứt Dứa", JamDifficultyTag.SuperHard,
                    flavorCount: 6, dominoChance: 0.24f, mixChaos: 0.68f, rewardCoins: 120,
                    primaryGoals: new[] { JamOrderGoal.Jars(JamFlavor.Pineapple, 4), JamOrderGoal.Jars(JamFlavor.Strawberry, 2) },
                    crates: new[] { new Vector2Int(1, 1), new Vector2Int(2, 2) },
                    stamps: new[]
                    {
                        new JamStampedTileDef(0, 0, JamFlavor.Pineapple),
                        new JamStampedTileDef(1, 0, JamFlavor.Pineapple),
                        new JamStampedTileDef(2, 3, JamFlavor.Pineapple),
                        new JamStampedTileDef(3, 3, JamFlavor.Pineapple)
                    },
                    lockedTrays: new[]
                    {
                        (new Vector2Int(2, 1), new JamTrayData(JamFlavor.Pineapple, JamFlavor.Pineapple, JamFlavor.Pineapple)),
                        (new Vector2Int(1, 2), new JamTrayData(JamFlavor.Strawberry, JamFlavor.Strawberry, JamFlavor.Strawberry))
                    });
                lv.PresetTrays.Add((new Vector2Int(0, 2), new JamTrayData(JamFlavor.Pineapple, JamFlavor.Pineapple, JamFlavor.Strawberry)));
                return lv;
            }
        }

        // =====================================================================
        // Levels 21–50+: Sawtooth cycle (1–3 jars/tray; Crates & RibbonLocks capped <= 2 & spaced >= 1 cell; FruitSlices exempt & allowed adjacent!)
        // =====================================================================
        int posInCycle = (levelNumber - 1) % 5; // 0:Breather, 1:Normal, 2:Medium, 3:Hard, 4:Peak
        bool isBreather = posInCycle == 0;
        bool isSuperHard = (levelNumber % 10 == 0) || levelNumber == 45 || levelNumber >= 49;
        bool useBasketGoal = isBreather || posInCycle == 2 || levelNumber == 48;

        int fCount = isBreather ? 5 : 6;
        JamDifficultyTag dynTag = isSuperHard ? JamDifficultyTag.SuperHard
                                : posInCycle >= 3 ? JamDifficultyTag.Hard
                                : posInCycle == 2 ? JamDifficultyTag.Medium
                                : isBreather ? JamDifficultyTag.Breather
                                : JamDifficultyTag.Normal;

        JamOrderGoal[] dynGoals;
        if (useBasketGoal)
        {
            int bCnt = isBreather ? 5 + (levelNumber >= 31 ? 1 : 0) + (levelNumber >= 41 ? 1 : 0)
                                  : Mathf.Clamp(6 + (levelNumber - 20) / 5, 6, 11);
            dynGoals = new[] { JamOrderGoal.Baskets(bCnt) };
        }
        else
        {
            int gCnt = (levelNumber >= 40 && isSuperHard) ? 3 : 2;
            int packsPerGoal = (levelNumber >= 35 && posInCycle >= 3) ? 3 : 2;
            if (levelNumber == 50) packsPerGoal = 4;
            dynGoals = new JamOrderGoal[gCnt];
            for (int i = 0; i < gCnt; i++)
                dynGoals[i] = JamOrderGoal.Jars(AllSixFlavors[(levelNumber + i * 2) % fCount], packsPerGoal);
        }

        float dom = isBreather ? 0.14f : Mathf.Clamp(0.16f + (levelNumber - 20) * 0.006f + posInCycle * 0.02f, 0.14f, 0.38f);
        float chaos = isBreather ? 0.25f : Mathf.Clamp(0.36f + posInCycle * 0.08f + (levelNumber - 20) * 0.007f, 0.32f, 0.92f);
        int coins = isSuperHard ? 130 + (levelNumber == 50 ? 70 : 0) : (dynTag == JamDifficultyTag.Hard ? 90 : 70);

        // Crates & RibbonLocks stay strictly capped at <= 2 (and spaced >= 1 cell); FruitSlices are exempt and can reach 2..5 (adjacent clusters)!
        int cCount = isBreather ? 1 : 2;
        int rCount = isBreather ? 1 : (posInCycle >= 3 ? 2 : 1);
        int sCount = isBreather ? 2 : Mathf.Clamp(2 + posInCycle / 2 + (isSuperHard && levelNumber >= 30 ? 1 : 0), 2, 5);

        // Pick ONE signature Fruit Slice flavor per level (aligned with primary FlavorJars goal when present!)
        JamFlavor levelSliceFlavor = !useBasketGoal && dynGoals.Length > 0 && dynGoals[0].Flavor != JamFlavor.None
            ? dynGoals[0].Flavor
            : AllSixFlavors[levelNumber % fCount];

        // Diagonal-friendly order of all 16 unique cells so Crates & RibbonLocks naturally form crisp diagonal / checkerboard pairs!
        Vector2Int[] boardOrder =
        {
            new Vector2Int(1, 1), new Vector2Int(2, 2), new Vector2Int(2, 1), new Vector2Int(1, 2),
            new Vector2Int(0, 0), new Vector2Int(3, 3), new Vector2Int(3, 0), new Vector2Int(0, 3),
            new Vector2Int(0, 1), new Vector2Int(3, 2), new Vector2Int(3, 1), new Vector2Int(0, 2),
            new Vector2Int(1, 0), new Vector2Int(2, 3), new Vector2Int(2, 0), new Vector2Int(1, 3)
        };

        var usedCells = new HashSet<Vector2Int>();
        var cList = new List<Vector2Int>();
        var stList = new List<JamStampedTileDef>();
        var lkList = new List<(Vector2Int, JamTrayData)>();
        var lkCells = new List<Vector2Int>();

        int startCursor = (levelNumber * 3) % boardOrder.Length;

        bool TryPickSpacedCell(List<Vector2Int> sameGroup, out Vector2Int picked)
        {
            for (int step = 0; step < boardOrder.Length; step++)
            {
                Vector2Int cand = boardOrder[(startCursor + step) % boardOrder.Length];
                if (usedCells.Contains(cand)) continue;
                bool spacedOk = true;
                if (sameGroup != null)
                {
                    foreach (var other in sameGroup)
                        if (!IsNotOrthogonallyAdjacent(cand, other)) { spacedOk = false; break; }
                }
                if (!spacedOk) continue;
                usedCells.Add(cand);
                picked = cand;
                startCursor = (startCursor + step + 1) % boardOrder.Length;
                return true;
            }
            picked = default;
            return false;
        }

        for (int i = 0; i < cCount; i++)
        {
            if (TryPickSpacedCell(cList, out Vector2Int cCell)) cList.Add(cCell);
        }
        for (int i = 0; i < rCount; i++)
        {
            if (TryPickSpacedCell(lkCells, out Vector2Int rCell))
            {
                lkCells.Add(rCell);
                JamFlavor fA = i == 0 ? levelSliceFlavor : AllSixFlavors[(levelNumber + i) % fCount];
                JamFlavor fB = AllSixFlavors[(Array.IndexOf(AllSixFlavors, fA) + 1) % fCount];
                lkList.Add((rCell, new JamTrayData(fA, fA, fB)));
            }
        }

        // Fruit Slices can sit adjacent in a clean contiguous patch (BFS growth from an open seed cell)
        Vector2Int[] dirs = { new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(-1, 0), new Vector2Int(0, -1) };
        if (TryPickSpacedCell(null, out Vector2Int seedSlice))
        {
            stList.Add(new JamStampedTileDef(seedSlice.x, seedSlice.y, levelSliceFlavor));
            var frontier = new Queue<Vector2Int>();
            frontier.Enqueue(seedSlice);
            while (stList.Count < sCount && frontier.Count > 0)
            {
                Vector2Int cur = frontier.Dequeue();
                for (int d = 0; d < dirs.Length && stList.Count < sCount; d++)
                {
                    Vector2Int nb = new Vector2Int(cur.x + dirs[(d + levelNumber) % 4].x, cur.y + dirs[(d + levelNumber) % 4].y);
                    if (nb.x < 0 || nb.x >= 4 || nb.y < 0 || nb.y >= 4) continue;
                    if (usedCells.Contains(nb)) continue;
                    usedCells.Add(nb);
                    stList.Add(new JamStampedTileDef(nb.x, nb.y, levelSliceFlavor));
                    frontier.Enqueue(nb);
                }
            }
        }
        while (stList.Count < sCount && TryPickSpacedCell(null, out Vector2Int extraSlice))
        {
            stList.Add(new JamStampedTileDef(extraSlice.x, extraSlice.y, levelSliceFlavor));
        }

        var nextDef = MakeAuthoredLevel(levelNumber, $"Màn {levelNumber} · Quầy Mứt Thủ Công", dynTag,
            fCount, dom, chaos, coins, dynGoals, cList.ToArray(), stList.ToArray(), lkList.ToArray());

        PopulateStarterTrays(nextDef, 1);
        return nextDef;
    }

    // Attempts to merge/swap shared flavors between Tray A and Tray B if doing so strictly increases total purity score.
    public static bool TryConsolidatePair(
        JamTrayData trayA, Vector2Int cellA,
        JamTrayData trayB, Vector2Int cellB,
        out JamTrayData nextA, out JamTrayData nextB,
        List<JamHopMove> outMoves)
    {
        nextA = null;
        nextB = null;
        if (trayA == null || trayB == null || trayA.IsEmpty || trayB.IsEmpty) return false;
        if (!trayA.HasSharedFlavorWith(trayB)) return false;

        int beforeScore = trayA.PurityScore() + trayB.PurityScore();

        // Pool all jars from A and B with source tracking so we can animate exact hops!
        var pool = new List<(JamFlavor flavor, Vector2Int cell, int slot)>(12);
        for (int i = 0; i < JamTrayData.Capacity; i++)
            if (trayA.Slots[i] != JamFlavor.None) pool.Add((trayA.Slots[i], cellA, i));
        for (int i = 0; i < JamTrayData.Capacity; i++)
            if (trayB.Slots[i] != JamFlavor.None) pool.Add((trayB.Slots[i], cellB, i));

        int[] counts = new int[6];
        int[] inA = new int[6];
        foreach (var item in pool)
        {
            int f = (int)item.flavor;
            counts[f]++;
            if (item.cell == cellA) inA[f]++;
        }

        List<int> flavors = new List<int>(6);
        for (int c = 0; c < 6; c++)
            if (counts[c] > 0) flavors.Add(c);

        // Sort largest group first; break ties by whichever already has more jars in trayA (minimizes unnecessary swaps)
        flavors.Sort((x, y) =>
        {
            int cmp = counts[y].CompareTo(counts[x]);
            return cmp != 0 ? cmp : inA[y].CompareTo(inA[x]);
        });

        // Greedily assign each flavor group to whichever tray has room and maximizes purity
        var listA = new List<(JamFlavor flavor, Vector2Int cell, int slot)>(6);
        var listB = new List<(JamFlavor flavor, Vector2Int cell, int slot)>(6);

        bool aIsFuller = trayA.Count >= trayB.Count;

        foreach (int f in flavors)
        {
            JamFlavor jf = (JamFlavor)f;
            var group = new List<(JamFlavor flavor, Vector2Int cell, int slot)>();
            // Prefer keeping jars already in target tray first
            foreach (var p in pool) if (p.flavor == jf) group.Add(p);

            int roomA = JamTrayData.Capacity - listA.Count;
            int roomB = JamTrayData.Capacity - listB.Count;

            // Prefer putting whole group into a single tray if it fits!
            bool preferA;
            if (group.Count <= roomA && group.Count > roomB) preferA = true;
            else if (group.Count <= roomB && group.Count > roomA) preferA = false;
            else if (inA[f] != counts[f] - inA[f]) preferA = inA[f] > (counts[f] - inA[f]);
            else preferA = aIsFuller ? roomA >= roomB : roomA > roomB;

            if (preferA)
            {
                group.Sort((u, v) => (v.cell == cellA ? 1 : 0).CompareTo(u.cell == cellA ? 1 : 0));
                foreach (var item in group)
                {
                    if (listA.Count < JamTrayData.Capacity) listA.Add(item);
                    else listB.Add(item);
                }
            }
            else
            {
                group.Sort((u, v) => (v.cell == cellB ? 1 : 0).CompareTo(u.cell == cellB ? 1 : 0));
                foreach (var item in group)
                {
                    if (listB.Count < JamTrayData.Capacity) listB.Add(item);
                    else listA.Add(item);
                }
            }
        }

        var candA = new JamTrayData();
        for (int i = 0; i < listA.Count; i++) candA.Slots[i] = listA[i].flavor;
        var candB = new JamTrayData();
        for (int i = 0; i < listB.Count; i++) candB.Slots[i] = listB[i].flavor;

        int afterScore = candA.PurityScore() + candB.PurityScore();
        if (afterScore <= beforeScore) return false;

        nextA = candA;
        nextB = candB;

        if (outMoves != null)
        {
            for (int i = 0; i < listA.Count; i++)
            {
                if (listA[i].cell != cellA)
                {
                    outMoves.Add(new JamHopMove
                    {
                        FromCell = listA[i].cell,
                        FromSlot = listA[i].slot,
                        ToCell = cellA,
                        ToSlot = i,
                        Flavor = listA[i].flavor
                    });
                }
            }
            for (int i = 0; i < listB.Count; i++)
            {
                if (listB[i].cell != cellB)
                {
                    outMoves.Add(new JamHopMove
                    {
                        FromCell = listB[i].cell,
                        FromSlot = listB[i].slot,
                        ToCell = cellB,
                        ToSlot = i,
                        Flavor = listB[i].flavor
                    });
                }
            }
        }
        return true;
    }
}
