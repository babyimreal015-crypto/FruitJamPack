using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class JamPackGameplayController : MonoBehaviour
{
    public const string SceneName = "JamPackGameplay";
    public const string CoinsPrefKey = "FruitJam_Coins";
    public const string LevelPrefKey = "FruitJam_CurrentLevel";
    public const string BoosterRerollPrefKey = "FruitJam_Booster_Reroll";
    public const string BoosterClearPrefKey = "FruitJam_Booster_Clear";
    public const string BoosterMagnetPrefKey = "FruitJam_Booster_Magnet";
    public const int DefaultBoosterStartCount = 2;

    private const int GridSize = 4;
    private const int ShelfCount = 3;

    public static JamPackGameplayController Instance { get; private set; }
    public static bool IsRoundOver => Instance != null && (Instance.isLevelWon || Instance.isLevelLost);

    public static void CancelActiveInteraction()
    {
        if (Instance != null) Instance.CancelDragInternal();
    }

    [Header("3 Visual Prefabs (Edit directly in Unity with your mouse!)")]
    [SerializeField] private JamPackTrayView jamTrayPrefab;
    [SerializeField] private JamPackBoardView tableBoardPrefab;
    [SerializeField] private JamPackShelfView queueShelfPrefab;

    [Header("Optional Pre-Assigned Sprites (Auto-loads from Resources/JamPack if null)")]
    [SerializeField] private Sprite marketBackgroundSprite;
    [SerializeField] private Sprite packingTableSprite;
    [SerializeField] private Sprite queueShelfSprite;
    [SerializeField] private Sprite jamTraySprite;
    [SerializeField] private Sprite picnicBasketOpenSprite;
    [SerializeField] private Sprite picnicBasketClosedSprite;
    [SerializeField] private Sprite crateBlockerSprite;
    [Tooltip("Fallback base sprite for Fruit Slice Tile if individual fruit slice sprites are unassigned.")]
    [SerializeField] private Sprite flavorStampTileSprite;
    [Tooltip("Sprite for Covered Lid + Ribbon Lock over locked trays (Lv 12+). Leaves white band when unassigned!")]
    [SerializeField] private Sprite ribbonLockOverlaySprite;
    [SerializeField] [Range(0.5f, 1.5f)] private float crateBlockerScale = 0.96f;
    [SerializeField] private float crateBlockerOffsetY = 0f;
    [SerializeField] [Range(0.6f, 1.4f)] private float stampTileScale = 1.04f;
    [SerializeField] [Range(0.5f, 1.4f)] private float ribbonLockScale = 1.02f;
    [SerializeField] private TMP_FontAsset mainFont;

    [Header("6 Fruit Slice Floor Tile Sprites (Ô Lát Hoa Quả — Mechanic 3, Lv 8+)")]
    [SerializeField] private Sprite fruitSliceStrawberry;
    [SerializeField] private Sprite fruitSliceOrange;
    [SerializeField] private Sprite fruitSliceKiwi;
    [SerializeField] private Sprite fruitSliceBlueberry;
    [SerializeField] private Sprite fruitSliceGrape;
    [SerializeField] private Sprite fruitSlicePineapple;

    [Header("Fruit Slice Tray Tint (Đổi màu khay khi đặt lên ô Lát Hoa Quả)")]
    [SerializeField] private Color trayTintStrawberry = new Color32(255, 134, 146, 255);
    [SerializeField] private Color trayTintOrange     = new Color32(255, 182, 92, 255);
    [SerializeField] private Color trayTintKiwi       = new Color32(160, 232, 110, 255);
    [SerializeField] private Color trayTintBlueberry  = new Color32(130, 174, 255, 255);
    [SerializeField] private Color trayTintGrape      = new Color32(204, 138, 255, 255);
    [SerializeField] private Color trayTintPineapple  = new Color32(255, 230, 96, 255);

    [Header("Customer Order Targets (Chỉnh tay trực tiếp từng màn trong CustomerOrderCard -> LevelTargets)")]
    [SerializeField] private Vector2 orderGoalsCenterOffset = new Vector2(104f, -2f);
    [SerializeField, Range(80f, 240f)] private float orderGoalSpacing = 152f;

    [Header("Goal Completed Checkmark (Dấu tick xanh thay chữ OK khi xong mục tiêu)")]
    [Tooltip("Kéo ảnh dấu tick từ Project vào đây (mặc định tự nhận bgquest1 1_2 nếu đang trống trong Editor).")]
    [SerializeField] private Sprite goalCompleteCheckmarkSprite;
    [Tooltip("Kích thước dấu tick: X = Chiều Rộng (Width), Y = Chiều Cao (Height).")]
    [SerializeField] private Vector2 goalCheckmarkSize = new Vector2(56f, 56f);
    [Tooltip("Dịch vị trí dấu tick so với vị trí số Count: X = trái/phải, Y = lên/xuống.")]
    [SerializeField] private Vector2 goalCheckmarkOffset = Vector2.zero;
    [Tooltip("Bật để giữ đúng tỉ lệ ảnh gốc (đồng bộ trực tiếp với Preserve Aspect của Goal_DoneTick trong SpriteCatalog_Hierarchy).")]
    [SerializeField] private bool goalCheckmarkPreserveAspect = true;

    [Header("6 Jar Sprites (Drag your own sprites from Assets/Image here!)")]
    [SerializeField] private Sprite jarStrawberry;
    [SerializeField] private Sprite jarOrange;
    [SerializeField] private Sprite jarKiwi;
    [SerializeField] private Sprite jarBlueberry;
    [SerializeField] private Sprite jarGrape;
    [SerializeField] private Sprite jarPineapple;

    [Header("6 Cloth Cap Sprites (Drag your own sprites from Assets/Image here!)")]
    [SerializeField] private Sprite capStrawberry;
    [SerializeField] private Sprite capOrange;
    [SerializeField] private Sprite capKiwi;
    [SerializeField] private Sprite capBlueberry;
    [SerializeField] private Sprite capGrape;
    [SerializeField] private Sprite capPineapple;

    [Header("3/4 Table Calibration (Measured from PackingTable4x4.png 504x472)")]
    [SerializeField] private float gridTopNormFromTop = 0.114f;    // 54 / 472
    [SerializeField] private float gridBottomNormFromTop = 0.610f; // 288 / 472
    [SerializeField] private float topRowLeftNormX = 0.171f;       // 86 / 504
    [SerializeField] private float topRowRightNormX = 0.831f;      // 419 / 504
    [SerializeField] private float botRowLeftNormX = 0.133f;       // 67 / 504
    [SerializeField] private float botRowRightNormX = 0.871f;      // 439 / 504

    [Header("Queue Shelf Calibration (Measured from QueueShelf3Slot.png 569x195)")]
    [SerializeField] private float shelfSlotCenterNormY = 0.20f;   // Above center so trays sit in top cream recesses
    [SerializeField] private float shelfSlotSpacingNormX = 0.258f; // Left=-0.258, Mid=0, Right=+0.258

    [Header("Vertical Domino Shelf Tuning (Khay Đôi Dọc 2x1 — từ Level 10+)")]
    [Tooltip("Tỉ lệ kích thước mỗi khay trong khay đôi dọc trên kệ (0.92 = đúng kích thước 1 khay bình thường).")]
    [SerializeField, Range(0.55f, 1.10f)] private float shelfDominoScale = 0.92f;
    [Tooltip("Khoảng cách dọc giữa 2 khay của khay đôi dọc (0.96 = xếp sát dọc gọn gàng).")]
    [SerializeField, Range(0.65f, 1.15f)] private float shelfDominoVerticalSpacing = 0.96f;
    [Tooltip("Dịch vị trí Y của khay đôi dọc trên kệ (dương = đẩy lên trên cho khỏi đè nút Booster).")]
    [SerializeField, Range(-80f, 120f)] private float shelfDominoOffsetY = 26f;

    [Header("Shelf Refill & Intro Animation")]
    [SerializeField, Range(0.15f, 1.5f)] private float shelfSlideDuration = 0.50f;
    [SerializeField, Range(0.02f, 0.5f)] private float shelfSlideStagger = 0.15f;
    [SerializeField, Range(300f, 1800f)] private float shelfSlideStartOffsetX = 1150f;
    [SerializeField, Range(0f, 2.5f)] private float shelfSlideOvershoot = 1.15f;
    [SerializeField, Range(0.1f, 1.0f)] private float boardIntroPopDuration = 0.28f;
    [SerializeField, Range(0f, 0.25f)] private float boardIntroStagger = 0.055f;
    [SerializeField, Range(0f, 150f)] private float boardIntroDropY = 36f;

    [Header("Jar Hop & Tray Bounce Tuning")]
    [SerializeField, Range(0.08f, 0.8f)] private float jarHopDuration = 0.21f;
    [SerializeField, Range(0f, 0.15f)] private float jarHopStagger = 0.038f;
    [SerializeField, Range(0f, 200f)] private float jarHopArcHeight = 72f;
    [SerializeField, Range(1.0f, 1.35f)] private float trayTransferBounceScale = 1.07f;
    [SerializeField, Range(0.04f, 0.4f)] private float trayTransferBounceDuration = 0.11f;
    [SerializeField, Range(0f, 0.3f)] private float jarHopPostDelay = 0.06f;

    [Header("Picnic Basket Pack Tuning")]
    [SerializeField, Range(-100f, 150f)] private float basketPackOffsetY = 45f;
    [SerializeField, Range(0.5f, 1.8f)] private float basketPackScale = 1.05f;

    [Header("Booster Settings")]
    [SerializeField] private Color boosterEmptyDimTint = new Color(0.45f, 0.45f, 0.48f, 1f);
    private readonly Dictionary<Graphic, Color> boosterBaseColors = new Dictionary<Graphic, Color>();

    private int activePackingCount;

    private readonly Dictionary<JamFlavor, Sprite> jarSprites = new Dictionary<JamFlavor, Sprite>();
    private readonly Dictionary<JamFlavor, Sprite> capSprites = new Dictionary<JamFlavor, Sprite>();
    private Sprite[] customerSprites;
    private Sprite coinAppleSprite, levelFrameSprite, settingsGearSprite, boosterFrameSprite;
    private Sprite boosterRerollSprite, boosterClearSprite, boosterMagnetSprite;
    private Sprite whitePixelSprite;

    // Scene UI Hierarchy (Serialized so you can edit them directly in Edit Mode!)
    [Header("Scene UI References (Auto-populated by FruitJam/Bake JamPack UI Into Scene)")]
    [SerializeField] private Canvas rootCanvas;
    [SerializeField] private RectTransform safeRoot;
    [SerializeField] private RectTransform tableRect;
    [SerializeField] private RectTransform shelfContainerRect;
    [SerializeField] private RectTransform shelfCrateRect;
    [SerializeField] private RectTransform fxLayerRect;
    [SerializeField] private RectTransform[] shelfSlotRoots = new RectTransform[ShelfCount];

    // HUD & Modals
    [Header("HUD & Modal References")]
    [SerializeField] private TMP_Text coinText;
    [SerializeField] private TMP_Text levelTitleText;
    [SerializeField] private TMP_Text orderProgressText;
    [SerializeField] private Image orderFillBar;
    [SerializeField] private Image customerAvatarImage;
    [SerializeField] private RectTransform orderBasketTargetRect;
    [SerializeField] private Button homeButton;
    [SerializeField] private Button replayButton;
    [SerializeField] private Button rerollButton;
    [SerializeField] private Button clearButton;
    [SerializeField] private Button magnetButton;
    [SerializeField] private TMP_Text rerollBadgeText;
    [SerializeField] private TMP_Text clearBadgeText;
    [SerializeField] private TMP_Text magnetBadgeText;
    [SerializeField] private GameObject winModalObj;
    [SerializeField] private TMP_Text winRewardText;
    [SerializeField] private TMP_Text winSubtitleText;
    [SerializeField] private Button winNextLevelBtn;
    [SerializeField] private Button winBonusHarvestBtn;
    [SerializeField] private GameObject loseModalObj;
    [SerializeField] private Button loseReviveBtn;
    [SerializeField] private Button loseRetryBtn;

    // Runtime-only dynamic layers
    private JamPackBoardView activeBoardView;
    private JamPackShelfView activeShelfView;
    private FruitJam.JamPack.JamPackMascotAnimator cachedMascotAnimator;
    private FruitJamSettingsController gameplaySettingsController;
    private JamPackWinModalAnimator winModalAnimator;
    private JamPackLoseModalAnimator loseModalAnimator;
    private const int PlayOnCoinCost = 20;
    private RectTransform boardItemsRoot;
    private RectTransform dragProxyRoot;
    private JamPackTrayView dragPrimaryView, dragSecondaryView;

    // Booster Free Uses (Shuffle, Broom, Swap Tray)
    private int freeRerolls = 2, freeClears = 2, freeMagnets = 2;
    private bool isClearTargetMode;
    private bool isSwapTargetMode;
    private Vector2Int? swapFirstCell;
    private Vector2Int? swapVisualCell;
    private Vector2 swapVisualBasePos;
    private Vector3 swapVisualBaseScale;

    // Board State (4x4)
    private readonly JamTrayData[,] boardData = new JamTrayData[GridSize, GridSize];
    private readonly int[,] crateHp = new int[GridSize, GridSize];
    private readonly JamFlavor[,] stampedTileFlavors = new JamFlavor[GridSize, GridSize];
    private readonly bool[,] ribbonLockedCells = new bool[GridSize, GridSize];
    private readonly bool[,] unlockingRibbonCells = new bool[GridSize, GridSize];
    private readonly bool[,] packingCells = new bool[GridSize, GridSize];
    private readonly JamPackTrayView[,] boardViews = new JamPackTrayView[GridSize, GridSize];
    private readonly Image[,] crateViews = new Image[GridSize, GridSize];
    private readonly Image[,] stampBaseViews = new Image[GridSize, GridSize];
    private readonly Image[,] stampEmblemViews = new Image[GridSize, GridSize];
    private readonly Image[,] ribbonLockViews = new Image[GridSize, GridSize];
    private readonly Image[,] highlightTiles = new Image[GridSize, GridSize];

    // Per-level Manual Target Containers under CustomerOrderCard/LevelTargets (LevelTarget_1..20+)
    // Code NEVER overwrites Icon sprite, size, position, or text color — ONLY toggles active level & updates countdown text!
    public const string LevelTargetsRootName = "LevelTargets";
    private RectTransform levelTargetsRootRect;
    private readonly List<int> activeGoalRemaining = new List<int>(4);

    // Queue Shelf State (3 slots)
    private readonly JamSpawnPiece[] shelfPieces = new JamSpawnPiece[ShelfCount];
    private readonly JamPackTrayView[] shelfPrimaryViews = new JamPackTrayView[ShelfCount];
    private readonly JamPackTrayView[] shelfSecondaryViews = new JamPackTrayView[ShelfCount];

    private JamPackLevelDef currentLevel;
    private int currentLevelNum = 1;
    private int packedBasketsCount = 0;
    private int coins = 100;
    private bool isResolving;
    private bool isShelfRefilling;
    private Vector2Int? queuedResolveCell;
    private bool isLevelWon;
    private bool isLevelLost;
    private int selectedShelfIndex = -1;
    private int draggingShelfIndex = -1;
    private Vector2Int? hoveredDropCell;
    private System.Random rng;

    // Optional Tutorial Mode hooks (used ONLY by JamPackTutorial.unity; null/false in normal JamPackGameplay.unity)
    private JamPackLevelDef tutorialCustomLevel;
    private string tutorialHeaderOverride;
    private Func<Vector2Int, bool> tutorialCellFilter;
    private Action<Vector2Int> tutorialOnPiecePlaced;
    private Action tutorialOnNextLevelOverride;
    private bool tutorialLockBoosters;

    private void Awake()
    {
        Instance = this;
        EnsureWhiteSprite();
        LoadAssets();
        BuildSceneUiIfNeeded();
        EnsureBoosterReferencesWired();
        gameplaySettingsController = GetComponentInChildren<FruitJamSettingsController>(true);
        if (winModalObj != null) winModalAnimator = winModalObj.GetComponent<JamPackWinModalAnimator>();
        if (loseModalObj != null) loseModalAnimator = loseModalObj.GetComponent<JamPackLoseModalAnimator>();
        BindUiButtons();
        EnsureRuntimeBoardAndShelfItems();
        cachedMascotAnimator = GetComponentInChildren<FruitJam.JamPack.JamPackMascotAnimator>(true);
    }

    private void EnsureBoosterReferencesWired()
    {
        if (safeRoot == null) return;
        Transform bar = safeRoot.Find("BottomBoosterBar");
        if (bar == null) return;

        AutoWireBoosterSlot(bar, "BoosterReroll", ref rerollButton, ref rerollBadgeText);
        AutoWireBoosterSlot(bar, "BoosterClearCell", ref clearButton, ref clearBadgeText);
        AutoWireBoosterSlot(bar, "BoosterSwapTray", ref magnetButton, ref magnetBadgeText);
        AutoWireBoosterSlot(bar, "BoosterMagnetPack", ref magnetButton, ref magnetBadgeText);
    }

    private static void AutoWireBoosterSlot(Transform bar, string childName, ref Button btnField, ref TMP_Text badgeField)
    {
        Transform tr = bar.Find(childName);
        if (tr == null) return;
        if (btnField == null) btnField = tr.GetComponent<Button>();

        // Ensure Booster button Image has Raycast Target ON so clicks/taps are never ignored!
        Image bgImg = tr.GetComponent<Image>();
        if (bgImg != null)
        {
            bgImg.raycastTarget = true;
            if (btnField != null && btnField.targetGraphic == null)
                btnField.targetGraphic = bgImg;
        }
        if (btnField != null && btnField.targetGraphic != null)
            btnField.targetGraphic.raycastTarget = true;

        if (badgeField == null)
        {
            foreach (Transform sub in tr)
            {
                if (sub.name.IndexOf("Badge", StringComparison.OrdinalIgnoreCase) >= 0
                    || sub.name.IndexOf("Count", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    badgeField = sub.GetComponentInChildren<TMP_Text>(true);
                    if (badgeField != null) break;
                }
            }
            if (badgeField == null)
                badgeField = tr.GetComponentInChildren<TMP_Text>(true);
        }
    }

    public JamPackLevelDef CurrentLevel => currentLevel;
    public int CurrentLevelNumber => currentLevelNum;
    public int CurrentCoins => coins;
    public int FreeRerollsCount => freeRerolls;
    public int FreeClearsCount => freeClears;
    public int FreeMagnetsCount => freeMagnets;
    public int PackedBasketsCount => packedBasketsCount;
    public bool IsDraggingFromShelf => draggingShelfIndex >= 0;
    public bool IsBusyOrIntro => isResolving || isShelfRefilling || isLevelWon || isLevelLost;
    public RectTransform SafeRootRect => safeRoot;
    public RectTransform TableRect => tableRect;
    public RectTransform ShelfContainerRect => shelfContainerRect;
    public RectTransform FxLayerRect => fxLayerRect;

    public void ConfigureTutorialMode(
        JamPackLevelDef customLevel,
        string headerTitleOverride,
        bool lockBoosters,
        Func<Vector2Int, bool> allowedCellFilter,
        Action<Vector2Int> onPiecePlaced,
        Action onNextLevelOverride)
    {
        tutorialCustomLevel = customLevel;
        tutorialHeaderOverride = headerTitleOverride;
        tutorialLockBoosters = lockBoosters;
        tutorialCellFilter = allowedCellFilter;
        tutorialOnPiecePlaced = onPiecePlaced;
        tutorialOnNextLevelOverride = onNextLevelOverride;
    }

    public void SetTutorialCellFilter(Func<Vector2Int, bool> allowedCellFilter) => tutorialCellFilter = allowedCellFilter;
    public void SetTutorialLockBoosters(bool locked) => tutorialLockBoosters = locked;

    public bool HasTrayAtCell(int col, int row) =>
        col >= 0 && col < GridSize && row >= 0 && row < GridSize && boardData[col, row] != null;

    public bool TryGetFirstAvailableShelfSlotWorldPos(out int slotIndex, out Vector3 worldPos)
    {
        slotIndex = -1;
        worldPos = Vector3.zero;
        if (shelfSlotRoots == null) return false;
        for (int i = 0; i < ShelfCount && i < shelfSlotRoots.Length; i++)
        {
            if (shelfPieces[i] != null && shelfSlotRoots[i] != null)
            {
                slotIndex = i;
                worldPos = shelfSlotRoots[i].position;
                return true;
            }
        }
        return false;
    }

    public bool TryGetBoardCellWorldPos(Vector2Int cell, out Vector3 worldPos)
    {
        worldPos = Vector3.zero;
        if (!InBounds(cell)) return false;
        if (activeBoardView == null)
            activeBoardView = GetComponentInChildren<JamPackBoardView>(true);
        if (activeBoardView != null)
        {
            RectTransform cellRt = activeBoardView.GetCell(cell.x, cell.y);
            if (cellRt != null)
            {
                worldPos = cellRt.position;
                return true;
            }
            if (tableRect == null)
                tableRect = activeBoardView.transform as RectTransform;
        }
        if (tableRect == null) return false;
        Vector2 local = GetCellLocalPosInTable(cell.x, cell.y);
        worldPos = tableRect.TransformPoint(new Vector3(local.x, local.y, 0f));
        return true;
    }

    public void SetTileTutorialPulse(Vector2Int cell, Color pulseColor)
    {
        if (draggingShelfIndex >= 0 || !InBounds(cell) || highlightTiles[cell.x, cell.y] == null) return;
        for (int r = 0; r < GridSize; r++)
        {
            for (int c = 0; c < GridSize; c++)
            {
                if (highlightTiles[c, r] != null)
                    highlightTiles[c, r].color = (c == cell.x && r == cell.y) ? pulseColor : new Color(1f, 1f, 1f, 0f);
            }
        }
    }

    public void ClearTutorialPulse()
    {
        if (draggingShelfIndex >= 0) return;
        ClearHighlights();
    }

    private void Start()
    {
        FruitJamBuildConfigData cfg = FruitJamBuildConfig.Current;
        coins = PlayerPrefs.GetInt(CoinsPrefKey, cfg.startCoins);
        LoadBoosterInventory();
        if (tutorialCustomLevel != null)
        {
            StartCustomTutorialLevel(tutorialCustomLevel);
            return;
        }
        currentLevelNum = Mathf.Max(1, PlayerPrefs.GetInt(LevelPrefKey, 1));
        StartLevel(currentLevelNum);
    }

    private void LoadBoosterInventory()
    {
        FruitJamBuildConfigData cfg = FruitJamBuildConfig.Current;
        freeRerolls = Mathf.Max(0, PlayerPrefs.GetInt(BoosterRerollPrefKey, cfg.startShuffleCount));
        freeClears = Mathf.Max(0, PlayerPrefs.GetInt(BoosterClearPrefKey, cfg.startBroomCount));
        freeMagnets = Mathf.Max(0, PlayerPrefs.GetInt(BoosterMagnetPrefKey, cfg.startSwapCount));
    }

    private void SaveBoosterInventory()
    {
        PlayerPrefs.SetInt(BoosterRerollPrefKey, Mathf.Max(0, freeRerolls));
        PlayerPrefs.SetInt(BoosterClearPrefKey, Mathf.Max(0, freeClears));
        PlayerPrefs.SetInt(BoosterMagnetPrefKey, Mathf.Max(0, freeMagnets));
        PlayerPrefs.Save();
    }

    public void DevSetAllBoosters(int amount)
    {
        int clamped = Mathf.Clamp(amount, 0, 999);
        freeRerolls = clamped;
        freeClears = clamped;
        freeMagnets = clamped;
        SaveBoosterInventory();
        if (clamped <= 0 && isClearTargetMode) ExitClearTargetMode();
        if (Application.isPlaying) RefreshHud();
    }

    public void DevAddAllBoosters(int delta)
    {
        if (!Application.isPlaying) LoadBoosterInventory();
        freeRerolls = Mathf.Clamp(freeRerolls + delta, 0, 999);
        freeClears = Mathf.Clamp(freeClears + delta, 0, 999);
        freeMagnets = Mathf.Clamp(freeMagnets + delta, 0, 999);
        SaveBoosterInventory();
        if (freeClears <= 0 && isClearTargetMode) ExitClearTargetMode();
        if (Application.isPlaying) RefreshHud();
    }

    public void DevAddSingleBooster(int boosterSlotIndex, int delta)
    {
        if (!Application.isPlaying) LoadBoosterInventory();
        switch (boosterSlotIndex)
        {
            case 0: freeRerolls = Mathf.Clamp(freeRerolls + delta, 0, 999); break;
            case 1: freeClears = Mathf.Clamp(freeClears + delta, 0, 999); break;
            case 2: freeMagnets = Mathf.Clamp(freeMagnets + delta, 0, 999); break;
        }
        SaveBoosterInventory();
        if (freeClears <= 0 && isClearTargetMode) ExitClearTargetMode();
        if (Application.isPlaying) RefreshHud();
    }

    public void DevAddCoins(int delta)
    {
        coins = Mathf.Clamp(coins + delta, 0, 999999);
        PlayerPrefs.SetInt(CoinsPrefKey, coins);
        PlayerPrefs.Save();
        if (Application.isPlaying) RefreshHud();
    }

    public void DevTriggerWinPopup()
    {
        if (!Application.isPlaying) return;
        isLevelLost = false;
        if (loseModalObj != null) loseModalObj.SetActive(false);
        isLevelWon = true;
        int reward = currentLevel != null ? currentLevel.RewardCoins : 50;
        if (winModalAnimator == null && winModalObj != null)
            winModalAnimator = winModalObj.GetComponent<JamPackWinModalAnimator>();
        if (winModalAnimator != null)
        {
            winModalAnimator.ShowWin(reward, NextLevel, ClaimDoubleWinCoinsAndNext);
            return;
        }
        FruitJamAudioManager.PlayWinPopup();
        if (winModalObj != null)
        {
            winModalObj.transform.SetAsLastSibling();
            winModalObj.SetActive(true);
        }
    }

    public void DevTriggerLosePopup()
    {
        if (!Application.isPlaying) return;
        isLevelWon = false;
        if (winModalObj != null) winModalObj.SetActive(false);
        isLevelLost = true;
        if (loseModalAnimator == null && loseModalObj != null)
            loseModalAnimator = loseModalObj.GetComponent<JamPackLoseModalAnimator>();
        if (loseModalAnimator != null)
        {
            loseModalAnimator.ShowLose(coins, PlayOnCoinCost, TryPlayOnWithCoins, ReviveFreeAndContinue, GoHome);
            return;
        }
        FruitJamAudioManager.PlayLosePopup();
        if (loseModalObj != null)
        {
            loseModalObj.transform.SetAsLastSibling();
            loseModalObj.SetActive(true);
        }
    }

#if UNITY_EDITOR
    private void Update()
    {
        // Quick keyboard level stepping in Play Mode: F7 / PageUp = previous, F8 / PageDown = next
        // Compiled out in Android/Mobile builds so Unity doesn't invoke an empty Update() every frame!
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null)
        {
            if (kb.f7Key.wasPressedThisFrame || kb.pageUpKey.wasPressedThisFrame)
                StartLevel(Mathf.Max(1, currentLevelNum - 1));
            else if (kb.f8Key.wasPressedThisFrame || kb.pageDownKey.wasPressedThisFrame)
                StartLevel(currentLevelNum + 1);
        }
    }
#endif

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void EnsureWhiteSprite()
    {
        var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        var cols = new Color32[16];
        for (int i = 0; i < 16; i++) cols[i] = new Color32(255, 255, 255, 255);
        tex.SetPixels32(cols);
        tex.Apply();
        whitePixelSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite LoadJamPackSprite(string resourceName)
    {
        Sprite s = Resources.Load<Sprite>("JamPack/" + resourceName);
        if (s != null) return s;
        Texture2D tex = Resources.Load<Texture2D>("JamPack/" + resourceName);
        if (tex != null)
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        return null;
    }

    public const string SpriteCatalogRootName = "SpriteCatalog_Hierarchy";

    private void LoadAssets()
    {
        PullSpritesFromHierarchyCatalog();

        if (marketBackgroundSprite == null) marketBackgroundSprite = LoadJamPackSprite("MarketBackground");
        if (packingTableSprite == null) packingTableSprite = LoadJamPackSprite("PackingTable4x4");
        if (queueShelfSprite == null) queueShelfSprite = LoadJamPackSprite("QueueShelf3Slot");
        if (jamTraySprite == null) jamTraySprite = LoadJamPackSprite("JamTray6Slot");
        if (picnicBasketOpenSprite == null) picnicBasketOpenSprite = LoadJamPackSprite("PicnicBasketOpen");
        if (picnicBasketClosedSprite == null) picnicBasketClosedSprite = LoadJamPackSprite("PicnicBasketClosed");
        if (crateBlockerSprite == null) crateBlockerSprite = LoadJamPackSprite("CrateBlocker");

        jarSprites[JamFlavor.Strawberry] = jarStrawberry != null ? jarStrawberry : LoadJamPackSprite("Jar_Strawberry");
        jarSprites[JamFlavor.Orange]     = jarOrange     != null ? jarOrange     : LoadJamPackSprite("Jar_Orange");
        jarSprites[JamFlavor.Kiwi]       = jarKiwi       != null ? jarKiwi       : LoadJamPackSprite("Jar_Kiwi");
        jarSprites[JamFlavor.Blueberry]  = jarBlueberry  != null ? jarBlueberry  : LoadJamPackSprite("Jar_Blueberry");
        jarSprites[JamFlavor.Grape]      = jarGrape      != null ? jarGrape      : LoadJamPackSprite("Jar_Grape");
        jarSprites[JamFlavor.Pineapple]  = jarPineapple  != null ? jarPineapple  : LoadJamPackSprite("Jar_Pineapple");

        capSprites[JamFlavor.Strawberry] = capStrawberry != null ? capStrawberry : LoadJamPackSprite("ClothCap_Strawberry");
        capSprites[JamFlavor.Orange]     = capOrange     != null ? capOrange     : LoadJamPackSprite("ClothCap_Orange");
        capSprites[JamFlavor.Kiwi]       = capKiwi       != null ? capKiwi       : LoadJamPackSprite("ClothCap_Kiwi");
        capSprites[JamFlavor.Blueberry]  = capBlueberry  != null ? capBlueberry  : LoadJamPackSprite("ClothCap_Blueberry");
        capSprites[JamFlavor.Grape]      = capGrape      != null ? capGrape      : LoadJamPackSprite("ClothCap_Grape");
        capSprites[JamFlavor.Pineapple]  = capPineapple  != null ? capPineapple  : LoadJamPackSprite("ClothCap_Pineapple");

        // Auto-harvest sprites directly from JamTrayPrefab if user painted them on the prefab!
        if (jamTrayPrefab != null)
        {
            if (jamTraySprite == null && jamTrayPrefab.TrayImage != null && jamTrayPrefab.TrayImage.sprite != null)
                jamTraySprite = jamTrayPrefab.TrayImage.sprite;

            JamFlavor[] defaultOrder = {
                JamFlavor.Strawberry, JamFlavor.Blueberry, JamFlavor.Orange,
                JamFlavor.Kiwi, JamFlavor.Grape, JamFlavor.Pineapple
            };
            for (int i = 0; i < defaultOrder.Length; i++)
            {
                JamFlavor fl = defaultOrder[i];
                if (jarSprites[fl] == null && jamTrayPrefab.JarImages != null && i < jamTrayPrefab.JarImages.Length && jamTrayPrefab.JarImages[i] != null && jamTrayPrefab.JarImages[i].sprite != null)
                    jarSprites[fl] = jamTrayPrefab.JarImages[i].sprite;
                if (capSprites[fl] == null && jamTrayPrefab.CapImages != null && i < jamTrayPrefab.CapImages.Length && jamTrayPrefab.CapImages[i] != null && jamTrayPrefab.CapImages[i].sprite != null)
                    capSprites[fl] = jamTrayPrefab.CapImages[i].sprite;
            }
        }

        var custList = new List<Sprite>();
        foreach (string c in new[] { "customer_bunny", "customer_shiba", "customer_squirrel" })
        {
            Sprite cs = LoadJamPackSprite(c);
            if (cs != null) custList.Add(cs);
        }
        customerSprites = custList.ToArray();

        coinAppleSprite = LoadJamPackSprite("UI_CoinApple");
        levelFrameSprite = LoadJamPackSprite("UI_LevelFrame");
        settingsGearSprite = LoadJamPackSprite("UI_Settings");
        boosterFrameSprite = LoadJamPackSprite("UI_BoosterFrame");
        boosterRerollSprite = LoadJamPackSprite("UI_BoosterShuffle");
        boosterClearSprite = LoadJamPackSprite("UI_BoosterUndo");
        boosterMagnetSprite = LoadJamPackSprite("UI_BoosterAddJar");

        if (mainFont == null)
        {
            mainFont = Resources.Load<TMP_FontAsset>("JamPack/BalooBhainaSDF");
            if (mainFont == null) mainFont = TMP_Settings.defaultFontAsset;
        }

        ResolveGoalCheckmarkSprite();
    }

    private Sprite ResolveGoalCheckmarkSprite()
    {
        if (goalCompleteCheckmarkSprite != null) return goalCompleteCheckmarkSprite;
#if UNITY_EDITOR
        UnityEngine.Object[] all = UnityEditor.AssetDatabase.LoadAllAssetsAtPath("Assets/Image/FruitJamGameplayUI/bgquest1 1.png");
        if (all != null)
        {
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is Sprite s && s.name == "bgquest1 1_2")
                {
                    goalCompleteCheckmarkSprite = s;
                    return s;
                }
            }
        }
#endif
        return null;
    }

    public void PullSpritesFromHierarchyCatalog()
    {
        Transform catalog = transform.Find(SpriteCatalogRootName);
        if (catalog == null) return;

        TryReadCatalogSprite(catalog, "Mechanic_Crate1HP", ref crateBlockerSprite, false);
        TryReadCatalogSprite(catalog, "Mechanic_FlavorStampTile", ref flavorStampTileSprite, true);
        TryReadCatalogSprite(catalog, "Mechanic_RibbonLock", ref ribbonLockOverlaySprite, true);
        TryReadCatalogSprite(catalog, "FruitSlice_Strawberry", ref fruitSliceStrawberry, true);
        TryReadCatalogSprite(catalog, "FruitSlice_Orange", ref fruitSliceOrange, true);
        TryReadCatalogSprite(catalog, "FruitSlice_Kiwi", ref fruitSliceKiwi, true);
        TryReadCatalogSprite(catalog, "FruitSlice_Blueberry", ref fruitSliceBlueberry, true);
        TryReadCatalogSprite(catalog, "FruitSlice_Grape", ref fruitSliceGrape, true);
        TryReadCatalogSprite(catalog, "FruitSlice_Pineapple", ref fruitSlicePineapple, true);
        TryReadCatalogSprite(catalog, "Goal_PicnicBasket", ref picnicBasketClosedSprite, false);
        TryReadCatalogSprite(catalog, "Goal_DoneTick", ref goalCompleteCheckmarkSprite, false);
        Transform doneTickCat = catalog.Find("Goal_DoneTick");
        if (doneTickCat != null)
        {
            Image doneTickImg = doneTickCat.GetComponent<Image>();
            if (doneTickImg != null)
                goalCheckmarkPreserveAspect = doneTickImg.preserveAspect;
        }
        TryReadCatalogSprite(catalog, "Jar_Strawberry", ref jarStrawberry, false);
        TryReadCatalogSprite(catalog, "Jar_Orange", ref jarOrange, false);
        TryReadCatalogSprite(catalog, "Jar_Kiwi", ref jarKiwi, false);
        TryReadCatalogSprite(catalog, "Jar_Blueberry", ref jarBlueberry, false);
        TryReadCatalogSprite(catalog, "Jar_Grape", ref jarGrape, false);
        TryReadCatalogSprite(catalog, "Jar_Pineapple", ref jarPineapple, false);
    }

    private static void TryReadCatalogSprite(Transform catalog, string childName, ref Sprite targetField, bool allowNullOverride)
    {
        Transform child = catalog.Find(childName);
        if (child == null) return;
        Image img = child.GetComponent<Image>();
        if (img == null) return;
        if (img.sprite != null || allowNullOverride)
            targetField = img.sprite;
    }

    private Sprite GetJarSprite(JamFlavor f) => jarSprites.TryGetValue(f, out Sprite s) ? s : whitePixelSprite;
    private Sprite GetCapSprite(JamFlavor f) => capSprites.TryGetValue(f, out Sprite s) ? s : whitePixelSprite;
    private Sprite GetStampTileSprite() => flavorStampTileSprite != null ? flavorStampTileSprite : whitePixelSprite;
    private Sprite GetRibbonLockSprite() => ribbonLockOverlaySprite != null ? ribbonLockOverlaySprite : whitePixelSprite;

    private Sprite GetFruitSliceTileSprite(JamFlavor flavor, out bool hasDedicatedSlice)
    {
        Sprite dedicated = flavor switch
        {
            JamFlavor.Strawberry => fruitSliceStrawberry,
            JamFlavor.Orange => fruitSliceOrange,
            JamFlavor.Kiwi => fruitSliceKiwi,
            JamFlavor.Blueberry => fruitSliceBlueberry,
            JamFlavor.Grape => fruitSliceGrape,
            JamFlavor.Pineapple => fruitSlicePineapple,
            _ => null
        };
        if (dedicated != null)
        {
            hasDedicatedSlice = true;
            return dedicated;
        }
        hasDedicatedSlice = false;
        return GetStampTileSprite();
    }

    private Color GetFruitSliceTrayTint(JamFlavor flavor)
    {
        return flavor switch
        {
            JamFlavor.Strawberry => trayTintStrawberry,
            JamFlavor.Orange     => trayTintOrange,
            JamFlavor.Kiwi       => trayTintKiwi,
            JamFlavor.Blueberry  => trayTintBlueberry,
            JamFlavor.Grape      => trayTintGrape,
            JamFlavor.Pineapple  => trayTintPineapple,
            _                    => Color.white
        };
    }

    private void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            var esGo = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            esGo.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            esGo.AddComponent<StandaloneInputModule>();
