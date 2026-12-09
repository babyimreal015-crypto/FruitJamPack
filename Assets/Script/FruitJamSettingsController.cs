using System.Collections;
using FMODUnity;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Unified Settings controller supporting BOTH:
/// - HomeModal mode (Home.unity: cozy popup card with Sound, Music, Vibrations, Language, Support, Replay Tutorial)
/// - GameplayDropdown mode (JamPackGameplay.unity: vertical staggered dropdown under top-right Gear icon with Sound, Music, Vibration, Exit Home)
/// Uses the exact same FMOD buses (bus:/Music, bus:/SFX) and PlayerPrefs keys as AudioSettingsUI.
/// Zero per-frame Update() cost on Android APK!
/// </summary>
[DisallowMultipleComponent]
public sealed class FruitJamSettingsController : MonoBehaviour
{
    public enum PresentationMode
    {
        HomeModal = 0,
        GameplayDropdown = 1
    }

    private const string MusicVolKey = "Audio_MusicVolume";
    private const string SfxVolKey = "Audio_SFXVolume";
    private const string MusicEnabledKey = "Audio_MusicEnabled";
    private const string SfxEnabledKey = "Audio_SFXEnabled";
    private const string VibrationKey = "FruitJam_VibrationEnabled";
    private const string LanguageKey = "FruitJam_LanguageIndex";

    [Header("Mode & Root Wiring")]
    [SerializeField] private PresentationMode mode = PresentationMode.HomeModal;
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private RectTransform animatedCardRoot;
    [SerializeField] private Image dimBackdropImage;
    [SerializeField] private Button triggerGearButton;
    [SerializeField] private Button closeButton;
    [Tooltip("Chỉ áp dụng cho HomeModal: tắt để bắt buộc bấm nút X mới đóng bảng Settings.")]
    [SerializeField] private bool closeModalOnBackdropClick = false;

    [Header("Toggle Buttons (Sound / Music / Vibrations)")]
    [SerializeField] private Button soundButton;
    [SerializeField] private Image soundBgImage;
    [SerializeField] private GameObject soundOffSlash;

    [SerializeField] private Button musicButton;
    [SerializeField] private Image musicBgImage;
    [SerializeField] private GameObject musicOffSlash;

    [SerializeField] private Button vibrationButton;
    [SerializeField] private Image vibrationBgImage;
    [SerializeField] private GameObject vibrationOffSlash;

    [Header("Optional Volume Sliders (0% – 100%, đồng bộ 2 chiều với nút Mute & FMOD)")]
    [SerializeField] private Slider soundSlider;
    [SerializeField] private TMP_Text soundPercentText;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private TMP_Text musicPercentText;

    [Header("Optional Extra Buttons (Home Modal & Gameplay Dropdown)")]
    [SerializeField] private Button languageButton;
    [SerializeField] private TMP_Text languageLabel;
    [SerializeField] private Button supportButton;
    [SerializeField] private TMP_Text supportToastLabel;
    [SerializeField] private Button replayTutorialOrExitButton;
    [SerializeField] private string targetSceneForExitOrTutorial = "Home";

    [Header("Gameplay Dropdown Items (Staggered Vertical Fan-Out)")]
    [SerializeField] private RectTransform[] dropdownItemRects;

    [Header("FMOD Buses & Visual Tints")]
    [SerializeField] private string musicBusPath = "bus:/Music";
    [SerializeField] private string sfxBusPath = "bus:/SFX";
    [SerializeField] private string uiBusPath = "bus:/UI";
    [SerializeField] private Color activeToggleTint = Color.white;
    [SerializeField] private Color mutedToggleTint = new Color(0.68f, 0.68f, 0.72f, 1f);
    [Tooltip("When OffSlash carries a full grey muted button sprite, hides the underlying green image (alpha=0) so no green border peeks out behind the muted button.")]
    [SerializeField] private bool hideBgImageWhenMuted = true;
    [SerializeField] private GameObject[] extraBounceOnlyButtons;

