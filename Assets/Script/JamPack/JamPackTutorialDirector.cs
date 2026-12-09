using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Drives the standalone Tutorial Scene (JamPackTutorial.unity):
/// - Pre-populates 2 trays of 4 jars at (1,0) and (2,2), plus 3 shelf trays of 2 jars each (matching Coffee Pack).
/// - Shines dual rounded-rectangle spotlights on the 4x4 Table and 3-slot Queue Shelf.
/// - Animates the gloved hand (finger.png) gliding from the active shelf tray to target cell (1,1), then (2,1).
/// - Displays Booster padlocks & bottom golden prompt caption, then transitions to JamPackGameplay on win.
/// </summary>
[DefaultExecutionOrder(-50)]
[DisallowMultipleComponent]
public sealed class JamPackTutorialDirector : MonoBehaviour
{
    public const string TutorialDonePrefKey = "FruitJam_TutorialDone";

    [Header("Core References (Pre-wired in JamPackTutorial.unity)")]
    [SerializeField] private JamPackGameplayController gameplayController;
    [SerializeField] private JamPackSpotlightOverlay spotlightOverlay;
    [SerializeField] private RectTransform handRect;
    [SerializeField] private CanvasGroup handCanvasGroup;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private CanvasGroup promptCanvasGroup;
    [SerializeField] private GameObject[] boosterPadlockObjects;
    [SerializeField] private GameObject[] hiddenBoosterCountBadges;

    [Header("Tutorial Level Configuration")]
    [SerializeField] private JamFlavor tutorialFlavor = JamFlavor.Strawberry;
    [SerializeField, Range(1, 6)] private int targetBasketsCount = 4;
    [SerializeField] private int tutorialRewardCoins = 40;
    [SerializeField] private string headerTitleOverride = "Tutorial";
    [SerializeField] private bool returnHomeAfterWin = true;
    [SerializeField] private string nextSceneAfterWin = "Home";

    [Header("Guided Board Setup & Target Cells")]
    [SerializeField] private Vector2Int presetTrayCell1 = new Vector2Int(1, 0);
    [SerializeField] private Vector2Int step1DropCell = new Vector2Int(1, 1);
    [SerializeField] private Vector2Int presetTrayCell2 = new Vector2Int(2, 2);
    [SerializeField] private Vector2Int step2DropCell = new Vector2Int(2, 1);
    [SerializeField] private bool restrictDropToGuidedCell = true;
    [SerializeField] private bool fadeSpotlightAfterGuidedSteps = true;
    [SerializeField] private bool keepBoostersLockedEntireTutorial = true;

    [Header("Hand Drag Loop Tuning")]
    [Tooltip("Offset from fingertip to Hand RectTransform center so the index fingertip lands right on the cell/tray.")]
    [SerializeField] private Vector2 handFingertipOffset = new Vector2(24f, -72f);
    [SerializeField] private float handRestAngleZ = -38f;
    [SerializeField, Range(0.6f, 2.5f)] private float handCycleDuration = 1.45f;
    [SerializeField, Range(0f, 120f)] private float handGlideArcHeight = 36f;

    private float baseSpotlightAlpha = 0.74f;
    private float handTimer;
    private bool guidedPhaseFinished;
    private bool waitingForPlaceResolve;

    private void Reset()
    {
        gameplayController = GetComponent<JamPackGameplayController>();
    }

    private void Awake()
    {
        if (gameplayController == null)
            gameplayController = GetComponent<JamPackGameplayController>();

        if (spotlightOverlay != null)
            baseSpotlightAlpha = spotlightOverlay.color.a > 0.05f ? spotlightOverlay.color.a : 0.74f;

        ApplyBoosterLockVisuals(true);

        if (gameplayController != null)
        {
            JamPackLevelDef tutDef = BuildTutorialLevelDef();
            gameplayController.ConfigureTutorialMode(
                tutDef,
                headerTitleOverride,
                lockBoosters: true,
                allowedCellFilter: ValidateGuidedDropCell,
                onPiecePlaced: OnPiecePlacedOnBoard,
                onNextLevelOverride: OnTutorialWinNextClicked);
        }
    }

