using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shared persistent storage for FruitJam Quest stats so JamPackGameplayController
/// and Home's QuestModalController read/write the exact same PlayerPrefs keys.
/// </summary>
public static class QuestProgressStore
{
    public const string SeededKey = "FruitJam_Quest_SeededV1";
    public const string ShuffleKey = "FruitJam_Quest_ShuffleUsed";
    public const string CoinsEarnedKey = "FruitJam_Quest_CoinsEarned";
    public const string BroomKey = "FruitJam_Quest_BroomUsed";
    public const string MagnetKey = "FruitJam_Quest_MagnetUsed";
    public const string HoneyPotsKey = "FruitJam_Quest_HoneyPots";
    public const string TaskClaimedPrefix = "FruitJam_Quest_TaskClaimed_";
    public const string MilestoneClaimedPrefix = "FruitJam_Quest_MilestoneClaimed_";

    public static void AddShuffleUsed(int delta = 1) => Increment(ShuffleKey, delta);
    public static void AddCoinsEarned(int delta) => Increment(CoinsEarnedKey, delta);
    public static void AddBroomUsed(int delta = 1) => Increment(BroomKey, delta);
    public static void AddMagnetUsed(int delta = 1) => Increment(MagnetKey, delta);
    public static void AddSwapUsed(int delta = 1) => Increment(MagnetKey, delta);

    public static int GetStat(string key) => Mathf.Max(0, PlayerPrefs.GetInt(key, 0));
    public static void SetStat(string key, int value, bool saveNow = true)
    {
        PlayerPrefs.SetInt(key, Mathf.Max(0, value));
        if (saveNow) PlayerPrefs.Save();
    }

    public static bool IsTaskClaimed(int index) => PlayerPrefs.GetInt(TaskClaimedPrefix + index, 0) != 0;
    public static void SetTaskClaimed(int index, bool claimed, bool saveNow = true)
    {
        PlayerPrefs.SetInt(TaskClaimedPrefix + index, claimed ? 1 : 0);
        if (saveNow) PlayerPrefs.Save();
    }

    public static bool IsMilestoneClaimed(int index) => PlayerPrefs.GetInt(MilestoneClaimedPrefix + index, 0) != 0;
    public static void SetMilestoneClaimed(int index, bool claimed, bool saveNow = true)
    {
        PlayerPrefs.SetInt(MilestoneClaimedPrefix + index, claimed ? 1 : 0);
        if (saveNow) PlayerPrefs.Save();
    }

    public static int GetHoneyPots() => Mathf.Max(0, PlayerPrefs.GetInt(HoneyPotsKey, 0));
    public static void SetHoneyPots(int value, bool saveNow = true)
    {
        PlayerPrefs.SetInt(HoneyPotsKey, Mathf.Max(0, value));
        if (saveNow) PlayerPrefs.Save();
    }

    public static void ResetAll(bool reseedDemo = false)
    {
        // Keep SeededKey = 1 when resetting to 0 so Start() NEVER re-seeds demo values back on next Play!
        PlayerPrefs.SetInt(SeededKey, 1);
        PlayerPrefs.SetInt(ShuffleKey, 0);
        PlayerPrefs.SetInt(CoinsEarnedKey, 0);
        PlayerPrefs.SetInt(BroomKey, 0);
        PlayerPrefs.SetInt(MagnetKey, 0);
        PlayerPrefs.SetInt(HoneyPotsKey, 0);
        for (int i = 0; i < 8; i++)
        {
            PlayerPrefs.SetInt(TaskClaimedPrefix + i, 0);
            PlayerPrefs.SetInt(MilestoneClaimedPrefix + i, 0);
        }
        if (reseedDemo) SeedDemoStarterProgress();
        else PlayerPrefs.Save();
    }

    public static void SeedDemoStarterProgress()
    {
        // Gives 3 ready-to-claim tasks + 1 in-progress task so player can immediately test Claim -> Milestone 3/3 -> Gift Box!
        PlayerPrefs.SetInt(SeededKey, 1);
        PlayerPrefs.SetInt(ShuffleKey, 2);
        PlayerPrefs.SetInt(CoinsEarnedKey, 100);
        PlayerPrefs.SetInt(BroomKey, 2);
        PlayerPrefs.SetInt(MagnetKey, 1);
        PlayerPrefs.SetInt(HoneyPotsKey, 0);
        for (int i = 0; i < 4; i++) PlayerPrefs.SetInt(TaskClaimedPrefix + i, 0);
        for (int i = 0; i < 3; i++) PlayerPrefs.SetInt(MilestoneClaimedPrefix + i, 0);
        PlayerPrefs.Save();
    }

    private static void Increment(string key, int delta)
    {
        if (delta <= 0) return;
        PlayerPrefs.SetInt(key, GetStat(key) + delta);
        PlayerPrefs.Save();
    }
}

/// <summary>
/// Full interactive Quest Modal controller for Home.unity:
/// - Smooth open/close toggle from Canvas/Task button, CloseButton (X), and DimOverlay.
/// - Real task titles + live progress bars + crisp progress text ("2/2", "100/100", etc.).
/// - Claim animation: honey pot flies to milestone bar, morphs into green checkmark while card cell flips beige -> gold.
/// - Top 3 milestone bars animate smoothly & Present_1..3 bob gently up and down (with excited wiggle when ready to claim!).
/// </summary>
[DisallowMultipleComponent]
public sealed class QuestModalController : MonoBehaviour
{
    [Serializable]
    public sealed class QuestTaskSlot
    {
        public string title = "Use Shuffle 2 times";
        public string statPrefKey = QuestProgressStore.ShuffleKey;
        public int targetAmount = 2;
        public int honeyReward = 1;