#endif
        }
    }

    // Builds the full 9:16 mobile UI cleanly on Canvas (1080x1920 reference resolution)
    // If UI was already baked into the scene in Edit Mode (safeRoot != null), keeps the user's edited layout!
    private void BuildSceneUiIfNeeded()
    {
        EnsureEventSystem();
        if (safeRoot != null) return;

        BuildStaticSceneUi();
    }

    private void BuildStaticSceneUi()
    {
        rootCanvas = GetComponentInChildren<Canvas>(true);
        if (rootCanvas == null)
        {
            var canvasGo = new GameObject("JamPackCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            rootCanvas = canvasGo.GetComponent<Canvas>();
            rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            rootCanvas.sortingOrder = 10;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        // 1. Fullscreen Flat 2D Sunlit Market Background
        var bgObj = CreateImage("MarketBackground", rootCanvas.transform, marketBackgroundSprite, false);
        StretchFull(bgObj.rectTransform);
        var bgFitter = bgObj.gameObject.AddComponent<AspectRatioFitter>();
        bgFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        bgFitter.aspectRatio = marketBackgroundSprite != null
            ? (float)marketBackgroundSprite.rect.width / Mathf.Max(1f, marketBackgroundSprite.rect.height)
            : 9f / 16f;

        // Safe gameplay container (1080x1920 centered)
        var rootGo = new GameObject("GameplaySafeContainer", typeof(RectTransform));
        safeRoot = rootGo.GetComponent<RectTransform>();
        safeRoot.SetParent(rootCanvas.transform, false);
        safeRoot.anchorMin = safeRoot.anchorMax = new Vector2(0.5f, 0.5f);
        safeRoot.sizeDelta = new Vector2(1080f, 1920f);

        BuildTopHud();
        BuildOrderBanner();
        BuildPackingTable4x4();
        BuildQueueShelf();
        BuildBoosterBar();

        // FX & Floating Drag Layer on top of table + shelf
        var fxGo = new GameObject("FXAndDragLayer", typeof(RectTransform));
        fxLayerRect = fxGo.GetComponent<RectTransform>();
        fxLayerRect.SetParent(safeRoot, false);
        StretchFull(fxLayerRect);

        BuildModals();
    }

    private void BindUiButtons()
    {
        RebindButton(homeButton, GoHome);
        BoosterPressFeedback.AttachTransform(homeButton, 1.07f);
        // If Gameplay Settings Dropdown is wired onto the top-right gear button (replayButton), do not overwrite it with RestartLevel!
        if (gameplaySettingsController == null)
        {
            RebindButton(replayButton, RestartLevel);
            BoosterPressFeedback.AttachTransform(replayButton, 1.07f);
        }
        RebindButton(rerollButton, OnBoosterRerollClicked);
        BoosterPressFeedback.AttachTransform(rerollButton, 1.07f);
        RebindButton(clearButton, OnBoosterClearTileClicked);
        BoosterPressFeedback.AttachTransform(clearButton, 1.07f);
        RebindButton(magnetButton, OnBoosterSwapClicked);
        BoosterPressFeedback.AttachTransform(magnetButton, 1.07f);
        if (winModalAnimator == null)
        {
            RebindButton(winNextLevelBtn, NextLevel);
            RebindButton(winBonusHarvestBtn, OpenBonusFruitHarvest);
        }
        if (loseModalAnimator == null)
        {
            RebindButton(loseReviveBtn, ReviveClearTwoTrays);
            RebindButton(loseRetryBtn, RestartLevel);
        }
    }

    private static void RebindButton(Button btn, UnityEngine.Events.UnityAction action)
    {
        if (btn == null) return;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(action);
    }

    private void EnsureRuntimeBoardAndShelfItems()
    {
        // Auto-recover references if the user replaced Table_4x4Prefab or QueueShelfPrefab in Scene
        if (tableRect == null)
        {
            var foundBoard = GetComponentInChildren<JamPackBoardView>(true);
            if (foundBoard != null) tableRect = foundBoard.transform as RectTransform;
        }
        if (shelfCrateRect == null)
        {
            var foundShelf = GetComponentInChildren<JamPackShelfView>(true);
            if (foundShelf != null) shelfCrateRect = foundShelf.transform as RectTransform;
            else if (shelfContainerRect != null && shelfContainerRect.childCount > 0)
                shelfCrateRect = shelfContainerRect.GetChild(0) as RectTransform;
        }

        // Ensure QueueShelfViewport renders in front of Table_4x4Prefab's bottom legs so full-size vertical dominoes are never clipped
        if (shelfContainerRect != null && tableRect != null && shelfContainerRect.parent == tableRect.parent
            && shelfContainerRect.GetSiblingIndex() < tableRect.GetSiblingIndex())
        {
            shelfContainerRect.SetSiblingIndex(tableRect.GetSiblingIndex());
        }

        if (tableRect != null)
        {
            activeBoardView = tableRect.GetComponent<JamPackBoardView>();
            if (activeBoardView != null && activeBoardView.CellAnchors != null)
            {
                foreach (var cell in activeBoardView.CellAnchors)
                {
                    if (cell == null) continue;
                    Transform prev = cell.Find("PreviewTray");
                    if (prev != null) Destroy(prev.gameObject);
                }
            }
            var tableClick = tableRect.GetComponent<JamPackTableTapReceiver>();
            if (tableClick == null) tableClick = tableRect.gameObject.AddComponent<JamPackTableTapReceiver>();
            tableClick.Init(this);

            float tableW = tableRect.sizeDelta.x;
            float tableH = tableRect.sizeDelta.y;

            // Remove any stale runtime-only children if present
            Transform oldHl = tableRect.Find("GridHighlights");
            if (oldHl != null) Destroy(oldHl.gameObject);
            Transform oldLeaves = tableRect.Find("LeafPatchesLayer");
            if (oldLeaves != null) Destroy(oldLeaves.gameObject);
            Transform oldStamps = tableRect.Find("StampTilesLayer");
            if (oldStamps != null) Destroy(oldStamps.gameObject);
            Transform oldItems = tableRect.Find("BoardItemsYSorted");
            if (oldItems != null) Destroy(oldItems.gameObject);

            // Tile highlight overlay (under trays)
            var hlRoot = CreateRect("GridHighlights", tableRect, Vector2.zero, new Vector2(tableW, tableH));
            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    var hl = CreateImage($"TileHighlight_{c}_{r}", hlRoot, whitePixelSprite, false);
                    hl.rectTransform.anchoredPosition = GetCellLocalPosInTable(c, r);
                    hl.rectTransform.sizeDelta = GetCellTraySize(r) * 0.92f;
                    hl.color = new Color(0.45f, 0.85f, 0.35f, 0f);
                    highlightTiles[c, r] = hl;
                }
            }

            // Mechanic 3: Flavor-Stamped Tiles Layer (sits on table tiles UNDER trays; shows white placeholder + flavor icon!)
            var stampRoot = CreateRect("StampTilesLayer", tableRect, Vector2.zero, new Vector2(tableW, tableH));
            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    Vector2 pos = GetCellLocalPosInTable(c, r);
                    Vector2 traySize = GetCellTraySize(r);
                    var stampImg = CreateImage($"StampTile_{c}_{r}", stampRoot, GetStampTileSprite(), true);
                    stampImg.rectTransform.anchoredPosition = pos;
                    stampImg.rectTransform.sizeDelta = new Vector2(traySize.x * stampTileScale, traySize.x * stampTileScale);

                    var emblemImg = CreateImage("RequiredFlavorEmblem", stampImg.rectTransform, whitePixelSprite, true);
                    emblemImg.rectTransform.anchoredPosition = new Vector2(0f, 0f);
                    emblemImg.rectTransform.sizeDelta = new Vector2(traySize.x * 0.50f, traySize.x * 0.50f);

                    stampImg.gameObject.SetActive(false);
                    stampBaseViews[c, r] = stampImg;
                    stampEmblemViews[c, r] = emblemImg;
                }
            }

            // Board Trays, Ribbon Locks & Blockers Root (Y-sorted back-to-front: row 0 -> row 3)
            boardItemsRoot = CreateRect("BoardItemsYSorted", tableRect, Vector2.zero, new Vector2(tableW, tableH));
            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    Vector2 pos = GetCellLocalPosInTable(c, r);
                    Vector2 traySize = GetCellTraySize(r);

                    var trayView = SpawnTrayView(boardItemsRoot, $"BoardTray_{c}_{r}", traySize);
                    trayView.Rect.anchoredPosition = pos;
                    trayView.gameObject.SetActive(false);
                    boardViews[c, r] = trayView;

                    // Mechanic 4: Ribbon / Sticky Honey Lock Overlay sitting directly ON TOP of BoardTray_{c}_{r}
                    var lockImg = CreateImage($"RibbonLock_{c}_{r}", boardItemsRoot, GetRibbonLockSprite(), false);
                    lockImg.rectTransform.anchoredPosition = pos;
                    lockImg.rectTransform.sizeDelta = ribbonLockOverlaySprite != null
                        ? new Vector2(traySize.x * ribbonLockScale, traySize.y * ribbonLockScale)
                        : new Vector2(traySize.x * 1.04f, traySize.y * 0.36f);
                    lockImg.gameObject.SetActive(false);
                    ribbonLockViews[c, r] = lockImg;

                    var crateImg = CreateImage($"CrateBlocker_{c}_{r}", boardItemsRoot, crateBlockerSprite, true);
                    crateImg.rectTransform.anchoredPosition = pos + new Vector2(0f, crateBlockerOffsetY);
                    crateImg.rectTransform.sizeDelta = new Vector2(traySize.x * crateBlockerScale, traySize.x * crateBlockerScale);
                    crateImg.gameObject.SetActive(false);
                    crateViews[c, r] = crateImg;
                }
            }
        }

        if (shelfCrateRect != null)
        {
            activeShelfView = shelfCrateRect.GetComponent<JamPackShelfView>();
            if (shelfSlotRoots == null || shelfSlotRoots.Length != ShelfCount)
                shelfSlotRoots = new RectTransform[ShelfCount];

            for (int i = 0; i < ShelfCount; i++)
            {
                RectTransform slot = null;
                if (activeShelfView != null && activeShelfView.SlotAnchors != null && i < activeShelfView.SlotAnchors.Length)
                    slot = activeShelfView.SlotAnchors[i];
                if (slot == null)
                    slot = shelfCrateRect.Find($"ShelfSlot_{i}") as RectTransform;
                if (slot != null)
                    shelfSlotRoots[i] = slot;
            }
        }

        if (shelfSlotRoots != null && shelfSlotRoots.Length == ShelfCount)
        {
            for (int i = 0; i < ShelfCount; i++)
            {
                RectTransform slotRoot = shelfSlotRoots[i];
                if (slotRoot == null) continue;

                Vector2 slotTraySize = slotRoot.sizeDelta.x > 40f
                    ? new Vector2(slotRoot.sizeDelta.x * 0.92f, slotRoot.sizeDelta.y * 0.92f)
                    : new Vector2(204f, 102f);

                var dragHandler = slotRoot.GetComponent<JamPackShelfSlotInput>();
                if (dragHandler == null) dragHandler = slotRoot.gameObject.AddComponent<JamPackShelfSlotInput>();
                dragHandler.Init(this, i);

                Transform oldPrev = slotRoot.Find("PreviewTray");
                if (oldPrev != null) Destroy(oldPrev.gameObject);
                Transform oldP = slotRoot.Find("PrimaryTray");
                if (oldP != null) Destroy(oldP.gameObject);
                Transform oldS = slotRoot.Find("SecondaryTray");
                if (oldS != null) Destroy(oldS.gameObject);

                var pView = SpawnTrayView(slotRoot, "PrimaryTray", slotTraySize);
                var sView = SpawnTrayView(slotRoot, "SecondaryTray", slotTraySize);
                sView.gameObject.SetActive(false);

                shelfPrimaryViews[i] = pView;
                shelfSecondaryViews[i] = sView;
            }
        }

        if (fxLayerRect != null)
        {
            Transform oldProxy = fxLayerRect.Find("DragFloatingProxy");
            if (oldProxy != null) Destroy(oldProxy.gameObject);
            BuildDragProxy();
        }

        EnsureOrderGoalsRowUi();
    }

    private void EnsureOrderGoalsRowUi()
    {
        Transform orderCard = FindCustomerOrderCard();
        if (orderCard == null) return;

        HideLegacyOrderCardChildren(orderCard);

        Transform existing = orderCard.Find(LevelTargetsRootName);
        if (existing != null)
        {
            levelTargetsRootRect = existing as RectTransform;
            return;
        }

        levelTargetsRootRect = CreateRect(LevelTargetsRootName, orderCard, orderGoalsCenterOffset, new Vector2(620f, 150f));
        for (int lv = 1; lv <= 20; lv++)
            CreateManualLevelTargetNodeIfMissing(lv);
    }

    private RectTransform CreateManualLevelTargetNodeIfMissing(int levelNumber)
    {
        if (levelTargetsRootRect == null) return null;
        string nodeName = $"LevelTarget_{levelNumber}";
        Transform existing = levelTargetsRootRect.Find(nodeName);
        if (existing != null) return existing as RectTransform;

        var lvRoot = CreateRect(nodeName, levelTargetsRootRect, Vector2.zero, new Vector2(620f, 150f));
        JamPackLevelDef def = JamPackCatalog.BuildLevel(levelNumber);
        if (def != null && def.OrderGoals != null)
        {
            int count = def.OrderGoals.Count;
            float spacing = count >= 4 ? orderGoalSpacing * 0.86f : orderGoalSpacing;
            float startX = -0.5f * (count - 1) * spacing;

            for (int i = 0; i < count; i++)
            {
                var g = def.OrderGoals[i];
                var goalRt = CreateRect($"Goal_{i}", lvRoot, new Vector2(startX + i * spacing, 0f), new Vector2(150f, 140f));

                Sprite initialSprite = g.Kind == JamGoalKind.PicnicBaskets
                    ? (picnicBasketClosedSprite != null ? picnicBasketClosedSprite : whitePixelSprite)
                    : g.Kind == JamGoalKind.StampedTiles
                        ? (g.Flavor != JamFlavor.None ? GetFruitSliceTileSprite(g.Flavor, out _) : GetStampTileSprite())
                        : GetJarSprite(g.Flavor);

                Vector2 initSize = g.Kind == JamGoalKind.PicnicBaskets ? new Vector2(170f, 135f)
                                 : g.Kind == JamGoalKind.StampedTiles ? new Vector2(116f, 116f)
                                 : new Vector2(108f, 132f);
                Vector2 initPos = g.Kind == JamGoalKind.PicnicBaskets ? new Vector2(-9f, 12.4f) : new Vector2(-8f, 4f);

                var iconImg = CreateImage("Icon", goalRt, initialSprite, true);
                iconImg.rectTransform.anchorMin = iconImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                iconImg.rectTransform.anchoredPosition = initPos;
                iconImg.rectTransform.sizeDelta = initSize;

                var cntTxt = CreateLabel("Count", goalRt, g.TargetCount.ToString(), 40f, Color.white, TextAlignmentOptions.Center);
                cntTxt.fontStyle = FontStyles.Bold;
                cntTxt.enableAutoSizing = false;
                cntTxt.rectTransform.anchoredPosition = new Vector2(48f, -32f);
                cntTxt.rectTransform.sizeDelta = new Vector2(76f, 54f);
            }
        }

        lvRoot.gameObject.SetActive(false);
        return lvRoot;
    }

    public Transform FindActiveLevelTargetNode(int levelNumber)
    {
        if (levelTargetsRootRect == null) return null;
        Transform exact = levelTargetsRootRect.Find($"LevelTarget_{levelNumber}");
        if (exact != null) return exact;
        if (levelTargetsRootRect.childCount > 0)
            return levelTargetsRootRect.GetChild(0);
        return null;
    }

    private RectTransform GetActiveGoalTargetRect(int goalIdx)
    {
        if (currentLevel == null) return null;
        Transform lvNode = FindActiveLevelTargetNode(currentLevel.LevelNumber);
        if (lvNode == null) return null;
        Transform g = lvNode.Find($"Goal_{goalIdx}");
        if (g == null && goalIdx >= 0 && goalIdx < lvNode.childCount)
            g = lvNode.GetChild(goalIdx);
        return g as RectTransform;
    }

    private Transform FindCustomerOrderCard()
    {
        if (safeRoot != null)
        {
            Transform found = safeRoot.Find("CustomerOrderCard");
            if (found != null) return found;
        }
        if (orderBasketTargetRect != null && orderBasketTargetRect.parent != null)
            return orderBasketTargetRect.parent;
        if (orderProgressText != null && orderProgressText.transform.parent != null && orderProgressText.transform.parent.parent != null)
            return orderProgressText.transform.parent.parent;
        return null;
    }

    private void HideLegacyOrderCardChildren(Transform orderCard)
    {
        if (orderBasketTargetRect != null)
            orderBasketTargetRect.gameObject.SetActive(false);
        if (orderProgressText != null && orderProgressText.transform.parent != null && orderProgressText.transform.parent != orderCard)
            orderProgressText.transform.parent.gameObject.SetActive(false);
        if (orderFillBar != null && orderFillBar.transform.parent != null && orderFillBar.transform.parent != orderCard)
            orderFillBar.transform.parent.gameObject.SetActive(false);

        if (orderCard == null) return;
        string[] legacyNames = { "Target", "BasketOrderTarget", "ProgressBarBg", "OrderCaption", "OrderGoalsRow" };
        foreach (string legacy in legacyNames)
        {
            Transform t = orderCard.Find(legacy);
            if (t != null && t.gameObject.activeSelf)
                t.gameObject.SetActive(false);
        }
    }

