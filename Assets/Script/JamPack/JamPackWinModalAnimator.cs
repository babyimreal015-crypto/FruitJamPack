using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Coffee Pack-inspired WinPopup animation controller for JamPackGameplay.unity:
/// 1. Dark dim backdrop fades in cleanly.
/// 2. Title letters ("W" -> "e" -> "l" -> "l" -> "D" -> "o" -> "n" -> "e" -> "!") SLAM in
///    ONE CHARACTER AT A TIME (big 2.85x -> slam down to 0.94x -> crisp impact bounce!).
/// 3. SIMULTANEOUSLY while the letters slam in, the Coin pile pops in at center with
///    rotating sunburst light rays, pulsing glow halo, and twinkling sparkles.
/// 4. Green "Continue" and golden "x2 Coins" buttons bounce in cleanly at the bottom.
/// Supports LIVE 60 FPS animation playback directly in Edit Mode via Inspector button!
/// </summary>
[DisallowMultipleComponent]
public sealed class JamPackWinModalAnimator : MonoBehaviour
{
    [Header("Editable Hierarchy References")]
    [SerializeField] private Image dimBackdropImage;
    [SerializeField] private RectTransform[] titleWordRects;
    [SerializeField] private CanvasGroup[] titleWordGroups;
    [SerializeField] private RectTransform coinShowcaseRoot;
    [SerializeField] private CanvasGroup coinShowcaseGroup;
    [SerializeField] private RectTransform sunburstRaysRect;
    [SerializeField] private RectTransform centerGlowRect;
    [SerializeField] private RectTransform coinPileRect;
    [SerializeField] private RectTransform[] sparkleRects;
    [SerializeField] private TMP_Text baseRewardBadgeText;
    [SerializeField] private RectTransform continueBtnRect;
    [SerializeField] private CanvasGroup continueBtnGroup;
    [SerializeField] private Button continueButton;
    [SerializeField] private RectTransform doubleCoinBtnRect;
    [SerializeField] private CanvasGroup doubleCoinBtnGroup;
    [SerializeField] private Button doubleCoinButton;
    [SerializeField] private TMP_Text doubleCoinAmountText;

    [Header("Per-Letter Slam Animation Tuning")]
    [SerializeField, Range(0.02f, 0.25f)] private float letterStaggerDelay = 0.068f;
    [SerializeField, Range(0.10f, 0.45f)] private float letterSlamDuration = 0.22f;
    [SerializeField, Range(1.4f, 4.0f)] private float letterSlamStartScale = 2.85f;
    [SerializeField, Range(0f, 80f)] private float letterSlamDropY = 34f;
    [SerializeField, Range(0f, 25f)] private float letterSlamTiltAngle = 11f;

    [Header("Coin Glow & Buttons Timing")]
    [SerializeField, Range(0f, 0.6f)] private float coinStartDelay = 0.16f;
    [SerializeField, Range(0.2f, 0.7f)] private float coinPopDuration = 0.42f;
    [SerializeField, Range(0.2f, 1.2f)] private float buttonsStartDelay = 0.66f;
    [SerializeField, Range(5f, 60f)] private float raysRotateSpeed = 20f;
    [SerializeField, Range(0.02f, 0.2f)] private float glowPulseAmount = 0.085f;

    private sealed class CachedTmpWord
    {
        public TMP_Text Tmp;
        public Vector3[][] BaseVertices;
        public Color32[][] BaseColors;
        public int VisibleCharCount;
    }

    private float baseBackdropAlpha = 0.76f;
    private CachedTmpWord[] cachedWords;
    private Vector2[] wordRestPositions;
    private Vector3[] wordRestScales;
    private Vector2 coinRestPos;
    private Vector3 coinRestScale = Vector3.one;
    private Vector2 continueRestPos;
    private Vector2 doubleRestPos;
    private WinPopupButtonPressFeedback continuePressFx;
    private WinPopupButtonPressFeedback doublePressFx;
    private bool layoutCaptured;
    private bool isPlayingRuntime;
    private bool buttonsLocked;
    private float runtimeElapsed;
    private int lastSlammedLetterAudioIdx = -1;
    private int currentRewardCoins = 50;
    private Action onContinueCallback;
    private Action<int> onDoubleClaimCallback;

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

