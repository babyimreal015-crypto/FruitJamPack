using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class FruitHarvestController : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public const string ScenePath = "Assets/Scenes/FruitHarvest.unity";
    private const int StartingTurns = 8;
    private const float FlightDuration = .59f;
    private const float LocalFlightDuration = .36f;
    private const float FlightStagger = .073f;
    private const float BurstLeadIn = .055f;
    private const float BurstDuration = .31f;
    private const float GoalPulseDuration = .22f;
    private const int LandingDrops = 4;

    [Header("Board")]
    [SerializeField] private Sprite[] fruits;
    [SerializeField] private RectTransform[] cells;
    [SerializeField] private Image[] tileFruit, hints;
    [SerializeField] private Image boardBackgroundRim;
    [SerializeField, Range(0f, 1f)] private float boardBackgroundOpacity = .8f;
    [SerializeField, Range(.12f, .5f)] private float fruitFallSecondsPerRow = .17f;
    [Header("Harvest HUD")]
    [SerializeField] private TMP_Text turns, comboLabel, continueCaption;
    [SerializeField] private RectTransform goalBanner, playArea;
    [SerializeField, Min(1f)] private float oneRowHeight = 49f, twoRowHeight = 76f;
    [SerializeField, Min(0f)] private float twoRowBoardSpacing = 56f;
    [SerializeField] private GoalTarget[] goals =
    {
        new GoalTarget { fruit = FruitKind.Strawberry, amount = 6 },
        new GoalTarget { fruit = FruitKind.Blueberry, amount = 6 }
    };
    [SerializeField] private GoalSlot[] goalSlots;
    [SerializeField] private Button restart, continueButton;
    [Header("Harvest effects")]
    [SerializeField] private RectTransform bear, effects;
    [SerializeField] private string continueScene = "JamPackGameplay";
    [SerializeField, Range(.08f, .35f)] private float matchPopDuration = .18f;
    [SerializeField, Range(1f, 1.6f)] private float matchPopScale = 1.32f;
    [Header("Jam Trail")]
    [SerializeField] private Sprite jamDrop;
    [SerializeField, Range(1, 12)] private int trailDrops = 8;
    [SerializeField, Range(4f, 24f)] private float jamDropSize = 11f;
    [SerializeField, Range(8f, 64f)] private float jamBurstSpread = 30f;
    [SerializeField, Range(4f, 40f)] private float jamLandingSpread = 18f;
    [SerializeField] private Color strawberryJam = new Color32(255, 111, 150, 255);
    [SerializeField] private Color blueberryJam = new Color32(117, 163, 255, 255);
    [SerializeField] private Color kiwiJam = new Color32(177, 228, 85, 255);
    [SerializeField] private Color orangeJam = new Color32(255, 167, 65, 255);
    [SerializeField] private Color grapeJam = new Color32(176, 103, 236, 255);
    [SerializeField] private Color pineappleJam = new Color32(255, 212, 75, 255);
    [SerializeField] private Color peachJam = new Color32(255, 157, 136, 255);
    [Header("Orchard Bear Motion")]
    [SerializeField, Range(0f, 4f)] private float bearIdleLift = 1.4f;
    [SerializeField, Range(0f, 4f)] private float bearSwayDegrees = 1.25f;
    [SerializeField, Range(0f, 8f)] private float bearNodDegrees = 5f;
    [SerializeField, Range(2f, 8f)] private float bearBlinkInterval = 3.8f;
    [SerializeField, Range(0f, 1f)] private float bearMouthMotion = 1f;
    [SerializeField, Range(3f, 14f)] private float bearMouthCycleSeconds = 6.8f;
    [SerializeField, Range(.15f, 2f)] private float bearMouthOpenSeconds = .85f;
    [SerializeField, Range(0f, 1f)] private float bearMouthTransitionSeconds = .35f;
    [SerializeField, Range(0f, 1f)] private float bearBodyMotion = .85f;
    [SerializeField, Range(0f, 1f)] private float bearHandMotion = 1f;
    [SerializeField] private Sprite bearSmileFrame, bearBlinkFrame, bearLiftFrame;

    private readonly FruitHarvestBoard board = new();
    private readonly int[] goalAmounts = new int[FruitHarvestBoard.KindCount];
    private readonly int[] slotByFruit = new int[FruitHarvestBoard.KindCount];
    private readonly int[] fruitBySlot = new int[FruitHarvestBoard.KindCount];
    private readonly int[] collected = new int[FruitHarvestBoard.KindCount];
    private readonly Vector3[] goalIconScales = new Vector3[FruitHarvestBoard.KindCount];
    private readonly float[] goalPopTimes = new float[FruitHarvestBoard.KindCount];
    private readonly int[] goalSplashStarts = new int[FruitHarvestBoard.KindCount];
    private readonly int[] falls = new int[FruitHarvestBoard.CellCount];
    private readonly float[] fallDurations = new float[FruitHarvestBoard.Width];
    private readonly Vector3[] restingFruitPositions = new Vector3[FruitHarvestBoard.CellCount];
    private readonly Vector3[] restingFruitScales = new Vector3[FruitHarvestBoard.CellCount];
    private readonly List<Image> effectPool = new();
    private readonly List<Flight> flights = new();
    private readonly List<BurstParticle> bursts = new();
    private int activeGoalCount;
    private Vector3 bearScale, bearRestPosition;
    private Quaternion bearRestRotation;
    private float bearNodStarted = float.NegativeInfinity;
    private float bearNextBlink, bearAnimationStarted;
    private float bearMouthOpenness, bearMouthOpenUntil;
    private Image bearImage, bearMouthOverlay;
    private Sprite bearOpenFrame;
    private bool bearCelebrating;
    private const float BearNodDuration = .48f;
    private const float BearBlinkDuration = .14f;
    private int turnsRemaining, selected = -1, dragStart = -1, pointerId, activeEffects;
    private Vector2 pointerStart;
    private bool busy, finished, loading;

    private enum FruitKind { Strawberry, Blueberry, Kiwi, Orange, Grape, Pineapple, Peach }

    [Serializable]
    private struct GoalTarget
    {
        public FruitKind fruit;
        [Min(1)] public int amount;
    }

    [Serializable]
    private struct GoalSlot
    {
        public RectTransform root;
        public Image icon;
        public TMP_Text count;
    }

    private sealed class Flight
    {
        public Image image;
        public Vector2 origin, launch, approach, destination;
        public int fruit, trailStart, trailCount;
        public float delay, duration, tilt;
        public bool toGoal, finished;
    }

    private struct BurstParticle
    {
        public Image image;
        public Vector2 origin, velocity;
        public Color tint;
        public float angle;
    }

    private void Awake()
    {
        if (!ValidateBoard())
        {
            enabled = false;
            return;
        }
        ConfigureGoals();
        ApplyBoardBackgroundOpacity();
        bearScale = bear.localScale;
        bearRestPosition = bear.localPosition;
        bearRestRotation = bear.localRotation;
        bearImage = bear.GetComponent<Image>();
        bearOpenFrame = bearImage != null ? bearImage.sprite : null;
        if (bearOpenFrame != null && bearSmileFrame != null)
            CreateBearMouthOverlay();
        for (int i = 0; i < restingFruitPositions.Length; i++)
        {
            RectTransform cell = cells[i];
            RectTransform fruit = tileFruit[i].rectTransform;
            restingFruitScales[i] = fruit.localScale;
            Vector3 center = cell.TransformPoint(cell.rect.center);
            Vector3 pivotOffset = fruit.TransformVector(fruit.rect.center);
            restingFruitPositions[i] = fruit.parent.InverseTransformPoint(center - pivotOffset);
        }
        restart.onClick.AddListener(ResetBoard);
        continueButton.onClick.AddListener(Continue);
        BoosterPressFeedback.Attach(restart, null, 1.05f);
        BoosterPressFeedback.Attach(continueButton, null, 1.05f);
        ResetBoard();
    }

    private bool ValidateBoard()
    {
        int cellCount = FruitHarvestBoard.CellCount;
        if (cells == null || cells.Length != cellCount || tileFruit == null || tileFruit.Length != cellCount)
        {
            Debug.LogError("FruitHarvest needs 25 board cells and 25 fruit images.", this);
            return false;
        }
        for (int i = 0; i < cellCount; i++)
        {
            if (cells[i] != null && tileFruit[i] != null) continue;
            Debug.LogError($"FruitHarvest cell {i + 1:00} is missing its cell or fruit reference.", this);
            return false;
        }
        return true;
    }

    private void ApplyBoardBackgroundOpacity()
    {
        if (boardBackgroundRim != null) SetBackgroundOpacity(boardBackgroundRim);
        if (cells == null) return;
        foreach (RectTransform cell in cells)
            if (cell != null && cell.TryGetComponent(out Image background)) SetBackgroundOpacity(background);
    }

    private void SetBackgroundOpacity(Image image)
    {
        Color color = image.color;
        color.a = boardBackgroundOpacity;
        image.color = color;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        UnityEditor.EditorApplication.delayCall -= PreviewLayout;
        UnityEditor.EditorApplication.delayCall += PreviewLayout;
    }

    private void PreviewLayout()
    {
        if (this == null || Application.isPlaying || !gameObject.scene.IsValid()) return;
        ConfigureGoals();
        DrawGoalCounts();
        ApplyBoardBackgroundOpacity();
    }