        [Header("Scene UI References")]
        public Image cardBackgroundImage;
        public Button claimButton;
        public TMP_Text titleText;
        public Slider progressSlider;
        public TMP_Text progressText;
        public Image rewardIconImage;
        public TMP_Text rewardCountText;

        [NonSerialized] public Vector3 baseRewardScale = Vector3.one;
        [NonSerialized] public Vector3 baseCardScale = Vector3.one;
        [NonSerialized] public bool isClaiming;
        [NonSerialized] public bool cachedReadyToClaim;
    }

    [Serializable]
    public sealed class MilestoneSlot
    {
        public int requiredPotsInTier = 3;
        public int rewardCoins = 50;

        [Header("Scene UI References")]
        public RectTransform presentRect;
        public Image presentImage;
        public Button presentButton;
        public Slider barSlider;
        public TMP_Text barText;
        public RectTransform honeyIconRect;

        [NonSerialized] public Vector2 basePresentPos;
        [NonSerialized] public Vector3 basePresentScale = Vector3.one;
        [NonSerialized] public bool baseCaptured;
        [NonSerialized] public Image claimedTickBadge;
        [NonSerialized] public bool isClaiming;
        [NonSerialized] public bool cachedClaimed;
        [NonSerialized] public bool cachedReady;
    }

    [Header("Modal Open / Close Wiring")]
    [SerializeField] private GameObject modalRoot;
    [SerializeField] private RectTransform[] animatedRoots;
    [SerializeField] private Image dimOverlayImage;
    [SerializeField] private Button openTaskButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private bool closeOnDimOverlayClick = true;
    [SerializeField] private bool startClosedOnPlay = true;

    [Header("Sprites (bgquest1 1_0 beige, bgquest1 1_1 gold, bgquest1 1_2 tick, honey_0)")]
    [SerializeField] private Sprite cardUnclaimedSprite;
    [SerializeField] private Sprite cardClaimedGoldSprite;
    [SerializeField] private Sprite honeyPotSprite;
    [SerializeField] private Sprite checkmarkSprite;
    [SerializeField] private TMP_FontAsset mainFont;

    [Header("4 Real Quest Tasks & 3 Gift Milestones")]
    [SerializeField] private QuestTaskSlot[] tasks = new QuestTaskSlot[4];
    [SerializeField] private MilestoneSlot[] milestones = new MilestoneSlot[3];

    [Header("Demo / Live Settings")]
    [Tooltip("If player has 0 saved quest data on first run, seeds starter progress (3 ready tasks + 1 half-done) so animations can be tested immediately.")]
    [SerializeField] private bool seedDemoProgressIfEmpty = true;
    [SerializeField] private TMP_Text homeCoinText;

    [Header("Gift Box Gentle Float Animation")]
    [SerializeField, Range(1f, 16f)] private float presentFloatAmplitude = 4.8f;
    [SerializeField, Range(0.5f, 5f)] private float presentFloatSpeed = 2.0f;
    [SerializeField, Range(0f, 12f)] private float readyWiggleAngle = 6.5f;

    private CanvasGroup modalCanvasGroup;
    private float baseDimAlpha = 0.58f;
    private bool isOpen;
    private Coroutine modalAnimRoutine;
    private int displayedHoneyPots;
    private bool initialized;

    private void Awake()
    {
        EnsureInit();
    }

    private void Start()
    {
        if (seedDemoProgressIfEmpty && PlayerPrefs.GetInt(QuestProgressStore.SeededKey, 0) == 0)
        {
            bool anyRealData =
                QuestProgressStore.GetStat(QuestProgressStore.ShuffleKey) > 0 ||
                QuestProgressStore.GetStat(QuestProgressStore.CoinsEarnedKey) > 0 ||
                QuestProgressStore.GetStat(QuestProgressStore.BroomKey) > 0 ||
                QuestProgressStore.GetStat(QuestProgressStore.MagnetKey) > 0 ||
                QuestProgressStore.GetHoneyPots() > 0;
            if (!anyRealData)
                QuestProgressStore.SeedDemoStarterProgress();
            else
                PlayerPrefs.SetInt(QuestProgressStore.SeededKey, 1);
        }

        displayedHoneyPots = QuestProgressStore.GetHoneyPots();
        RefreshAllVisualsInstant();

        if (startClosedOnPlay && modalRoot != null)
        {
            isOpen = false;
            modalRoot.SetActive(false);
        }
        else if (modalRoot != null)
        {
            isOpen = modalRoot.activeSelf;
        }
    }

    private void EnsureInit()
    {
        if (initialized) return;
        initialized = true;

        if (modalRoot == null) modalRoot = gameObject;

        modalCanvasGroup = modalRoot.GetComponent<CanvasGroup>();
        if (modalCanvasGroup == null)
            modalCanvasGroup = modalRoot.AddComponent<CanvasGroup>();

        if (dimOverlayImage != null)
        {
            baseDimAlpha = dimOverlayImage.color.a > 0.05f ? dimOverlayImage.color.a : 0.58f;
            if (closeOnDimOverlayClick)
            {
                Button dimBtn = dimOverlayImage.GetComponent<Button>();
                if (dimBtn == null)
                {
                    dimBtn = dimOverlayImage.gameObject.AddComponent<Button>();
                    dimBtn.transition = Selectable.Transition.None;
                }
                dimBtn.onClick.RemoveAllListeners();
                dimBtn.onClick.AddListener(CloseModal);
            }
        }

        if (openTaskButton != null)
        {
            openTaskButton.onClick.RemoveAllListeners();
            openTaskButton.onClick.AddListener(ToggleModal);
        }

        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(CloseModal);
        }

