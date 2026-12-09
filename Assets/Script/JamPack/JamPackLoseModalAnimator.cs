using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Out-of-space LosePopup animation controller for JamPackGameplay.unity:
/// 1. Dark dim backdrop fades in smoothly.
/// 2. Title ("Out of space!") scales cleanly from small to full size (full alpha=1, NO fade-in!).
/// 3. Center Red Heart icon + "-1" pops in cleanly (NO sunburst/glow halo) with gentle bob.
/// 4. 3 tactile buttons (press darkens & shrinks slightly, NO hover bounce):
///    - Top-left:  Green "Play on [Coin] 20"
///    - Top-right: Green "Home" (returns to Home scene)
///    - Bottom-center: Golden "Free + [Ad Icon]" (currently free revive without ads)
/// Supports LIVE 60 FPS Edit Mode preview and Play Mode Dev test button!
/// </summary>
[DisallowMultipleComponent]
public sealed class JamPackLoseModalAnimator : MonoBehaviour
{
    [Header("Editable Hierarchy References")]
    [SerializeField] private Image dimBackdropImage;
    [SerializeField] private RectTransform titleRect;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private RectTransform heartShowcaseRoot;
    [SerializeField] private RectTransform heartIconRect;
    [SerializeField] private TMP_Text heartPenaltyText;

    [Header("Buttons (Top Row: Play On + Home | Bottom Center: Free)")]
    [SerializeField] private RectTransform playOnBtnRect;
    [SerializeField] private CanvasGroup playOnBtnGroup;
    [SerializeField] private Button playOnButton;
    [SerializeField] private TMP_Text playOnCostText;

    [SerializeField] private RectTransform homeBtnRect;
    [SerializeField] private CanvasGroup homeBtnGroup;
    [SerializeField] private Button homeButton;

    [SerializeField] private RectTransform freeBtnRect;
    [SerializeField] private CanvasGroup freeBtnGroup;
    [SerializeField] private Button freeButton;

    [Header("Animation Tuning")]
    [SerializeField, Range(0.15f, 0.7f)] private float titlePopDuration = 0.34f;
    [SerializeField, Range(0f, 0.5f)] private float titleStartScale = 0.08f;
    [SerializeField, Range(0f, 0.4f)] private float heartStartDelay = 0.14f;
    [SerializeField, Range(0.18f, 0.6f)] private float heartPopDuration = 0.36f;
    [SerializeField, Range(0.15f, 0.9f)] private float buttonsStartDelay = 0.34f;
    [SerializeField, Min(1)] private int defaultPlayOnCoinCost = 20;

    private float baseBackdropAlpha = 0.78f;
    private Vector3 titleRestScale = Vector3.one;
    private Vector2 heartRestPos;
    private Vector3 heartRestScale = Vector3.one;
    private Vector2 playOnRestPos;
    private Vector2 homeRestPos;
    private Vector2 freeRestPos;
    private Color playOnCostBaseColor = Color.white;
    private bool playOnCostColorCaptured;

    private WinPopupButtonPressFeedback playOnPressFx;
    private WinPopupButtonPressFeedback homePressFx;
    private WinPopupButtonPressFeedback freePressFx;

    private bool layoutCaptured;
    private bool isPlayingRuntime;
    private bool buttonsLocked;
    private float runtimeElapsed;
    private float playOnShakeTimer;

    private int currentCoinsAvailable = 120;
    private int currentPlayOnCost = 20;
    private Func<bool> onPlayOnCoinsCallback;
    private Action onFreeReviveCallback;
    private Action onGoHomeCallback;

#if UNITY_EDITOR
    private bool isEditModePreviewing;
    private double editPreviewStartTime;
    public bool IsEditModePreviewing => isEditModePreviewing;
#endif

    private void Awake()
    {
        CaptureRestLayout(bindRuntimeButtons: true);
    }