#if UNITY_EDITOR
    public bool EnsureHierarchyCatalogAndOrderRowInEditor(int previewLevelNumber = 1)
    {
        if (Application.isPlaying) return false;
        bool modified = false;

        Transform catalog = transform.Find(SpriteCatalogRootName);
        if (catalog == null)
        {
            var catGo = new GameObject(SpriteCatalogRootName, typeof(RectTransform));
            catGo.layer = gameObject.layer;
            catGo.transform.SetParent(transform, false);
            catGo.transform.SetSiblingIndex(0);
            catGo.SetActive(false); // Inactive container so template Images never draw on game screen, but stay editable in Hierarchy!
            catalog = catGo.transform;
            modified = true;
        }
        else if (catalog.gameObject.activeSelf)
        {
            catalog.gameObject.SetActive(false);
            modified = true;
        }

        // Remove deprecated 2-HP Crate catalog entries if they exist from older scene
        string[] deprecatedCatalog = { "Mechanic_Crate2HP", "Mechanic_CrateDamaged" };
        foreach (string oldName in deprecatedCatalog)
        {
            Transform oldChild = catalog.Find(oldName);
            if (oldChild != null)
            {
                DestroyImmediate(oldChild.gameObject);
                modified = true;
            }
        }

        modified |= EnsureCatalogEntryInEditor(catalog, "Mechanic_Crate1HP", ref crateBlockerSprite, false);
        modified |= EnsureCatalogEntryInEditor(catalog, "Mechanic_RibbonLock", ref ribbonLockOverlaySprite, true);
        modified |= EnsureCatalogEntryInEditor(catalog, "FruitSlice_Strawberry", ref fruitSliceStrawberry, true);
        modified |= EnsureCatalogEntryInEditor(catalog, "FruitSlice_Orange", ref fruitSliceOrange, true);
        modified |= EnsureCatalogEntryInEditor(catalog, "FruitSlice_Kiwi", ref fruitSliceKiwi, true);
        modified |= EnsureCatalogEntryInEditor(catalog, "FruitSlice_Blueberry", ref fruitSliceBlueberry, true);
        modified |= EnsureCatalogEntryInEditor(catalog, "FruitSlice_Grape", ref fruitSliceGrape, true);
        modified |= EnsureCatalogEntryInEditor(catalog, "FruitSlice_Pineapple", ref fruitSlicePineapple, true);
        modified |= EnsureCatalogEntryInEditor(catalog, "Mechanic_FlavorStampTile", ref flavorStampTileSprite, true);
        ResolveGoalCheckmarkSprite();
        modified |= EnsureCatalogEntryInEditor(catalog, "Goal_PicnicBasket", ref picnicBasketClosedSprite, false);
        modified |= EnsureCatalogEntryInEditor(catalog, "Goal_DoneTick", ref goalCompleteCheckmarkSprite, false);
        modified |= EnsureCatalogEntryInEditor(catalog, "Jar_Strawberry", ref jarStrawberry, false);
        modified |= EnsureCatalogEntryInEditor(catalog, "Jar_Orange", ref jarOrange, false);
        modified |= EnsureCatalogEntryInEditor(catalog, "Jar_Kiwi", ref jarKiwi, false);
        modified |= EnsureCatalogEntryInEditor(catalog, "Jar_Blueberry", ref jarBlueberry, false);
        modified |= EnsureCatalogEntryInEditor(catalog, "Jar_Grape", ref jarGrape, false);
        modified |= EnsureCatalogEntryInEditor(catalog, "Jar_Pineapple", ref jarPineapple, false);

        whitePixelSprite = null;
        LoadAssets();

        Transform orderCard = FindCustomerOrderCard();
        if (orderCard != null)
        {
            Transform legacyTarget = orderCard.Find("Target");
            if (legacyTarget != null && legacyTarget.gameObject.activeSelf) modified = true;
            Transform legacyBar = orderCard.Find("ProgressBarBg");
            if (legacyBar != null && legacyBar.gameObject.activeSelf) modified = true;
            Transform legacyRow = orderCard.Find("OrderGoalsRow");
            if (legacyRow != null && legacyRow.gameObject.activeSelf) modified = true;
            if (orderCard.Find(LevelTargetsRootName) == null) modified = true;

            EnsureOrderGoalsRowUi();
            PreviewLevelGoalsInEditor(previewLevelNumber);
        }

        if (modified)
        {
            UnityEditor.EditorUtility.SetDirty(this);
            if (gameObject.scene.IsValid())
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
        return modified;
    }

    private static bool EnsureCatalogEntryInEditor(Transform catalog, string childName, ref Sprite fieldSprite, bool allowNullFromHierarchy)
    {
        bool changed = false;
        Transform child = catalog.Find(childName);
        Image img;
        if (child == null)
        {
            var go = new GameObject(childName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = catalog.gameObject.layer;
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(catalog, false);
            rt.sizeDelta = new Vector2(100f, 100f);
            img = go.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.sprite = fieldSprite;
            changed = true;
        }
        else
        {
            img = child.GetComponent<Image>();
            if (img == null)
            {
                img = child.gameObject.AddComponent<Image>();
                img.preserveAspect = true;
                img.raycastTarget = false;
                img.sprite = fieldSprite;
                changed = true;
            }
            else
            {
                // Hierarchy wins whenever user assigns (or clears an optional mechanic sprite) in Hierarchy!
                if (img.sprite != fieldSprite)
                {
                    if (img.sprite != null || allowNullFromHierarchy)
                    {
                        fieldSprite = img.sprite;
                        changed = true;
                    }
                    else if (fieldSprite != null)
                    {
                        img.sprite = fieldSprite;
                        UnityEditor.EditorUtility.SetDirty(img);
                        changed = true;
                    }
                }
            }
        }
        return changed;
    }

    public void PreviewLevelGoalsInEditor(int levelNumber)
    {
        if (Application.isPlaying) return;
        whitePixelSprite = null;
        LoadAssets();
        EnsureOrderGoalsRowUi();

        JamPackLevelDef def = JamPackCatalog.BuildLevel(Mathf.Max(1, levelNumber));
        if (def == null) return;

        if (levelTitleText != null)
        {
            levelTitleText.text = $"Level {def.LevelNumber}";
            UnityEditor.EditorUtility.SetDirty(levelTitleText);
        }

        ApplyOrderGoalsToSlots(def, null);
    }

    public void PreviewGoalCheckmarkInEditor(int levelNumber, bool showCheckmark)
    {
        if (Application.isPlaying) return;
        whitePixelSprite = null;
        LoadAssets();
        EnsureOrderGoalsRowUi();

        JamPackLevelDef def = JamPackCatalog.BuildLevel(Mathf.Max(1, levelNumber));
        if (def == null) return;

        if (showCheckmark && def.OrderGoals != null)
        {
            var zeros = new List<int>(def.OrderGoals.Count);
            for (int i = 0; i < def.OrderGoals.Count; i++) zeros.Add(0);
            ApplyOrderGoalsToSlots(def, zeros);
        }
        else
        {
            ApplyOrderGoalsToSlots(def, null);
        }
    }

    public bool IsAnyGoalCheckmarkPreviewActive(int levelNumber)
    {
        if (levelTargetsRootRect == null)
        {
            Transform orderCard = FindCustomerOrderCard();
            if (orderCard != null)
                levelTargetsRootRect = orderCard.Find(LevelTargetsRootName) as RectTransform;
        }
        Transform lvNode = FindActiveLevelTargetNode(Mathf.Max(1, levelNumber));
        if (lvNode == null) return false;
        for (int i = 0; i < lvNode.childCount; i++)
        {
            Transform tickTr = lvNode.GetChild(i).Find("DoneTick");
            if (tickTr != null && tickTr.gameObject.activeSelf) return true;
        }
        return false;
    }

    public void SyncAllLevelTargetsFromCatalogInEditor(int activePreviewLevel = 1)
    {
        if (Application.isPlaying) return;
        whitePixelSprite = null;
        LoadAssets();
        EnsureOrderGoalsRowUi();
        if (levelTargetsRootRect == null) return;

        for (int lv = 1; lv <= 50; lv++)
        {
            Transform lvNode = levelTargetsRootRect.Find($"LevelTarget_{lv}");
            if (lvNode == null) continue;
            JamPackLevelDef def = JamPackCatalog.BuildLevel(lv);
            if (def == null || def.OrderGoals == null) continue;

            for (int i = 0; i < def.OrderGoals.Count; i++)
            {
                var g = def.OrderGoals[i];
                Transform goalTr = lvNode.Find($"Goal_{i}");
                if (goalTr == null && i < lvNode.childCount) goalTr = lvNode.GetChild(i);
                if (goalTr == null) continue;

                Image iconImg = goalTr.Find("Icon")?.GetComponent<Image>();
                if (iconImg != null)
                {
                    Sprite targetSprite = g.Kind == JamGoalKind.PicnicBaskets
                        ? (picnicBasketClosedSprite != null ? picnicBasketClosedSprite : iconImg.sprite)
                        : g.Kind == JamGoalKind.StampedTiles
                            ? (g.Flavor != JamFlavor.None ? GetFruitSliceTileSprite(g.Flavor, out _) : GetStampTileSprite())
                            : GetJarSprite(g.Flavor);

                    if (targetSprite != null && targetSprite != whitePixelSprite)
                    {
                        iconImg.sprite = targetSprite;
                        UnityEditor.EditorUtility.SetDirty(iconImg);
                    }
                }

                TMP_Text cntTxt = goalTr.Find("Count")?.GetComponent<TMP_Text>();
                if (cntTxt == null) cntTxt = goalTr.GetComponentInChildren<TMP_Text>(true);
                if (cntTxt != null)
                {
                    cntTxt.text = g.TargetCount.ToString();
                    UnityEditor.EditorUtility.SetDirty(cntTxt);
                }
            }
        }

        PreviewLevelGoalsInEditor(activePreviewLevel);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }
#endif

#if UNITY_EDITOR
    [ContextMenu("Bake UI Into Scene (Edit Mode)")]
    public void BakeSceneUiInEditor()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("[JamPack] Stop Play Mode before baking UI into the scene.");
            return;
        }

        // Do not assign runtime Texture2D sprites in Edit Mode (Image with null sprite renders solid white cleanly)
        whitePixelSprite = null;
        LoadAssets();

        // Remove any previous Canvas children under this root
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(transform.GetChild(i).gameObject);
        }

        rootCanvas = null;
        safeRoot = null;
        tableRect = null;
        shelfContainerRect = null;
        shelfCrateRect = null;
        fxLayerRect = null;
        shelfSlotRoots = new RectTransform[ShelfCount];

        EnsureEventSystem();
        BuildStaticSceneUi();

        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        Debug.Log("[JamPack] Baked JamPack UI into scene. You can now select and edit all UI objects directly in Edit Mode!");
    }