    private FMOD.Studio.Bus musicBus;
    private FMOD.Studio.Bus sfxBus;
    private FMOD.Studio.Bus uiBus;
    private CanvasGroup panelCanvasGroup;
    private float baseDimAlpha = 0.58f;
    private bool soundEnabled = true;
    private bool musicEnabled = true;
    private float soundVolume = 0.8f;
    private float musicVolume = 0.7f;
    private bool vibrationEnabled = true;
    private bool suppressSliderEvents;
    private int languageIndex;
    private bool isOpen;
    private bool initialized;
    private Coroutine animRoutine;
    private Coroutine supportToastRoutine;
    private Vector2[] dropdownRestPositions;
    private BoosterPressFeedback[] dropdownFeedbacks;

    public bool IsOpen => isOpen;

    private void Awake()
    {
        EnsureInitialized();
    }

    private IEnumerator Start()
    {
        // Wait until FMOD banks finish loading, then sync FMOD Music & SFX buses
        while (!RuntimeManager.HaveAllBanksLoaded)
            yield return null;

        RuntimeManager.StudioSystem.getBus(musicBusPath, out musicBus);
        RuntimeManager.StudioSystem.getBus(sfxBusPath, out sfxBus);
        RuntimeManager.StudioSystem.getBus(uiBusPath, out uiBus);
        ApplyFmodVolumes();
    }