    private void CaptureRestLayout(bool bindRuntimeButtons)
    {
        if (!layoutCaptured)
        {
            layoutCaptured = true;

            if (dimBackdropImage != null && dimBackdropImage.color.a > 0.05f)
                baseBackdropAlpha = dimBackdropImage.color.a;

            if (titleRect != null)
            {
                titleRestScale = titleRect.localScale.sqrMagnitude > 0.01f
                    ? titleRect.localScale
                    : Vector3.one;
            }

            if (heartIconRect != null)
            {
                heartRestPos = heartIconRect.anchoredPosition;
                heartRestScale = heartIconRect.localScale.sqrMagnitude > 0.01f
                    ? heartIconRect.localScale
                    : Vector3.one;
            }

            if (playOnBtnRect != null) playOnRestPos = playOnBtnRect.anchoredPosition;
            if (homeBtnRect != null) homeRestPos = homeBtnRect.anchoredPosition;
            if (freeBtnRect != null) freeRestPos = freeBtnRect.anchoredPosition;

            if (playOnCostText != null && !playOnCostColorCaptured)
            {
                playOnCostBaseColor = playOnCostText.color;
                playOnCostColorCaptured = true;
            }
        }

        if (bindRuntimeButtons && Application.isPlaying)
        {
            if (playOnButton != null)
            {
                playOnButton.onClick.RemoveAllListeners();
                playOnButton.onClick.AddListener(HandlePlayOnClicked);
                playOnPressFx = ConfigureButtonPressFeedback(playOnButton);
            }
            if (homeButton != null)
            {
                homeButton.onClick.RemoveAllListeners();
                homeButton.onClick.AddListener(HandleHomeClicked);
                homePressFx = ConfigureButtonPressFeedback(homeButton);
            }
            if (freeButton != null)
            {
                freeButton.onClick.RemoveAllListeners();
                freeButton.onClick.AddListener(HandleFreeClicked);
                freePressFx = ConfigureButtonPressFeedback(freeButton);
            }
        }
    }

    private static WinPopupButtonPressFeedback ConfigureButtonPressFeedback(Button btn)
    {
        if (btn == null) return null;
        btn.transition = Selectable.Transition.None;

        var oldHoverFx = btn.GetComponent<BoosterPressFeedback>();
        if (oldHoverFx != null)
        {
            oldHoverFx.SetSuspended(true);
            oldHoverFx.enabled = false;
        }

        var pressFx = btn.GetComponent<WinPopupButtonPressFeedback>();
        if (pressFx == null)
            pressFx = btn.gameObject.AddComponent<WinPopupButtonPressFeedback>();
        pressFx.Bind(btn);
        return pressFx;
    }

    /// <summary>
    /// Displays the LoseModal ("Out of space!" zoom pop-in with full alpha, Heart -1, Play on 20, Home, Free).
    /// Also triggers FMOD Lose popup audio and pauses gameplay BGM!
    /// </summary>
    public void ShowLose(int availableCoins, int playOnCoinCost, Func<bool> onPlayOnCoins, Action onFreeRevive, Action onGoHome)
    {
        layoutCaptured = false;
        transform.SetAsLastSibling();
        gameObject.SetActive(true);
        CaptureRestLayout(bindRuntimeButtons: true);

        currentCoinsAvailable = Mathf.Max(0, availableCoins);
        currentPlayOnCost = Mathf.Max(1, playOnCoinCost);
        onPlayOnCoinsCallback = onPlayOnCoins;
        onFreeReviveCallback = onFreeRevive;
        onGoHomeCallback = onGoHome;
        buttonsLocked = false;
        playOnShakeTimer = 0f;

        if (titleText != null)
            titleText.text = "Out of space!";
        if (heartPenaltyText != null)
            heartPenaltyText.text = "-1";
        if (playOnCostText != null)
        {
            playOnCostText.text = currentPlayOnCost.ToString();
            playOnCostText.color = playOnCostBaseColor;
        }

        isPlayingRuntime = true;
        runtimeElapsed = 0f;
        FruitJamAudioManager.PlayLosePopup();
        EvaluateAtTime(0f);
    }

    public void ReplayPreviewInPlayMode()
    {
        if (!Application.isPlaying) return;
        if (onPlayOnCoinsCallback == null && JamPackGameplayController.Instance != null)
        {
            JamPackGameplayController.Instance.DevTriggerLosePopup();
            return;
        }
        int coins = PlayerPrefs.GetInt(JamPackGameplayController.CoinsPrefKey, 120);
        ShowLose(coins, defaultPlayOnCoinCost, onPlayOnCoinsCallback, onFreeReviveCallback, onGoHomeCallback);
    }

    private void OnDisable()
    {
        if (Application.isPlaying && isPlayingRuntime)
            FruitJamAudioManager.StopResultPopupAudio();
        isPlayingRuntime = false;
        playOnShakeTimer = 0f;
#if UNITY_EDITOR
        if (isEditModePreviewing)
            StopEditModePreview(restoreRestPose: true);
#endif
    }

    private void OnDestroy()
    {
#if UNITY_EDITOR
        if (isEditModePreviewing)
            StopEditModePreview(restoreRestPose: false);
#endif
    }

    private void Update()
    {
        if (!Application.isPlaying || !isPlayingRuntime) return;
        runtimeElapsed += Time.unscaledDeltaTime;
        if (playOnShakeTimer > 0f)
        {
            playOnShakeTimer = Mathf.Max(0f, playOnShakeTimer - Time.unscaledDeltaTime);
            if (playOnShakeTimer <= 0f && playOnCostText != null)
                playOnCostText.color = playOnCostBaseColor;
        }
        EvaluateAtTime(runtimeElapsed);
    }