        if (tasks != null)
        {
            for (int i = 0; i < tasks.Length; i++)
            {
                var t = tasks[i];
                if (t == null) continue;
                if (t.rewardIconImage != null)
                {
                    t.baseRewardScale = t.rewardIconImage.rectTransform.localScale;
                    // Detach the "1" label from inside the honey pot transform so ONLY the honey pot animates (never the "1")!
                    if (t.rewardCountText != null && t.rewardCountText.transform.IsChildOf(t.rewardIconImage.transform))
                    {
                        Transform cardParent = t.rewardIconImage.transform.parent;
                        if (cardParent != null)
                        {
                            t.rewardCountText.transform.SetParent(cardParent, true);
                            t.rewardCountText.transform.SetSiblingIndex(t.rewardIconImage.transform.GetSiblingIndex() + 1);
                        }
                    }
                }
                if (t.cardBackgroundImage != null)
                    t.baseCardScale = t.cardBackgroundImage.rectTransform.localScale;

                if (t.progressSlider != null)
                {
                    NormalizeSliderFillRect(t.progressSlider, 2f, 2f);
                }

                if (t.claimButton == null && t.cardBackgroundImage != null)
                {
                    t.claimButton = t.cardBackgroundImage.GetComponent<Button>();
                    if (t.claimButton == null)
                    {
                        t.claimButton = t.cardBackgroundImage.gameObject.AddComponent<Button>();
                        t.claimButton.transition = Selectable.Transition.None;
                    }
                }

                int capturedIdx = i;
                if (t.claimButton != null)
                {
                    t.claimButton.onClick.RemoveAllListeners();
                    t.claimButton.onClick.AddListener(() => OnTaskClicked(capturedIdx));
                }
            }
        }