    private void EnsureInitialized()
    {
        if (initialized) return;
        initialized = true;

        soundEnabled = PlayerPrefs.GetInt(SfxEnabledKey, 1) != 0;
        musicEnabled = PlayerPrefs.GetInt(MusicEnabledKey, 1) != 0;
        soundVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolKey, 0.8f));
        musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolKey, 0.7f));
        vibrationEnabled = PlayerPrefs.GetInt(VibrationKey, 1) != 0;
        languageIndex = PlayerPrefs.GetInt(LanguageKey, 0);

        if (panelRoot != null)
        {
            panelCanvasGroup = panelRoot.GetComponent<CanvasGroup>();
            if (panelCanvasGroup == null)
                panelCanvasGroup = panelRoot.AddComponent<CanvasGroup>();
        }

        if (dimBackdropImage != null)
        {
            baseDimAlpha = dimBackdropImage.color.a > 0.02f ? dimBackdropImage.color.a : (mode == PresentationMode.HomeModal ? 0.62f : 0.22f);
            bool allowOutsideClose = mode == PresentationMode.GameplayDropdown || closeModalOnBackdropClick;
            Button dimBtn = dimBackdropImage.GetComponent<Button>();
            if (allowOutsideClose)
            {
                if (dimBtn == null)
                {
                    dimBtn = dimBackdropImage.gameObject.AddComponent<Button>();
                    dimBtn.transition = Selectable.Transition.None;
                }
                dimBtn.onClick.RemoveAllListeners();
                dimBtn.onClick.AddListener(ClosePanel);
            }
            else if (dimBtn != null)
            {
                dimBtn.onClick.RemoveAllListeners();
                dimBtn.enabled = false;
            }
        }

        if (dropdownItemRects != null && dropdownItemRects.Length > 0)
        {
            dropdownRestPositions = new Vector2[dropdownItemRects.Length];
            dropdownFeedbacks = new BoosterPressFeedback[dropdownItemRects.Length];
            for (int i = 0; i < dropdownItemRects.Length; i++)
            {
                if (dropdownItemRects[i] != null)
                    dropdownRestPositions[i] = dropdownItemRects[i].anchoredPosition;
            }
        }

        if (triggerGearButton != null)
        {
            triggerGearButton.onClick.RemoveAllListeners();
            // In HomeModal mode (which has a dedicated red X close button), Gear only opens the modal
            // so stray clicks or slider releases can NEVER accidentally toggle SettingsModal closed!
            if (mode == PresentationMode.HomeModal)
                triggerGearButton.onClick.AddListener(OpenPanel);
            else
                triggerGearButton.onClick.AddListener(TogglePanel);

            bool modalIsChildOfGear = panelRoot != null && panelRoot.transform.IsChildOf(triggerGearButton.transform);
            if (modalIsChildOfGear)
            {
                // Firewall: swallow pointer events on SettingsModal so slider releases & clicks inside
                // the modal NEVER bubble up to parent Settings_button!
                if (panelRoot.GetComponent<PointerEventFirewall>() == null)
                    panelRoot.AddComponent<PointerEventFirewall>();
                BoosterPressFeedback.Attach(triggerGearButton, null, 1.07f);
            }
            else
            {
                BoosterPressFeedback.AttachTransform(triggerGearButton, 1.07f);
            }
        }
        BindButton(closeButton, ClosePanel);
        BindButton(soundButton, ToggleSound);
        BindButton(musicButton, ToggleMusic);
        BindButton(vibrationButton, ToggleVibration);
        BindButton(languageButton, CycleLanguage);
        BindButton(supportButton, OnSupportClicked);
        BindButton(replayTutorialOrExitButton, OnExitOrTutorialClicked);
        BindVolumeSlider(soundSlider, OnSoundSliderChanged);
        BindVolumeSlider(musicSlider, OnMusicSliderChanged);

        // Ensure extra cosmetic buttons (Privacy, Restore, or Inspector-assigned) also have hover-pop & bounce-on-click!
        AttachCosmeticBounceButtons();

        // Cache dropdown item feedbacks so open/close fan animation never fights BoosterPressFeedback
        if (dropdownItemRects != null && dropdownFeedbacks != null)
        {
            for (int i = 0; i < dropdownItemRects.Length; i++)
            {
                if (dropdownItemRects[i] != null)
                    dropdownFeedbacks[i] = dropdownItemRects[i].GetComponent<BoosterPressFeedback>();
            }
        }

        if (supportToastLabel != null)
            supportToastLabel.gameObject.SetActive(false);

        RefreshToggleVisuals();

        if (panelRoot != null)
        {
            isOpen = false;
            panelRoot.SetActive(false);
        }
    }

    private sealed class PointerEventFirewall : MonoBehaviour, IPointerClickHandler, IPointerDownHandler, IPointerUpHandler
    {
        public void OnPointerClick(PointerEventData eventData) { }
        public void OnPointerDown(PointerEventData eventData) { }
        public void OnPointerUp(PointerEventData eventData) { }
    }

    private static void BindButton(Button btn, UnityEngine.Events.UnityAction action)
    {
        if (btn == null) return;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(action);
        // Full-Transform bounce so child icons (OffSlash grey mute sprite, Close X, Labels) scale together cleanly!
        BoosterPressFeedback.AttachTransform(btn, 1.07f);
    }

    private static void BindVolumeSlider(Slider slider, UnityEngine.Events.UnityAction<float> onChanged)
    {
        if (slider == null) return;
        slider.interactable = true;
        slider.transition = Selectable.Transition.None;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.onValueChanged.RemoveAllListeners();
        slider.onValueChanged.AddListener(onChanged);
    }

    private void AttachCosmeticBounceButtons()
    {
        if (animatedCardRoot != null)
        {
            string[] autoNames = { "Privacy", "Restore" };
            for (int i = 0; i < autoNames.Length; i++)
            {
                Transform tr = animatedCardRoot.Find(autoNames[i]);
                if (tr != null) EnsureBounceOnlyButton(tr.gameObject);
            }
        }
        if (extraBounceOnlyButtons != null)
        {
            for (int i = 0; i < extraBounceOnlyButtons.Length; i++)
                if (extraBounceOnlyButtons[i] != null) EnsureBounceOnlyButton(extraBounceOnlyButtons[i]);
        }
    }

    private static void EnsureBounceOnlyButton(GameObject go)
    {
        Image img = go.GetComponent<Image>();
        if (img != null) img.raycastTarget = true;

        Button btn = go.GetComponent<Button>();
        if (btn == null)
        {
            btn = go.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            if (img != null) btn.targetGraphic = img;
        }
        BoosterPressFeedback.AttachTransform(btn, 1.07f);
    }

    private void SetDropdownFeedbackSuspended(bool suspended)
    {
        if (dropdownFeedbacks == null) return;
        for (int i = 0; i < dropdownFeedbacks.Length; i++)
            if (dropdownFeedbacks[i] != null) dropdownFeedbacks[i].SetSuspended(suspended);
    }

    public void TogglePanel()
    {
        EnsureInitialized();
        if (isOpen) ClosePanel();
        else OpenPanel();
    }

    public void OpenPanel()
    {
        EnsureInitialized();
        if (panelRoot == null) return;
        if (mode == PresentationMode.GameplayDropdown && JamPackGameplayController.IsRoundOver)
            return;

        // Re-sync in case player toggled audio in another scene
        soundEnabled = PlayerPrefs.GetInt(SfxEnabledKey, 1) != 0;
        musicEnabled = PlayerPrefs.GetInt(MusicEnabledKey, 1) != 0;
        soundVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolKey, 0.8f));
        musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolKey, 0.7f));
        vibrationEnabled = PlayerPrefs.GetInt(VibrationKey, 1) != 0;
        languageIndex = PlayerPrefs.GetInt(LanguageKey, 0);
        RefreshToggleVisuals();
        ApplyFmodVolumes();

        if (mode == PresentationMode.GameplayDropdown)
            JamPackGameplayController.CancelActiveInteraction();

        isOpen = true;
        FruitJamAudioManager.PlayUiToggle();
        panelRoot.SetActive(true);
        if (mode == PresentationMode.HomeModal)
            panelRoot.transform.SetAsLastSibling();

        if (animRoutine != null) StopCoroutine(animRoutine);
        animRoutine = StartCoroutine(mode == PresentationMode.HomeModal
            ? AnimateHomeModalOpen()
            : AnimateDropdownOpen());
    }

    public void ClosePanel()
    {
        if (!isOpen || panelRoot == null) return;
        isOpen = false;
        FruitJamAudioManager.PlayUiClick();

        if (animRoutine != null) StopCoroutine(animRoutine);
        animRoutine = StartCoroutine(mode == PresentationMode.HomeModal
            ? AnimateHomeModalClose()
            : AnimateDropdownClose());
    }

    private IEnumerator AnimateHomeModalOpen()
    {
        panelCanvasGroup.blocksRaycasts = true;
        panelCanvasGroup.interactable = true;

        float dur = 0.22f;
        for (float e = 0f; e < dur; e += Time.unscaledDeltaTime)
        {
            float p = Mathf.Clamp01(e / dur);
            float c1 = 1.65f;
            float c3 = c1 + 1f;
            float easeBack = 1f + c3 * Mathf.Pow(p - 1f, 3f) + c1 * Mathf.Pow(p - 1f, 2f);
            float s = Mathf.LerpUnclamped(0.84f, 1f, easeBack);

            panelCanvasGroup.alpha = Mathf.Clamp01(p * 2.2f);
            if (animatedCardRoot != null) animatedCardRoot.localScale = Vector3.one * s;
            if (dimBackdropImage != null)
            {
                Color c = dimBackdropImage.color;
                c.a = Mathf.Lerp(0f, baseDimAlpha, p);
                dimBackdropImage.color = c;
            }
            yield return null;
        }

        panelCanvasGroup.alpha = 1f;
        if (animatedCardRoot != null) animatedCardRoot.localScale = Vector3.one;
        if (dimBackdropImage != null)
        {
            Color c = dimBackdropImage.color;
            c.a = baseDimAlpha;
            dimBackdropImage.color = c;
        }
        animRoutine = null;
    }

    private IEnumerator AnimateHomeModalClose()
    {
        panelCanvasGroup.blocksRaycasts = false;
        panelCanvasGroup.interactable = false;

        float dur = 0.15f;
        for (float e = 0f; e < dur; e += Time.unscaledDeltaTime)
        {
            float p = Mathf.Clamp01(e / dur);
            panelCanvasGroup.alpha = 1f - p * p;
            if (animatedCardRoot != null) animatedCardRoot.localScale = Vector3.one * Mathf.Lerp(1f, 0.88f, p);
            yield return null;
        }

        if (animatedCardRoot != null) animatedCardRoot.localScale = Vector3.one;
        panelCanvasGroup.alpha = 1f;
        panelRoot.SetActive(false);
        animRoutine = null;
    }

    private IEnumerator AnimateDropdownOpen()
    {
        panelCanvasGroup.blocksRaycasts = true;
        panelCanvasGroup.interactable = true;
        panelCanvasGroup.alpha = 1f;

        if (dimBackdropImage != null)
        {
            Color c = dimBackdropImage.color;
            c.a = baseDimAlpha;
            dimBackdropImage.color = c;
        }

        int count = dropdownItemRects != null ? dropdownItemRects.Length : 0;
        if (count == 0)
        {
            animRoutine = null;
            yield break;
        }

        SetDropdownFeedbackSuspended(true);
        float itemDur = 0.17f;
        float stagger = 0.042f;
        float totalDur = itemDur + stagger * (count - 1);

        for (float e = 0f; e < totalDur; e += Time.unscaledDeltaTime)
        {
            for (int i = 0; i < count; i++)
            {
                RectTransform rt = dropdownItemRects[i];
                if (rt == null) continue;
                float p = Mathf.Clamp01((e - i * stagger) / itemDur);
                float c1 = 1.55f;
                float c3 = c1 + 1f;
                float easeBack = p <= 0f ? 0f : (1f + c3 * Mathf.Pow(p - 1f, 3f) + c1 * Mathf.Pow(p - 1f, 2f));
                rt.localScale = Vector3.one * Mathf.Max(0f, easeBack);
                rt.anchoredPosition = dropdownRestPositions[i] + new Vector2(0f, Mathf.Lerp(32f, 0f, Mathf.Clamp01(p * 1.25f)));
            }
            yield return null;
        }

        for (int i = 0; i < count; i++)
        {
            if (dropdownItemRects[i] == null) continue;
            dropdownItemRects[i].localScale = Vector3.one;
            dropdownItemRects[i].anchoredPosition = dropdownRestPositions[i];
        }
        SetDropdownFeedbackSuspended(false);
        animRoutine = null;
    }

    private IEnumerator AnimateDropdownClose()
    {
        panelCanvasGroup.blocksRaycasts = false;
        panelCanvasGroup.interactable = false;
        SetDropdownFeedbackSuspended(true);

        int count = dropdownItemRects != null ? dropdownItemRects.Length : 0;
        float dur = 0.13f;
        for (float e = 0f; e < dur; e += Time.unscaledDeltaTime)
        {
            float p = Mathf.Clamp01(e / dur);
            panelCanvasGroup.alpha = 1f - p;
            for (int i = 0; i < count; i++)
            {
                if (dropdownItemRects[i] == null) continue;
                dropdownItemRects[i].localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, p);
                dropdownItemRects[i].anchoredPosition = dropdownRestPositions[i] + new Vector2(0f, p * 26f);
            }
            yield return null;
        }

        for (int i = 0; i < count; i++)
        {
            if (dropdownItemRects[i] == null) continue;
            dropdownItemRects[i].localScale = Vector3.one;
            dropdownItemRects[i].anchoredPosition = dropdownRestPositions[i];
        }
        panelCanvasGroup.alpha = 1f;
        SetDropdownFeedbackSuspended(false);
        panelRoot.SetActive(false);
        animRoutine = null;
    }

    public void ToggleSound()
    {
        soundEnabled = !soundEnabled;
        if (soundEnabled && soundVolume <= 0.01f)
            soundVolume = 0.8f;
        SaveAndApply();
        if (soundEnabled) FruitJamAudioManager.PlayUiToggle();
    }

    public void ToggleMusic()
    {
        musicEnabled = !musicEnabled;
        if (musicEnabled && musicVolume <= 0.01f)
            musicVolume = 0.7f;
        SaveAndApply();
        FruitJamAudioManager.PlayUiToggle();
    }

    private void OnSoundSliderChanged(float value)
    {
        if (suppressSliderEvents) return;
        soundVolume = Mathf.Clamp01(value);
        soundEnabled = soundVolume > 0.005f;
        SaveAndApply();
    }

    private void OnMusicSliderChanged(float value)
    {
        if (suppressSliderEvents) return;
        musicVolume = Mathf.Clamp01(value);
        musicEnabled = musicVolume > 0.005f;
        SaveAndApply();
    }

    public void ToggleVibration()
    {
        vibrationEnabled = !vibrationEnabled;
        SaveAndApply();
        FruitJamAudioManager.PlayUiToggle();
        if (vibrationEnabled) AudioSettingsUI.PlayHaptic();
    }

    public void CycleLanguage()
    {
        languageIndex = (languageIndex + 1) % 2;
        PlayerPrefs.SetInt(LanguageKey, languageIndex);
        PlayerPrefs.Save();
        RefreshToggleVisuals();
        FruitJamAudioManager.PlayUiClick();
        AudioSettingsUI.PlayHaptic();
    }

    private void OnSupportClicked()
    {
        FruitJamAudioManager.PlayUiClick();
        AudioSettingsUI.PlayHaptic();
        if (supportToastLabel == null) return;
        if (supportToastRoutine != null) StopCoroutine(supportToastRoutine);
        supportToastRoutine = StartCoroutine(ShowSupportToastCoroutine());
    }

    private IEnumerator ShowSupportToastCoroutine()
    {
        supportToastLabel.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(2.2f);
        if (supportToastLabel != null)
            supportToastLabel.gameObject.SetActive(false);
        supportToastRoutine = null;
    }

    private void OnExitOrTutorialClicked()
    {
        FruitJamAudioManager.PlayUiClick();
        AudioSettingsUI.PlayHaptic();
        if (!string.IsNullOrEmpty(targetSceneForExitOrTutorial) && Application.CanStreamedLevelBeLoaded(targetSceneForExitOrTutorial))
        {
            SceneManager.LoadScene(targetSceneForExitOrTutorial);
        }
        else
        {
            ClosePanel();
        }
    }

    private void SaveAndApply()
    {
        PlayerPrefs.SetInt(SfxEnabledKey, soundEnabled ? 1 : 0);
        PlayerPrefs.SetInt(MusicEnabledKey, musicEnabled ? 1 : 0);
        PlayerPrefs.SetFloat(SfxVolKey, soundVolume);
        PlayerPrefs.SetFloat(MusicVolKey, musicVolume);
        PlayerPrefs.SetInt(VibrationKey, vibrationEnabled ? 1 : 0);
        PlayerPrefs.Save();
        ApplyFmodVolumes();
        FruitJamAudioManager.ApplySavedBusSettings();
        RefreshToggleVisuals();
    }

    private void ApplyFmodVolumes()
    {
        // Perceptual squared taper (v*v) so slider travel sounds smooth from 0% to 100%
        float mLinear = musicEnabled ? musicVolume : 0f;
        float sLinear = soundEnabled ? soundVolume : 0f;
        float musicGain = mLinear * mLinear;
        float sfxGain = sLinear * sLinear;
        if (musicBus.isValid()) musicBus.setVolume(musicGain);
        if (sfxBus.isValid()) sfxBus.setVolume(sfxGain);
        if (uiBus.isValid()) uiBus.setVolume(sfxGain);
    }

    private void RefreshToggleVisuals()
    {
        ApplySingleToggleVisual(soundBgImage, soundOffSlash, soundEnabled);
        ApplySingleToggleVisual(musicBgImage, musicOffSlash, musicEnabled);
        ApplySingleToggleVisual(vibrationBgImage, vibrationOffSlash, vibrationEnabled);

        suppressSliderEvents = true;
        float displaySound = soundEnabled ? soundVolume : 0f;
        float displayMusic = musicEnabled ? musicVolume : 0f;
        if (soundSlider != null) soundSlider.SetValueWithoutNotify(displaySound);
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(displayMusic);
        if (soundPercentText != null) soundPercentText.text = $"{Mathf.RoundToInt(displaySound * 100f)}%";
        if (musicPercentText != null) musicPercentText.text = $"{Mathf.RoundToInt(displayMusic * 100f)}%";
        suppressSliderEvents = false;

        if (languageLabel != null)
            languageLabel.text = languageIndex == 0 ? "English" : "Tiếng Việt";
    }

    private void ApplySingleToggleVisual(Image bgImg, GameObject offSlash, bool isOn)
    {
        if (offSlash != null)
            offSlash.SetActive(!isOn);

        if (bgImg != null)
        {
            // Keep Image enabled with raycastTarget=true so clicks/hover keep working,
            // while alpha=0 completely hides the green button underneath the grey muted sprite!
            if (!isOn && offSlash != null && hideBgImageWhenMuted)
                bgImg.color = new Color(1f, 1f, 1f, 0f);
            else
                bgImg.color = isOn ? activeToggleTint : mutedToggleTint;
        }
    }
}