    /// <summary>
    /// Deterministic timeline evaluation shared by BOTH Play Mode and Edit Mode preview.
    /// </summary>
    private void EvaluateAtTime(float t)
    {
        // 1. Backdrop smooth fade-in
        if (dimBackdropImage != null)
        {
            Color c = dimBackdropImage.color;
            c.a = Mathf.Lerp(0f, baseBackdropAlpha, Mathf.Clamp01(t / 0.22f));
            dimBackdropImage.color = c;
        }

        // 2. Title ("Out of space!"): Scale small -> full with FULL alpha=1 (NO fade-in!)
        if (titleRect != null)
        {
            float tp = Mathf.Clamp01(t / Mathf.Max(0.05f, titlePopDuration));
            float ts = tp < 1f
                ? Mathf.LerpUnclamped(titleStartScale, 1f, EaseOutBack(tp, 1.55f))
                : 1f;
            titleRect.localScale = titleRestScale * Mathf.Max(0.01f, ts);
            if (titleText != null)
            {
                Color tc = titleText.color;
                if (!Mathf.Approximately(tc.a, 1f))
                {
                    tc.a = 1f;
                    titleText.color = tc;
                }
            }
        }

        // 3. Center Heart (-1) showcase: pure scale pop-in (alpha=1, NO halo) + gentle bob
        float hp = Mathf.Clamp01((t - heartStartDelay) / Mathf.Max(0.05f, heartPopDuration));
        if (heartShowcaseRoot != null)
        {
            float hs = hp <= 0f ? 0f : (hp < 1f ? EaseOutBack(hp, 1.65f) : 1f);
            heartShowcaseRoot.localScale = Vector3.one * Mathf.Max(0f, hs);
        }

        if (heartIconRect != null)
        {
            float bob = Mathf.Sin(t * 2.4f) * 5f;
            heartIconRect.anchoredPosition = heartRestPos + new Vector2(0f, bob);
            heartIconRect.localScale = heartRestScale;
        }

        // 4. Three buttons pure scale pop-in (0 -> 1), multiplied cleanly by press-shrink scale (no hover bounce!)
        float btnDur = 0.28f;

        float bp1 = Mathf.Clamp01((t - buttonsStartDelay) / btnDur);
        float s1 = (bp1 <= 0f ? 0f : (bp1 < 1f ? EaseOutBack(bp1, 1.55f) : 1f))
                 * (playOnPressFx != null ? playOnPressFx.CurrentScale : 1f);
        float shakeX = playOnShakeTimer > 0f ? Mathf.Sin(playOnShakeTimer * 48f) * 14f * (playOnShakeTimer / 0.32f) : 0f;
        SetButtonGroupState(playOnBtnRect, playOnBtnGroup, bp1 > 0f ? 1f : 0f, s1, new Vector2(shakeX, 0f), playOnRestPos, bp1 >= 0.8f);

        float bp2 = Mathf.Clamp01((t - (buttonsStartDelay + 0.08f)) / btnDur);
        float s2 = (bp2 <= 0f ? 0f : (bp2 < 1f ? EaseOutBack(bp2, 1.55f) : 1f))
                 * (homePressFx != null ? homePressFx.CurrentScale : 1f);
        SetButtonGroupState(homeBtnRect, homeBtnGroup, bp2 > 0f ? 1f : 0f, s2, Vector2.zero, homeRestPos, bp2 >= 0.8f);

        float bp3 = Mathf.Clamp01((t - (buttonsStartDelay + 0.16f)) / btnDur);
        float s3 = (bp3 <= 0f ? 0f : (bp3 < 1f ? EaseOutBack(bp3, 1.55f) : 1f))
                 * (freePressFx != null ? freePressFx.CurrentScale : 1f);
        SetButtonGroupState(freeBtnRect, freeBtnGroup, bp3 > 0f ? 1f : 0f, s3, Vector2.zero, freeRestPos, bp3 >= 0.8f);
    }

    private void RestoreRestPose()
    {
        if (!layoutCaptured) return;

        if (dimBackdropImage != null)
        {
            Color c = dimBackdropImage.color;
            c.a = baseBackdropAlpha;
            dimBackdropImage.color = c;
        }
        if (titleRect != null)
            titleRect.localScale = titleRestScale;
        if (heartShowcaseRoot != null)
            heartShowcaseRoot.localScale = Vector3.one;
        if (heartIconRect != null)
        {
            heartIconRect.anchoredPosition = heartRestPos;
            heartIconRect.localScale = heartRestScale;
        }

        SetButtonGroupState(playOnBtnRect, playOnBtnGroup, 1f, 1f, Vector2.zero, playOnRestPos, true);
        SetButtonGroupState(homeBtnRect, homeBtnGroup, 1f, 1f, Vector2.zero, homeRestPos, true);
        SetButtonGroupState(freeBtnRect, freeBtnGroup, 1f, 1f, Vector2.zero, freeRestPos, true);
    }