    private JamPackLevelDef BuildTutorialLevelDef()
    {
        JamFlavor f = tutorialFlavor == JamFlavor.None ? JamFlavor.Strawberry : tutorialFlavor;
        var def = new JamPackLevelDef
        {
            LevelNumber = 1, // Reuses LevelTarget_1 goal layout in CustomerOrderCard
            TitleVi = "Hướng Dẫn Đóng Giỏ",
            DifficultyTag = JamDifficultyTag.Normal,
            TargetBaskets = Mathf.Max(1, targetBasketsCount),
            RewardCoins = Mathf.Max(0, tutorialRewardCoins),
            AllowedFlavors = new[] { f },
            DominoChance = 0f,
            MixChaos = 0f
        };

        def.OrderGoals.Add(JamOrderGoal.Baskets(Mathf.Max(1, targetBasketsCount)));

        // Pre-place two 4/6 trays on the 4x4 board at (1,0) and (2,2), identical to Coffee Pack reference
        def.PresetTrays.Add((presetTrayCell1, new JamTrayData(f, f, f, f)));
        if (targetBasketsCount >= 2)
            def.PresetTrays.Add((presetTrayCell2, new JamTrayData(f, f, f, f)));

        // All 3 opening queue shelf slots hold clean 2/6 trays of the same flavor
        for (int i = 0; i < 3; i++)
        {
            def.ScriptedOpeningQueue.Add(new JamSpawnPiece
            {
                Shape = JamTrayShape.Single1x1,
                Primary = new JamTrayData(f, f)
            });
        }

        return def;
    }

    private bool TryGetActiveGuidedTargetCell(out Vector2Int targetCell)
    {
        targetCell = default;
        if (gameplayController == null || guidedPhaseFinished)
            return false;

        if (gameplayController.HasTrayAtCell(presetTrayCell1.x, presetTrayCell1.y))
        {
            targetCell = step1DropCell;
            return true;
        }

        if (targetBasketsCount >= 2 && gameplayController.HasTrayAtCell(presetTrayCell2.x, presetTrayCell2.y))
        {
            targetCell = step2DropCell;
            return true;
        }

        return false;
    }

    private bool ValidateGuidedDropCell(Vector2Int candidateCell)
    {
        if (!restrictDropToGuidedCell || guidedPhaseFinished)
            return true;

        if (TryGetActiveGuidedTargetCell(out Vector2Int expected))
            return candidateCell == expected;

        return true;
    }

    private void OnPiecePlacedOnBoard(Vector2Int placedCell)
    {
        waitingForPlaceResolve = true;
        handTimer = 0f;
        if (gameplayController != null)
            gameplayController.ClearTutorialPulse();
    }