#endif

    private void BuildTopHud()
    {
        var hudBar = CreateRect("TopHudBar", safeRoot, new Vector2(0f, 855f), new Vector2(1000f, 120f));

        // Coin Pill (Left) - Strictly updates ONLY at Level Complete!
        var coinPill = CreateRoundedCard("CoinPill", hudBar, new Vector2(-345f, 0f), new Vector2(265f, 84f), new Color32(255, 248, 232, 245), new Color32(162, 112, 64, 255));
        var coinIcon = CreateImage("CoinIcon", coinPill, coinAppleSprite != null ? coinAppleSprite : GetJarSprite(JamFlavor.Orange), true);
        coinIcon.rectTransform.anchoredPosition = new Vector2(-84f, 0f);
        coinIcon.rectTransform.sizeDelta = new Vector2(76f, 76f);
        coinText = CreateLabel("CoinAmount", coinPill, "120", 42f, new Color32(94, 54, 24, 255), TextAlignmentOptions.MidlineLeft);
        coinText.rectTransform.anchoredPosition = new Vector2(28f, -2f);
        coinText.rectTransform.sizeDelta = new Vector2(150f, 70f);

        // Home Button (Top-Right 1)
        homeButton = CreateHudButton("HomeButton", hudBar, new Vector2(315f, 0f), new Vector2(88f, 88f), "⌂", GoHome);
        // Replay Button (Top-Right 2)
        replayButton = CreateHudButton("ReplayButton", hudBar, new Vector2(420f, 0f), new Vector2(88f, 88f), "↻", RestartLevel);
        if (settingsGearSprite != null)
        {
            // Keep crisp icon look if desired
            _ = homeButton; _ = replayButton;
        }
    }

    private void BuildOrderBanner()
    {
        var orderCard = CreateRoundedCard("CustomerOrderCard", safeRoot, new Vector2(0f, 675f), new Vector2(940f, 195f),
            new Color32(255, 249, 235, 248), new Color32(172, 118, 68, 255));

        // Level Title Ribbon on top of Order Card
        var ribbon = CreateRoundedCard("LevelRibbon", orderCard, new Vector2(0f, 92f), new Vector2(540f, 64f),
            new Color32(214, 142, 76, 255), new Color32(126, 74, 34, 255));
        if (levelFrameSprite != null)
        {
            var lf = ribbon.GetComponent<Image>();
            lf.sprite = levelFrameSprite;
            lf.color = Color.white;
        }
        levelTitleText = CreateLabel("LevelTitle", ribbon, "Level 1", 30f, new Color32(78, 42, 16, 255), TextAlignmentOptions.Center);
        StretchFull(levelTitleText.rectTransform);

        // Cute Customer Mascot on Left
        customerAvatarImage = CreateImage("CustomerMascot", orderCard,
            customerSprites != null && customerSprites.Length > 0 ? customerSprites[0] : picnicBasketClosedSprite, true);
        customerAvatarImage.rectTransform.anchoredPosition = new Vector2(-365f, -8f);
        customerAvatarImage.rectTransform.sizeDelta = new Vector2(152f, 152f);

        // Target Picnic Basket Icon + Progress Bar
        var basketSlot = CreateRoundedCard("BasketOrderTarget", orderCard, new Vector2(-180f, -12f), new Vector2(138f, 132f),
            new Color32(246, 234, 208, 255), new Color32(188, 140, 90, 255));
        orderBasketTargetRect = basketSlot;
        var basketImg = CreateImage("PicnicBasketIcon", basketSlot, picnicBasketClosedSprite, true);
        basketImg.rectTransform.sizeDelta = new Vector2(118f, 114f);

        var caption = CreateLabel("OrderCaption", orderCard, "Đơn Giỏ Picnic 6 Hũ:", 28f, new Color32(116, 72, 36, 255), TextAlignmentOptions.MidlineLeft);
        caption.rectTransform.anchoredPosition = new Vector2(135f, 22f);
        caption.rectTransform.sizeDelta = new Vector2(430f, 44f);

        var barBg = CreateRoundedCard("ProgressBarBg", orderCard, new Vector2(135f, -32f), new Vector2(430f, 48f),
            new Color32(228, 210, 182, 255), new Color32(168, 122, 76, 255));

        var fillGo = CreateImage("ProgressBarFill", barBg, whitePixelSprite, false);
        fillGo.color = new Color32(126, 192, 68, 255);
        fillGo.rectTransform.anchorMin = new Vector2(0f, 0f);
        fillGo.rectTransform.anchorMax = new Vector2(0f, 1f);
        fillGo.rectTransform.pivot = new Vector2(0f, 0.5f);
        fillGo.rectTransform.offsetMin = new Vector2(6f, 6f);
        fillGo.rectTransform.offsetMax = new Vector2(6f, -6f);
        orderFillBar = fillGo;

        orderProgressText = CreateLabel("OrderProgressText", barBg, "0 / 4 Giỏ", 28f, new Color32(72, 40, 16, 255), TextAlignmentOptions.Center);
        StretchFull(orderProgressText.rectTransform);
    }

    private void BuildPackingTable4x4()
    {
        float tableW = 960f;
        float aspect = packingTableSprite != null
            ? packingTableSprite.rect.height / Mathf.Max(1f, packingTableSprite.rect.width)
            : 472f / 504f;
        float tableH = tableW * aspect;

        tableRect = CreateRect("PackingTable4x4", safeRoot, new Vector2(0f, 45f), new Vector2(tableW, tableH));
        var tableImg = tableRect.gameObject.AddComponent<Image>();
        tableImg.sprite = packingTableSprite != null ? packingTableSprite : whitePixelSprite;
        tableImg.preserveAspect = false;
        tableImg.raycastTarget = true;

        // Allow tapping directly on a table tile when a shelf tray was selected by tap!
        var tableClick = tableRect.gameObject.AddComponent<JamPackTableTapReceiver>();
        if (Application.isPlaying) tableClick.Init(this);
    }

    private void BuildQueueShelf()
    {
        float shelfW = 980f;
        float aspect = queueShelfSprite != null
            ? queueShelfSprite.rect.height / Mathf.Max(1f, queueShelfSprite.rect.width)
            : 195f / 569f;
        float shelfH = shelfW * aspect;

        shelfContainerRect = CreateRect("QueueShelfViewport", safeRoot, new Vector2(0f, -545f), new Vector2(shelfW, shelfH));
        shelfCrateRect = CreateRect("WoodenCrateShelf", shelfContainerRect, Vector2.zero, new Vector2(shelfW, shelfH));

        var shelfImg = shelfCrateRect.gameObject.AddComponent<Image>();
        shelfImg.sprite = queueShelfSprite != null ? queueShelfSprite : whitePixelSprite;
        shelfImg.preserveAspect = false;
        shelfImg.raycastTarget = false;

        if (shelfSlotRoots == null || shelfSlotRoots.Length != ShelfCount)
            shelfSlotRoots = new RectTransform[ShelfCount];

        for (int i = 0; i < ShelfCount; i++)
        {
            float slotX = (i - 1) * (shelfW * shelfSlotSpacingNormX);
            float slotY = shelfH * shelfSlotCenterNormY;

            var slotRoot = CreateRect($"ShelfSlot_{i}", shelfCrateRect, new Vector2(slotX, slotY), new Vector2(260f, 190f));
            var hitImg = slotRoot.gameObject.AddComponent<Image>();
            hitImg.sprite = whitePixelSprite;
            hitImg.color = new Color(1f, 1f, 1f, 0.001f); // Invisible generous touch hitbox
            hitImg.raycastTarget = true;

            var dragHandler = slotRoot.gameObject.AddComponent<JamPackShelfSlotInput>();
            if (Application.isPlaying) dragHandler.Init(this, i);

            shelfSlotRoots[i] = slotRoot;
        }
    }

    private void BuildBoosterBar()
    {
        var bar = CreateRect("BottomBoosterBar", safeRoot, new Vector2(0f, -815f), new Vector2(920f, 175f));

        rerollBadgeText = CreateBoosterButton(bar, "BoosterReroll", new Vector2(-280f, 0f),
            boosterRerollSprite, "Đổi Mâm", OnBoosterRerollClicked, out rerollButton);
        clearBadgeText = CreateBoosterButton(bar, "BoosterClearCell", new Vector2(0f, 0f),
            boosterClearSprite, "Dọn Ô", OnBoosterClearTileClicked, out clearButton);
        magnetBadgeText = CreateBoosterButton(bar, "BoosterMagnetPack", new Vector2(280f, 0f),
            boosterMagnetSprite, "Đổi Khay", OnBoosterSwapClicked, out magnetButton);
    }

    private TMP_Text CreateBoosterButton(RectTransform parent, string name, Vector2 pos, Sprite iconSprite, string labelVi, UnityEngine.Events.UnityAction onClick, out Button createdButton)
    {
        var btnRect = CreateRoundedCard(name, parent, pos, new Vector2(215f, 152f),
            new Color32(252, 242, 220, 250), new Color32(154, 102, 54, 255));
        if (boosterFrameSprite != null)
        {
            var bg = btnRect.GetComponent<Image>();
            bg.sprite = boosterFrameSprite;
            bg.color = Color.white;
        }

        var btn = btnRect.gameObject.AddComponent<Button>();
        if (Application.isPlaying) btn.onClick.AddListener(onClick);
        BoosterPressFeedback.Attach(btn, null, 1.07f);
        createdButton = btn;

        if (iconSprite != null)
        {
            var icon = CreateImage("Icon", btnRect, iconSprite, true);
            icon.rectTransform.anchoredPosition = new Vector2(0f, 18f);
            icon.rectTransform.sizeDelta = new Vector2(94f, 94f);
        }

        var cap = CreateLabel("Caption", btnRect, labelVi, 24f, new Color32(88, 48, 20, 255), TextAlignmentOptions.Center);
        cap.rectTransform.anchoredPosition = new Vector2(0f, -48f);
        cap.rectTransform.sizeDelta = new Vector2(190f, 36f);

        var badge = CreateRoundedCard("CountBadge", btnRect, new Vector2(76f, 54f), new Vector2(68f, 44f),
            new Color32(226, 72, 68, 255), new Color32(132, 34, 32, 255));
        var badgeTxt = CreateLabel("BadgeText", badge, "2", 24f, Color.white, TextAlignmentOptions.Center);
        StretchFull(badgeTxt.rectTransform);
        return badgeTxt;
    }

    private void BuildDragProxy()
    {
        dragProxyRoot = CreateRect("DragFloatingProxy", fxLayerRect, Vector2.zero, new Vector2(300f, 300f));
        Vector2 boardTraySize = GetCellTraySize(2);
        dragPrimaryView = SpawnTrayView(dragProxyRoot, "DragPrimary", boardTraySize);
        dragSecondaryView = SpawnTrayView(dragProxyRoot, "DragSecondary", boardTraySize);
        dragProxyRoot.gameObject.SetActive(false);
    }

    private void BuildModals()
    {
        // Cozy Win Modal (Strictly awards level-clear coins ONCE here!)
        winModalObj = BuildOverlayModal("WinModal", "HOÀN THÀNH ĐƠN CHỢ!", out RectTransform winCard);
        var winBasket = CreateImage("WinPicnicBasket", winCard, picnicBasketClosedSprite, true);
        winBasket.rectTransform.anchoredPosition = new Vector2(0f, 75f);
        winBasket.rectTransform.sizeDelta = new Vector2(250f, 240f);

        winSubtitleText = CreateLabel("WinSubtitle", winCard, "Các giỏ mứt thủ công đã sẵn sàng giao khách!", 30f,
            new Color32(106, 64, 32, 255), TextAlignmentOptions.Center);
        winSubtitleText.rectTransform.anchoredPosition = new Vector2(0f, -70f);
        winSubtitleText.rectTransform.sizeDelta = new Vector2(680f, 70f);

        var rewardPill = CreateRoundedCard("RewardPill", winCard, new Vector2(0f, -155f), new Vector2(340f, 82f),
            new Color32(255, 238, 188, 255), new Color32(188, 132, 54, 255));
        var rIcon = CreateImage("CoinIcon", rewardPill, coinAppleSprite != null ? coinAppleSprite : GetJarSprite(JamFlavor.Orange), true);
        rIcon.rectTransform.anchoredPosition = new Vector2(-95f, 0f);
        rIcon.rectTransform.sizeDelta = new Vector2(66f, 66f);
        winRewardText = CreateLabel("WinRewardText", rewardPill, "+50 Xu", 38f, new Color32(112, 62, 18, 255), TextAlignmentOptions.MidlineLeft);
        winRewardText.rectTransform.anchoredPosition = new Vector2(30f, -2f);
        winRewardText.rectTransform.sizeDelta = new Vector2(200f, 64f);

        winNextLevelBtn = CreatePrimaryActionButton(winCard, "NextLevelBtn", new Vector2(0f, -275f), new Vector2(420f, 96f),
            "MÀN TIẾP THEO ▶", new Color32(114, 186, 62, 255), NextLevel);

        winBonusHarvestBtn = CreatePrimaryActionButton(winCard, "BonusHarvestBtn", new Vector2(0f, -385f), new Vector2(420f, 80f),
            "🍎 MÀN BONUS HÁI QUẢ", new Color32(236, 148, 48, 255), OpenBonusFruitHarvest);

        winModalObj.SetActive(false);

        // Cozy Out-of-Space Lose Modal
        loseModalObj = BuildOverlayModal("LoseModal", "BÀN ĐÓNG GÓI ĐÃ ĐẦY!", out RectTransform loseCard);
        var loseSub = CreateLabel("LoseSubtitle", loseCard, "Không còn đủ ô trống trên bàn 4×4 cho khay tiếp theo.", 30f,
            new Color32(106, 64, 32, 255), TextAlignmentOptions.Center);
        loseSub.rectTransform.anchoredPosition = new Vector2(0f, 20f);
        loseSub.rectTransform.sizeDelta = new Vector2(660f, 90f);

        loseReviveBtn = CreatePrimaryActionButton(loseCard, "ReviveClearBtn", new Vector2(0f, -110f), new Vector2(460f, 96f),
            "DỌN 2 Ô BÀN & CHƠI TIẾP", new Color32(238, 152, 48, 255), ReviveClearTwoTrays);
        loseRetryBtn = CreatePrimaryActionButton(loseCard, "RetryBtn", new Vector2(0f, -230f), new Vector2(380f, 88f),
            "CHƠI LẠI MÀN NÀY", new Color32(124, 178, 72, 255), RestartLevel);

        loseModalObj.SetActive(false);
    }

    private GameObject BuildOverlayModal(string name, string headerTitle, out RectTransform card)
    {
        var overlay = CreateImage(name, safeRoot, whitePixelSprite, false);
        StretchFull(overlay.rectTransform);
        overlay.color = new Color(0.14f, 0.08f, 0.03f, 0.68f);
        overlay.raycastTarget = true;

        card = CreateRoundedCard("ModalCard", overlay.rectTransform, Vector2.zero, new Vector2(780f, 880f),
            new Color32(255, 249, 236, 255), new Color32(164, 110, 60, 255));

        var title = CreateLabel("HeaderTitle", card, headerTitle, 44f, new Color32(96, 52, 20, 255), TextAlignmentOptions.Center);
        title.rectTransform.anchoredPosition = new Vector2(0f, 330f);
        title.rectTransform.sizeDelta = new Vector2(720f, 80f);
        return overlay.gameObject;
    }

    // -------------------------------------------------------------------------
    // 3/4 Trapezoidal Table Grid Math (Maps 4x4 onto the 16 cream ceramic tiles)
    // -------------------------------------------------------------------------
    private JamPackTrayView SpawnTrayView(Transform parent, string objName, Vector2 targetSize)
    {
        if (jamTrayPrefab != null)
        {
            var view = Instantiate(jamTrayPrefab, parent);
            view.name = objName;
            view.BindLookups(GetJarSprite, GetCapSprite);
            Vector2 baseSize = view.Rect.sizeDelta;
            if (baseSize.x > 1f && baseSize.y > 1f)
            {
                float uniformScale = Mathf.Min(targetSize.x / baseSize.x, targetSize.y / baseSize.y);
                view.Rect.localScale = new Vector3(uniformScale, uniformScale, 1f);
            }
            view.Rect.anchoredPosition = Vector2.zero;
            return view;
        }
        return JamPackTrayView.Create(parent, objName, jamTraySprite, targetSize, GetJarSprite, GetCapSprite);
    }

    public Vector2 GetCellLocalPosInTable(int col, int row)
    {
        if (activeBoardView == null)
            activeBoardView = GetComponentInChildren<JamPackBoardView>(true);

        if (activeBoardView != null)
        {
            RectTransform cell = activeBoardView.GetCell(col, row);
            if (cell != null) return cell.anchoredPosition;
            if (tableRect == null) tableRect = activeBoardView.transform as RectTransform;
        }

        if (tableRect == null) return Vector2.zero;
        float w = tableRect.sizeDelta.x;
        float h = tableRect.sizeDelta.y;

        float tRow = (row + 0.5f) / GridSize;
        float yFromTop = Mathf.Lerp(gridTopNormFromTop, gridBottomNormFromTop, tRow) * h;
        float localY = (0.5f * h) - yFromTop;

        float leftX = Mathf.Lerp(topRowLeftNormX, botRowLeftNormX, tRow) * w;
        float rightX = Mathf.Lerp(topRowRightNormX, botRowRightNormX, tRow) * w;
        float xFromLeft = Mathf.Lerp(leftX, rightX, (col + 0.5f) / GridSize);
        float localX = xFromLeft - (0.5f * w);

        return new Vector2(localX, localY);
    }

    public Vector2 GetCellTraySize(int row)
    {
        if (activeBoardView == null)
            activeBoardView = GetComponentInChildren<JamPackBoardView>(true);

        if (activeBoardView != null)
        {
            RectTransform cell = activeBoardView.GetCell(0, row);
            if (cell != null && cell.sizeDelta.x > 20f && cell.sizeDelta.y > 20f)
                return cell.sizeDelta;
            if (tableRect == null) tableRect = activeBoardView.transform as RectTransform;
        }

        if (tableRect == null) return new Vector2(205f, 163f);
        float w = tableRect.sizeDelta.x;
        float tRow = (row + 0.5f) / GridSize;
        float rowSpan = Mathf.Lerp(topRowRightNormX - topRowLeftNormX, botRowRightNormX - botRowLeftNormX, tRow) * w;
        float cellW = (rowSpan / GridSize) * 0.95f;
        float cellH = cellW * (273f / 551f);
        return new Vector2(cellW, cellH);
    }

    public bool TryScreenPointToCell(Vector2 screenPos, Camera eventCam, out Vector2Int cell)
    {
        cell = default;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(tableRect, screenPos, eventCam, out Vector2 local))
            return false;

        float bestDist = float.MaxValue;
        Vector2Int best = new Vector2Int(-1, -1);
        for (int r = 0; r < GridSize; r++)
        {
            for (int c = 0; c < GridSize; c++)
            {
                Vector2 center = GetCellLocalPosInTable(c, r);
                float d = Vector2.Distance(local, center);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = new Vector2Int(c, r);
                }
            }
        }

        float snapRadius = GetCellTraySize(2).x * 0.78f;
        if (best.x >= 0 && bestDist <= snapRadius)
        {
            cell = best;
            return true;
        }
        return false;
    }

    // -------------------------------------------------------------------------
    // Level Lifecycle & Queue Dealing
    // -------------------------------------------------------------------------
    public void StartLevel(int levelNumber)
    {
        StopAllCoroutines();
        FruitJamAudioManager.StopResultPopupAudio();
        isResolving = false;
        isShelfRefilling = false;
        isLevelWon = false;
        isLevelLost = false;
        isClearTargetMode = false;
        ClearSwapSelectionVisual();
        isSwapTargetMode = false;
        swapFirstCell = null;
        selectedShelfIndex = -1;
        draggingShelfIndex = -1;
        hoveredDropCell = null;
        ClearHighlights();
        if (dragProxyRoot != null) dragProxyRoot.gameObject.SetActive(false);
        ClearTransientFxChildren();
        winModalObj.SetActive(false);
        loseModalObj.SetActive(false);

        currentLevelNum = Mathf.Max(1, levelNumber);
        PlayerPrefs.SetInt(LevelPrefKey, currentLevelNum);
        PlayerPrefs.Save();

        currentLevel = JamPackCatalog.BuildLevel(currentLevelNum);
        ApplyAndBeginLoadedLevel();
    }

    public void StartCustomTutorialLevel(JamPackLevelDef customDef)
    {
        if (customDef == null) return;
        StopAllCoroutines();
        FruitJamAudioManager.StopResultPopupAudio();
        isResolving = false;
        isShelfRefilling = false;
        isLevelWon = false;
        isLevelLost = false;
        isClearTargetMode = false;
        ClearSwapSelectionVisual();
        isSwapTargetMode = false;
        swapFirstCell = null;
        selectedShelfIndex = -1;
        draggingShelfIndex = -1;
        hoveredDropCell = null;
        ClearHighlights();
        if (dragProxyRoot != null) dragProxyRoot.gameObject.SetActive(false);
        ClearTransientFxChildren();
        if (winModalObj != null) winModalObj.SetActive(false);
        if (loseModalObj != null) loseModalObj.SetActive(false);

        currentLevelNum = Mathf.Max(1, customDef.LevelNumber);
        currentLevel = customDef;
        ApplyAndBeginLoadedLevel();
    }

    private void ApplyAndBeginLoadedLevel()
    {
        rng = new System.Random(Environment.TickCount ^ (currentLevelNum * 4099));
        packedBasketsCount = 0;

        activeGoalRemaining.Clear();
        if (currentLevel.OrderGoals != null)
        {
            foreach (var g in currentLevel.OrderGoals)
                activeGoalRemaining.Add(Mathf.Max(1, g.TargetCount));
        }

        if (customerSprites != null && customerSprites.Length > 0)
            customerAvatarImage.sprite = customerSprites[(currentLevelNum - 1) % customerSprites.Length];

        // Clear & populate 4x4 board
        for (int r = 0; r < GridSize; r++)
        {
            for (int c = 0; c < GridSize; c++)
            {
                boardData[c, r] = null;
                crateHp[c, r] = 0;
                stampedTileFlavors[c, r] = JamFlavor.None;
                ribbonLockedCells[c, r] = false;
                unlockingRibbonCells[c, r] = false;
                packingCells[c, r] = false;
            }
        }

        foreach (Vector2Int cratePos in currentLevel.CrateCells)
        {
            if (InBounds(cratePos))
                crateHp[cratePos.x, cratePos.y] = 1;
        }
        if (currentLevel.StampedCells != null)
        {
            foreach (var st in currentLevel.StampedCells)
            {
                if (InBounds(st.Cell) && crateHp[st.Cell.x, st.Cell.y] <= 0)
                    stampedTileFlavors[st.Cell.x, st.Cell.y] = st.RequiredFlavor;
            }
        }
        foreach (var preset in currentLevel.PresetTrays)
        {
            if (InBounds(preset.cell) && crateHp[preset.cell.x, preset.cell.y] <= 0)
                boardData[preset.cell.x, preset.cell.y] = preset.tray.Clone();
        }
        if (currentLevel.RibbonLockedCells != null)
        {
            foreach (Vector2Int lkPos in currentLevel.RibbonLockedCells)
            {
                if (InBounds(lkPos) && boardData[lkPos.x, lkPos.y] != null)
                    ribbonLockedCells[lkPos.x, lkPos.y] = true;
            }
        }

        RefreshAllBoardViews();

        // Deal opening 3 shelf trays
        shelfCrateRect.anchoredPosition = Vector2.zero;
        for (int i = 0; i < ShelfCount; i++)
        {
            if (i < currentLevel.ScriptedOpeningQueue.Count)
                shelfPieces[i] = currentLevel.ScriptedOpeningQueue[i];
            else
                shelfPieces[i] = GenerateSmartSpawnPiece();
        }
        RefreshShelfViews();
        RefreshHud();
        StartCoroutine(AnimateLevelIntroCoroutine());
    }

    private JamSpawnPiece GenerateSmartSpawnPiece()
    {
        JamFlavor[] allowed = currentLevel.AllowedFlavors;
        // Bias slightly toward flavors currently sitting on the board so combos feel great!
        List<JamFlavor> boardFlavors = new List<JamFlavor>();
        int emptyCells = 0;
        bool hasV = false;

        for (int r = 0; r < GridSize; r++)
        {
            for (int c = 0; c < GridSize; c++)
            {
                if (IsCellFree(c, r))
                {
                    emptyCells++;
                    if (r + 1 < GridSize && IsCellFree(c, r + 1)) hasV = true;
                }
                else if (boardData[c, r] != null)
                {
                    for (int s = 0; s < JamTrayData.Capacity; s++)
                        if (boardData[c, r].Slots[s] != JamFlavor.None)
                            boardFlavors.Add(boardData[c, r].Slots[s]);
                }
            }
        }

        // Also feed active Stamped Tile & unfinished Flavor-Specific Goal flavors into boardFlavors so player is never starved of target flavors!
        for (int r = 0; r < GridSize; r++)
            for (int c = 0; c < GridSize; c++)
                if (stampedTileFlavors[c, r] != JamFlavor.None)
                    boardFlavors.Add(stampedTileFlavors[c, r]);
        if (currentLevel != null && currentLevel.OrderGoals != null)
        {
            for (int i = 0; i < currentLevel.OrderGoals.Count; i++)
            {
                var g = currentLevel.OrderGoals[i];
                if (g.Kind == JamGoalKind.FlavorJars && g.Flavor != JamFlavor.None
                    && i < activeGoalRemaining.Count && activeGoalRemaining[i] > 0)
                {
                    boardFlavors.Add(g.Flavor);
                }
            }
        }

        JamTrayShape shape = JamTrayShape.Single1x1;
        // Vertical Domino (2x1) unlocks starting from Level 10+
        if (currentLevel.LevelNumber >= 10 && currentLevel.DominoChance > 0f && emptyCells >= 4 && hasV && rng.NextDouble() < currentLevel.DominoChance)
        {
            shape = JamTrayShape.DominoV2x1;
        }

        return new JamSpawnPiece
        {
            Shape = shape,
            Primary = RollRandomTray(allowed, boardFlavors, emptyCells),
            Secondary = shape == JamTrayShape.Single1x1 ? null : RollRandomTray(allowed, boardFlavors, emptyCells)
        };
    }

    private JamTrayData RollRandomTray(JamFlavor[] allowed, List<JamFlavor> boardFlavors, int emptyCells)
    {
        float chaos = currentLevel != null ? Mathf.Clamp01(currentLevel.MixChaos) : 0.25f;
        // Strictly 1..3 jars per spawned tray on the shelf (never > 3!)
        double sizeRoll = rng.NextDouble();
        int totalJars = sizeRoll < 0.22 ? 1 : (sizeRoll < 0.68 ? 2 : 3);

        // MixChaos controls how often a 2-jar or 3-jar tray mixes flavors vs clean single-flavor stacks
        int distinctTypes = 1;
        if (totalJars == 2)
        {
            double mix2Chance = Mathf.Lerp(0.18f, 0.58f, chaos);
            if (rng.NextDouble() < mix2Chance) distinctTypes = 2;
        }
        else if (totalJars == 3)
        {
            double mix3Chance = Mathf.Lerp(0.32f, 0.72f, chaos);
            if (rng.NextDouble() < mix3Chance)
                distinctTypes = (chaos >= 0.55f && rng.NextDouble() < (chaos - 0.45f) * 0.45f) ? 3 : 2;
        }

        // Fair RNG / Mercy Rule: high match bias on low chaos or when board is tight (<= 3 free cells)
        double matchBias = emptyCells <= 3 ? 0.72 : Mathf.Lerp(0.68f, 0.38f, chaos);

        JamFlavor PickFlavor()
        {
            if (boardFlavors.Count > 0 && rng.NextDouble() < matchBias)
                return boardFlavors[rng.Next(boardFlavors.Count)];
            return allowed[rng.Next(allowed.Length)];
        }

        JamFlavor f1 = PickFlavor();
        JamFlavor f2 = PickFlavor();
        if (distinctTypes >= 2 && allowed.Length > 1 && f2 == f1)
            f2 = allowed[(Array.IndexOf(allowed, f1) + 1) % allowed.Length];
        JamFlavor f3 = PickFlavor();
        if (distinctTypes >= 3 && allowed.Length > 2 && (f3 == f1 || f3 == f2))
            f3 = allowed[(Array.IndexOf(allowed, f2) + 1) % allowed.Length];

        var list = new List<JamFlavor>(totalJars);
        for (int i = 0; i < totalJars; i++)
        {
            if (distinctTypes == 1) list.Add(f1);
            else if (distinctTypes == 2) list.Add(i < (totalJars + 1) / 2 ? f1 : f2);
            else list.Add(i == 0 ? f1 : (i == 1 ? f2 : f3));
        }

        return new JamTrayData(list.ToArray());
    }

    // -------------------------------------------------------------------------
    // Input: Drag-and-Drop OR Tap-Shelf-Then-Tap-Cell
    // -------------------------------------------------------------------------
    private bool CanInteractWithShelf() => !isLevelWon && !isLevelLost && !isShelfRefilling;

    public void OnShelfSlotTap(int slotIdx)
    {
        if (isClearTargetMode) ExitClearTargetMode();
        if (isSwapTargetMode) ExitSwapTargetMode();
        if (!CanInteractWithShelf() || shelfPieces[slotIdx] == null) return;
        selectedShelfIndex = selectedShelfIndex == slotIdx ? -1 : slotIdx;
        RefreshShelfViews();
    }

    public void OnTableTapped(PointerEventData eventData)
    {
        // If Swap Tray targeting mode is active: 1st tap selects an unlocked tray, 2nd tap swaps with another tray or moves to an empty cell!
        if (isSwapTargetMode)
        {
            if (IsInputLocked()) { ExitSwapTargetMode(); return; }
            if (TryScreenPointToCell(eventData.position, eventData.pressEventCamera, out Vector2Int tappedCell))
            {
                HandleSwapCellTap(tappedCell);
            }
            return;
        }

        // If Broom Clear-Cell targeting mode is active, tapping any occupied cell sweeps it clean!
        if (isClearTargetMode)
        {
            if (IsInputLocked()) { ExitClearTargetMode(); return; }
            if (TryScreenPointToCell(eventData.position, eventData.pressEventCamera, out Vector2Int targetCell)
                && IsCellClearableByBroom(targetCell.x, targetCell.y))
            {
                ExitClearTargetMode();
                if (!TrySpendBooster(ref freeClears, BoosterClearPrefKey)) return;
                QuestProgressStore.AddBroomUsed(1);
                StartCoroutine(AnimateBroomSweepCellCoroutine(targetCell));
            }
            return;
        }

        if (!CanInteractWithShelf() || selectedShelfIndex < 0 || shelfPieces[selectedShelfIndex] == null) return;
        if (TryScreenPointToCell(eventData.position, eventData.pressEventCamera, out Vector2Int cell))
        {
            if (CanPlacePieceAt(shelfPieces[selectedShelfIndex], cell))
            {
                int useIdx = selectedShelfIndex;
                selectedShelfIndex = -1;
                PlaceShelfPiece(useIdx, cell);
            }
        }
    }

    public void OnShelfBeginDrag(int slotIdx, PointerEventData eventData)
    {
        if (isClearTargetMode) ExitClearTargetMode();
        if (isSwapTargetMode) ExitSwapTargetMode();
        if (!CanInteractWithShelf() || shelfPieces[slotIdx] == null) return;
        selectedShelfIndex = -1;
        draggingShelfIndex = slotIdx;
        if (shelfPrimaryViews[slotIdx] != null) shelfPrimaryViews[slotIdx].gameObject.SetActive(false);
        if (shelfSecondaryViews[slotIdx] != null) shelfSecondaryViews[slotIdx].gameObject.SetActive(false);

        JamSpawnPiece piece = shelfPieces[slotIdx];
        Vector2 boardCellSize = GetCellTraySize(2);
        dragPrimaryView.Rect.sizeDelta = boardCellSize;
        dragPrimaryView.Rect.localScale = Vector3.one;
        dragPrimaryView.Bind(piece.Primary);

        if (piece.IsDomino)
        {
            dragSecondaryView.Rect.sizeDelta = boardCellSize;
            dragSecondaryView.Rect.localScale = Vector3.one;
            dragSecondaryView.Bind(piece.Secondary);
            float halfH = boardCellSize.y * 0.52f;
            dragPrimaryView.Rect.anchoredPosition = new Vector2(0f, halfH);
            dragSecondaryView.Rect.anchoredPosition = new Vector2(0f, -halfH);
            // 2.5D top-down depth: bottom tray (Secondary, row+1) renders in front of top tray (Primary, row)
            dragPrimaryView.transform.SetAsFirstSibling();
            dragSecondaryView.transform.SetAsLastSibling();
        }
        else
        {
            dragPrimaryView.Rect.anchoredPosition = Vector2.zero;
            dragSecondaryView.gameObject.SetActive(false);
        }

        dragProxyRoot.localScale = Vector3.one;
        dragProxyRoot.gameObject.SetActive(true);
        UpdateDragPosition(eventData);
    }

    public void OnShelfDrag(int slotIdx, PointerEventData eventData)
    {
        if (draggingShelfIndex != slotIdx) return;
        UpdateDragPosition(eventData);
    }

    public void OnShelfEndDrag(int slotIdx, PointerEventData eventData)
    {
        if (draggingShelfIndex != slotIdx) return;
        JamSpawnPiece piece = shelfPieces[slotIdx];
        Vector2Int? target = hoveredDropCell;

        draggingShelfIndex = -1;
        hoveredDropCell = null;
        ClearHighlights();
        dragProxyRoot.gameObject.SetActive(false);

        if (target.HasValue && CanPlacePieceAt(piece, target.Value))
        {
            PlaceShelfPiece(slotIdx, target.Value);
        }
        else
        {
            RefreshShelfViews();
        }
    }

    private void CancelDragInternal()
    {
        if (isClearTargetMode) ExitClearTargetMode();
        if (isSwapTargetMode) ExitSwapTargetMode();
        draggingShelfIndex = -1;
        selectedShelfIndex = -1;
        hoveredDropCell = null;
        ClearHighlights();
        if (dragProxyRoot != null) dragProxyRoot.gameObject.SetActive(false);
        RefreshShelfViews();
    }

    private void UpdateDragPosition(PointerEventData eventData)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(fxLayerRect, eventData.position, eventData.pressEventCamera, out Vector2 localPt))
            return;

        dragProxyRoot.anchoredPosition = localPt;

        JamSpawnPiece piece = shelfPieces[draggingShelfIndex];
        // For vertical dominoes, sample directly from the top tray (dragPrimaryView) so the 2-cell highlight locks 1:1 under the trays!
        Vector3 sampleWorldPos = (piece != null && piece.IsDomino && dragPrimaryView != null)
            ? dragPrimaryView.Rect.position
            : dragProxyRoot.position;
        Vector2 liftedScreen = RectTransformUtility.WorldToScreenPoint(eventData.pressEventCamera, sampleWorldPos);

        ClearHighlights();
        hoveredDropCell = null;

        if (TryScreenPointToCell(liftedScreen, eventData.pressEventCamera, out Vector2Int anchorCell))
        {
            if (piece.Shape == JamTrayShape.DominoH1x2 && anchorCell.x == GridSize - 1)
                anchorCell.x = GridSize - 2;
            if (piece.Shape == JamTrayShape.DominoV2x1 && anchorCell.y == GridSize - 1)
                anchorCell.y = GridSize - 2;

            bool valid = CanPlacePieceAt(piece, anchorCell);
            Color c = valid ? new Color(0.38f, 0.86f, 0.34f, 0.42f) : new Color(0.92f, 0.32f, 0.28f, 0.38f);
            if (InBounds(anchorCell)) highlightTiles[anchorCell.x, anchorCell.y].color = c;
            if (piece.IsDomino)
            {
                Vector2Int sec = SecondCell(piece.Shape, anchorCell);
                if (InBounds(sec)) highlightTiles[sec.x, sec.y].color = c;
            }
            if (valid) hoveredDropCell = anchorCell;
        }
    }

    private void ClearHighlights()
    {
        if (highlightTiles[0, 0] == null) return;
        for (int r = 0; r < GridSize; r++)
            for (int c = 0; c < GridSize; c++)
                highlightTiles[c, r].color = new Color(1f, 1f, 1f, 0f);
    }

    // -------------------------------------------------------------------------
    // Placement, Auto-Hop Chain, Picnic Basket Seal & Crate Refill Swap!
    // -------------------------------------------------------------------------
    private static bool InBounds(Vector2Int p) => p.x >= 0 && p.x < GridSize && p.y >= 0 && p.y < GridSize;
    private bool IsCellFree(int x, int y) => x >= 0 && x < GridSize && y >= 0 && y < GridSize && crateHp[x, y] <= 0 && !packingCells[x, y] && boardData[x, y] == null;

    private static Vector2Int SecondCell(JamTrayShape shape, Vector2Int primary)
    {
        return shape == JamTrayShape.DominoH1x2 ? new Vector2Int(primary.x + 1, primary.y)
             : shape == JamTrayShape.DominoV2x1 ? new Vector2Int(primary.x, primary.y + 1)
             : primary;
    }

    private bool CanPlacePieceAt(JamSpawnPiece piece, Vector2Int primary)
    {
        if (piece == null || !InBounds(primary) || !IsCellFree(primary.x, primary.y)) return false;
        if (tutorialCellFilter != null && !tutorialCellFilter(primary)) return false;
        if (!piece.IsDomino) return true;
        Vector2Int sec = SecondCell(piece.Shape, primary);
        return InBounds(sec) && IsCellFree(sec.x, sec.y);
    }

    private bool AnyShelfPieceFitsBoard()
    {
        for (int i = 0; i < ShelfCount; i++)
        {
            JamSpawnPiece p = shelfPieces[i];
            if (p == null) continue;
            for (int r = 0; r < GridSize; r++)
                for (int c = 0; c < GridSize; c++)
                    if (CanPlacePieceAt(p, new Vector2Int(c, r))) return true;
        }
        return false;
    }

    private void PlaceShelfPiece(int shelfIdx, Vector2Int cell)
    {
        JamSpawnPiece piece = shelfPieces[shelfIdx];
        shelfPieces[shelfIdx] = null;

        // Reveal any '?' Mystery Jars immediately upon placing the tray onto the wooden board!
        piece.Primary.RevealAllHidden();
        boardData[cell.x, cell.y] = piece.Primary;
        if (piece.IsDomino)
        {
            piece.Secondary.RevealAllHidden();
            Vector2Int sec = SecondCell(piece.Shape, cell);
            boardData[sec.x, sec.y] = piece.Secondary;
        }

        AudioSettingsUI.PlayHaptic();
        FruitJamAudioManager.PlayTrayPlace();
        RefreshAllBoardViews();
        RefreshShelfViews();
        tutorialOnPiecePlaced?.Invoke(cell);
        if (isResolving)
        {
            queuedResolveCell = cell;
        }
        else
        {
            StartCoroutine(ResolveBoardChainCoroutine(cell));
        }
    }

    private IEnumerator ResolveBoardChainCoroutine(Vector2Int prioritizedCell)
    {
        isResolving = true;
        yield return new WaitForSeconds(0.05f);

        int safety = 0;
        int hopComboStep = 0;
        while (safety++ < 48)
        {
            // 1. Pack any 6/6 completed single-flavor trays into Picnic Baskets FIRST (non-blocking so player can keep placing trays!)
            List<(Vector2Int cell, JamFlavor flavor)> readyBaskets = FindCompletedTrays();
            if (readyBaskets.Count > 0)
            {
                foreach (var item in readyBaskets)
                {
                    StartCoroutine(AnimatePicnicBasketPackCoroutine(item.cell, item.flavor, null));
                }
                continue;
            }

            // 2. Find an adjacent pair whose consolidation strictly increases Convex Purity Score
            if (TryFindNextMergeStep(prioritizedCell, out Vector2Int cellA, out Vector2Int cellB,
                out JamTrayData nextA, out JamTrayData nextB, out List<JamHopMove> moves))
            {
                yield return StartCoroutine(AnimateJarHopWaveCoroutine(cellA, cellB, nextA, nextB, moves, hopComboStep));
                hopComboStep = Mathf.Min(7, hopComboStep + 1);
                prioritizedCell = cellA;
                continue;
            }

            // 2b. If player dropped another tray while we were resolving, continue checking from it!
            if (queuedResolveCell.HasValue)
            {
                prioritizedCell = queuedResolveCell.Value;
                queuedResolveCell = null;
                continue;
            }

            break;
        }

        // 3. If all 3 slots on the Wooden Crate Shelf are empty, play the Full Wooden Crate Refill Swap!
        if (shelfPieces[0] == null && shelfPieces[1] == null && shelfPieces[2] == null)
        {
            yield return StartCoroutine(AnimateCrateShelfRefillCoroutine());
        }

        // 4. Check win or out-of-space fail state (only lose if no baskets are still mid-pack)
        if (AreAllOrderGoalsComplete())
        {
            CompleteLevelWin();
        }
        else if (activePackingCount == 0 && !AnyShelfPieceFitsBoard())
        {
            TriggerLevelLose();
        }

        isResolving = false;
    }

    private List<(Vector2Int cell, JamFlavor flavor)> FindCompletedTrays()
    {
        var list = new List<(Vector2Int, JamFlavor)>();
        for (int r = 0; r < GridSize; r++)
        {
            for (int c = 0; c < GridSize; c++)
            {
                if (ribbonLockedCells[c, r]) continue;
                JamTrayData d = boardData[c, r];
                if (d != null && d.IsFullSingleFlavor(out JamFlavor f))
                    list.Add((new Vector2Int(c, r), f));
            }
        }
        return list;
    }

    private bool TryFindNextMergeStep(
        Vector2Int preferred,
        out Vector2Int outA, out Vector2Int outB,
        out JamTrayData nextA, out JamTrayData nextB,
        out List<JamHopMove> moves)
    {
        outA = default; outB = default; nextA = null; nextB = null;
        moves = new List<JamHopMove>();

        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        // Check pairs touching preferred cell first so chain feels responsive to player's drop!
        if (InBounds(preferred) && !ribbonLockedCells[preferred.x, preferred.y] && boardData[preferred.x, preferred.y] != null)
        {
            foreach (Vector2Int d in dirs)
            {
                Vector2Int nb = preferred + d;
                if (!InBounds(nb) || ribbonLockedCells[nb.x, nb.y] || boardData[nb.x, nb.y] == null) continue;
                moves.Clear();
                if (JamPackCatalog.TryConsolidatePair(boardData[preferred.x, preferred.y], preferred,
                    boardData[nb.x, nb.y], nb, out nextA, out nextB, moves))
                {
                    outA = preferred; outB = nb;
                    return true;
                }
            }
        }

        // Scan remaining orthogonal pairs across the 4x4 table
        for (int r = 0; r < GridSize; r++)
        {
            for (int c = 0; c < GridSize; c++)
            {
                Vector2Int a = new Vector2Int(c, r);
                if (ribbonLockedCells[c, r] || boardData[c, r] == null) continue;
                foreach (Vector2Int d in new[] { Vector2Int.right, Vector2Int.down })
                {
                    Vector2Int b = a + d;
                    if (!InBounds(b) || ribbonLockedCells[b.x, b.y] || boardData[b.x, b.y] == null) continue;
                    moves.Clear();
                    if (JamPackCatalog.TryConsolidatePair(boardData[a.x, a.y], a,
                        boardData[b.x, b.y], b, out nextA, out nextB, moves))
                    {
                        outA = a; outB = b;
                        return true;
                    }
                }
            }
        }
        return false;
    }

    private IEnumerator AnimateJarHopWaveCoroutine(
        Vector2Int cellA, Vector2Int cellB,
        JamTrayData nextA, JamTrayData nextB,
        List<JamHopMove> moves,
        int comboStep = 0)
    {
        FruitJamAudioManager.PlayJarHop(comboStep);
        JamPackTrayView viewA = boardViews[cellA.x, cellA.y];
        JamPackTrayView viewB = boardViews[cellB.x, cellB.y];

        var flyingJars = new List<(RectTransform rect, Vector3 fromW, Vector3 toW, float delay, float arcHeight)>();
        Vector2 jarSize = viewA.JarRoots[0].sizeDelta;

        var departedA = new HashSet<int>();
        var departedB = new HashSet<int>();
        var arrivedA = new HashSet<int>();
        var arrivedB = new HashSet<int>();

        for (int i = 0; i < moves.Count; i++)
        {
            JamHopMove m = moves[i];
            JamPackTrayView srcView = m.FromCell == cellA ? viewA : viewB;
            JamPackTrayView dstView = m.ToCell == cellA ? viewA : viewB;

            if (m.FromCell == cellA) departedA.Add(m.FromSlot); else departedB.Add(m.FromSlot);
            if (m.ToCell == cellA) arrivedA.Add(m.ToSlot); else arrivedB.Add(m.ToSlot);

            // Hide departing slot during flight
            srcView.JarImages[m.FromSlot].enabled = false;

            var flyImg = CreateImage("FlyingJar", fxLayerRect, GetJarSprite(m.Flavor), true);
            flyImg.rectTransform.sizeDelta = jarSize;
            flyImg.rectTransform.pivot = new Vector2(0.5f, 0.30f);
            flyImg.rectTransform.position = srcView.GetSlotWorldPosition(m.FromSlot);

            flyingJars.Add((flyImg.rectTransform, srcView.GetSlotWorldPosition(m.FromSlot), dstView.GetSlotWorldPosition(m.ToSlot), i * jarHopStagger, jarHopArcHeight));
        }

        // Also animate remaining jars inside each tray that shift slots (compact) so they hop smoothly instead of snapping!
        void AddInternalShifts(JamTrayData oldData, JamTrayData newData, JamPackTrayView view, HashSet<int> departed, HashSet<int> arrived)
        {
            if (oldData == null || newData == null || newData.IsEmpty) return;
            var usedNewSlots = new HashSet<int>(arrived);
            int shiftIdx = 0;
            for (int oldSlot = 0; oldSlot < JamTrayData.Capacity; oldSlot++)
            {
                if (departed.Contains(oldSlot)) continue;
                JamFlavor f = oldData.Slots[oldSlot];
                if (f == JamFlavor.None) continue;

                // Prefer staying in place if same flavor is still at oldSlot and not taken
                int targetSlot = -1;
                if (!usedNewSlots.Contains(oldSlot) && newData.Slots[oldSlot] == f)
                {
                    targetSlot = oldSlot;
                }
                else
                {
                    for (int ns = 0; ns < JamTrayData.Capacity; ns++)
                    {
                        if (!usedNewSlots.Contains(ns) && newData.Slots[ns] == f)
                        {
                            targetSlot = ns;
                            break;
                        }
                    }
                }

                if (targetSlot < 0) continue;
                usedNewSlots.Add(targetSlot);
                if (targetSlot == oldSlot) continue;

                view.JarImages[oldSlot].enabled = false;
                var shiftImg = CreateImage("ShiftingJar", fxLayerRect, GetJarSprite(f), true);
                shiftImg.rectTransform.sizeDelta = jarSize;
                shiftImg.rectTransform.pivot = new Vector2(0.5f, 0.30f);
                Vector3 fromPos = view.GetSlotWorldPosition(oldSlot);
                Vector3 toPos = view.GetSlotWorldPosition(targetSlot);
                shiftImg.rectTransform.position = fromPos;

                float delay = 0.03f + shiftIdx * jarHopStagger;
                shiftIdx++;
                flyingJars.Add((shiftImg.rectTransform, fromPos, toPos, delay, jarHopArcHeight * 0.45f));
            }
        }

        AddInternalShifts(boardData[cellA.x, cellA.y], nextA, viewA, departedA, arrivedA);
        AddInternalShifts(boardData[cellB.x, cellB.y], nextB, viewB, departedB, arrivedB);

        float hopDuration = Mathf.Max(0.05f, jarHopDuration);
        float maxDelay = 0f;
        foreach (var fj in flyingJars)
            if (fj.delay > maxDelay) maxDelay = fj.delay;
        float totalTime = hopDuration + maxDelay;
        float elapsed = 0f;

        while (elapsed < totalTime)
        {
            elapsed += Time.deltaTime;
            foreach (var fj in flyingJars)
            {
                float t = Mathf.Clamp01((elapsed - fj.delay) / hopDuration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                Vector3 pos = Vector3.Lerp(fj.fromW, fj.toW, eased);
                pos.y += Mathf.Sin(t * Mathf.PI) * fj.arcHeight; // Juicy parabolic arc!
                fj.rect.position = pos;
                float s = 1f + 0.16f * Mathf.Sin(t * Mathf.PI);
                fj.rect.localScale = new Vector3(s, s, 1f);
            }
            yield return null;
        }

        foreach (var fj in flyingJars)
            Destroy(fj.rect.gameObject);

        if (nextA.IsEmpty)
            StartCoroutine(AnimateEmptyTrayShrinkOutCoroutine(viewA.Rect.position, viewA.Rect.sizeDelta));
        if (nextB.IsEmpty)
            StartCoroutine(AnimateEmptyTrayShrinkOutCoroutine(viewB.Rect.position, viewB.Rect.sizeDelta));

        boardData[cellA.x, cellA.y] = nextA.IsEmpty ? null : nextA;
        boardData[cellB.x, cellB.y] = nextB.IsEmpty ? null : nextB;

        RefreshCellView(cellA.x, cellA.y);
        RefreshCellView(cellB.x, cellB.y);
        AudioSettingsUI.PlayHaptic();

        if (trayTransferBounceScale > 1.001f)
        {
            // Only bounce a tray if at least one jar actually hopped INTO it!
            if (arrivedA.Count > 0 && boardData[cellA.x, cellA.y] != null)
                StartCoroutine(AnimateScalePunch(viewA.Rect, trayTransferBounceScale, trayTransferBounceDuration));
            if (arrivedB.Count > 0 && boardData[cellB.x, cellB.y] != null)
                StartCoroutine(AnimateScalePunch(viewB.Rect, trayTransferBounceScale, trayTransferBounceDuration));
        }

        if (jarHopPostDelay > 0f)
            yield return new WaitForSeconds(jarHopPostDelay);
    }

    private IEnumerator AnimateEmptyTrayShrinkOutCoroutine(Vector3 worldPos, Vector2 size)
    {
        if (fxLayerRect == null) yield break;
        Sprite sprite = jamTraySprite != null ? jamTraySprite : (jamTrayPrefab != null && jamTrayPrefab.TrayImage != null ? jamTrayPrefab.TrayImage.sprite : null);
        if (sprite == null) yield break;

        Image ghostTray = CreateImage("EmptyTrayShrinkFX", fxLayerRect, sprite, true);
        ghostTray.rectTransform.SetAsFirstSibling();
        ghostTray.rectTransform.sizeDelta = size;
        ghostTray.rectTransform.position = worldPos;
        ghostTray.rectTransform.localScale = Vector3.one;

        float dur = 0.22f;
        for (float t = 0f; t < dur; t += Time.deltaTime)
        {
            float p = Mathf.Clamp01(t / dur);
            // Subtle pop-up then smooth shrink to zero
            float scale = p < 0.22f
                ? Mathf.Lerp(1f, 1.06f, p / 0.22f)
                : Mathf.Lerp(1.06f, 0f, Mathf.Pow((p - 0.22f) / 0.78f, 1.8f));
            ghostTray.rectTransform.localScale = Vector3.one * scale;
            ghostTray.color = new Color(1f, 1f, 1f, Mathf.Lerp(1f, 0f, p * p));
            yield return null;
        }

        Destroy(ghostTray.gameObject);
    }

    // -------------------------------------------------------------------------
    // 2-Stage Seal: 6 Ruffled Cloth Caps -> Open Picnic Basket -> Closed Basket Fly!
    // -------------------------------------------------------------------------
    private IEnumerator AnimatePicnicBasketPackCoroutine(Vector2Int cell, JamFlavor flavor, Action onDone)
    {
        activePackingCount++;
        packingCells[cell.x, cell.y] = true;

        // Capture world position & clear tray data so other trays don't merge into it while packing,
        // while packingCells[x,y] prevents dropping a new tray onto this exact cell until the basket lifts off!
        JamPackTrayView trayView = boardViews[cell.x, cell.y];
        Vector3 cellWorldCenter = trayView.Rect.position;
        Vector2 traySize = trayView.Rect.sizeDelta;

        boardData[cell.x, cell.y] = null;
        RefreshCellView(cell.x, cell.y);

        // Spawn the open Picnic Basket underneath (hidden at scale 0 until Stage 2)
        var basketImg = CreateImage("PackingPicnicBasket", fxLayerRect, picnicBasketOpenSprite, true);
        Vector2 basketSize = new Vector2(traySize.x * basketPackScale, traySize.x * basketPackScale);
        basketImg.rectTransform.sizeDelta = basketSize;
        basketImg.rectTransform.position = cellWorldCenter;
        basketImg.rectTransform.anchoredPosition += new Vector2(0f, basketPackOffsetY);
        basketImg.rectTransform.localScale = Vector3.zero;

        // Spawn an EXACT prefab clone of the tray (including TrayFrontRim, exact JarSlot positions & ClothCaps)
        JamPackTrayView fxTray = SpawnTrayView(fxLayerRect, "PackingTrayFX", traySize);
        fxTray.Rect.position = cellWorldCenter;
        fxTray.Bind(new JamTrayData(new[] { flavor, flavor, flavor, flavor, flavor, flavor }));

        // Stage 1: Drop 6 cloth caps from above onto the jars while sitting inside the exact tray prefab
        for (int i = 0; i < JamTrayData.Capacity; i++)
        {
            Image cap = fxTray.CapImages[i];
            if (cap != null)
            {
                cap.sprite = GetCapSprite(flavor);
                cap.enabled = true;
                StartCoroutine(AnimateCapDropCoroutine(cap.rectTransform, 46f, 0.14f));
            }
            if (i % 2 == 0)
                FruitJamAudioManager.PlayCapClose();
            yield return new WaitForSeconds(0.025f);
        }
        // Wait until the 6th cap fully lands before detaching jars & shrinking the tray
        yield return new WaitForSeconds(0.18f);

        // Stage 2: Reparent the 6 capped jars directly to fxLayerRect (keeping exact world pos/scale),
        // destroy the tray shell, shrink-out the empty tray, and lift the 6 jars cleanly UP & SPLIT into 3 Left / 3 Right!
        var fxJars = new List<RectTransform>(JamTrayData.Capacity);
        for (int i = 0; i < JamTrayData.Capacity; i++)
        {
            RectTransform jarRt = fxTray.JarRoots[i];
            jarRt.SetParent(fxLayerRect, true);
            fxJars.Add(jarRt);
        }
        Destroy(fxTray.gameObject);

        StartCoroutine(AnimateEmptyTrayShrinkOutCoroutine(cellWorldCenter, traySize));
        StartCoroutine(AnimatePopFromZero(basketImg.rectTransform, 0.20f));

        Vector2 basketAnch = basketImg.rectTransform.anchoredPosition;
        Vector2 leftTargetAnch = basketAnch + new Vector2(-basketSize.x * 0.24f, -6f);
        Vector2 rightTargetAnch = basketAnch + new Vector2(basketSize.x * 0.24f, -6f);

        int[] leftOrder = { 0, 3, 1 };
        int[] rightOrder = { 2, 5, 4 };

        Vector2[] startAnch = new Vector2[JamTrayData.Capacity];
        Vector2[] hoverAnch = new Vector2[JamTrayData.Capacity];
        Vector3[] startScales = new Vector3[JamTrayData.Capacity];
        for (int step = 0; step < 3; step++)
        {
            int lIdx = leftOrder[step];
            int rIdx = rightOrder[step];
            startAnch[lIdx] = fxJars[lIdx].anchoredPosition;
            startAnch[rIdx] = fxJars[rIdx].anchoredPosition;
            startScales[lIdx] = fxJars[lIdx].localScale;
            startScales[rIdx] = fxJars[rIdx].localScale;
            // Hover high above the left & right basket openings (staggered vertically like a neat drop queue)
            hoverAnch[lIdx] = leftTargetAnch + new Vector2(-14f, 125f + step * 28f);
            hoverAnch[rIdx] = rightTargetAnch + new Vector2(14f, 125f + step * 28f);
        }

        float liftDur = 0.20f;
        for (float t = 0f; t < liftDur; t += Time.deltaTime)
        {
            float p = Mathf.Clamp01(t / liftDur);
            float easeOut = 1f - Mathf.Pow(1f - p, 3f);
            for (int i = 0; i < JamTrayData.Capacity; i++)
            {
                fxJars[i].anchoredPosition = Vector2.Lerp(startAnch[i], hoverAnch[i], easeOut);
                fxJars[i].localScale = startScales[i] * Mathf.Lerp(1f, 0.88f, easeOut);
            }
            yield return null;
        }

        // Stage 3: Drop the 3 left jars & 3 right jars one-by-one smoothly from above into the two open sides!
        var flightQueue = new List<(RectTransform rect, Vector2 fromAnch, Vector2 toAnch, Vector3 baseScale, float delay)>(6);
        float pairStagger = 0.095f;
        for (int step = 0; step < 3; step++)
        {
            int lIdx = leftOrder[step];
            int rIdx = rightOrder[step];
            flightQueue.Add((fxJars[lIdx], hoverAnch[lIdx], leftTargetAnch, startScales[lIdx], step * pairStagger));
            flightQueue.Add((fxJars[rIdx], hoverAnch[rIdx], rightTargetAnch, startScales[rIdx], step * pairStagger + 0.04f));
        }

        float dropDur = 0.24f;
        float totalDropTime = dropDur + 2 * pairStagger + 0.04f;
        for (float t = 0f; t < totalDropTime; t += Time.deltaTime)
        {
            for (int i = 0; i < flightQueue.Count; i++)
            {
                var item = flightQueue[i];
                if (item.rect == null) continue;
                float elapsed = t - item.delay;
                if (elapsed <= 0f) continue;

                float p = Mathf.Clamp01(elapsed / dropDur);
                float easeIn = p * p;
                item.rect.anchoredPosition = Vector2.Lerp(item.fromAnch, item.toAnch, easeIn);
                item.rect.localScale = item.baseScale * Mathf.Lerp(0.88f, 0.50f, p);
                if (p >= 1f)
                    item.rect.gameObject.SetActive(false);
            }
            yield return null;
        }
        foreach (var j in fxJars)
            if (j != null) Destroy(j.gameObject);

        // Stage 3: Snap lids shut + crack adjacent Crates + cut adjacent Ribbon Locks + check Flavor-Stamped Tile!
        basketImg.sprite = picnicBasketClosedSprite;
        FruitJamAudioManager.PlayBasketPack();
        AudioSettingsUI.PlayHaptic();
        BreakAdjacentCrates(cell);
        UnlockAdjacentRibbonTrays(cell);

        if (stampedTileFlavors[cell.x, cell.y] == flavor)
        {
            stampedTileFlavors[cell.x, cell.y] = JamFlavor.None;
            RefreshCellView(cell.x, cell.y);
            StartCoroutine(AnimateStampCollectCoroutine(cellWorldCenter, traySize, flavor));
        }

        yield return StartCoroutine(AnimateScalePunch(basketImg.rectTransform, 1.18f, 0.16f));

        // Basket is lifting off now — release this cell so player can drop new trays here!
        packingCells[cell.x, cell.y] = false;

        int goalIdx = FindGoalIndexForPackedBasket(flavor, out int decrementBy);
        if (goalIdx >= 0 && goalIdx < activeGoalRemaining.Count)
        {
            RectTransform targetSlotRt = GetActiveGoalTargetRect(goalIdx);
            Vector3 flyStart = basketImg.rectTransform.position;
            Vector3 flyEnd = targetSlotRt != null ? targetSlotRt.position : flyStart + Vector3.up * 400f;
            float flyDur = 0.36f;

            for (float t = 0f; t < flyDur; t += Time.deltaTime)
            {
                float p = Mathf.Clamp01(t / flyDur);
                float ease = p * p * (3f - 2f * p);
                Vector3 pos = Vector3.Lerp(flyStart, flyEnd, ease);
                pos.x += Mathf.Sin(p * Mathf.PI) * -38f;
                pos.y += Mathf.Sin(p * Mathf.PI) * 62f;
                basketImg.rectTransform.position = pos;
                basketImg.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 0.48f, ease);
                yield return null;
            }

            Destroy(basketImg.gameObject);
            if (goalIdx < activeGoalRemaining.Count)
            {
                activeGoalRemaining[goalIdx] = Mathf.Max(0, activeGoalRemaining[goalIdx] - decrementBy);
                if (activeGoalRemaining[goalIdx] > 0)
                    FruitJamAudioManager.PlayTargetHit();
            }

            RefreshHud();
            if (targetSlotRt != null) StartCoroutine(AnimateScalePunch(targetSlotRt, 1.20f, 0.16f));
            if (cachedMascotAnimator != null)
                cachedMascotAnimator.PlayCheer();
            else if (customerAvatarImage != null)
                StartCoroutine(AnimateScalePunch(customerAvatarImage.rectTransform, 1.12f, 0.18f));
        }
        else
        {
            // Non-order flavor cleared to free board space / break blockers: quick celebratory hop & shrink out!
            Vector3 startP = basketImg.rectTransform.position;
            float clearDur = 0.22f;
            for (float t = 0f; t < clearDur; t += Time.deltaTime)
            {
                float p = Mathf.Clamp01(t / clearDur);
                basketImg.rectTransform.position = startP + Vector3.up * (42f * Mathf.Sin(p * Mathf.PI * 0.5f));
                basketImg.rectTransform.localScale = Vector3.one * (1f - p * p);
                yield return null;
            }
            Destroy(basketImg.gameObject);
        }

        packedBasketsCount++;
        activePackingCount = Mathf.Max(0, activePackingCount - 1);
        if (AreAllOrderGoalsComplete() && !isLevelWon)
        {
            CompleteLevelWin();
        }
        else if (activePackingCount == 0 && !isResolving && !isLevelWon && !isLevelLost && !AnyShelfPieceFitsBoard())
        {
            TriggerLevelLose();
        }

        onDone?.Invoke();
    }

    private IEnumerator AnimateCapDropCoroutine(RectTransform capRt, float dropHeight, float duration)
    {
        if (capRt == null) yield break;
        Vector2 targetPos = capRt.anchoredPosition;
        Vector2 startPos = targetPos + new Vector2(0f, dropHeight);
        capRt.anchoredPosition = startPos;
        capRt.localScale = Vector3.one * 0.85f;

        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            if (capRt == null) yield break;
            float p = Mathf.Clamp01(t / duration);
            float ease = 1f - Mathf.Pow(1f - p, 2f);
            capRt.anchoredPosition = Vector2.Lerp(startPos, targetPos, ease);
            capRt.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, ease);
            yield return null;
        }
        if (capRt != null)
        {
            capRt.anchoredPosition = targetPos;
            capRt.localScale = Vector3.one;
        }
    }

    private void BreakAdjacentCrates(Vector2Int packedCell)
    {
        bool brokeAny = false;
        foreach (Vector2Int d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
        {
            Vector2Int nb = packedCell + d;
            if (!InBounds(nb) || crateHp[nb.x, nb.y] <= 0) continue;

            crateHp[nb.x, nb.y] = 0;
            brokeAny = true;
            StartCoroutine(AnimateCrateBreakCoroutine(nb));
        }
        if (brokeAny) FruitJamAudioManager.PlayCrateBreak();
    }

    private IEnumerator AnimateCrateBreakCoroutine(Vector2Int cell)
    {
        Image crate = crateViews[cell.x, cell.y];
        RectTransform rt = crate.rectTransform;
        float dur = 0.22f;
        for (float t = 0f; t < dur; t += Time.deltaTime)
        {
            float p = Mathf.Clamp01(t / dur);
            // Subtle pop-up then smooth shrink to zero (solid, no alpha fade)
            float scale = p < 0.22f
                ? Mathf.Lerp(1f, 1.06f, p / 0.22f)
                : Mathf.Lerp(1.06f, 0f, Mathf.Pow((p - 0.22f) / 0.78f, 1.8f));
            rt.localScale = Vector3.one * scale;
            yield return null;
        }
        rt.localScale = Vector3.one;
        crate.color = Color.white;
        crate.gameObject.SetActive(false);
    }

    private void UnlockAdjacentRibbonTrays(Vector2Int packedCell)
    {
        bool unlockedAny = false;
        foreach (Vector2Int d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
        {
            Vector2Int nb = packedCell + d;
            if (!InBounds(nb) || !ribbonLockedCells[nb.x, nb.y] || unlockingRibbonCells[nb.x, nb.y]) continue;

            unlockingRibbonCells[nb.x, nb.y] = true;
            unlockedAny = true;
            StartCoroutine(AnimateRibbonUnlockCoroutine(nb));
        }
        if (unlockedAny) FruitJamAudioManager.PlayRibbonUnlock();
    }

    private IEnumerator AnimateRibbonUnlockCoroutine(Vector2Int cell)
    {
        activePackingCount++;
        JamPackTrayView trayView = boardViews[cell.x, cell.y];

        // Stage 1: Box lid (CoverBox) lifts up and fades out cleanly!
        if (trayView != null && trayView.HasCoverBox)
        {
            RectTransform rt = trayView.CoverBoxRoot;
            CanvasGroup cg = rt.GetComponent<CanvasGroup>();
            if (cg == null) cg = rt.gameObject.AddComponent<CanvasGroup>();

            Vector3 baseScale = rt.localScale;
            Vector2 basePos = rt.anchoredPosition;
            cg.alpha = 1f;

            float lidDur = 0.32f;
            for (float t = 0f; t < lidDur; t += Time.deltaTime)
            {
                float p = Mathf.Clamp01(t / lidDur);
                float easeOut = 1f - Mathf.Pow(1f - p, 2.4f);
                float mult = p < 0.25f
                    ? Mathf.Lerp(1f, 1.06f, p / 0.25f)
                    : Mathf.Lerp(1.06f, 0.78f, (p - 0.25f) / 0.75f);
                rt.localScale = baseScale * mult;
                rt.anchoredPosition = basePos + new Vector2(0f, 115f * easeOut);
                cg.alpha = p < 0.22f ? 1f : Mathf.Clamp01(1f - (p - 0.22f) / 0.78f);
                yield return null;
            }

            rt.localScale = baseScale;
            rt.anchoredPosition = basePos;
            cg.alpha = 1f;
            trayView.SetCoverLocked(false);
        }
        else
        {
            Image lockImg = ribbonLockViews[cell.x, cell.y];
            if (lockImg != null)
            {
                RectTransform rt = lockImg.rectTransform;
                Vector2 basePos = rt.anchoredPosition;
                float dur = 0.26f;
                for (float t = 0f; t < dur; t += Time.deltaTime)
                {
                    float p = Mathf.Clamp01(t / dur);
                    float easeOut = 1f - Mathf.Pow(1f - p, 2.2f);
                    rt.anchoredPosition = basePos + new Vector2(0f, 95f * easeOut);
                    lockImg.color = new Color(1f, 1f, 1f, 1f - p);
                    yield return null;
                }
                rt.anchoredPosition = basePos;
                lockImg.color = Color.white;
                lockImg.gameObject.SetActive(false);
            }
        }

        // Short pause so player sees the freshly uncovered capped jars
        yield return new WaitForSeconds(0.06f);

        // Stage 2: Jar cloth caps fly up and disappear sequentially one by one!
        if (trayView != null && trayView.CapImages != null && fxLayerRect != null)
        {
            var capsToPop = new List<int>(JamTrayData.Capacity);
            for (int i = 0; i < JamTrayData.Capacity; i++)
            {
                if (i < trayView.CapImages.Length && trayView.CapImages[i] != null
                    && trayView.CapImages[i].enabled && trayView.CapImages[i].sprite != null)
                {
                    capsToPop.Add(i);
                }
            }

            if (capsToPop.Count > 0)
            {
                float capStagger = 0.065f;
                float capDur = 0.26f;
                for (int idx = 0; idx < capsToPop.Count; idx++)
                {
                    int slotIdx = capsToPop[idx];
                    Image capImg = trayView.CapImages[slotIdx];
                    if (capImg != null && capImg.enabled && capImg.sprite != null)
                    {
                        float tiltDir = (idx % 2 == 0) ? 1f : -1f;
                        StartCoroutine(AnimateSingleCapFlyOffCoroutine(capImg, capDur, tiltDir));
                    }
                    if (idx < capsToPop.Count - 1)
                        yield return new WaitForSeconds(capStagger);
                }
                // Wait for the last cap to finish flying away
                yield return new WaitForSeconds(capDur);
            }
        }

        // Stage 3: Unlock cell completely and trigger auto-hop consolidation!
        ribbonLockedCells[cell.x, cell.y] = false;
        unlockingRibbonCells[cell.x, cell.y] = false;
        RefreshCellView(cell.x, cell.y);
        activePackingCount = Mathf.Max(0, activePackingCount - 1);

        if (isResolving)
            queuedResolveCell = cell;
        else if (!isLevelWon && !isLevelLost)
            StartCoroutine(ResolveBoardChainCoroutine(cell));
    }

    private IEnumerator AnimateSingleCapFlyOffCoroutine(Image sourceCap, float duration, float tiltDir)
    {
        if (sourceCap == null || fxLayerRect == null) yield break;

        Vector3[] corners = new Vector3[4];
        sourceCap.rectTransform.GetWorldCorners(corners);
        Vector3 localBL = fxLayerRect.InverseTransformPoint(corners[0]);
        Vector3 localTR = fxLayerRect.InverseTransformPoint(corners[2]);
        Vector2 exactSize = new Vector2(Mathf.Abs(localTR.x - localBL.x), Mathf.Abs(localTR.y - localBL.y));
        Vector2 startPos = (Vector2)((localBL + localTR) * 0.5f);

        Sprite capSp = sourceCap.sprite;
        sourceCap.enabled = false;

        var flyCap = CreateImage("FlyingUnlockCap", fxLayerRect, capSp, true);
        RectTransform rt = flyCap.rectTransform;
        rt.anchoredPosition = startPos;
        rt.sizeDelta = exactSize;

        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float p = Mathf.Clamp01(t / duration);
            float easeOut = 1f - Mathf.Pow(1f - p, 2.3f);
            float scale = p < 0.25f
                ? Mathf.Lerp(1f, 1.16f, p / 0.25f)
                : Mathf.Lerp(1.16f, 0.55f, (p - 0.25f) / 0.75f);

            rt.anchoredPosition = startPos + new Vector2(tiltDir * 10f * easeOut, 88f * easeOut);
            rt.localScale = Vector3.one * scale;
            rt.localRotation = Quaternion.Euler(0f, 0f, tiltDir * 15f * easeOut);
            flyCap.color = new Color(1f, 1f, 1f, p < 0.30f ? 1f : Mathf.Clamp01(1f - (p - 0.30f) / 0.70f));
            yield return null;
        }

        Destroy(flyCap.gameObject);
    }

    private bool AreAllOrderGoalsComplete()
    {
        if (activeGoalRemaining.Count == 0)
            return currentLevel != null && packedBasketsCount >= currentLevel.TargetBaskets;
        for (int i = 0; i < activeGoalRemaining.Count; i++)
            if (activeGoalRemaining[i] > 0) return false;
        return true;
    }

    private int FindGoalIndexForPackedBasket(JamFlavor flavor, out int decrementBy)
    {
        decrementBy = 0;
        if (currentLevel == null || currentLevel.OrderGoals == null) return -1;
        // 1. Check unfinished Specific Flavor goal first: 1 completed 6/6 pack of that flavor subtracts 1!
        for (int i = 0; i < currentLevel.OrderGoals.Count; i++)
        {
            var g = currentLevel.OrderGoals[i];
            if (g.Kind == JamGoalKind.FlavorJars && g.Flavor == flavor
                && i < activeGoalRemaining.Count && activeGoalRemaining[i] > 0)
            {
                decrementBy = 1;
                return i;
            }
        }
        // 2. Check unfinished Generic Picnic Baskets goal: 1 completed 6/6 pack subtracts 1!
        for (int i = 0; i < currentLevel.OrderGoals.Count; i++)
        {
            var g = currentLevel.OrderGoals[i];
            if (g.Kind == JamGoalKind.PicnicBaskets
                && i < activeGoalRemaining.Count && activeGoalRemaining[i] > 0)
            {
                decrementBy = 1;
                return i;
            }
        }
        return -1;
    }

    private int FindStampGoalIndex(JamFlavor matchedFlavor = JamFlavor.None)
    {
        if (currentLevel == null || currentLevel.OrderGoals == null) return -1;
        for (int i = 0; i < currentLevel.OrderGoals.Count; i++)
        {
            var g = currentLevel.OrderGoals[i];
            if (g.Kind == JamGoalKind.StampedTiles && (matchedFlavor == JamFlavor.None || g.Flavor == JamFlavor.None || g.Flavor == matchedFlavor))
                return i;
        }
        for (int i = 0; i < currentLevel.OrderGoals.Count; i++)
        {
            if (currentLevel.OrderGoals[i].Kind == JamGoalKind.StampedTiles) return i;
        }
        return -1;
    }

    private IEnumerator AnimateStampCollectCoroutine(Vector3 worldStart, Vector2 baseSize, JamFlavor matchedFlavor)
    {
        if (fxLayerRect == null) yield break;
        activePackingCount++;
        FruitJamAudioManager.PlayFruitSliceCollect();

        Sprite sliceSp = GetFruitSliceTileSprite(matchedFlavor, out bool hasDedicatedSlice);
        var flyStamp = CreateImage("FlyingStampTile", fxLayerRect, sliceSp, true);
        flyStamp.rectTransform.sizeDelta = new Vector2(baseSize.x * stampTileScale, baseSize.x * stampTileScale);
        flyStamp.rectTransform.position = worldStart;

        if (!hasDedicatedSlice)
        {
            var emb = CreateImage("Emblem", flyStamp.rectTransform, GetJarSprite(matchedFlavor), true);
            emb.rectTransform.sizeDelta = new Vector2(baseSize.x * 0.48f, baseSize.x * 0.48f);
        }

        int stampGoalIdx = FindStampGoalIndex(matchedFlavor);
        RectTransform targetRt = GetActiveGoalTargetRect(stampGoalIdx);
        Vector3 flyEnd = targetRt != null ? targetRt.position : worldStart + Vector3.up * 420f;

        float dur = 0.38f;
        for (float t = 0f; t < dur; t += Time.deltaTime)
        {
            float p = Mathf.Clamp01(t / dur);
            float ease = p * p * (3f - 2f * p);
            Vector3 pos = Vector3.Lerp(worldStart, flyEnd, ease);
            pos.x += Mathf.Sin(p * Mathf.PI) * 42f;
            pos.y += Mathf.Sin(p * Mathf.PI) * 75f;
            flyStamp.rectTransform.position = pos;
            flyStamp.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.06f, 0.52f, ease);
            yield return null;
        }

        Destroy(flyStamp.gameObject);
        if (stampGoalIdx >= 0 && stampGoalIdx < activeGoalRemaining.Count)
        {
            activeGoalRemaining[stampGoalIdx] = Mathf.Max(0, activeGoalRemaining[stampGoalIdx] - 1);
            if (activeGoalRemaining[stampGoalIdx] > 0)
                FruitJamAudioManager.PlayTargetHit();
        }

        RefreshHud();
        if (targetRt != null) StartCoroutine(AnimateScalePunch(targetRt, 1.22f, 0.16f));

        activePackingCount = Mathf.Max(0, activePackingCount - 1);
        if (AreAllOrderGoalsComplete() && !isLevelWon)
        {
            CompleteLevelWin();
        }
    }

    private void OnValidate()
    {
        RefreshActiveDoneTicksLayout();
        if (!Application.isPlaying || tableRect == null) return;
        for (int r = 0; r < GridSize; r++)
        {
            Vector2 traySize = GetCellTraySize(r);
            for (int c = 0; c < GridSize; c++)
            {
                Vector2 pos = GetCellLocalPosInTable(c, r);
                Image crate = crateViews[c, r];
                if (crate != null)
                {
                    crate.rectTransform.anchoredPosition = pos + new Vector2(0f, crateBlockerOffsetY);
                    crate.rectTransform.sizeDelta = new Vector2(traySize.x * crateBlockerScale, traySize.x * crateBlockerScale);
                }
                Image stamp = stampBaseViews[c, r];
                if (stamp != null)
                {
                    stamp.rectTransform.anchoredPosition = pos;
                    stamp.rectTransform.sizeDelta = new Vector2(traySize.x * stampTileScale, traySize.x * stampTileScale);
                }
                Image lk = ribbonLockViews[c, r];
                if (lk != null)
                {
                    lk.rectTransform.anchoredPosition = pos;
                    lk.rectTransform.sizeDelta = ribbonLockOverlaySprite != null
                        ? new Vector2(traySize.x * ribbonLockScale, traySize.y * ribbonLockScale)
                        : new Vector2(traySize.x * 1.04f, traySize.y * 0.36f);
                }
            }
        }
        RefreshAllBoardViews();
        RefreshShelfViews();
        RefreshHud();
    }

    // Level Start Intro: Board trays pop & drop in with a diagonal wave while shelf trays slide in from the right
    private IEnumerator AnimateLevelIntroCoroutine()
    {
        isShelfRefilling = true;

        // Gather active board trays in diagonal wave order (top-left to bottom-right)
        var boardEntries = new List<(RectTransform rt, Vector2 basePos, Vector3 baseScale)>();
        for (int wave = 0; wave <= (GridSize - 1) * 2; wave++)
        {
            for (int r = 0; r < GridSize; r++)
            {
                int c = wave - r;
                if (c < 0 || c >= GridSize) continue;
                var view = boardViews[c, r];
                if (view != null && view.gameObject.activeSelf)
                {
                    RectTransform rt = view.Rect;
                    boardEntries.Add((rt, rt.anchoredPosition, rt.localScale));
                }
                var crate = crateViews[c, r];
                if (crate != null && crate.gameObject.activeSelf)
                {
                    RectTransform crt = crate.rectTransform;
                    boardEntries.Add((crt, crt.anchoredPosition, crt.localScale));
                }
                var lk = ribbonLockViews[c, r];
                if (lk != null && lk.gameObject.activeSelf)
                {
                    RectTransform lrt = lk.rectTransform;
                    boardEntries.Add((lrt, lrt.anchoredPosition, lrt.localScale));
                }
            }
        }

        // Prepare initial states: board trays hidden & lifted slightly; shelf trays off-screen to the right
        float boardDropY = boardIntroDropY;
        float boardPopDur = Mathf.Max(0.05f, boardIntroPopDuration);
        float boardStagger = Mathf.Max(0f, boardIntroStagger);
        foreach (var entry in boardEntries)
        {
            entry.rt.localScale = Vector3.zero;
            entry.rt.anchoredPosition = entry.basePos + new Vector2(0f, boardDropY);
        }

        float startOffsetX = shelfSlideStartOffsetX;
        float slideDur = Mathf.Max(0.05f, shelfSlideDuration);
        float stagger = Mathf.Max(0f, shelfSlideStagger);
        float shelfStartDelay = boardEntries.Count > 0 ? 0.08f : 0f;

        Vector2[] priBase = new Vector2[ShelfCount];
        Vector2[] secBase = new Vector2[ShelfCount];
        for (int i = 0; i < ShelfCount; i++)
        {
            if (shelfPrimaryViews[i] != null) priBase[i] = shelfPrimaryViews[i].Rect.anchoredPosition;
            if (shelfSecondaryViews[i] != null) secBase[i] = shelfSecondaryViews[i].Rect.anchoredPosition;
            if (shelfPrimaryViews[i] != null && shelfPrimaryViews[i].gameObject.activeSelf)
                shelfPrimaryViews[i].Rect.anchoredPosition = priBase[i] + new Vector2(startOffsetX, 0f);
            if (shelfSecondaryViews[i] != null && shelfSecondaryViews[i].gameObject.activeSelf)
                shelfSecondaryViews[i].Rect.anchoredPosition = secBase[i] + new Vector2(startOffsetX, 0f);
        }

        float boardTotalDur = boardEntries.Count > 0 ? boardPopDur + boardStagger * (boardEntries.Count - 1) : 0f;
        float shelfTotalDur = shelfStartDelay + slideDur + stagger * (ShelfCount - 1);
        float totalDur = Mathf.Max(boardTotalDur, shelfTotalDur);

        for (float t = 0f; t < totalDur; t += Time.deltaTime)
        {
            // Animate board trays (pop + drop settle)
            for (int i = 0; i < boardEntries.Count; i++)
            {
                var entry = boardEntries[i];
                if (entry.rt == null) continue;
                float p = Mathf.Clamp01((t - i * boardStagger) / boardPopDur);
                if (p <= 0f)
                {
                    entry.rt.localScale = Vector3.zero;
                    entry.rt.anchoredPosition = entry.basePos + new Vector2(0f, boardDropY);
                    continue;
                }
                float c1 = 1.45f;
                float c3 = c1 + 1f;
                float easeBack = 1f + c3 * Mathf.Pow(p - 1f, 3f) + c1 * Mathf.Pow(p - 1f, 2f);
                float easeOut = 1f - Mathf.Pow(1f - p, 3f);
                entry.rt.localScale = entry.baseScale * easeBack;
                entry.rt.anchoredPosition = entry.basePos + new Vector2(0f, Mathf.Lerp(boardDropY, 0f, easeOut));
            }

            // Animate shelf trays (identical slide-in from right as refill, preserving Domino offsets)
            for (int i = 0; i < ShelfCount; i++)
            {
                if (shelfPrimaryViews[i] == null || !shelfPrimaryViews[i].gameObject.activeSelf) continue;
                float p = Mathf.Clamp01((t - shelfStartDelay - i * stagger) / slideDur);
                float c1 = shelfSlideOvershoot;
                float c3 = c1 + 1f;
                float ease = p <= 0f ? 0f : (1f + c3 * Mathf.Pow(p - 1f, 3f) + c1 * Mathf.Pow(p - 1f, 2f));
                Vector2 dx = new Vector2(Mathf.LerpUnclamped(startOffsetX, 0f, ease), 0f);
                shelfPrimaryViews[i].Rect.anchoredPosition = priBase[i] + dx;
                if (shelfSecondaryViews[i] != null && shelfSecondaryViews[i].gameObject.activeSelf)
                    shelfSecondaryViews[i].Rect.anchoredPosition = secBase[i] + dx;
            }

            yield return null;
        }

        // Snap final positions & scales cleanly
        foreach (var entry in boardEntries)
        {
            if (entry.rt == null) continue;
            entry.rt.localScale = entry.baseScale;
            entry.rt.anchoredPosition = entry.basePos;
        }
        RefreshShelfViews();

        isShelfRefilling = false;
    }

    // Coffee Pack-style Refill: Shelf stays completely still while the 3 trays slide in one-by-one from the right
    private IEnumerator AnimateCrateShelfRefillCoroutine()
    {
        isShelfRefilling = true;
        FruitJamAudioManager.PlayShelfRefill();
        for (int i = 0; i < ShelfCount; i++)
            shelfPieces[i] = GenerateSmartSpawnPiece();
        RefreshShelfViews();

        float startOffsetX = shelfSlideStartOffsetX;
        float slideDur = Mathf.Max(0.05f, shelfSlideDuration);
        float stagger = Mathf.Max(0f, shelfSlideStagger);

        Vector2[] priBase = new Vector2[ShelfCount];
        Vector2[] secBase = new Vector2[ShelfCount];
        for (int i = 0; i < ShelfCount; i++)
        {
            if (shelfPrimaryViews[i] != null) priBase[i] = shelfPrimaryViews[i].Rect.anchoredPosition;
            if (shelfSecondaryViews[i] != null) secBase[i] = shelfSecondaryViews[i].Rect.anchoredPosition;
            if (shelfPrimaryViews[i] != null && shelfPrimaryViews[i].gameObject.activeSelf)
                shelfPrimaryViews[i].Rect.anchoredPosition = priBase[i] + new Vector2(startOffsetX, 0f);
            if (shelfSecondaryViews[i] != null && shelfSecondaryViews[i].gameObject.activeSelf)
                shelfSecondaryViews[i].Rect.anchoredPosition = secBase[i] + new Vector2(startOffsetX, 0f);
        }

        float totalDur = slideDur + stagger * (ShelfCount - 1);
        for (float t = 0f; t < totalDur; t += Time.deltaTime)
        {
            for (int i = 0; i < ShelfCount; i++)
            {
                if (shelfPrimaryViews[i] == null || !shelfPrimaryViews[i].gameObject.activeSelf) continue;

                float p = Mathf.Clamp01((t - i * stagger) / slideDur);
                // Smooth EaseOutBack (subtle settle) so each tray glides into its slot cleanly
                float c1 = shelfSlideOvershoot;
                float c3 = c1 + 1f;
                float ease = p <= 0f ? 0f : (1f + c3 * Mathf.Pow(p - 1f, 3f) + c1 * Mathf.Pow(p - 1f, 2f));
                Vector2 dx = new Vector2(Mathf.LerpUnclamped(startOffsetX, 0f, ease), 0f);
                shelfPrimaryViews[i].Rect.anchoredPosition = priBase[i] + dx;
                if (shelfSecondaryViews[i] != null && shelfSecondaryViews[i].gameObject.activeSelf)
                    shelfSecondaryViews[i].Rect.anchoredPosition = secBase[i] + dx;
            }
            yield return null;
        }

        RefreshShelfViews();
        isShelfRefilling = false;
    }

    // -------------------------------------------------------------------------
    // Win, Reward (End-of-Level ONLY!), & Boosters
    // -------------------------------------------------------------------------
    private void CompleteLevelWin()
    {
        if (isLevelWon) return;
        isLevelWon = true;

        // STRICT DESIGN RULE: Award coins ONLY once upon completing the level!
        coins += currentLevel.RewardCoins;
        PlayerPrefs.SetInt(CoinsPrefKey, coins);
        QuestProgressStore.AddCoinsEarned(currentLevel.RewardCoins);
        if (tutorialCustomLevel == null)
            PlayerPrefs.SetInt(LevelPrefKey, currentLevelNum + 1);
        PlayerPrefs.Save();

        RefreshHud();

        if (winModalAnimator != null)
        {
            winModalAnimator.ShowWin(currentLevel.RewardCoins, NextLevel, ClaimDoubleWinCoinsAndNext);
            return;
        }

        FruitJamAudioManager.PlayWinPopup();

        if (winRewardText != null) winRewardText.text = $"+{currentLevel.RewardCoins} Xu";
        if (winSubtitleText != null) winSubtitleText.text = $"Hoàn thành đơn hàng: {currentLevel.FormatGoalsSummaryVi()}!";

        bool canBonus = Application.CanStreamedLevelBeLoaded("FruitHarvest") && (currentLevelNum % 3 == 0);
        if (winBonusHarvestBtn != null) winBonusHarvestBtn.gameObject.SetActive(canBonus);

        winModalObj.transform.SetAsLastSibling();
        winModalObj.SetActive(true);
    }

    private void ClaimDoubleWinCoinsAndNext(int bonusCoins)
    {
        if (bonusCoins > 0)
        {
            coins += bonusCoins;
            PlayerPrefs.SetInt(CoinsPrefKey, coins);
            QuestProgressStore.AddCoinsEarned(bonusCoins);
            PlayerPrefs.Save();
            RefreshHud();
        }
        NextLevel();
    }

    private bool TrySpendBooster(ref int freeCount, string prefKey)
    {
        if (freeCount <= 0)
            return false;

        freeCount--;
        PlayerPrefs.SetInt(prefKey, freeCount);
        PlayerPrefs.Save();
        RefreshHud();
        return true;
    }

    private void OnBoosterRerollClicked()
    {
        if (IsInputLocked() || tutorialLockBoosters || freeRerolls <= 0) return;
        if (isClearTargetMode) ExitClearTargetMode();
        if (isSwapTargetMode) ExitSwapTargetMode();
        if (!TrySpendBooster(ref freeRerolls, BoosterRerollPrefKey)) return;
        QuestProgressStore.AddShuffleUsed(1);
        FruitJamAudioManager.PlayBoosterShuffle();
        AudioSettingsUI.PlayHaptic();
        StartCoroutine(BoosterRerollRoutine());
    }

    private IEnumerator BoosterRerollRoutine()
    {
        isResolving = true;
        // Quickly slide/shrink current shelf trays away before dealing 3 fresh smart trays!
        float outDur = 0.16f;
        Vector3[] priScales = new Vector3[ShelfCount];
        Vector3[] secScales = new Vector3[ShelfCount];
        for (int i = 0; i < ShelfCount; i++)
        {
            if (shelfPrimaryViews[i] != null) priScales[i] = shelfPrimaryViews[i].Rect.localScale;
            if (shelfSecondaryViews[i] != null) secScales[i] = shelfSecondaryViews[i].Rect.localScale;
        }
        for (float t = 0f; t < outDur; t += Time.deltaTime)
        {
            float s = 1f - Mathf.Clamp01(t / outDur);
            for (int i = 0; i < ShelfCount; i++)
            {
                if (shelfPrimaryViews[i] != null && shelfPrimaryViews[i].gameObject.activeSelf)
                    shelfPrimaryViews[i].Rect.localScale = priScales[i] * s;
                if (shelfSecondaryViews[i] != null && shelfSecondaryViews[i].gameObject.activeSelf)
                    shelfSecondaryViews[i].Rect.localScale = secScales[i] * s;
            }
            yield return null;
        }

        yield return StartCoroutine(AnimateCrateShelfRefillCoroutine());
        isResolving = false;
    }

    private bool IsCellClearableByBroom(int c, int r)
    {
        if (c < 0 || c >= GridSize || r < 0 || r >= GridSize) return false;
        if (packingCells[c, r] || unlockingRibbonCells[c, r]) return false;
        return crateHp[c, r] > 0 || boardData[c, r] != null;
    }

    private void EnterClearTargetMode()
    {
        isClearTargetMode = true;
        selectedShelfIndex = -1;
        RefreshShelfViews();

        // Highlight every clearable tray / crate / locked tray on the 4x4 board in inviting warm amber!
        Color targetGlow = new Color(1f, 0.72f, 0.14f, 0.48f);
        for (int r = 0; r < GridSize; r++)
        {
            for (int c = 0; c < GridSize; c++)
            {
                if (highlightTiles[c, r] != null)
                    highlightTiles[c, r].color = IsCellClearableByBroom(c, r) ? targetGlow : new Color(1f, 1f, 1f, 0f);
            }
        }
        if (clearButton != null)
        {
            var img = clearButton.GetComponent<Image>();
            if (img != null) img.color = new Color(1f, 0.90f, 0.56f, 1f);
        }
    }

    private void ExitClearTargetMode()
    {
        isClearTargetMode = false;
        ClearHighlights();
        RefreshBoosterButtonsUi();
    }

    private void OnBoosterClearTileClicked()
    {
        if (IsInputLocked() || tutorialLockBoosters) return;
        if (isSwapTargetMode) ExitSwapTargetMode();

        // Clicking Broom again cancels target selection cleanly without spending a charge
        if (isClearTargetMode)
        {
            ExitClearTargetMode();
            return;
        }

        if (freeClears <= 0) return;

        bool hasAnyTarget = false;
        for (int r = 0; r < GridSize && !hasAnyTarget; r++)
            for (int c = 0; c < GridSize && !hasAnyTarget; c++)
                if (IsCellClearableByBroom(c, r)) hasAnyTarget = true;

        if (!hasAnyTarget)
        {
            if (clearButton != null)
                StartCoroutine(AnimateScalePunch(clearButton.GetComponent<RectTransform>(), 1.12f, 0.16f));
            return;
        }

        AudioSettingsUI.PlayHaptic();
        FruitJamAudioManager.PlayUiClick();
        EnterClearTargetMode();
    }

    private IEnumerator AnimateBroomSweepCellCoroutine(Vector2Int cell)
    {
        isResolving = true;
        FruitJamAudioManager.PlayBoosterBroom();
        AudioSettingsUI.PlayHaptic();

        RectTransform animTarget = null;
        if (crateHp[cell.x, cell.y] > 0 && crateViews[cell.x, cell.y] != null)
            animTarget = crateViews[cell.x, cell.y].rectTransform;
        else if (boardViews[cell.x, cell.y] != null && boardViews[cell.x, cell.y].gameObject.activeSelf)
            animTarget = boardViews[cell.x, cell.y].Rect;

        if (animTarget != null)
        {
            Vector2 basePos = animTarget.anchoredPosition;
            Vector3 baseScale = animTarget.localScale;
            float dur = 0.26f;
            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                float p = Mathf.Clamp01(t / dur);
                float scale = p < 0.22f
                    ? Mathf.Lerp(1f, 1.12f, p / 0.22f)
                    : Mathf.Lerp(1.12f, 0f, Mathf.Pow((p - 0.22f) / 0.78f, 1.6f));
                animTarget.localScale = baseScale * scale;
                animTarget.anchoredPosition = basePos + new Vector2(Mathf.Sin(p * Mathf.PI * 2f) * 16f, p * 54f);
                animTarget.localRotation = Quaternion.Euler(0f, 0f, p * 28f);
                yield return null;
            }
            animTarget.anchoredPosition = basePos;
            animTarget.localScale = baseScale;
            animTarget.localRotation = Quaternion.identity;
        }

        // Clear whatever occupied that cell (Crate Blocker, Ribbon-Locked Tray, or regular Tray!)
        crateHp[cell.x, cell.y] = 0;
        ribbonLockedCells[cell.x, cell.y] = false;
        boardData[cell.x, cell.y] = null;
        RefreshCellView(cell.x, cell.y);

        isResolving = false;
    }

    private bool IsCellSwappableTray(int c, int r)
    {
        if (c < 0 || c >= GridSize || r < 0 || r >= GridSize) return false;
        if (crateHp[c, r] > 0 || ribbonLockedCells[c, r] || packingCells[c, r] || unlockingRibbonCells[c, r]) return false;
        return boardData[c, r] != null;
    }

    private bool IsCellValidSwapDestination(int c, int r, Vector2Int firstCell)
    {
        if (c < 0 || c >= GridSize || r < 0 || r >= GridSize) return false;
        if (c == firstCell.x && r == firstCell.y) return false;
        if (crateHp[c, r] > 0 || ribbonLockedCells[c, r] || packingCells[c, r] || unlockingRibbonCells[c, r]) return false;
        // Supports both swapping 2 unlocked trays AND moving a tray to any empty non-crate cell!
        return true;
    }

    private bool HasAnyValidSwapMove()
    {
        int swappableCount = 0;
        int emptyCellCount = 0;
        for (int r = 0; r < GridSize; r++)
        {
            for (int c = 0; c < GridSize; c++)
            {
                if (crateHp[c, r] > 0 || ribbonLockedCells[c, r] || packingCells[c, r] || unlockingRibbonCells[c, r]) continue;
                if (boardData[c, r] != null) swappableCount++;
                else emptyCellCount++;
            }
        }
        return swappableCount >= 1 && (swappableCount >= 2 || emptyCellCount >= 1);
    }

    private void ClearSwapSelectionVisual()
    {
        if (!swapVisualCell.HasValue) return;
        Vector2Int prev = swapVisualCell.Value;
        JamPackTrayView v = boardViews[prev.x, prev.y];
        if (v != null)
        {
            v.Rect.anchoredPosition = swapVisualBasePos;
            v.Rect.localScale = swapVisualBaseScale;
        }
        swapVisualCell = null;
    }

    private void ApplySwapSelectionVisual(Vector2Int cell)
    {
        ClearSwapSelectionVisual();
        JamPackTrayView v = boardViews[cell.x, cell.y];
        if (v == null || !v.gameObject.activeSelf) return;

        swapVisualCell = cell;
        swapVisualBasePos = v.Rect.anchoredPosition;
        swapVisualBaseScale = v.Rect.localScale;
        v.Rect.anchoredPosition = swapVisualBasePos + new Vector2(0f, 14f);
        v.Rect.localScale = swapVisualBaseScale * 1.07f;
    }

    private void RefreshSwapHighlights()
    {
        Color sourceTrayGlow = new Color(0.28f, 0.78f, 1f, 0.44f);
        Color selectedGlow = new Color(1f, 0.80f, 0.16f, 0.56f);
        Color destTrayGlow = new Color(0.28f, 0.78f, 1f, 0.46f);
        Color destEmptyGlow = new Color(0.36f, 0.90f, 0.56f, 0.34f);
        Color clear = new Color(1f, 1f, 1f, 0f);

        for (int r = 0; r < GridSize; r++)
        {
            for (int c = 0; c < GridSize; c++)
            {
                if (highlightTiles[c, r] == null) continue;
                if (!swapFirstCell.HasValue)
                {
                    highlightTiles[c, r].color = IsCellSwappableTray(c, r) ? sourceTrayGlow : clear;
                }
                else
                {
                    Vector2Int first = swapFirstCell.Value;
                    if (c == first.x && r == first.y)
                        highlightTiles[c, r].color = selectedGlow;
                    else if (IsCellValidSwapDestination(c, r, first))
                        highlightTiles[c, r].color = boardData[c, r] != null ? destTrayGlow : destEmptyGlow;
                    else
                        highlightTiles[c, r].color = clear;
                }
            }
        }
    }

    private void EnterSwapTargetMode()
    {
        isSwapTargetMode = true;
        swapFirstCell = null;
        ClearSwapSelectionVisual();
        selectedShelfIndex = -1;
        RefreshShelfViews();
        RefreshSwapHighlights();
        RefreshBoosterButtonsUi();
    }

    private void ExitSwapTargetMode()
    {
        isSwapTargetMode = false;
        swapFirstCell = null;
        ClearSwapSelectionVisual();
        ClearHighlights();
        RefreshBoosterButtonsUi();
    }

    private void OnBoosterSwapClicked()
    {
        if (IsInputLocked() || tutorialLockBoosters) return;
        if (isClearTargetMode) ExitClearTargetMode();

        // Clicking Swap again cancels target selection cleanly without spending a charge
        if (isSwapTargetMode)
        {
            ExitSwapTargetMode();
            return;
        }

        if (freeMagnets <= 0) return;

        if (!HasAnyValidSwapMove())
        {
            if (magnetButton != null)
                StartCoroutine(AnimateScalePunch(magnetButton.GetComponent<RectTransform>(), 1.12f, 0.16f));
            return;
        }

        AudioSettingsUI.PlayHaptic();
        FruitJamAudioManager.PlayUiClick();
        EnterSwapTargetMode();
    }

    private void HandleSwapCellTap(Vector2Int tappedCell)
    {
        // Step 1: Pick the first unlocked tray to move/swap
        if (!swapFirstCell.HasValue)
        {
            if (!IsCellSwappableTray(tappedCell.x, tappedCell.y)) return;
            swapFirstCell = tappedCell;
            ApplySwapSelectionVisual(tappedCell);
            RefreshSwapHighlights();
            FruitJamAudioManager.PlayUiClick();
            AudioSettingsUI.PlayHaptic();
            return;
        }

        Vector2Int firstCell = swapFirstCell.Value;

        // Tapping the same tray again deselects it (lets player pick another tray without spending)
        if (tappedCell == firstCell)
        {
            swapFirstCell = null;
            ClearSwapSelectionVisual();
            RefreshSwapHighlights();
            FruitJamAudioManager.PlayUiClick();
            AudioSettingsUI.PlayHaptic();
            return;
        }

        // Step 2: Tap another unlocked tray (Swap 2 trays) OR an empty cell (Move tray)
        if (!IsCellValidSwapDestination(tappedCell.x, tappedCell.y, firstCell)) return;

        ExitSwapTargetMode();
        if (!TrySpendBooster(ref freeMagnets, BoosterMagnetPrefKey)) return;
        QuestProgressStore.AddSwapUsed(1);
        StartCoroutine(AnimateSwapTraysCoroutine(firstCell, tappedCell));
    }

    private IEnumerator AnimateSwapTraysCoroutine(Vector2Int cellA, Vector2Int cellB)
    {
        isResolving = true;
        FruitJamAudioManager.PlayBoosterSwap();
        AudioSettingsUI.PlayHaptic();

        JamTrayData dataA = boardData[cellA.x, cellA.y];
        JamTrayData dataB = boardData[cellB.x, cellB.y];

        TryGetBoardCellWorldPos(cellA, out Vector3 worldA);
        TryGetBoardCellWorldPos(cellB, out Vector3 worldB);
        Vector2 sizeA = GetCellTraySize(cellA.y);
        Vector2 sizeB = GetCellTraySize(cellB.y);

        if (boardViews[cellA.x, cellA.y] != null) boardViews[cellA.x, cellA.y].gameObject.SetActive(false);
        if (boardViews[cellB.x, cellB.y] != null) boardViews[cellB.x, cellB.y].gameObject.SetActive(false);

        if (fxLayerRect != null && dataA != null)
        {
            Vector2 posA = fxLayerRect.InverseTransformPoint(worldA);
            Vector2 posB = fxLayerRect.InverseTransformPoint(worldB);

            JamPackTrayView ghostA = SpawnTrayView(fxLayerRect, "SwapGhostA", sizeA);
            ghostA.Bind(dataA);
            ghostA.Rect.anchoredPosition = posA;
            Vector3 scaleA0 = ghostA.Rect.localScale;
            Vector3 scaleA1 = scaleA0 * (sizeB.x / Mathf.Max(1f, sizeA.x));

            JamPackTrayView ghostB = null;
            Vector3 scaleB0 = Vector3.one;
            Vector3 scaleB1 = Vector3.one;
            if (dataB != null)
            {
                ghostB = SpawnTrayView(fxLayerRect, "SwapGhostB", sizeB);
                ghostB.Bind(dataB);
                ghostB.Rect.anchoredPosition = posB;
                scaleB0 = ghostB.Rect.localScale;
                scaleB1 = scaleB0 * (sizeA.x / Mathf.Max(1f, sizeB.x));
            }

            Vector2 delta = posB - posA;
            Vector2 perp = delta.sqrMagnitude > 0.01f
                ? new Vector2(-delta.y, delta.x).normalized * (dataB != null ? 46f : 0f)
                : Vector2.zero;

            float dur = 0.28f;
            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                float p = Mathf.Clamp01(t / dur);
                float ease = p * p * (3f - 2f * p);
                float lift = Mathf.Sin(p * Mathf.PI);

                ghostA.Rect.anchoredPosition = Vector2.Lerp(posA, posB, ease) + perp * lift + new Vector2(0f, 54f * lift);
                ghostA.Rect.localScale = Vector3.Lerp(scaleA0, scaleA1, ease) * (1f + 0.10f * lift);

                if (ghostB != null)
                {
                    ghostB.Rect.anchoredPosition = Vector2.Lerp(posB, posA, ease) - perp * lift + new Vector2(0f, 32f * lift);
                    ghostB.Rect.localScale = Vector3.Lerp(scaleB0, scaleB1, ease) * (1f + 0.08f * lift);
                }
                yield return null;
            }

            if (ghostA != null) Destroy(ghostA.gameObject);
            if (ghostB != null) Destroy(ghostB.gameObject);
        }

        // Commit swapped positions on the 4x4 board
        boardData[cellB.x, cellB.y] = dataA;
        boardData[cellA.x, cellA.y] = dataB;
        RefreshCellView(cellA.x, cellA.y);
        RefreshCellView(cellB.x, cellB.y);
        AudioSettingsUI.PlayHaptic();

        if (boardViews[cellB.x, cellB.y] != null && boardViews[cellB.x, cellB.y].gameObject.activeSelf)
            StartCoroutine(AnimateScalePunch(boardViews[cellB.x, cellB.y].Rect, 1.09f, 0.16f));
        if (dataB != null && boardViews[cellA.x, cellA.y] != null && boardViews[cellA.x, cellA.y].gameObject.activeSelf)
            StartCoroutine(AnimateScalePunch(boardViews[cellA.x, cellA.y].Rect, 1.09f, 0.16f));

        // Resolve merges, packing, crates, ribbon locks, and win/lose checks for BOTH affected cells!
        if (dataB != null)
            queuedResolveCell = cellA;
        StartCoroutine(ResolveBoardChainCoroutine(cellB));
    }

    private void TriggerLevelLose()
    {
        if (isLevelLost || isLevelWon) return;
        isLevelLost = true;

        if (loseModalAnimator != null)
        {
            loseModalAnimator.ShowLose(coins, PlayOnCoinCost, TryPlayOnWithCoins, ReviveFreeAndContinue, GoHome);
            return;
        }

        FruitJamAudioManager.PlayLosePopup();
        if (loseModalObj != null)
        {
            loseModalObj.transform.SetAsLastSibling();
            loseModalObj.SetActive(true);
        }
    }

    private bool TryPlayOnWithCoins()
    {
        if (coins < PlayOnCoinCost)
            return false;

        coins -= PlayOnCoinCost;
        PlayerPrefs.SetInt(CoinsPrefKey, coins);
        PlayerPrefs.Save();
        RefreshHud();
        ReviveClearTwoTrays();
        return true;
    }

    private void ReviveFreeAndContinue()
    {
        ReviveClearTwoTrays(playUiClick: false);
    }

    private void ReviveClearTwoTrays()
    {
        ReviveClearTwoTrays(playUiClick: true);
    }

    private void ReviveClearTwoTrays(bool playUiClick)
    {
        if (playUiClick) FruitJamAudioManager.PlayUiClick();
        FruitJamAudioManager.StopResultPopupAudio();
        int cleared = 0;

        // First pass: prefer clearing unlocked trays (without ribbon locks)
        for (int r = GridSize - 1; r >= 0 && (cleared < 2 || !AnyShelfPieceFitsBoard()); r--)
        {
            for (int c = GridSize - 1; c >= 0 && (cleared < 2 || !AnyShelfPieceFitsBoard()); c--)
            {
                if (boardData[c, r] != null && !ribbonLockedCells[c, r])
                {
                    boardData[c, r] = null;
                    cleared++;
                }
            }
        }

        // Second pass fallback: if board still cannot fit any shelf piece, clear any remaining tray
        if (!AnyShelfPieceFitsBoard())
        {
            for (int r = GridSize - 1; r >= 0 && !AnyShelfPieceFitsBoard(); r--)
            {
                for (int c = GridSize - 1; c >= 0 && !AnyShelfPieceFitsBoard(); c--)
                {
                    if (boardData[c, r] != null)
                    {
                        boardData[c, r] = null;
                        ribbonLockedCells[c, r] = false;
                        cleared++;
                    }
                }
            }
        }

        isLevelLost = false;
        if (loseModalObj != null) loseModalObj.SetActive(false);
        RefreshAllBoardViews();
    }

    public void NextLevel()
    {
        if (tutorialOnNextLevelOverride != null)
        {
            tutorialOnNextLevelOverride.Invoke();
            return;
        }
        StartLevel(currentLevelNum + 1);
    }

    public void RestartLevel()
    {
        FruitJamAudioManager.PlayUiClick();
        FruitJamAudioManager.StopResultPopupAudio();
        if (tutorialCustomLevel != null)
        {
            StartCustomTutorialLevel(tutorialCustomLevel);
            return;
        }
        StartLevel(currentLevelNum);
    }

    public void GoHome()
    {
        FruitJamAudioManager.PlayUiClick();
        FruitJamAudioManager.StopResultPopupAudio();
        if (Application.CanStreamedLevelBeLoaded("Home"))
            SceneManager.LoadScene("Home");
    }

    private void OpenBonusFruitHarvest()
    {
        if (Application.CanStreamedLevelBeLoaded("FruitHarvest"))
            SceneManager.LoadScene("FruitHarvest");
    }

    private bool IsInputLocked() => isResolving || isLevelWon || isLevelLost || AudioSettingsUI.IsOpen || (gameplaySettingsController != null && gameplaySettingsController.IsOpen);

    // -------------------------------------------------------------------------
    // Visual Sync Helpers
    // -------------------------------------------------------------------------
    private void ClearTransientFxChildren()
    {
        if (fxLayerRect == null) return;
        for (int i = fxLayerRect.childCount - 1; i >= 0; i--)
        {
            Transform child = fxLayerRect.GetChild(i);
            if (child == null || child == dragProxyRoot) continue;
            Destroy(child.gameObject);
        }
    }

    private void RefreshAllBoardViews()
    {
        for (int r = 0; r < GridSize; r++)
            for (int c = 0; c < GridSize; c++)
                RefreshCellView(c, r);
    }

    private void RefreshCellView(int c, int r)
    {
        Vector2 cellPos = GetCellLocalPosInTable(c, r);
        if (stampBaseViews[c, r] != null)
        {
            stampBaseViews[c, r].rectTransform.localScale = Vector3.one;
            stampBaseViews[c, r].rectTransform.anchoredPosition = cellPos;
            JamFlavor reqF = stampedTileFlavors[c, r];
            if (reqF != JamFlavor.None)
            {
                stampBaseViews[c, r].sprite = GetFruitSliceTileSprite(reqF, out bool hasDedicatedSlice);
                stampBaseViews[c, r].color = Color.white;
                if (stampEmblemViews[c, r] != null)
                {
                    if (hasDedicatedSlice)
                    {
                        stampEmblemViews[c, r].gameObject.SetActive(false);
                    }
                    else
                    {
                        stampEmblemViews[c, r].sprite = GetJarSprite(reqF);
                        stampEmblemViews[c, r].color = new Color(1f, 1f, 1f, 0.88f);
                        stampEmblemViews[c, r].gameObject.SetActive(true);
                    }
                }
                stampBaseViews[c, r].gameObject.SetActive(true);
            }
            else
            {
                stampBaseViews[c, r].gameObject.SetActive(false);
            }
        }

        int hp = crateHp[c, r];
        if (crateViews[c, r] != null)
        {
            crateViews[c, r].rectTransform.localScale = Vector3.one;
            crateViews[c, r].rectTransform.anchoredPosition = cellPos;
        }
        if (boardViews[c, r] != null)
        {
            boardViews[c, r].Rect.localScale = Vector3.one;
            boardViews[c, r].Rect.anchoredPosition = cellPos;
        }
        if (ribbonLockViews[c, r] != null)
        {
            ribbonLockViews[c, r].rectTransform.localScale = Vector3.one;
            ribbonLockViews[c, r].rectTransform.anchoredPosition = cellPos;
        }

        if (hp > 0)
        {
            Image crate = crateViews[c, r];
            crate.sprite = crateBlockerSprite != null ? crateBlockerSprite : whitePixelSprite;

            crate.color = Color.white;
            crate.gameObject.SetActive(true);
            boardViews[c, r].gameObject.SetActive(false);
            if (ribbonLockViews[c, r] != null) ribbonLockViews[c, r].gameObject.SetActive(false);
            return;
        }

        crateViews[c, r].gameObject.SetActive(false);
        if (boardData[c, r] == null)
        {
            boardViews[c, r].SetTrayTint(Color.white);
            boardViews[c, r].gameObject.SetActive(false);
            if (ribbonLockViews[c, r] != null) ribbonLockViews[c, r].gameObject.SetActive(false);
        }
        else
        {
            if (unlockingRibbonCells[c, r]) return; // Preserve live CoverBox & ClothCap fly-off animation!

            bool locked = ribbonLockedCells[c, r];
            boardViews[c, r].Bind(boardData[c, r], locked);
            JamFlavor sliceUnder = stampedTileFlavors[c, r];
            boardViews[c, r].SetTrayTint(sliceUnder != JamFlavor.None ? GetFruitSliceTrayTint(sliceUnder) : Color.white);
            if (boardViews[c, r].HasCoverBox)
            {
                boardViews[c, r].SetCoverLocked(locked);
                if (ribbonLockViews[c, r] != null) ribbonLockViews[c, r].gameObject.SetActive(false);
            }
            else if (ribbonLockViews[c, r] != null)
            {
                if (locked)
                {
                    Vector2 traySize = GetCellTraySize(r);
                    ribbonLockViews[c, r].sprite = GetRibbonLockSprite();
                    ribbonLockViews[c, r].color = ribbonLockOverlaySprite != null ? Color.white : new Color(1f, 1f, 1f, 0.90f);
                    ribbonLockViews[c, r].rectTransform.sizeDelta = ribbonLockOverlaySprite != null
                        ? new Vector2(traySize.x * ribbonLockScale, traySize.y * ribbonLockScale)
                        : new Vector2(traySize.x * 1.04f, traySize.y * 0.36f);
                }
                ribbonLockViews[c, r].gameObject.SetActive(locked);
            }
        }
    }

    private void RefreshShelfViews()
    {
        for (int i = 0; i < ShelfCount; i++)
        {
            JamSpawnPiece p = shelfPieces[i];
            RectTransform root = shelfSlotRoots[i];
            if (root == null) continue;

            // Keep slot root active while dragging so Unity does NOT cancel OnDrag / OnEndDrag!
            if (p == null)
            {
                root.gameObject.SetActive(false);
                continue;
            }

            root.gameObject.SetActive(true);
            bool isBeingDragged = draggingShelfIndex == i;
            if (isBeingDragged)
            {
                if (shelfPrimaryViews[i] != null) shelfPrimaryViews[i].gameObject.SetActive(false);
                if (shelfSecondaryViews[i] != null) shelfSecondaryViews[i].gameObject.SetActive(false);
                continue;
            }

            // Ensure slot has an invisible raycast target so dragging always works
            var slotImg = root.GetComponent<Image>();
            if (slotImg != null)
            {
                slotImg.color = new Color(1f, 1f, 1f, 0f);
                slotImg.raycastTarget = true;
            }

            float selScale = selectedShelfIndex == i ? 1.10f : 1f;
            root.localScale = Vector3.one * selScale;

            Vector2 baseSize = jamTrayPrefab != null ? jamTrayPrefab.Rect.sizeDelta : new Vector2(210f, 163f);

            if (p.Shape == JamTrayShape.Single1x1)
            {
                root.sizeDelta = new Vector2(Mathf.Max(baseSize.x, 220f), Mathf.Max(baseSize.y, 170f));
                shelfPrimaryViews[i].Rect.sizeDelta = baseSize;
                shelfPrimaryViews[i].Rect.localScale = Vector3.one * 0.92f;
                shelfPrimaryViews[i].Rect.anchoredPosition = Vector2.zero;
                shelfPrimaryViews[i].Bind(p.Primary);
                shelfSecondaryViews[i].gameObject.SetActive(false);
            }
            else
            {
                // Always render Domino vertically at full normal tray size (same scale as Single1x1)!
                float s = shelfDominoScale;
                float stepY = baseSize.y * s * shelfDominoVerticalSpacing;
                float halfH = stepY * 0.5f;

                root.sizeDelta = new Vector2(Mathf.Max(baseSize.x * s + 16f, 220f), baseSize.y * s + stepY + 36f);
                shelfPrimaryViews[i].Rect.sizeDelta = baseSize;
                shelfSecondaryViews[i].Rect.sizeDelta = baseSize;
                shelfPrimaryViews[i].Rect.localScale = Vector3.one * s;
                shelfSecondaryViews[i].Rect.localScale = Vector3.one * s;
                shelfPrimaryViews[i].Rect.anchoredPosition = new Vector2(0f, shelfDominoOffsetY + halfH);
                shelfSecondaryViews[i].Rect.anchoredPosition = new Vector2(0f, shelfDominoOffsetY - halfH);
                shelfPrimaryViews[i].Bind(p.Primary);
                shelfSecondaryViews[i].Bind(p.Secondary);
                // 2.5D top-down depth: lower tray (Secondary) draws in front of upper tray (Primary)
                shelfPrimaryViews[i].transform.SetAsFirstSibling();
                shelfSecondaryViews[i].transform.SetAsLastSibling();
            }
        }
    }

    private void RefreshHud()
    {
        if (coinText != null) coinText.text = coins.ToString();
        if (levelTitleText != null && currentLevel != null)
        {
            levelTitleText.text = !string.IsNullOrEmpty(tutorialHeaderOverride)
                ? tutorialHeaderOverride
                : $"Level {currentLevel.LevelNumber}";
        }

        if (currentLevel != null)
            ApplyOrderGoalsToSlots(currentLevel, activeGoalRemaining);

        RefreshBoosterButtonsUi();
    }

    private void RefreshBoosterButtonsUi()
    {
        UpdateBoosterSlotUi(rerollButton, rerollBadgeText, freeRerolls, false);
        UpdateBoosterSlotUi(clearButton, clearBadgeText, freeClears, isClearTargetMode);
        UpdateBoosterSlotUi(magnetButton, magnetBadgeText, freeMagnets, isSwapTargetMode);
    }

    private void UpdateBoosterSlotUi(Button btn, TMP_Text badgeTxt, int count, bool isSelectedMode)
    {
        int clamped = Mathf.Max(0, count);
        bool available = clamped > 0;

        if (badgeTxt != null)
        {
            badgeTxt.textWrappingMode = TextWrappingModes.NoWrap;
            badgeTxt.text = clamped.ToString();
        }

        if (btn == null) return;

        // Avoid Unity's default ColorTint double-darkening only targetGraphic when interactable=false
        btn.transition = Selectable.Transition.None;
        btn.interactable = available;

        var pressFx = btn.GetComponent<BoosterPressFeedback>();
        if (pressFx != null)
            pressFx.SetSuspended(!available);

        Graphic[] graphics = btn.GetComponentsInChildren<Graphic>(true);
        for (int i = 0; i < graphics.Length; i++)
        {
            Graphic g = graphics[i];
            if (g == null) continue;
            if (!boosterBaseColors.TryGetValue(g, out Color baseCol))
            {
                baseCol = g.color;
                boosterBaseColors[g] = baseCol;
            }

            if (!available)
            {
                g.color = new Color(
                    baseCol.r * boosterEmptyDimTint.r,
                    baseCol.g * boosterEmptyDimTint.g,
                    baseCol.b * boosterEmptyDimTint.b,
                    baseCol.a);
            }
            else if (isSelectedMode && g.gameObject == btn.gameObject)
            {
                g.color = new Color(1f, 0.90f, 0.56f, baseCol.a);
            }
            else
            {
                g.color = baseCol;
            }
        }
    }

    private void ApplyOrderGoalsToSlots(JamPackLevelDef levelDef, List<int> remainingCounts)
    {
        if (levelDef == null || levelTargetsRootRect == null || levelDef.OrderGoals == null) return;

        // Show ONLY LevelTarget_{N}, hide all other LevelTarget_* — NEVER overwrite user's images, sizes, positions, or colors!
        Transform activeNode = FindActiveLevelTargetNode(levelDef.LevelNumber);
        for (int i = 0; i < levelTargetsRootRect.childCount; i++)
        {
            Transform child = levelTargetsRootRect.GetChild(i);
            bool shouldBeActive = child == activeNode;
            if (child.gameObject.activeSelf != shouldBeActive)
                child.gameObject.SetActive(shouldBeActive);
        }

        if (activeNode == null) return;

        Sprite tickSprite = ResolveGoalCheckmarkSprite();

        for (int i = 0; i < levelDef.OrderGoals.Count; i++)
        {
            var g = levelDef.OrderGoals[i];
            int rem = (remainingCounts != null && i < remainingCounts.Count) ? remainingCounts[i] : g.TargetCount;

            Transform goalTr = activeNode.Find($"Goal_{i}");
            if (goalTr == null && i < activeNode.childCount)
                goalTr = activeNode.GetChild(i);
            if (goalTr == null) continue;

            // Auto-sync StampedTiles goal icon to the dedicated Fruit Slice sprite if it is still unassigned/placeholder!
            if (g.Kind == JamGoalKind.StampedTiles && g.Flavor != JamFlavor.None)
            {
                Image iconImg = goalTr.Find("Icon")?.GetComponent<Image>();
                if (iconImg != null && (iconImg.sprite == null || iconImg.sprite == whitePixelSprite || iconImg.sprite == flavorStampTileSprite))
                {
                    Sprite dedicatedSlice = GetFruitSliceTileSprite(g.Flavor, out bool hasSlice);
                    if (hasSlice && dedicatedSlice != null)
                        iconImg.sprite = dedicatedSlice;
                }
            }

            TMP_Text cntTxt = goalTr.Find("Count")?.GetComponent<TMP_Text>();
            if (cntTxt == null) cntTxt = goalTr.GetComponentInChildren<TMP_Text>(true);

            Transform tickTr = goalTr.Find("DoneTick");
            bool isDone = rem <= 0;

            if (isDone && tickSprite != null)
            {
                if (cntTxt != null && cntTxt.gameObject.activeSelf)
                    cntTxt.gameObject.SetActive(false);

                Image tickImg = tickTr != null ? tickTr.GetComponent<Image>() : null;
                bool newlyCreated = false;
                if (tickImg == null)
                {
                    tickImg = CreateImage("DoneTick", goalTr, tickSprite, goalCheckmarkPreserveAspect);
                    tickImg.raycastTarget = false;
                    newlyCreated = true;
                }

                bool wasHidden = newlyCreated || !tickImg.gameObject.activeSelf;
                ApplyCheckmarkStyle(tickImg, cntTxt, tickSprite);

                if (!tickImg.gameObject.activeSelf)
                    tickImg.gameObject.SetActive(true);

                if (wasHidden && Application.isPlaying)
                {
                    FruitJamAudioManager.PlayOrderGoalTick();
                    tickImg.rectTransform.localScale = Vector3.one;
                    StartCoroutine(AnimatePopFromZero(tickImg.rectTransform, 0.24f));
                }
            }
            else
            {
                if (tickTr != null && tickTr.gameObject.activeSelf)
                    tickTr.gameObject.SetActive(false);

                if (cntTxt != null)
                {
                    if (!cntTxt.gameObject.activeSelf)
                        cntTxt.gameObject.SetActive(true);
                    cntTxt.text = isDone ? "OK" : rem.ToString();
                }
            }
        }
    }

    private void ApplyCheckmarkStyle(Image tickImg, TMP_Text cntTxt, Sprite tickSprite)
    {
        if (tickImg == null) return;
        tickImg.sprite = tickSprite;
        tickImg.color = Color.white;
        tickImg.preserveAspect = goalCheckmarkPreserveAspect;
        tickImg.raycastTarget = false;

        Vector2 basePos = cntTxt != null ? cntTxt.rectTransform.anchoredPosition : new Vector2(48f, -32f);
        RectTransform rt = tickImg.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = basePos + goalCheckmarkOffset;
        rt.sizeDelta = new Vector2(Mathf.Max(8f, goalCheckmarkSize.x), Mathf.Max(8f, goalCheckmarkSize.y));
    }

    public void RefreshActiveDoneTicksLayout()
    {
        if (levelTargetsRootRect == null)
        {
            Transform orderCard = FindCustomerOrderCard();
            if (orderCard != null)
                levelTargetsRootRect = orderCard.Find(LevelTargetsRootName) as RectTransform;
        }
        if (levelTargetsRootRect == null) return;

        Sprite tickSprite = ResolveGoalCheckmarkSprite();
        if (tickSprite == null) return;

        for (int l = 0; l < levelTargetsRootRect.childCount; l++)
        {
            Transform lvNode = levelTargetsRootRect.GetChild(l);
            if (!lvNode.gameObject.activeSelf) continue;
            for (int g = 0; g < lvNode.childCount; g++)
            {
                Transform goalTr = lvNode.GetChild(g);
                Transform tickTr = goalTr.Find("DoneTick");
                if (tickTr == null || !tickTr.gameObject.activeSelf) continue;
                Image tickImg = tickTr.GetComponent<Image>();
                TMP_Text cntTxt = goalTr.Find("Count")?.GetComponent<TMP_Text>();
                if (cntTxt == null) cntTxt = goalTr.GetComponentInChildren<TMP_Text>(true);
                ApplyCheckmarkStyle(tickImg, cntTxt, tickSprite);
            }
        }
    }

    // -------------------------------------------------------------------------
    // Lightweight Micro-Tweens & UI Builders
    // -------------------------------------------------------------------------
    private static IEnumerator AnimateScalePunch(RectTransform target, float peak, float duration)
    {
        if (target == null) yield break;
        Vector3 baseScale = target.localScale;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            if (target == null) yield break;
            float p = Mathf.Clamp01(t / duration);
            float mult = 1f + (peak - 1f) * Mathf.Sin(p * Mathf.PI);
            target.localScale = baseScale * mult;
            yield return null;
        }
        if (target != null) target.localScale = baseScale;
    }

    private static IEnumerator AnimatePopFromZero(RectTransform target, float duration)
    {
        if (target == null) yield break;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            if (target == null) yield break;
            float p = Mathf.Clamp01(t / duration);
            float s = Mathf.Lerp(0.15f, 1f, 1f - Mathf.Pow(1f - p, 3f)) + 0.14f * Mathf.Sin(p * Mathf.PI);
            target.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        if (target != null) target.localScale = Vector3.one;
    }

    private static RectTransform CreateRect(string name, Transform parent, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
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

    private static Image CreateImage(string name, Transform parent, Sprite sprite, bool preserveAspect)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.layer = parent.gameObject.layer;
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = preserveAspect;
        img.raycastTarget = false;
        return img;
    }

    private RectTransform CreateRoundedCard(string name, Transform parent, Vector2 pos, Vector2 size, Color fill, Color border)
    {
        var outer = CreateImage(name, parent, whitePixelSprite, false);
        outer.color = border;
        outer.rectTransform.anchoredPosition = pos;
        outer.rectTransform.sizeDelta = size;

        var inner = CreateImage("InnerFill", outer.rectTransform, whitePixelSprite, false);
        inner.color = fill;
        inner.rectTransform.anchorMin = Vector2.zero;
        inner.rectTransform.anchorMax = Vector2.one;
        inner.rectTransform.offsetMin = new Vector2(5f, 6f);
        inner.rectTransform.offsetMax = new Vector2(-5f, -4f);
        return outer.rectTransform;
    }

    private TMP_Text CreateLabel(string name, Transform parent, string text, float fontSize, Color color, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.layer = parent.gameObject.layer;
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (mainFont != null) tmp.font = mainFont;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.alignment = align;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;
        return tmp;
    }

    private Button CreateHudButton(string name, Transform parent, Vector2 pos, Vector2 size, string symbol, UnityEngine.Events.UnityAction onClick)
    {
        var card = CreateRoundedCard(name, parent, pos, size, new Color32(255, 246, 226, 248), new Color32(158, 106, 58, 255));
        card.GetComponent<Image>().raycastTarget = true;
        var btn = card.gameObject.AddComponent<Button>();
        btn.onClick.AddListener(onClick);
        BoosterPressFeedback.Attach(btn, null, 1.07f);
        var lbl = CreateLabel("Symbol", card, symbol, 44f, new Color32(94, 52, 22, 255), TextAlignmentOptions.Center);
        StretchFull(lbl.rectTransform);
        return btn;
    }

    private Button CreatePrimaryActionButton(Transform parent, string name, Vector2 pos, Vector2 size, string text, Color fill, UnityEngine.Events.UnityAction onClick)
    {
        var card = CreateRoundedCard(name, parent, pos, size, fill, new Color32(92, 52, 22, 255));
        card.GetComponent<Image>().raycastTarget = true;
        var btn = card.gameObject.AddComponent<Button>();
        btn.onClick.AddListener(onClick);
        BoosterPressFeedback.Attach(btn, null, 1.06f);
        var lbl = CreateLabel("Label", card, text, 32f, Color.white, TextAlignmentOptions.Center);
        StretchFull(lbl.rectTransform);
        return btn;
    }
}

public sealed class JamPackShelfSlotInput : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private JamPackGameplayController controller;
    private int slotIndex;
    private bool dragging;

    public void Init(JamPackGameplayController ctrl, int idx)
    {
        controller = ctrl;
        slotIndex = idx;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (dragging || controller == null) return;
        controller.OnShelfSlotTap(slotIndex);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (controller == null) return;
        dragging = true;
        controller.OnShelfBeginDrag(slotIndex, eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!dragging || controller == null) return;
        controller.OnShelfDrag(slotIndex, eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!dragging || controller == null) return;
        dragging = false;
        controller.OnShelfEndDrag(slotIndex, eventData);
    }
}

public sealed class JamPackTableTapReceiver : MonoBehaviour, IPointerClickHandler
{
    private JamPackGameplayController controller;
    public void Init(JamPackGameplayController ctrl) => controller = ctrl;

    public void OnPointerClick(PointerEventData eventData)
    {
        controller?.OnTableTapped(eventData);
    }
}