    private void HandlePlayOnClicked()
    {
        if (buttonsLocked) return;

        if (onPlayOnCoinsCallback != null)
        {
            bool paid = onPlayOnCoinsCallback.Invoke();
            if (!paid)
            {
                // Not enough coins: shake Play On button and flash cost text red
                FruitJamAudioManager.PlayUiClick();
                AudioSettingsUI.PlayHaptic();
                playOnShakeTimer = 0.32f;
                if (playOnCostText != null)
                    playOnCostText.color = new Color32(255, 88, 78, 255);
                return;
            }
            buttonsLocked = true;
            return;
        }

        // Dev preview fallback when no gameplay callback is bound
        buttonsLocked = true;
        FruitJamAudioManager.PlayUiClick();
        FruitJamAudioManager.StopResultPopupAudio();
        AudioSettingsUI.PlayHaptic();
        gameObject.SetActive(false);
    }

    private void HandleFreeClicked()
    {
        if (buttonsLocked) return;
        buttonsLocked = true;
        FruitJamAudioManager.PlayOrderGoalTick();
        FruitJamAudioManager.StopResultPopupAudio();
        AudioSettingsUI.PlayHaptic();

        if (onFreeReviveCallback != null)
            onFreeReviveCallback.Invoke();
        else
            gameObject.SetActive(false);
    }

    private void HandleHomeClicked()
    {
        if (buttonsLocked) return;
        buttonsLocked = true;
        FruitJamAudioManager.PlayUiClick();
        FruitJamAudioManager.StopResultPopupAudio();
        AudioSettingsUI.PlayHaptic();

        if (onGoHomeCallback != null)
        {
            onGoHomeCallback.Invoke();
        }
        else if (Application.CanStreamedLevelBeLoaded("Home"))
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("Home");
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    private static void SetButtonGroupState(RectTransform rt, CanvasGroup cg, float alpha, float scale, Vector2 offset, Vector2 restPos, bool clickable)
    {
        if (cg != null)
        {
            cg.alpha = alpha;
            cg.interactable = true;
            cg.blocksRaycasts = clickable;
        }
        if (rt != null)
        {
            rt.localScale = Vector3.one * Mathf.Max(0f, scale);
            rt.anchoredPosition = restPos + offset;
        }
    }

    private static float EaseOutBack(float p, float overshoot)
    {
        float c3 = overshoot + 1f;
        return 1f + c3 * Mathf.Pow(p - 1f, 3f) + overshoot * Mathf.Pow(p - 1f, 2f);
    }

#if UNITY_EDITOR
    public void StartEditModePreview()
    {
        if (Application.isPlaying) return;
        if (!gameObject.activeSelf) gameObject.SetActive(true);

        if (!isEditModePreviewing)
        {
            layoutCaptured = false;
            CaptureRestLayout(bindRuntimeButtons: false);
            EditorApplication.update += TickEditModePreview;
            EditorApplication.playModeStateChanged += OnPlayModeChangedInEditor;
            isEditModePreviewing = true;
        }

        editPreviewStartTime = EditorApplication.timeSinceStartup;
        EvaluateAtTime(0f);
        EditorApplication.QueuePlayerLoopUpdate();
        SceneView.RepaintAll();
    }

    public void StopEditModePreview(bool restoreRestPose = true)
    {
        if (!isEditModePreviewing) return;
        isEditModePreviewing = false;
        EditorApplication.update -= TickEditModePreview;
        EditorApplication.playModeStateChanged -= OnPlayModeChangedInEditor;

        if (restoreRestPose && this != null)
            RestoreRestPose();

        layoutCaptured = false;
        EditorApplication.QueuePlayerLoopUpdate();
        SceneView.RepaintAll();
        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
    }

    private void TickEditModePreview()
    {
        if (this == null || !gameObject.activeInHierarchy || Application.isPlaying)
        {
            StopEditModePreview(restoreRestPose: this != null);
            return;
        }

        float elapsed = (float)(EditorApplication.timeSinceStartup - editPreviewStartTime);
        EvaluateAtTime(elapsed);
        EditorApplication.QueuePlayerLoopUpdate();
        SceneView.RepaintAll();
        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
    }

    private void OnPlayModeChangedInEditor(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode)
            StopEditModePreview(restoreRestPose: true);
    }
#endif
}