#endif

    private void ConfigureGoals()
    {
        Array.Fill(slotByFruit, -1);
        Array.Clear(goalAmounts, 0, goalAmounts.Length);
        activeGoalCount = 0;
        if (goalSlots == null || fruits == null) return;

        int capacity = Mathf.Min(goalSlots.Length, fruitBySlot.Length);
        if (goals != null)
        {
            foreach (GoalTarget goal in goals)
            {
                int fruit = (int)goal.fruit;
                if (fruit < 0 || fruit >= goalAmounts.Length || fruit >= fruits.Length || goal.amount <= 0)
                    continue;

                if (slotByFruit[fruit] < 0)
                {
                    if (activeGoalCount == capacity) continue;
                    GoalSlot view = goalSlots[activeGoalCount];
                    if (view.root == null || view.icon == null || view.count == null) continue;
                    slotByFruit[fruit] = activeGoalCount;
                    fruitBySlot[activeGoalCount++] = fruit;
                }
                goalAmounts[fruit] = Mathf.Max(goalAmounts[fruit], goal.amount);
            }
        }

        bool twoRows = activeGoalCount > 3;
        int columns = twoRows ? (activeGoalCount + 1) / 2 : activeGoalCount;
        if (goalBanner != null)
        {
            float height = Mathf.Max(1f, twoRows ? twoRowHeight : oneRowHeight);
            goalBanner.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            if (goalBanner.TryGetComponent(out Image banner) &&
                banner.type == Image.Type.Sliced && banner.hasBorder && banner.overrideSprite != null)
            {
                // Scale the end slices uniformly so the berries keep their proportions.
                banner.pixelsPerUnitMultiplier = banner.overrideSprite.rect.height / (height * banner.pixelsPerUnit);
            }
        }
        if (playArea != null)
            playArea.offsetMax = new Vector2(playArea.offsetMax.x, twoRows ? -twoRowBoardSpacing : 0f);

        for (int i = 0; i < goalSlots.Length; i++)
        {
            GoalSlot view = goalSlots[i];
            if (view.root == null) continue;
            bool visible = i < activeGoalCount;
            if (view.root.gameObject.activeSelf != visible) view.root.gameObject.SetActive(visible);
            if (!visible) continue;

            float y = twoRows ? (i < columns ? .74f : .26f) : .5f;
            Vector2 anchor = new Vector2((i % columns + .5f) / columns, y);
            Vector2 offset = view.root.anchoredPosition;
            view.root.anchorMin = view.root.anchorMax = anchor;
            view.root.anchoredPosition = offset;
            int fruit = fruitBySlot[i];
            view.icon.sprite = fruits[fruit];
            goalIconScales[fruit] = view.icon.rectTransform.localScale;
        }
    }

    private void CreateBearMouthOverlay()
    {
        var overlay = new GameObject("Mouth Transition", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        overlay.layer = bear.gameObject.layer;
        var rect = (RectTransform)overlay.transform;
        rect.SetParent(bear, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = bear.pivot;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        bearMouthOverlay = overlay.GetComponent<Image>();
        bearMouthOverlay.sprite = bearOpenFrame;
        bearMouthOverlay.preserveAspect = bearImage.preserveAspect;
        bearMouthOverlay.color = bearImage.color;
        bearMouthOverlay.raycastTarget = false;
        bearMouthOverlay.enabled = false;
    }

    private void LateUpdate()
    {
        if (bearCelebrating || bear == null) return;
        float time = Time.unscaledTime;
        float breath = (1f - Mathf.Cos(time * 1.5f)) * .5f;
        float sway = Mathf.Sin(time * 1.28f);
        float nod = Mathf.Sin(Mathf.PI * Mathf.Clamp01((time - bearNodStarted) / BearNodDuration));
        bear.localPosition = bearRestPosition + new Vector3(.65f * sway * bearBodyMotion, bearIdleLift * breath * bearBodyMotion - nod, 0f);
        bear.localRotation = bearRestRotation * Quaternion.Euler(0f, 0f, bearSwayDegrees * sway * bearBodyMotion - .5f * bearNodDegrees * nod);
        AnimateBearFrames(time, nod);
    }

    private void AnimateBearFrames(float time, float reaction)
    {
        if (bearImage == null || bearOpenFrame == null) return;
        float transition = Mathf.Max(0f, bearMouthTransitionSeconds);
        float period = Mathf.Max(bearMouthCycleSeconds, 3f);
        float phase = Mathf.Repeat(time - bearAnimationStarted, period);
        float start = Mathf.Min(2.1f, period * .25f);
        float idleOpenUntil = Mathf.Min(start + transition + bearMouthOpenSeconds * bearMouthMotion, period - transition);
        bool open = bearMouthMotion <= 0f || (phase >= start && phase < idleOpenUntil) ||
            time < bearMouthOpenUntil || reaction > .23f;
        float target = open ? 1f : 0f;
        bearMouthOpenness = transition <= 0f ? target :
            Mathf.MoveTowards(bearMouthOpenness, target, Time.unscaledDeltaTime / transition);

        float idleLiftStart = start + transition + .1f;
        float reactionLiftUntil = bearMouthOpenUntil - Mathf.Max(0f, bearMouthOpenSeconds - .24f * bearHandMotion);
        bool lifting = bearLiftFrame != null && bearHandMotion > 0f && bearMouthOpenness >= .99f &&
            (reaction > 1f - .57f * bearHandMotion || time < reactionLiftUntil ||
                (phase >= idleLiftStart && phase < idleLiftStart + .31f * bearHandMotion));
        if (time >= bearNextBlink + BearBlinkDuration)
            bearNextBlink = time + bearBlinkInterval + .42f * Mathf.Sin(time * 1.73f);
        bool blinking = time >= bearNextBlink;
        if (blinking && (lifting || (bearMouthMotion > 0f && bearMouthOpenness > 0f)))
        {
            bearNextBlink = time + .09f;
            blinking = false;
        }

        Sprite frame = bearOpenFrame;
        bool blendMouth = false;
        if (lifting) frame = bearLiftFrame;
        else if (blinking && bearBlinkFrame != null) frame = bearBlinkFrame;
        else if (bearSmileFrame != null && bearMouthOpenness < 1f)
        {
            frame = bearSmileFrame;
            blendMouth = bearMouthOpenness > 0f;
        }
        if (bearImage.sprite != frame) bearImage.sprite = frame;
        if (bearMouthOverlay == null) return;
        if (bearMouthOverlay.enabled != blendMouth) bearMouthOverlay.enabled = blendMouth;
        if (blendMouth) bearMouthOverlay.canvasRenderer.SetAlpha(bearMouthOpenness);
    }

    private void ResetBearPose()
    {
        bear.localPosition = bearRestPosition;
        bear.localRotation = bearRestRotation;
        bear.localScale = bearScale;
        if (bearMouthOverlay != null) bearMouthOverlay.enabled = false;
        if (bearImage != null && bearOpenFrame != null) bearImage.sprite = bearOpenFrame;
    }

    private bool CanPlay => isActiveAndEnabled && !busy && !finished && !loading && !AudioSettingsUI.IsOpen;

    public void OnPointerDown(PointerEventData data)
    {
        if (!CanPlay || dragStart >= 0 || data.button != PointerEventData.InputButton.Left) return;
        dragStart = CellAt(data.position, data.pressEventCamera);
        pointerStart = data.position;
        pointerId = data.pointerId;
    }

    public void OnPointerUp(PointerEventData data)
    {
        if (dragStart < 0 || pointerId != data.pointerId) return;
        int from = dragStart;
        dragStart = -1;
        if (!CanPlay) return;
        Vector2 delta = data.position - pointerStart;
        float threshold = 12f * GetComponentInParent<Canvas>().scaleFactor;
        if (Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y)) >= threshold)
        {
            int step = Mathf.Abs(delta.x) >= Mathf.Abs(delta.y)
                ? (delta.x > 0 ? 1 : -1)
                : (delta.y < 0 ? FruitHarvestBoard.Width : -FruitHarvestBoard.Width);
            if (FruitHarvestBoard.Adjacent(from, from + step))
                StartCoroutine(Swap(from, from + step));
            return;
        }
        if (selected == from) selected = -1;
        else if (FruitHarvestBoard.Adjacent(selected, from)) StartCoroutine(Swap(selected, from));
        else selected = from;
        DrawHints();
    }

    private int CellAt(Vector2 position, Camera camera)
    {
        for (int i = 0; i < cells.Length; i++)
            if (RectTransformUtility.RectangleContainsScreenPoint(cells[i], position, camera)) return i;
        return -1;
    }

    private void ResetBoard()
    {
        if (busy || loading || AudioSettingsUI.IsOpen) return;
        board.Reset();
        Array.Clear(collected, 0, collected.Length);
        turnsRemaining = StartingTurns;
        finished = false;
        selected = dragStart = -1;
        bearNodStarted = float.NegativeInfinity;
        bearAnimationStarted = Time.unscaledTime;
        bearNextBlink = bearAnimationStarted + 1.05f;
        bearMouthOpenUntil = float.NegativeInfinity;
        bearMouthOpenness = 0f;
        ResetBearPose();
        comboLabel.gameObject.SetActive(false);
        continueCaption.text = "Bỏ qua";
        DrawBoard();
        DrawHud();
    }

    private void DrawBoard(float fallRowHeight = 0f)
    {
        for (int i = 0; i < tileFruit.Length; i++)
        {
            tileFruit[i].enabled = true;
            tileFruit[i].sprite = fruits[board[i]];
            RectTransform fruit = tileFruit[i].rectTransform;
            fruit.localScale = restingFruitScales[i];
            fruit.localPosition = restingFruitPositions[i] + Vector3.up * (falls[i] * fallRowHeight);
        }
        DrawHints();
    }

    private void DrawHints()
    {
        for (int i = 0; i < hints.Length; i++)
            hints[i].enabled = !finished && (i == selected ||
                (!busy && selected < 0 && turnsRemaining == StartingTurns && (i == 17 || i == 18)));
    }

    private void DrawHud()
    {
        turns.text = turnsRemaining.ToString();
        DrawGoalCounts();
    }

    private void DrawGoalCounts()
    {
        for (int i = 0; i < activeGoalCount; i++)
        {
            int fruit = fruitBySlot[i];
            goalSlots[i].count.text = Mathf.Min(goalAmounts[fruit], collected[fruit]) + "/" + goalAmounts[fruit];
        }
    }

    private bool AllGoalsCollected()
    {
        for (int i = 0; i < activeGoalCount; i++)
        {
            int fruit = fruitBySlot[i];
            if (collected[fruit] < goalAmounts[fruit]) return false;
        }
        return activeGoalCount > 0;
    }

    private IEnumerator Swap(int a, int b)
    {
        if (!CanPlay) yield break;
        busy = true;
        restart.interactable = continueButton.interactable = false;
        selected = -1;
        DrawHints();

        yield return Slide(a, b);
        board.Exchange(a, b);
        DrawBoard();
        uint matches = board.FindMatches();
        if (matches == 0)
        {
            yield return Slide(a, b);
            board.Exchange(a, b);
            DrawBoard();
        }
        else
        {
            turnsRemaining--;
            DrawHud();
            int chain = 0;
            do
            {
                yield return Harvest(matches, ++chain);
                matches = board.FindMatches();
            } while (matches != 0);
            if (AllGoalsCollected())
                yield return Win();
            else if (turnsRemaining == 0)
                finished = true;
            else
            {
                board.EnsurePlayable();
                DrawBoard();
            }
        }

        busy = false;
        restart.interactable = continueButton.interactable = true;
        DrawHints();
    }

    private IEnumerator Slide(int a, int b)
    {
        RectTransform one = tileFruit[a].rectTransform;
        RectTransform two = tileFruit[b].rectTransform;
        Vector3 first = one.position, second = two.position;
        for (float elapsed = 0; elapsed < .105f; elapsed += Time.unscaledDeltaTime)
        {
            float t = Mathf.SmoothStep(0, 1, elapsed / .105f);
            one.position = Vector3.LerpUnclamped(first, second, t);
            two.position = Vector3.LerpUnclamped(second, first, t);
            yield return null;
        }
    }

    private IEnumerator Harvest(uint matches, int chain)
    {
        yield return InflateMatches(matches);
        flights.Clear();
        bursts.Clear();
        activeEffects = 0;
        for (int i = 0; i < goalPopTimes.Length; i++)
        {
            goalPopTimes[i] = float.NegativeInfinity;
            goalSplashStarts[i] = -1;
        }
        int goalOrder = 0;
        float duration = BurstDuration;
        for (int i = 0; i < tileFruit.Length; i++)
        {
            if (!FruitHarvestBoard.Includes(matches, i)) continue;
            Image fruit = tileFruit[i];
            Vector2 origin = ToEffects(fruit.rectTransform);
            fruit.enabled = false;
            fruit.rectTransform.localScale = restingFruitScales[i];
            int kind = board[i];
            bool isGoal = slotByFruit[kind] >= 0;
            Flight flight = AddFlight(origin, kind, isGoal, isGoal ? goalOrder++ : i);
            duration = Mathf.Max(duration, flight.delay + flight.duration);
            AddBurst(origin, i, kind);
        }
        if (chain > 1)
        {
            comboLabel.text = "COMBO ×" + chain;
            comboLabel.gameObject.SetActive(true);
        }
        AudioSettingsUI.PlayHaptic();
        // Capture the matched sprites and origins before the existing cell images are reused for the refill.
        board.Refill(matches, falls);
        float rowHeight = Mathf.Abs(restingFruitPositions[0].y - restingFruitPositions[FruitHarvestBoard.Width].y);
        DrawBoard(rowHeight);
        float fallDuration = PrepareFall();
        bool falling = fallDuration > 0f;
        float tailDuration = goalOrder > 0 ? GoalPulseDuration : .08f;
        float animationDuration = Mathf.Max(fallDuration, duration + tailDuration);
        for (float elapsed = 0; elapsed < animationDuration; elapsed += Time.unscaledDeltaTime)
        {
            if (falling)
            {
                DrawFall(rowHeight, elapsed);
                falling = elapsed < fallDuration;
            }
            foreach (Flight flight in flights) DrawFlight(flight, elapsed);
            foreach (BurstParticle particle in bursts) DrawBurst(particle, elapsed);
            for (int i = 0; i < activeGoalCount; i++)
            {
                int fruit = fruitBySlot[i];
                float phase = Mathf.Clamp01((elapsed - goalPopTimes[fruit]) / GoalPulseDuration);
                goalSlots[i].icon.rectTransform.localScale = goalIconScales[fruit] * (1f + .22f * Mathf.Sin(phase * Mathf.PI));
                DrawLandingSplash(fruit, phase);
            }
            if (chain > 1)
            {
                float pop = Mathf.Clamp01(elapsed / .24f);
                comboLabel.rectTransform.localScale = Vector3.one * (.8f + .2f * pop + .16f * Mathf.Sin(pop * Mathf.PI));
                comboLabel.alpha = 1f - Mathf.Clamp01((elapsed - duration + .1f) / .18f);
            }
            yield return null;
        }
        if (falling) DrawFall(rowHeight, fallDuration);
        foreach (Flight flight in flights) DrawFlight(flight, duration + .01f);
        for (int i = 0; i < activeEffects; i++) effectPool[i].enabled = false;
        for (int i = 0; i < activeGoalCount; i++)
            goalSlots[i].icon.rectTransform.localScale = goalIconScales[fruitBySlot[i]];
        comboLabel.gameObject.SetActive(false);
    }

    private IEnumerator InflateMatches(uint matches)
    {
        float duration = Mathf.Max(.01f, matchPopDuration);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed = Mathf.Min(elapsed + Time.unscaledDeltaTime, duration);
            DrawMatchPop(matches, elapsed / duration);
            yield return null;
        }
    }

    private void DrawMatchPop(uint matches, float progress)
    {
        float scale = Mathf.Lerp(1f, matchPopScale, progress * progress);
        for (int i = 0; i < tileFruit.Length; i++)
            if (FruitHarvestBoard.Includes(matches, i))
                tileFruit[i].rectTransform.localScale = restingFruitScales[i] * scale;
    }

    private Vector2 ToEffects(RectTransform source) =>
        effects.InverseTransformPoint(source.TransformPoint(source.rect.center));

    private Color JamTint(int fruit) => fruit switch
    {
        0 => strawberryJam,
        1 => blueberryJam,
        2 => kiwiJam,
        3 => orangeJam,
        4 => grapeJam,
        5 => pineappleJam,
        _ => peachJam
    };

    private Flight AddFlight(Vector2 origin, int fruit, bool toGoal, int order)
    {
        int trailStart = activeEffects;
        int trailCount = Mathf.Clamp(trailDrops, 1, 12);
        for (int i = 0; i < trailCount; i++)
            Effect(jamDrop, jamDropSize * Mathf.Lerp(1f, .55f, i / (float)trailCount), Color.clear);

        if (toGoal && goalSplashStarts[fruit] < 0)
        {
            goalSplashStarts[fruit] = activeEffects;
            for (int i = 0; i < LandingDrops; i++)
                Effect(jamDrop, jamDropSize * (.72f + .15f * (i % 2)), Color.clear);
        }

        Image image = Effect(fruits[fruit], 42f, Color.white);
        image.rectTransform.anchoredPosition = origin;
        float side = order % 2 == 0 ? -1f : 1f;
        Vector2 destination = toGoal ? ToEffects(goalSlots[slotByFruit[fruit]].icon.rectTransform)
            : origin + new Vector2(side * 16f, 34f);
        var flight = new Flight
        {
            image = image, origin = origin, destination = destination,
            launch = origin + (toGoal ? new Vector2(46f + 11f * (order % 3 - 1), 45f) : new Vector2(side * 7f, 22f)),
            approach = destination + (toGoal ? new Vector2(32f, -25f) : new Vector2(-side * 7f, -12f)),
            fruit = fruit, trailStart = trailStart, trailCount = trailCount, toGoal = toGoal,
            delay = BurstLeadIn + (toGoal ? Mathf.Min(order, 6) * FlightStagger : 0f),
            duration = toGoal ? FlightDuration : LocalFlightDuration, tilt = side * 22f
        };
        flights.Add(flight);
        return flight;
    }

    private void AddBurst(Vector2 origin, int cell, int fruit)
    {
        const int count = 7;
        Color tint = JamTint(fruit);
        for (int i = 0; i < count; i++)
        {
            float angle = (i / (float)count + .053f * cell) * Mathf.PI * 2f;
            float size = jamDropSize * (.62f + .2f * (i % 3));
            bursts.Add(new BurstParticle
            {
                image = Effect(jamDrop, size, Color.clear),
                origin = origin, tint = tint,
                velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (jamBurstSpread + 3f * (i % 2)),
                angle = angle * Mathf.Rad2Deg
            });
        }
    }

    private Image Effect(Sprite sprite, float size, Color color)
    {
        if (activeEffects == effectPool.Count)
        {
            var instance = new GameObject("Harvest Particle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            instance.transform.SetParent(effects, false);
            effectPool.Add(instance.GetComponent<Image>());
        }
        Image image = effectPool[activeEffects++];
        image.enabled = true;
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.rectTransform.sizeDelta = Vector2.one * size;
        image.rectTransform.localScale = Vector3.one;
        image.rectTransform.localRotation = Quaternion.identity;
        image.color = color;
        return image;
    }

    private void DrawFlight(Flight flight, float time)
    {
        if (flight.finished) return;
        if (time < flight.delay)
        {
            flight.image.enabled = false;
            return;
        }
        float t = Mathf.Clamp01((time - flight.delay) / flight.duration);
        DrawTrail(flight, t);
        if (t >= 1f)
        {
            flight.image.enabled = false;
            flight.finished = true;
            if (flight.toGoal)
            {
                collected[flight.fruit] = Mathf.Min(goalAmounts[flight.fruit], collected[flight.fruit] + 1);
                goalPopTimes[flight.fruit] = time;
                if (Time.unscaledTime - bearNodStarted >= BearNodDuration)
                    bearNodStarted = Time.unscaledTime;
                bearMouthOpenUntil = Time.unscaledTime + bearMouthTransitionSeconds + bearMouthOpenSeconds;
                DrawHud();
            }
            return;
        }
        flight.image.enabled = true;
        RectTransform rect = flight.image.rectTransform;
        rect.anchoredPosition = FlightPoint(flight, t);
        rect.localScale = Vector3.one * (1f - .62f * t * t + .2f * Mathf.Sin(Mathf.PI * t));
        rect.localRotation = Quaternion.Euler(0, 0, flight.tilt * Mathf.Sin(t * Mathf.PI));
        float opacity = Mathf.InverseLerp(0f, .14f, t) * (1f - Mathf.InverseLerp(flight.toGoal ? .85f : .42f, 1f, t));
        flight.image.color = new Color(1f, 1f, 1f, opacity);
    }

    private static Vector2 FlightPoint(Flight flight, float t)
    {
        float u = 1f - t;
        return u * u * u * flight.origin + 3f * u * u * t * flight.launch +
            3f * u * t * t * flight.approach + t * t * t * flight.destination;
    }

    private void DrawTrail(Flight flight, float t)
    {
        float fade = 1f - Mathf.InverseLerp(.88f, 1f, t);
        float lagStep = (flight.toGoal ? .225f : .44f) / flight.trailCount;
        Color tint = JamTint(flight.fruit);
        for (int i = 0; i < flight.trailCount; i++)
        {
            float lag = (i + 1) * lagStep;
            float tail = i / (float)flight.trailCount;
            Vector2 point = FlightPoint(flight, Mathf.Max(0f, t - lag));
            point.x += Mathf.Sin(i * 1.9f) * (2f + tail * 4f);
            PlaceParticle(effectPool[flight.trailStart + i], point, 1f - .38f * tail, -18f + i * 11f,
                tint, t > lag ? fade * Mathf.Lerp(.95f, .26f, tail) : 0f);
        }
    }

    private static void DrawBurst(BurstParticle particle, float time)
    {
        float t = Mathf.Clamp01(time / BurstDuration);
        Vector2 point = particle.origin + particle.velocity * Mathf.Sqrt(t);
        point.y -= 11f * t * t;
        PlaceParticle(particle.image, point, 1f - .48f * t, particle.angle + 54f * t,
            particle.tint, 1f - t);
    }

    private void DrawLandingSplash(int fruit, float phase)
    {
        int start = goalSplashStarts[fruit];
        if (start < 0) return;
        Vector2 origin = ToEffects(goalSlots[slotByFruit[fruit]].icon.rectTransform);
        Color tint = JamTint(fruit);
        for (int i = 0; i < LandingDrops; i++)
        {
            float angle = (i + .4f) * Mathf.PI * .5f;
            float radius = 3f + jamLandingSpread * Mathf.Sqrt(phase);
            Vector2 point = origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            PlaceParticle(effectPool[start + i], point, 1f - .4f * phase, angle * Mathf.Rad2Deg, tint, 1f - phase);
        }
    }

    private static void PlaceParticle(Image image, Vector2 point, float scale, float rotation, Color tint, float opacity)
    {
        image.enabled = opacity > .008f;
        if (!image.enabled) return;
        RectTransform transform = image.rectTransform;
        transform.anchoredPosition = point;
        transform.localScale = Vector3.one * scale;
        transform.localRotation = Quaternion.Euler(0, 0, rotation);
        tint.a *= opacity;
        image.color = tint;
    }

    private float PrepareFall()
    {
        float secondsPerRow = Mathf.Max(.01f, fruitFallSecondsPerRow);
        float endTime = 0f;
        for (int column = 0; column < FruitHarvestBoard.Width; column++)
        {
            int longestFall = 0;
            for (int i = column; i < falls.Length; i += FruitHarvestBoard.Width)
                longestFall = Mathf.Max(longestFall, falls[i]);
            float duration = Mathf.Sqrt(longestFall) * secondsPerRow;
            fallDurations[column] = duration;
            endTime = Mathf.Max(endTime, duration);
        }
        return endTime;
    }

    private void DrawFall(float rowHeight, float elapsed)
    {
        for (int column = 0; column < FruitHarvestBoard.Width; column++)
        {
            float duration = fallDurations[column];
            if (duration <= 0f) continue;
            // A shared easing phase preserves the gap between neighboring pieces.
            float t = Mathf.Clamp01(elapsed / duration);
            float smooth = t * (2f - t);
            float remaining = rowHeight * (1f - smooth * smooth);
            for (int i = column; i < tileFruit.Length; i += FruitHarvestBoard.Width)
            {
                if (falls[i] == 0) continue;
                tileFruit[i].rectTransform.localPosition = restingFruitPositions[i] +
                    Vector3.up * (falls[i] * remaining);
            }
        }
    }

    private IEnumerator Win()
    {
        finished = true;
        bearCelebrating = true;
        continueCaption.text = "Tiếp tục";
        ResetBearPose();
        for (float elapsed = 0f; elapsed < .43f; elapsed += Time.unscaledDeltaTime)
        {
            float up = Mathf.Sin(Mathf.PI * elapsed / .43f);
            bear.localPosition = bearRestPosition + Vector3.up * (12f * up);
            AnimateBearFrames(Time.unscaledTime, up);
            yield return null;
        }
        ResetBearPose();
        bearCelebrating = false;
    }

    private void Continue()
    {
        if (busy || loading || AudioSettingsUI.IsOpen) return;
        if (!Application.CanStreamedLevelBeLoaded(continueScene)) return;
        loading = SceneManager.LoadSceneAsync(continueScene) != null;
    }
}