            if (titleWordRects != null)
            {
                wordRestPositions = new Vector2[titleWordRects.Length];
                wordRestScales = new Vector3[titleWordRects.Length];
                cachedWords = new CachedTmpWord[titleWordRects.Length];

                for (int i = 0; i < titleWordRects.Length; i++)
                {
                    if (titleWordRects[i] == null) continue;
                    wordRestPositions[i] = titleWordRects[i].anchoredPosition;
                    wordRestScales[i] = titleWordRects[i].localScale.sqrMagnitude > 0.01f
                        ? titleWordRects[i].localScale
                        : Vector3.one;

                    TMP_Text tmp = titleWordRects[i].GetComponent<TMP_Text>();
                    if (tmp != null)
                        cachedWords[i] = CacheTmpBaseMesh(tmp);
                }
            }

            if (coinPileRect != null)
            {
                coinRestPos = coinPileRect.anchoredPosition;
                coinRestScale = coinPileRect.localScale.sqrMagnitude > 0.01f
                    ? coinPileRect.localScale
                    : Vector3.one;
            }
            if (continueBtnRect != null) continueRestPos = continueBtnRect.anchoredPosition;
            if (doubleCoinBtnRect != null) doubleRestPos = doubleCoinBtnRect.anchoredPosition;
        }

        if (bindRuntimeButtons && Application.isPlaying)
        {
            if (continueButton != null)
            {
                continueButton.onClick.RemoveAllListeners();
                continueButton.onClick.AddListener(HandleContinueClicked);
                continuePressFx = ConfigureWinPopupButton(continueButton);
            }
            if (doubleCoinButton != null)
            {
                doubleCoinButton.onClick.RemoveAllListeners();
                doubleCoinButton.onClick.AddListener(HandleDoubleClicked);
                doublePressFx = ConfigureWinPopupButton(doubleCoinButton);
            }
        }
    }

    private static WinPopupButtonPressFeedback ConfigureWinPopupButton(Button btn)
    {
        if (btn == null) return null;

        // Disable hover highlight/color tint so hovering does nothing
        btn.transition = Selectable.Transition.None;

        // Remove any old hover-bounce BoosterPressFeedback if present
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

    private static CachedTmpWord CacheTmpBaseMesh(TMP_Text tmp)
    {
        tmp.ForceMeshUpdate(true, true);
        TMP_TextInfo info = tmp.textInfo;
        int meshCount = info.meshInfo != null ? info.meshInfo.Length : 0;

        var entry = new CachedTmpWord
        {
            Tmp = tmp,
            BaseVertices = new Vector3[meshCount][],
            BaseColors = new Color32[meshCount][],
            VisibleCharCount = 0
        };

        for (int m = 0; m < meshCount; m++)
        {
            var srcV = info.meshInfo[m].vertices;
            var srcC = info.meshInfo[m].colors32;
            entry.BaseVertices[m] = srcV != null ? (Vector3[])srcV.Clone() : Array.Empty<Vector3>();
            entry.BaseColors[m] = srcC != null ? (Color32[])srcC.Clone() : Array.Empty<Color32>();
        }

        for (int c = 0; c < info.characterCount; c++)
        {
            if (info.characterInfo[c].isVisible)
                entry.VisibleCharCount++;
        }
        return entry;
    }

    /// <summary>
    /// Displays the WinModal with per-character slam-in + glowing coin pile + Continue / x2 Coins animation.
    /// </summary>
    public void ShowWin(int baseRewardCoins, Action onContinue, Action<int> onDoubleBonusClaimed)
    {
        layoutCaptured = false;
        transform.SetAsLastSibling();
        gameObject.SetActive(true);
        CaptureRestLayout(bindRuntimeButtons: true);

        currentRewardCoins = Mathf.Max(10, baseRewardCoins);
        onContinueCallback = onContinue;
        onDoubleClaimCallback = onDoubleBonusClaimed;
        buttonsLocked = false;

        if (baseRewardBadgeText != null)
            baseRewardBadgeText.text = $"+{currentRewardCoins}";
        if (doubleCoinAmountText != null)
            doubleCoinAmountText.text = (currentRewardCoins * 2).ToString();

        isPlayingRuntime = true;
        runtimeElapsed = 0f;
        lastSlammedLetterAudioIdx = -1;
        FruitJamAudioManager.PlayWinPopup();
        EvaluateAtTime(0f);
    }

    public void ReplayPreviewInPlayMode()
    {
        if (!Application.isPlaying) return;
        if (onContinueCallback == null && JamPackGameplayController.Instance != null)
        {
            JamPackGameplayController.Instance.DevTriggerWinPopup();
            return;
        }
        ShowWin(currentRewardCoins, onContinueCallback, onDoubleClaimCallback);
    }

    private void OnDisable()
    {
        if (Application.isPlaying && isPlayingRuntime)
            FruitJamAudioManager.StopResultPopupAudio();
        isPlayingRuntime = false;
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
        EvaluateAtTime(runtimeElapsed);
    }

    /// <summary>
    /// Deterministic timeline evaluation shared by BOTH Play Mode and Edit Mode preview!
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

        // 2. Per-character SLAM-IN across Word_0 ("Well") -> Word_1 ("Done!")!
        // Each letter slams down from big (2.85x) -> 0.94x with slight alternating tilt & crisp impact bounce!
        EvaluatePerLetterSlam(t);

        // 3. Coin pile + sunburst rays + glow pop-in SIMULTANEOUSLY while letters are slamming in!
        float cp = Mathf.Clamp01((t - coinStartDelay) / Mathf.Max(0.05f, coinPopDuration));
        if (coinShowcaseGroup != null)
            coinShowcaseGroup.alpha = Mathf.Clamp01(cp * 2.4f);
        if (coinShowcaseRoot != null)
        {
            float cs = cp <= 0f ? 0f : (cp < 1f ? EaseOutBack(cp, 1.85f) : 1f);
            coinShowcaseRoot.localScale = Vector3.one * Mathf.Max(0f, cs);
        }

        // Continuous sunburst rotation, glow pulse, coin hover, and twinkling sparkles
        if (sunburstRaysRect != null)
            sunburstRaysRect.localRotation = Quaternion.Euler(0f, 0f, -t * raysRotateSpeed);

        if (centerGlowRect != null)
        {
            float pulse = 1f + glowPulseAmount * Mathf.Sin(t * 2.8f);
            centerGlowRect.localScale = Vector3.one * pulse;
        }

        if (coinPileRect != null)
        {
            float bob = Mathf.Sin(t * 2.4f) * 5.5f;
            coinPileRect.anchoredPosition = coinRestPos + new Vector2(0f, bob);
        }

        if (sparkleRects != null)
        {
            for (int i = 0; i < sparkleRects.Length; i++)
            {
                RectTransform sp = sparkleRects[i];
                if (sp == null) continue;
                float phase = t * 3.1f + i * 1.35f;
                float s = 0.55f + 0.55f * Mathf.Abs(Mathf.Sin(phase));
                sp.localScale = Vector3.one * s;
                sp.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(phase * 0.6f) * 18f);
            }
        }

        // 4. Bottom buttons pure scale pop-in (0 -> 1), multiplied cleanly by press-shrink scale (no hover bounce!)
        float btnDur = 0.30f;
        float bp1 = Mathf.Clamp01((t - buttonsStartDelay) / btnDur);
        float s1 = (bp1 <= 0f ? 0f : (bp1 < 1f ? EaseOutBack(bp1, 1.65f) : 1f))
                 * (continuePressFx != null ? continuePressFx.CurrentScale : 1f);
        SetButtonGroupState(continueBtnRect, continueBtnGroup, bp1 > 0f ? 1f : 0f, s1, 0f, continueRestPos, bp1 >= 0.8f);

        float bp2 = Mathf.Clamp01((t - (buttonsStartDelay + 0.11f)) / btnDur);
        float s2 = (bp2 <= 0f ? 0f : (bp2 < 1f ? EaseOutBack(bp2, 1.65f) : 1f))
                 * (doublePressFx != null ? doublePressFx.CurrentScale : 1f);
        SetButtonGroupState(doubleCoinBtnRect, doubleCoinBtnGroup, bp2 > 0f ? 1f : 0f, s2, 0f, doubleRestPos, bp2 >= 0.8f);
    }

    private void EvaluatePerLetterSlam(float t)
    {
        if (titleWordRects == null || cachedWords == null) return;

        int globalLetterIdx = 0;
        float slamDur = Mathf.Max(0.06f, letterSlamDuration);
        float stagger = Mathf.Max(0.01f, letterStaggerDelay);

        for (int w = 0; w < titleWordRects.Length; w++)
        {
            if (titleWordRects[w] != null && wordRestPositions != null && w < wordRestPositions.Length)
            {
                titleWordRects[w].anchoredPosition = wordRestPositions[w];
                titleWordRects[w].localScale = wordRestScales[w];
                titleWordRects[w].localRotation = Quaternion.identity;
            }
            if (titleWordGroups != null && w < titleWordGroups.Length && titleWordGroups[w] != null)
                titleWordGroups[w].alpha = 1f;

            CachedTmpWord cw = cachedWords[w];
            if (cw == null || cw.Tmp == null) continue;

            TMP_TextInfo info = cw.Tmp.textInfo;
            if (info == null || info.meshInfo == null || info.meshInfo.Length != cw.BaseVertices.Length)
            {
                cw = CacheTmpBaseMesh(cw.Tmp);
                cachedWords[w] = cw;
                info = cw.Tmp.textInfo;
            }

            // Copy pristine base vertices & colors before transforming each character quad
            for (int m = 0; m < info.meshInfo.Length; m++)
            {
                if (cw.BaseVertices[m] == null || info.meshInfo[m].vertices == null) continue;
                int vLen = Mathf.Min(cw.BaseVertices[m].Length, info.meshInfo[m].vertices.Length);
                Array.Copy(cw.BaseVertices[m], info.meshInfo[m].vertices, vLen);
                int cLen = Mathf.Min(cw.BaseColors[m].Length, info.meshInfo[m].colors32.Length);
                Array.Copy(cw.BaseColors[m], info.meshInfo[m].colors32, cLen);
            }

            for (int c = 0; c < info.characterCount; c++)
            {
                TMP_CharacterInfo ch = info.characterInfo[c];
                if (!ch.isVisible) continue;

                int matIdx = ch.materialReferenceIndex;
                int vIdx = ch.vertexIndex;
                if (matIdx < 0 || matIdx >= info.meshInfo.Length) { globalLetterIdx++; continue; }

                Vector3[] dstVerts = info.meshInfo[matIdx].vertices;
                Color32[] dstCols = info.meshInfo[matIdx].colors32;
                if (vIdx + 3 >= dstVerts.Length || vIdx + 3 >= dstCols.Length) { globalLetterIdx++; continue; }

                float p = Mathf.Clamp01((t - globalLetterIdx * stagger) / slamDur);

                if (Application.isPlaying && isPlayingRuntime && p >= 0.55f && globalLetterIdx > lastSlammedLetterAudioIdx)
                {
                    lastSlammedLetterAudioIdx = globalLetterIdx;
                    FruitJamAudioManager.PlayWinLetterSlam(globalLetterIdx);
                }

                if (p <= 0f)
                {
                    // Hidden until this character's turn to slam in!
                    Vector3 center = (dstVerts[vIdx] + dstVerts[vIdx + 2]) * 0.5f;
                    for (int k = 0; k < 4; k++)
                    {
                        dstVerts[vIdx + k] = center;
                        Color32 col = dstCols[vIdx + k];
                        col.a = 0;
                        dstCols[vIdx + k] = col;
                    }
                }
                else if (p < 1f)
                {
                    // Approach (0..0.64): BIG 2.85x slamming down fast to 0.94x with tilt & vertical drop!
                    // Impact Settle (0.64..1.0): punchy rebound 0.94x -> 1.09x -> 1.00x!
                    float scale;
                    float yOff;
                    float angleDeg;
                    float alpha;

                    if (p < 0.64f)
                    {
                        float ap = p / 0.64f;
                        // EaseInQuad-Out feel for crisp heavy stamp impact
                        float slamEase = 1f - Mathf.Pow(1f - ap, 2.4f);
                        scale = Mathf.Lerp(letterSlamStartScale, 0.94f, slamEase);
                        yOff = letterSlamDropY * (1f - slamEase);
                        float sign = (globalLetterIdx % 2 == 0) ? 1f : -1f;
                        angleDeg = sign * letterSlamTiltAngle * (1f - ap);
                        alpha = Mathf.Clamp01(ap * 4.5f);
                    }
                    else
                    {
                        float sp = (p - 0.64f) / 0.36f;
                        float settleEase = 1f - Mathf.Pow(1f - sp, 2f);
                        scale = Mathf.Lerp(0.94f, 1f, settleEase) + 0.095f * Mathf.Sin(sp * Mathf.PI);
                        yOff = -4f * Mathf.Sin(sp * Mathf.PI); // Tiny squash impact dip
                        angleDeg = 0f;
                        alpha = 1f;
                    }

                    Vector3 center = (dstVerts[vIdx] + dstVerts[vIdx + 2]) * 0.5f;
                    float rad = angleDeg * Mathf.Deg2Rad;
                    float cosA = Mathf.Cos(rad);
                    float sinA = Mathf.Sin(rad);
                    Vector3 offset = new Vector3(0f, yOff, 0f);

                    for (int k = 0; k < 4; k++)
                    {
                        Vector3 rel = (dstVerts[vIdx + k] - center) * scale;
                        Vector3 rot = new Vector3(rel.x * cosA - rel.y * sinA, rel.x * sinA + rel.y * cosA, rel.z);
                        dstVerts[vIdx + k] = center + rot + offset;

                        Color32 col = dstCols[vIdx + k];
                        col.a = (byte)Mathf.RoundToInt(col.a * alpha);
                        dstCols[vIdx + k] = col;
                    }
                }

                globalLetterIdx++;
            }

            cw.Tmp.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
        }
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

        int wordCount = titleWordRects != null ? titleWordRects.Length : 0;
        for (int i = 0; i < wordCount; i++)
        {
            if (titleWordRects[i] != null && wordRestPositions != null && i < wordRestPositions.Length)
            {
                titleWordRects[i].anchoredPosition = wordRestPositions[i];
                titleWordRects[i].localScale = wordRestScales[i];
                titleWordRects[i].localRotation = Quaternion.identity;

                TMP_Text tmp = titleWordRects[i].GetComponent<TMP_Text>();
                if (tmp != null) tmp.ForceMeshUpdate(true, true);
            }
            if (titleWordGroups != null && i < titleWordGroups.Length && titleWordGroups[i] != null)
                titleWordGroups[i].alpha = 1f;
        }

        if (coinShowcaseRoot != null) coinShowcaseRoot.localScale = Vector3.one;
        if (coinShowcaseGroup != null) coinShowcaseGroup.alpha = 1f;
        if (sunburstRaysRect != null) sunburstRaysRect.localRotation = Quaternion.identity;
        if (centerGlowRect != null) centerGlowRect.localScale = Vector3.one;
        if (coinPileRect != null)
        {
            coinPileRect.anchoredPosition = coinRestPos;
            coinPileRect.localScale = coinRestScale;
        }
        if (sparkleRects != null)
        {
            for (int i = 0; i < sparkleRects.Length; i++)
            {
                if (sparkleRects[i] == null) continue;
                sparkleRects[i].localScale = Vector3.one;
                sparkleRects[i].localRotation = Quaternion.identity;
            }
        }
        SetButtonGroupState(continueBtnRect, continueBtnGroup, 1f, 1f, 0f, continueRestPos, true);
        SetButtonGroupState(doubleCoinBtnRect, doubleCoinBtnGroup, 1f, 1f, 0f, doubleRestPos, true);
    }

    private void HandleContinueClicked()
    {
        if (buttonsLocked) return;
        buttonsLocked = true;
        FruitJamAudioManager.PlayUiClick();
        FruitJamAudioManager.StopResultPopupAudio();
        AudioSettingsUI.PlayHaptic();
        if (onContinueCallback != null)
            onContinueCallback.Invoke();
        else
            gameObject.SetActive(false);
    }

    private void HandleDoubleClicked()
    {
        if (buttonsLocked) return;
        buttonsLocked = true;
        FruitJamAudioManager.PlayOrderGoalTick();
        FruitJamAudioManager.StopResultPopupAudio();
        AudioSettingsUI.PlayHaptic();
        StartCoroutine(DoubleCoinCelebrateAndProceed());
    }

    private IEnumerator DoubleCoinCelebrateAndProceed()
    {
        if (baseRewardBadgeText != null)
            baseRewardBadgeText.text = $"+{currentRewardCoins * 2}!";

        float dur = 0.28f;
        for (float e = 0f; e < dur; e += Time.unscaledDeltaTime)
        {
            float p = Mathf.Clamp01(e / dur);
            float mult = 1f + 0.24f * Mathf.Sin(p * Mathf.PI);
            if (coinPileRect != null) coinPileRect.localScale = coinRestScale * mult;
            yield return null;
        }
        if (coinPileRect != null) coinPileRect.localScale = coinRestScale;

        if (onDoubleClaimCallback != null)
            onDoubleClaimCallback.Invoke(currentRewardCoins);
        else
            gameObject.SetActive(false);
    }

    private static void SetButtonGroupState(RectTransform rt, CanvasGroup cg, float alpha, float scale, float yOffset, Vector2 restPos, bool clickable)
    {
        if (cg != null)
        {
            cg.alpha = alpha;
            // Always keep interactable=true so Unity Button never tints dark/grey with DisabledColor while scaling up!
            cg.interactable = true;
            cg.blocksRaycasts = clickable;
        }
        if (rt != null)
        {
            rt.localScale = Vector3.one * Mathf.Max(0f, scale);
            rt.anchoredPosition = restPos + new Vector2(0f, yOffset);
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

/// <summary>
/// Clean press-only feedback for WinPopup buttons:
/// - No hover animation or bounce.
/// - On PointerDown: slightly darkens button visuals and smoothly shrinks to ~0.94x.
/// - On PointerUp / PointerExit / Disable: smoothly returns to full brightness and 1.0x.
/// </summary>
[DisallowMultipleComponent]
public sealed class WinPopupButtonPressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    private const float PressedScale = 0.94f;
    private const float PressedBrightness = 0.76f;
    private const float TransitionSpeed = 14f;

    private Button button;
    private Graphic[] cachedGraphics;
    private Color[] baseColors;
    private bool isPressed;
    private float currentT; // 0 = rest, 1 = pressed

    public float CurrentScale => Mathf.Lerp(1f, PressedScale, currentT);

    public void Bind(Button btn)
    {
        button = btn;
        if (cachedGraphics == null || cachedGraphics.Length == 0)
            CacheGraphics();
        isPressed = false;
        currentT = 0f;
        ApplyColorTint(0f);
    }

    private void CacheGraphics()
    {
        cachedGraphics = GetComponentsInChildren<Graphic>(includeInactive: true);
        baseColors = new Color[cachedGraphics.Length];
        for (int i = 0; i < cachedGraphics.Length; i++)
        {
            baseColors[i] = cachedGraphics[i] != null ? cachedGraphics[i].color : Color.white;
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        if (button != null && (!button.isActiveAndEnabled || !button.IsInteractable())) return;
        isPressed = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            isPressed = false;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isPressed = false;
    }

    private void Update()
    {
        float target = isPressed ? 1f : 0f;
        if (!Mathf.Approximately(currentT, target))
        {
            currentT = Mathf.MoveTowards(currentT, target, Time.unscaledDeltaTime * TransitionSpeed);
            ApplyColorTint(currentT);
        }
    }

    private void OnDisable()
    {
        isPressed = false;
        currentT = 0f;
        ApplyColorTint(0f);
    }

    private void ApplyColorTint(float t)
    {
        if (cachedGraphics == null || baseColors == null) return;
        float mult = Mathf.Lerp(1f, PressedBrightness, t);
        for (int i = 0; i < cachedGraphics.Length; i++)
        {
            Graphic g = cachedGraphics[i];
            if (g == null) continue;
            Color b = baseColors[i];
            g.color = new Color(b.r * mult, b.g * mult, b.b * mult, b.a);
        }
    }
}