    private void Update()
    {
        if (gameplayController == null) return;

        if (!gameplayController.IsBusyOrIntro)
            waitingForPlaceResolve = false;

        Vector2Int targetCell = default;
        bool hasGuidedStep = !waitingForPlaceResolve && TryGetActiveGuidedTargetCell(out targetCell);

        // Transition out of guided spotlight once both preset trays (1,0) and (2,2) have been packed!
        if (!guidedPhaseFinished && !waitingForPlaceResolve && !hasGuidedStep && gameplayController.PackedBasketsCount >= Mathf.Min(2, targetBasketsCount))
        {
            guidedPhaseFinished = true;
            gameplayController.SetTutorialCellFilter(null);
            gameplayController.ClearTutorialPulse();
            if (!keepBoostersLockedEntireTutorial)
            {
                gameplayController.SetTutorialLockBoosters(false);
                ApplyBoosterLockVisuals(false);
            }
            if (spotlightOverlay != null && fadeSpotlightAfterGuidedSteps)
                spotlightOverlay.BlockClicksOutsideSpotlights = false;
        }

        // Smoothly fade out spotlight & prompt text after guided steps if configured
        if (guidedPhaseFinished && fadeSpotlightAfterGuidedSteps)
        {
            if (spotlightOverlay != null && spotlightOverlay.color.a > 0.005f)
            {
                Color c = spotlightOverlay.color;
                c.a = Mathf.MoveTowards(c.a, 0f, Time.deltaTime * 1.8f);
                spotlightOverlay.color = c;
                if (c.a <= 0.005f)
                    spotlightOverlay.gameObject.SetActive(false);
            }
            if (promptCanvasGroup != null && promptCanvasGroup.alpha > 0.005f)
            {
                promptCanvasGroup.alpha = Mathf.MoveTowards(promptCanvasGroup.alpha, 0f, Time.deltaTime * 2.2f);
            }
        }

        UpdateHandAndTilePulse(hasGuidedStep, targetCell);
    }