        if (milestones != null)
        {
            for (int i = 0; i < milestones.Length; i++)
            {
                var m = milestones[i];
                if (m == null) continue;
                if (m.presentRect != null && !m.baseCaptured)
                {
                    m.basePresentPos = m.presentRect.anchoredPosition;
                    m.basePresentScale = m.presentRect.localScale;
                    m.baseCaptured = true;
                }
                if (m.barSlider != null)
                {
                    NormalizeSliderFillRect(m.barSlider, 2f, 2.5f);
                }
                if (m.presentButton == null && m.presentRect != null)
                {
                    m.presentButton = m.presentRect.GetComponent<Button>();
                    if (m.presentButton == null)
                    {
                        m.presentButton = m.presentRect.gameObject.AddComponent<Button>();
                        m.presentButton.transition = Selectable.Transition.None;
                    }
                }
                if (m.presentImage != null) m.presentImage.raycastTarget = true;

                int capturedIdx = i;
                if (m.presentButton != null)
                {
                    m.presentButton.onClick.RemoveAllListeners();
                    m.presentButton.onClick.AddListener(() => OnMilestoneClicked(capturedIdx));
                }

                EnsureMilestoneClaimedTickBadge(m);
            }
        }
    }

    private void EnsureMilestoneClaimedTickBadge(MilestoneSlot m)
    {
        if (m == null || m.presentRect == null || checkmarkSprite == null) return;
        Transform existing = m.presentRect.Find("ClaimedTickBadge");
        if (existing != null)
        {
            m.claimedTickBadge = existing.GetComponent<Image>();
            return;
        }

        var go = new GameObject("ClaimedTickBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.layer = m.presentRect.gameObject.layer;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(m.presentRect, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(14f, -14f);
        rt.sizeDelta = new Vector2(28f, 28f);

        Image img = go.GetComponent<Image>();
        img.sprite = checkmarkSprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        go.SetActive(false);
        m.claimedTickBadge = img;
    }

    private void Update()
    {
        if (!isOpen || modalRoot == null || !modalRoot.activeInHierarchy) return;

        float t = Time.unscaledTime;

        // 1. Gentle slow floating up-and-down animation for all 3 Gift Boxes (Present_1..3) — zero PlayerPrefs JNI calls per frame!
        if (milestones != null)
        {
            for (int i = 0; i < milestones.Length; i++)
            {
                var m = milestones[i];
                if (m == null || m.presentRect == null || !m.baseCaptured || m.isClaiming) continue;

                if (m.cachedClaimed)
                {
                    m.presentRect.anchoredPosition = Vector2.Lerp(m.presentRect.anchoredPosition, m.basePresentPos, Time.unscaledDeltaTime * 8f);
                    m.presentRect.localRotation = Quaternion.Lerp(m.presentRect.localRotation, Quaternion.identity, Time.unscaledDeltaTime * 8f);
                    m.presentRect.localScale = Vector3.Lerp(m.presentRect.localScale, m.basePresentScale * 0.94f, Time.unscaledDeltaTime * 8f);
                }
                else if (m.cachedReady)
                {
                    float phase = t * (presentFloatSpeed * 1.65f) + i * 1.25f;
                    float yOff = Mathf.Abs(Mathf.Sin(phase)) * (presentFloatAmplitude * 1.45f);
                    float rotZ = Mathf.Sin(phase * 2.0f) * readyWiggleAngle;
                    float s = 1f + 0.045f * Mathf.Sin(phase * 2f);
                    m.presentRect.anchoredPosition = m.basePresentPos + new Vector2(0f, yOff);
                    m.presentRect.localRotation = Quaternion.Euler(0f, 0f, rotZ);
                    m.presentRect.localScale = m.basePresentScale * s;
                }
                else
                {
                    float phase = t * presentFloatSpeed + i * 1.35f;
                    float yOff = Mathf.Sin(phase) * presentFloatAmplitude;
                    m.presentRect.anchoredPosition = m.basePresentPos + new Vector2(0f, yOff);
                    m.presentRect.localRotation = Quaternion.identity;
                    m.presentRect.localScale = m.basePresentScale;
                }
            }
        }

        // 2. Subtle ready-to-claim pulse on completed unclaimed tasks' Honey Pot icons (cached, zero per-frame I/O)
        if (tasks != null)
        {
            for (int i = 0; i < tasks.Length; i++)
            {
                var task = tasks[i];
                if (task == null || task.isClaiming || task.rewardIconImage == null) continue;

                if (task.cachedReadyToClaim)
                {
                    float pulse = 1f + 0.08f * Mathf.Sin(t * 5.2f + i * 0.9f);
                    float tilt = Mathf.Sin(t * 3.6f + i * 0.9f) * 5.5f;
                    task.rewardIconImage.rectTransform.localScale = task.baseRewardScale * pulse;
                    task.rewardIconImage.rectTransform.localRotation = Quaternion.Euler(0f, 0f, tilt);
                }
                else
                {
                    task.rewardIconImage.rectTransform.localScale = task.baseRewardScale;
                    task.rewardIconImage.rectTransform.localRotation = Quaternion.identity;
                }
            }
        }
    }

    // -------------------------------------------------------------------------
    // Open / Close / Toggle Modal
    // -------------------------------------------------------------------------
    public void ToggleModal()
    {
        if (isOpen) CloseModal();
        else OpenModal();
    }

    public void OpenModal()
    {
        EnsureInit();
        if (modalRoot == null) return;

        isOpen = true;
        FruitJamAudioManager.PlayUiClick();
        displayedHoneyPots = QuestProgressStore.GetHoneyPots();
        modalRoot.SetActive(true);
        modalRoot.transform.SetAsLastSibling();
        RefreshAllVisualsInstant();

        if (modalAnimRoutine != null) StopCoroutine(modalAnimRoutine);
        modalAnimRoutine = StartCoroutine(AnimateModalOpenCoroutine());
    }

    public void CloseModal()
    {
        if (!isOpen || modalRoot == null) return;
        isOpen = false;
        FruitJamAudioManager.PlayUiClick();

        if (modalAnimRoutine != null) StopCoroutine(modalAnimRoutine);
        modalAnimRoutine = StartCoroutine(AnimateModalCloseCoroutine());
    }

    private IEnumerator AnimateModalOpenCoroutine()
    {
        modalCanvasGroup.blocksRaycasts = true;
        modalCanvasGroup.interactable = true;

        float dur = 0.24f;
        for (float elapsed = 0f; elapsed < dur; elapsed += Time.unscaledDeltaTime)
        {
            float p = Mathf.Clamp01(elapsed / dur);
            float c1 = 1.65f;
            float c3 = c1 + 1f;
            float easeBack = 1f + c3 * Mathf.Pow(p - 1f, 3f) + c1 * Mathf.Pow(p - 1f, 2f);
            float s = Mathf.LerpUnclamped(0.86f, 1f, easeBack);

            modalCanvasGroup.alpha = Mathf.Clamp01(p * 2.2f);
            if (dimOverlayImage != null)
            {
                Color c = dimOverlayImage.color;
                c.a = Mathf.Lerp(0f, baseDimAlpha, p);
                dimOverlayImage.color = c;
            }
            SetAnimatedRootsScale(s);
            yield return null;
        }

        modalCanvasGroup.alpha = 1f;
        if (dimOverlayImage != null)
        {
            Color c = dimOverlayImage.color;
            c.a = baseDimAlpha;
            dimOverlayImage.color = c;
        }
        SetAnimatedRootsScale(1f);
        modalAnimRoutine = null;
    }

    private IEnumerator AnimateModalCloseCoroutine()
    {
        modalCanvasGroup.blocksRaycasts = false;
        modalCanvasGroup.interactable = false;

        float dur = 0.16f;
        for (float elapsed = 0f; elapsed < dur; elapsed += Time.unscaledDeltaTime)
        {
            float p = Mathf.Clamp01(elapsed / dur);
            float ease = p * p;
            modalCanvasGroup.alpha = 1f - ease;
            SetAnimatedRootsScale(Mathf.Lerp(1f, 0.90f, ease));
            yield return null;
        }

        SetAnimatedRootsScale(1f);
        modalCanvasGroup.alpha = 1f;
        modalRoot.SetActive(false);
        modalAnimRoutine = null;
    }

    private void SetAnimatedRootsScale(float scale)
    {
        if (animatedRoots == null) return;
        for (int i = 0; i < animatedRoots.Length; i++)
        {
            if (animatedRoots[i] != null)
                animatedRoots[i].localScale = Vector3.one * scale;
        }
    }

    // -------------------------------------------------------------------------
    // Visual Refresh & Claim Animations
    // -------------------------------------------------------------------------
    public void RefreshAllVisualsInstant()
    {
        if (tasks != null)
        {
            for (int i = 0; i < tasks.Length; i++)
                RefreshTaskVisual(i);
        }
        RefreshMilestonesInstant(displayedHoneyPots);
        RefreshHomeCoinLabel();
    }

    private void RefreshTaskVisual(int index)
    {
        if (tasks == null || index < 0 || index >= tasks.Length) return;
        var t = tasks[index];
        if (t == null) return;

        int target = Mathf.Max(1, t.targetAmount);
        int current = Mathf.Clamp(QuestProgressStore.GetStat(t.statPrefKey), 0, target);
        bool claimed = QuestProgressStore.IsTaskClaimed(index);
        if (claimed) current = target;
        t.cachedReadyToClaim = !claimed && current >= target;

        if (t.titleText != null)
            t.titleText.text = t.title;

        if (t.progressSlider != null)
            SetSliderFillNormalized(t.progressSlider, (float)current / target);

        if (t.progressText != null)
            t.progressText.text = $"{current}/{target}";

        if (t.cardBackgroundImage != null)
        {
            Sprite bg = claimed ? cardClaimedGoldSprite : cardUnclaimedSprite;
            if (bg != null) t.cardBackgroundImage.sprite = bg;
        }

        if (t.rewardIconImage != null)
        {
            Sprite icon = claimed ? checkmarkSprite : honeyPotSprite;
            if (icon != null) t.rewardIconImage.sprite = icon;
            t.rewardIconImage.preserveAspect = true;
            t.rewardIconImage.rectTransform.localScale = t.baseRewardScale;
            t.rewardIconImage.rectTransform.localRotation = Quaternion.identity;
        }

        if (t.rewardCountText != null)
        {
            t.rewardCountText.gameObject.SetActive(!claimed);
            t.rewardCountText.text = Mathf.Max(1, t.honeyReward).ToString();
        }
    }

    private void RefreshMilestonesInstant(int totalPots)
    {
        if (milestones == null) return;
        int offset = 0;
        for (int i = 0; i < milestones.Length; i++)
        {
            var m = milestones[i];
            if (m == null) continue;
            int req = Mathf.Max(1, m.requiredPotsInTier);
            int filled = Mathf.Clamp(totalPots - offset, 0, req);
            offset += req;

            if (m.barSlider != null)
                SetSliderFillNormalized(m.barSlider, (float)filled / req);

            if (m.barText != null)
                m.barText.text = $"{filled}/{req}";

            bool claimed = QuestProgressStore.IsMilestoneClaimed(i);
            m.cachedClaimed = claimed;
            m.cachedReady = !claimed && filled >= req;
            if (m.presentImage != null)
                m.presentImage.color = claimed ? new Color(0.80f, 0.80f, 0.80f, 0.90f) : Color.white;
            if (m.claimedTickBadge != null)
                m.claimedTickBadge.gameObject.SetActive(claimed);
        }
    }

    private void OnTaskClicked(int index)
    {
        if (tasks == null || index < 0 || index >= tasks.Length) return;
        var task = tasks[index];
        if (task == null || task.isClaiming) return;

        bool claimed = QuestProgressStore.IsTaskClaimed(index);
        if (claimed) return;

        int target = Mathf.Max(1, task.targetAmount);
        int current = QuestProgressStore.GetStat(task.statPrefKey);
        if (current < target)
        {
            // Gentle nudge shake if task is not finished yet
            if (task.cardBackgroundImage != null)
                StartCoroutine(AnimateScalePunch(task.cardBackgroundImage.rectTransform, task.baseCardScale, 1.03f, 0.14f));
            return;
        }

        StartCoroutine(AnimateClaimTaskCoroutine(index));
    }

    private IEnumerator AnimateClaimTaskCoroutine(int index)
    {
        var task = tasks[index];
        task.isClaiming = true;

        int rewardPots = Mathf.Max(1, task.honeyReward);
        int oldPots = QuestProgressStore.GetHoneyPots();
        int newPots = oldPots + rewardPots;

        QuestProgressStore.SetTaskClaimed(index, true, saveNow: false);
        QuestProgressStore.SetHoneyPots(newPots, saveNow: true);
        task.cachedReadyToClaim = false;
        FruitJamAudioManager.PlayOrderGoalTick();
        AudioSettingsUI.PlayHaptic();

        // Hide the small "1" badge immediately
        if (task.rewardCountText != null)
            task.rewardCountText.gameObject.SetActive(false);

        // Determine which top milestone receives this honey pot
        int targetMilestoneIdx = FindReceivingMilestoneIndex(oldPots);
        MilestoneSlot targetMilestone = (milestones != null && targetMilestoneIdx >= 0 && targetMilestoneIdx < milestones.Length)
            ? milestones[targetMilestoneIdx]
            : null;

        // 1. Spawn a flying Honey Pot from this task's reward box up to the active milestone bar!
        Coroutine flyRoutine = null;
        if (task.rewardIconImage != null && targetMilestone != null && honeyPotSprite != null)
        {
            RectTransform dest = targetMilestone.honeyIconRect != null
                ? targetMilestone.honeyIconRect
                : (targetMilestone.barSlider != null ? targetMilestone.barSlider.GetComponent<RectTransform>() : targetMilestone.presentRect);
            if (dest != null)
                flyRoutine = StartCoroutine(AnimateFlyingHoneyPotCoroutine(task.rewardIconImage.rectTransform, dest));
        }

        // 2. Morph Honey Pot -> Green Checkmark + Flip Card Beige -> Bright Golden-Yellow!
        RectTransform iconRt = task.rewardIconImage != null ? task.rewardIconImage.rectTransform : null;
        RectTransform cardRt = task.cardBackgroundImage != null ? task.cardBackgroundImage.rectTransform : null;

        // Phase 2a: Honey pot squashes & spins down to 0
        float shrinkDur = 0.14f;
        for (float e = 0f; e < shrinkDur; e += Time.unscaledDeltaTime)
        {
            float p = Mathf.Clamp01(e / shrinkDur);
            if (iconRt != null)
            {
                float s = p < 0.35f ? Mathf.Lerp(1f, 1.18f, p / 0.35f) : Mathf.Lerp(1.18f, 0f, (p - 0.35f) / 0.65f);
                iconRt.localScale = task.baseRewardScale * s;
                iconRt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 18f, p));
            }
            yield return null;
        }

        // Swap beige card -> golden card & honey pot -> green checkmark!
        if (task.cardBackgroundImage != null && cardClaimedGoldSprite != null)
            task.cardBackgroundImage.sprite = cardClaimedGoldSprite;
        if (task.rewardIconImage != null && checkmarkSprite != null)
        {
            task.rewardIconImage.sprite = checkmarkSprite;
            task.rewardIconImage.preserveAspect = true;
        }

        // Phase 2b: Green checkmark bounces in with juicy EaseOutBack + card punch!
        if (cardRt != null)
            StartCoroutine(AnimateScalePunch(cardRt, task.baseCardScale, 1.045f, 0.22f));

        float popDur = 0.28f;
        for (float e = 0f; e < popDur; e += Time.unscaledDeltaTime)
        {
            float p = Mathf.Clamp01(e / popDur);
            float c1 = 2.1f;
            float c3 = c1 + 1f;
            float easeBack = 1f + c3 * Mathf.Pow(p - 1f, 3f) + c1 * Mathf.Pow(p - 1f, 2f);
            if (iconRt != null)
            {
                iconRt.localScale = task.baseRewardScale * Mathf.Max(0f, easeBack);
                iconRt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-20f, 0f, Mathf.Clamp01(p * 1.4f)));
            }
            yield return null;
        }

        if (iconRt != null)
        {
            iconRt.localScale = task.baseRewardScale;
            iconRt.localRotation = Quaternion.identity;
        }

        // Wait for flying Honey Pot to arrive at top milestone bar
        if (flyRoutine != null)
            yield return flyRoutine;

        // 3. Smoothly animate top Milestone progress bar filling up!
        yield return StartCoroutine(AnimateMilestoneBarsCoroutine(oldPots, newPots));

        displayedHoneyPots = newPots;
        RefreshMilestonesInstant(displayedHoneyPots);
        task.isClaiming = false;
    }

    private int FindReceivingMilestoneIndex(int currentTotalPots)
    {
        if (milestones == null || milestones.Length == 0) return -1;
        int offset = 0;
        for (int i = 0; i < milestones.Length; i++)
        {
            int req = Mathf.Max(1, milestones[i].requiredPotsInTier);
            if (currentTotalPots < offset + req)
                return i;
            offset += req;
        }
        return milestones.Length - 1;
    }

    private IEnumerator AnimateFlyingHoneyPotCoroutine(RectTransform fromRt, RectTransform toRt)
    {
        var go = new GameObject("FlyingHoneyPotFX", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.layer = modalRoot.layer;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(modalRoot.transform, false);
        rt.SetAsLastSibling();
        rt.sizeDelta = new Vector2(44f, 44f);
        rt.position = fromRt.position;

        Image img = go.GetComponent<Image>();
        img.sprite = honeyPotSprite;
        img.preserveAspect = true;
        img.raycastTarget = false;

        Vector3 startPos = fromRt.position;
        Vector3 endPos = toRt.position;
        float dur = 0.42f;
        for (float e = 0f; e < dur; e += Time.unscaledDeltaTime)
        {
            float p = Mathf.Clamp01(e / dur);
            float ease = p * p * (3f - 2f * p);
            Vector3 pos = Vector3.Lerp(startPos, endPos, ease);
            pos.x += Mathf.Sin(p * Mathf.PI) * -32f;
            pos.y += Mathf.Sin(p * Mathf.PI) * 28f;
            rt.position = pos;
            rt.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(p * Mathf.PI));
            yield return null;
        }

        Destroy(go);
        StartCoroutine(AnimateScalePunch(toRt, toRt.localScale, 1.24f, 0.20f));
    }

    private IEnumerator AnimateMilestoneBarsCoroutine(int fromPots, int toPots)
    {
        if (milestones == null) yield break;
        float dur = 0.36f;

        for (float e = 0f; e < dur; e += Time.unscaledDeltaTime)
        {
            float p = Mathf.Clamp01(e / dur);
            float easeOut = 1f - Mathf.Pow(1f - p, 3f);
            float curFloat = Mathf.Lerp(fromPots, toPots, easeOut);

            int offset = 0;
            for (int i = 0; i < milestones.Length; i++)
            {
                var m = milestones[i];
                if (m == null) continue;
                int req = Mathf.Max(1, m.requiredPotsInTier);
                float filledF = Mathf.Clamp(curFloat - offset, 0f, req);
                int filledInt = Mathf.Clamp(Mathf.FloorToInt(curFloat + 0.001f) - offset, 0, req);
                offset += req;

                if (m.barSlider != null)
                    SetSliderFillNormalized(m.barSlider, filledF / req);
                if (m.barText != null)
                    m.barText.text = $"{filledInt}/{req}";
            }
            yield return null;
        }

        RefreshMilestonesInstant(toPots);

        // Celebrate any Gift Box that JUST crossed its 3/3 threshold!
        int checkOffset = 0;
        for (int i = 0; i < milestones.Length; i++)
        {
            var m = milestones[i];
            if (m == null) continue;
            int threshold = checkOffset + Mathf.Max(1, m.requiredPotsInTier);
            checkOffset = threshold;
            if (fromPots < threshold && toPots >= threshold && m.presentRect != null)
            {
                StartCoroutine(AnimateScalePunch(m.presentRect, m.basePresentScale, 1.25f, 0.26f));
            }
        }
    }

    // -------------------------------------------------------------------------
    // Milestone Gift Box Claim (Present_1..3)
    // -------------------------------------------------------------------------
    private void OnMilestoneClicked(int index)
    {
        if (milestones == null || index < 0 || index >= milestones.Length) return;
        var m = milestones[index];
        if (m == null || m.isClaiming) return;
        if (QuestProgressStore.IsMilestoneClaimed(index)) return;

        int requiredTotal = 0;
        for (int i = 0; i <= index; i++)
            requiredTotal += Mathf.Max(1, milestones[i].requiredPotsInTier);

        if (QuestProgressStore.GetHoneyPots() < requiredTotal)
        {
            // Soft bounce feedback showing box isn't unlocked yet
            if (m.presentRect != null)
                StartCoroutine(AnimateScalePunch(m.presentRect, m.basePresentScale, 1.12f, 0.16f));
            return;
        }

        StartCoroutine(AnimateClaimGiftBoxCoroutine(index));
    }

    private IEnumerator AnimateClaimGiftBoxCoroutine(int index)
    {
        var m = milestones[index];
        m.isClaiming = true;
        QuestProgressStore.SetMilestoneClaimed(index, true, saveNow: false);
        m.cachedClaimed = true;
        m.cachedReady = false;

        int rewardCoins = Mathf.Max(10, m.rewardCoins);
        int totalCoins = PlayerPrefs.GetInt(JamPackGameplayController.CoinsPrefKey, 120) + rewardCoins;
        PlayerPrefs.SetInt(JamPackGameplayController.CoinsPrefKey, totalCoins);
        PlayerPrefs.Save();
        FruitJamAudioManager.PlayOrderGoalTick();
        AudioSettingsUI.PlayHaptic();

        // Squash -> celebratory jump pop on Gift Box!
        if (m.presentRect != null)
        {
            float dur = 0.36f;
            for (float e = 0f; e < dur; e += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(e / dur);
                if (p < 0.30f)
                {
                    float t = p / 0.30f;
                    m.presentRect.localScale = new Vector3(
                        m.basePresentScale.x * Mathf.Lerp(1f, 1.18f, t),
                        m.basePresentScale.y * Mathf.Lerp(1f, 0.78f, t),
                        1f);
                }
                else
                {
                    float t = (p - 0.30f) / 0.70f;
                    float jump = Mathf.Sin(t * Mathf.PI);
                    m.presentRect.anchoredPosition = m.basePresentPos + new Vector2(0f, jump * 18f);
                    m.presentRect.localScale = m.basePresentScale * (1f + 0.24f * jump);
                }
                yield return null;
            }
            m.presentRect.anchoredPosition = m.basePresentPos;
            m.presentRect.localScale = m.basePresentScale * 0.94f;
        }

        // Floating "+50 Coins" reward toast rising above the Gift Box!
        if (m.presentRect != null)
            StartCoroutine(SpawnFloatingRewardToast(m.presentRect.position, $"+{rewardCoins} Coins!"));

        if (m.presentImage != null)
            m.presentImage.color = new Color(0.80f, 0.80f, 0.80f, 0.90f);
        if (m.claimedTickBadge != null)
        {
            m.claimedTickBadge.gameObject.SetActive(true);
            StartCoroutine(AnimateScalePunch(m.claimedTickBadge.rectTransform, Vector3.one, 1.35f, 0.24f));
        }

        RefreshHomeCoinLabel();
        m.isClaiming = false;
    }

    private IEnumerator SpawnFloatingRewardToast(Vector3 worldStart, string message)
    {
        var go = new GameObject("RewardToastFX", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.layer = modalRoot.layer;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(modalRoot.transform, false);
        rt.SetAsLastSibling();
        rt.position = worldStart;
        rt.sizeDelta = new Vector2(180f, 44f);

        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (mainFont != null) tmp.font = mainFont;
        tmp.text = message;
        tmp.fontSize = 22f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color32(255, 234, 96, 255);
        tmp.outlineWidth = 0.28f;
        tmp.outlineColor = new Color32(74, 43, 24, 255);
        tmp.raycastTarget = false;

        Vector2 startAnch = rt.anchoredPosition + new Vector2(0f, 18f);
        float dur = 0.95f;
        for (float e = 0f; e < dur; e += Time.unscaledDeltaTime)
        {
            float p = Mathf.Clamp01(e / dur);
            rt.anchoredPosition = startAnch + new Vector2(0f, Mathf.Lerp(0f, 48f, 1f - Mathf.Pow(1f - p, 2f)));
            Color c = tmp.color;
            c.a = p < 0.65f ? 1f : Mathf.Clamp01(1f - (p - 0.65f) / 0.35f);
            tmp.color = c;
            yield return null;
        }
        Destroy(go);
    }

    private void RefreshHomeCoinLabel()
    {
        if (homeCoinText != null)
            homeCoinText.text = PlayerPrefs.GetInt(JamPackGameplayController.CoinsPrefKey, 120).ToString();
    }

    private static IEnumerator AnimateScalePunch(RectTransform target, Vector3 baseScale, float peak, float duration)
    {
        if (target == null) yield break;
        for (float e = 0f; e < duration; e += Time.unscaledDeltaTime)
        {
            if (target == null) yield break;
            float p = Mathf.Clamp01(e / duration);
            float mult = 1f + (peak - 1f) * Mathf.Sin(p * Mathf.PI);
            target.localScale = baseScale * mult;
            yield return null;
        }
        if (target != null) target.localScale = baseScale;
    }

    private static void NormalizeSliderFillRect(Slider slider, float padX, float padY)
    {
        if (slider == null) return;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.interactable = false;

        if (slider.fillRect != null)
        {
            RectTransform fill = slider.fillRect;
            // Clear leftover negative SizeDelta offsets that previously capped fill at ~65%
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(Mathf.Clamp01(slider.value), 1f);
            fill.offsetMin = new Vector2(padX, padY);
            fill.offsetMax = new Vector2(-padX, -padY);

            Image fillImg = fill.GetComponent<Image>();
            if (fillImg != null && fillImg.type == Image.Type.Filled)
            {
                // Avoid double-clipping when Slider drives fillRect.anchorMax.x
                fillImg.type = Image.Type.Sliced;
                fillImg.fillAmount = 1f;
            }
        }
    }

    private static void SetSliderFillNormalized(Slider slider, float normalizedValue)
    {
        if (slider == null) return;
        float clamped = Mathf.Clamp01(normalizedValue);
        slider.SetValueWithoutNotify(clamped);
        if (slider.fillRect != null)
        {
            bool visible = clamped > 0.005f;
            if (slider.fillRect.gameObject.activeSelf != visible)
                slider.fillRect.gameObject.SetActive(visible);
        }
    }

    public void DebugCompleteAllTasksAndMilestones()
    {
        StopRunningClaimAnimations();
        if (tasks != null)
        {
            for (int i = 0; i < tasks.Length; i++)
            {
                if (tasks[i] == null) continue;
                QuestProgressStore.SetStat(tasks[i].statPrefKey, Mathf.Max(1, tasks[i].targetAmount), saveNow: false);
                QuestProgressStore.SetTaskClaimed(i, false, saveNow: false);
            }
        }

        int totalMilestonePots = 0;
        if (milestones != null)
        {
            for (int i = 0; i < milestones.Length; i++)
            {
                if (milestones[i] == null) continue;
                totalMilestonePots += Mathf.Max(1, milestones[i].requiredPotsInTier);
                QuestProgressStore.SetMilestoneClaimed(i, false, saveNow: false);
            }
        }
        if (totalMilestonePots <= 0) totalMilestonePots = 9;

        int oldPots = displayedHoneyPots;
        QuestProgressStore.SetHoneyPots(totalMilestonePots, saveNow: true);

        if (Application.isPlaying && isOpen && modalRoot != null && modalRoot.activeInHierarchy)
        {
            RefreshAllVisualsInstant();
            StartCoroutine(AnimateMilestoneBarsCoroutine(oldPots, totalMilestonePots));
            displayedHoneyPots = totalMilestonePots;
        }
        else
        {
            displayedHoneyPots = totalMilestonePots;
            RefreshAllVisualsInstant();
        }
    }

    public void DebugResetQuest(bool reseedDemo)
    {
        StopRunningClaimAnimations();
        QuestProgressStore.ResetAll(reseedDemo);
        displayedHoneyPots = QuestProgressStore.GetHoneyPots();
        RefreshAllVisualsInstant();
    }

    private void StopRunningClaimAnimations()
    {
        StopAllCoroutines();
        modalAnimRoutine = null;
        if (tasks != null)
        {
            for (int i = 0; i < tasks.Length; i++)
                if (tasks[i] != null) tasks[i].isClaiming = false;
        }
        if (milestones != null)
        {
            for (int i = 0; i < milestones.Length; i++)
                if (milestones[i] != null) milestones[i].isClaiming = false;
        }
        if (modalRoot != null)
        {
            for (int i = modalRoot.transform.childCount - 1; i >= 0; i--)
            {
                Transform ch = modalRoot.transform.GetChild(i);
                if (ch.name == "FlyingHoneyPotFX" || ch.name == "RewardToastFX")
                    Destroy(ch.gameObject);
            }
        }
    }

    // -------------------------------------------------------------------------
    // Inspector / Debug Test Helpers
    // -------------------------------------------------------------------------
    public void DebugCompleteAllTasks()
    {
        if (tasks != null)
        {
            for (int i = 0; i < tasks.Length; i++)
            {
                if (tasks[i] == null) continue;
                QuestProgressStore.SetStat(tasks[i].statPrefKey, Mathf.Max(1, tasks[i].targetAmount));
            }
        }
        displayedHoneyPots = QuestProgressStore.GetHoneyPots();
        RefreshAllVisualsInstant();
    }

    public void DebugAddProgressStep()
    {
        QuestProgressStore.AddShuffleUsed(1);
        QuestProgressStore.AddCoinsEarned(50);
        QuestProgressStore.AddBroomUsed(1);
        QuestProgressStore.AddMagnetUsed(1);
        displayedHoneyPots = QuestProgressStore.GetHoneyPots();
        RefreshAllVisualsInstant();
    }

    public void DebugResetProgress(bool reseedDemo)
    {
        DebugResetQuest(reseedDemo);
    }
}

/// <summary>
/// Lightweight Inspector proxy attached directly to Canvas/QuestModal so clicking QuestModal
/// in the Hierarchy immediately exposes all Dev Reset / Complete-All test buttons.
/// </summary>
[DisallowMultipleComponent]
public sealed class QuestModalDevInspector : MonoBehaviour
{
    public QuestModalController controller;
}