    private void UpdateHandAndTilePulse(bool hasGuidedStep, Vector2Int targetCell)
    {
        bool shouldShowHand = hasGuidedStep
            && !gameplayController.IsDraggingFromShelf
            && !gameplayController.IsBusyOrIntro
            && gameplayController.TryGetFirstAvailableShelfSlotWorldPos(out _, out Vector3 shelfWorld)
            && gameplayController.TryGetBoardCellWorldPos(targetCell, out Vector3 cellWorld);

        if (!shouldShowHand)
        {
            if (handCanvasGroup != null)
                handCanvasGroup.alpha = Mathf.MoveTowards(handCanvasGroup.alpha, 0f, Time.deltaTime * 8f);
            else if (handRect != null && handRect.gameObject.activeSelf)
                handRect.gameObject.SetActive(false);

            if (!hasGuidedStep)
                gameplayController.ClearTutorialPulse();
            return;
        }

        // Pulse the target board tile with a warm inviting green-gold glow while waiting for drag
        float pulse = 0.24f + 0.16f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.2f));
        gameplayController.SetTileTutorialPulse(targetCell, new Color(0.46f, 0.92f, 0.36f, pulse));

        if (handRect == null || handRect.parent == null) return;
        if (!handRect.gameObject.activeSelf) handRect.gameObject.SetActive(true);

        gameplayController.TryGetFirstAvailableShelfSlotWorldPos(out _, out Vector3 fromWorld);
        gameplayController.TryGetBoardCellWorldPos(targetCell, out Vector3 toWorld);

        RectTransform parentRt = handRect.parent as RectTransform;
        Vector2 fromLocal = WorldToParentLocal(parentRt, fromWorld) + handFingertipOffset;
        Vector2 toLocal = WorldToParentLocal(parentRt, toWorld) + handFingertipOffset;

        handTimer += Time.unscaledDeltaTime;
        float cycle = Mathf.Max(0.5f, handCycleDuration);
        float p = (handTimer % cycle) / cycle;

        Vector2 pos;
        float scale = 1f;
        float alpha = 1f;

        if (p < 0.14f)
        {
            // Appear at shelf tray & press finger down
            float t = p / 0.14f;
            pos = fromLocal;
            scale = Mathf.Lerp(1.08f, 0.90f, t);
            alpha = Mathf.Clamp01(t * 2.2f);
        }
        else if (p < 0.62f)
        {
            // Smoothly drag tray up onto the target 4x4 cell
            float t = (p - 0.14f) / 0.48f;
            float ease = t * t * (3f - 2f * t);
            pos = Vector2.Lerp(fromLocal, toLocal, ease);
            pos.y += Mathf.Sin(ease * Mathf.PI) * handGlideArcHeight;
            scale = 0.90f;
            alpha = 1f;
        }
        else if (p < 0.86f)
        {
            // Release & point right at the target cell (matches Coffee Pack screenshot pose!)
            float t = (p - 0.62f) / 0.24f;
            pos = toLocal;
            scale = 0.90f + 0.12f * Mathf.Sin(t * Mathf.PI);
            alpha = 1f;
        }
        else
        {
            // Fade out before next loop
            float t = (p - 0.86f) / 0.14f;
            pos = toLocal;
            scale = 1.0f;
            alpha = 1f - t;
        }

        handRect.anchoredPosition = pos;
        handRect.localEulerAngles = new Vector3(0f, 0f, handRestAngleZ);
        handRect.localScale = Vector3.one * scale;
        if (handCanvasGroup != null)
            handCanvasGroup.alpha = alpha;
    }

    private static Vector2 WorldToParentLocal(RectTransform parentRt, Vector3 worldPos)
    {
        if (parentRt == null) return Vector2.zero;
        Vector3 local = parentRt.InverseTransformPoint(worldPos);
        return new Vector2(local.x, local.y);
    }

    private void ApplyBoosterLockVisuals(bool locked)
    {
        if (boosterPadlockObjects != null)
        {
            foreach (var go in boosterPadlockObjects)
                if (go != null) go.SetActive(locked);
        }
        if (hiddenBoosterCountBadges != null)
        {
            foreach (var badge in hiddenBoosterCountBadges)
                if (badge != null) badge.SetActive(!locked);
        }
    }

    private void OnTutorialWinNextClicked()
    {
        FruitJamAudioManager.StopResultPopupAudio();
        PlayerPrefs.SetInt(TutorialDonePrefKey, 1);
        if (!PlayerPrefs.HasKey(JamPackGameplayController.LevelPrefKey))
            PlayerPrefs.SetInt(JamPackGameplayController.LevelPrefKey, 1);
        PlayerPrefs.Save();

        string targetScene = returnHomeAfterWin ? "Home" : nextSceneAfterWin;
        if (!string.IsNullOrEmpty(targetScene) && Application.CanStreamedLevelBeLoaded(targetScene))
        {
            SceneManager.LoadScene(targetScene);
        }
        else if (gameplayController != null)
        {
            guidedPhaseFinished = false;
            if (spotlightOverlay != null)
            {
                spotlightOverlay.gameObject.SetActive(true);
                Color c = spotlightOverlay.color;
                c.a = baseSpotlightAlpha;
                spotlightOverlay.color = c;
                spotlightOverlay.BlockClicksOutsideSpotlights = true;
            }
            if (promptCanvasGroup != null) promptCanvasGroup.alpha = 1f;
            ApplyBoosterLockVisuals(true);
            gameplayController.SetTutorialCellFilter(ValidateGuidedDropCell);
            gameplayController.SetTutorialLockBoosters(true);
            gameplayController.StartCustomTutorialLevel(BuildTutorialLevelDef());
        }
    }

#if UNITY_EDITOR
    public void PreviewPoseAtCellInEditor(Vector2Int cell)
    {
        if (gameplayController == null) gameplayController = GetComponent<JamPackGameplayController>();
        if (handRect == null || handRect.parent == null || gameplayController == null) return;

        if (!gameplayController.TryGetBoardCellWorldPos(cell, out Vector3 world))
            return;

        Vector2 parentLocal = WorldToParentLocal(handRect.parent as RectTransform, world) + handFingertipOffset;

        UnityEditor.Undo.RecordObject(handRect, "Preview Tutorial Hand Pose");
        handRect.gameObject.SetActive(true);
        handRect.anchoredPosition = parentLocal;
        handRect.localEulerAngles = new Vector3(0f, 0f, handRestAngleZ);
        handRect.localScale = Vector3.one;
        if (handCanvasGroup != null) handCanvasGroup.alpha = 1f;
        UnityEditor.EditorUtility.SetDirty(handRect);
    }
#endif
}
