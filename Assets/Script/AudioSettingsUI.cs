using System.Collections;
using FMODUnity;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class AudioSettingsUI : MonoBehaviour
{
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Button settingsButton;
    [SerializeField] private RectTransform settingsActions;
    [SerializeField] private CanvasGroup actionsGroup;
    [SerializeField] private Button soundButton, musicButton, vibrationButton, exitButton;
    [SerializeField] private GameObject soundOff, musicOff, vibrationOff;

    [SerializeField] private string musicBusPath = "bus:/Music";
    [SerializeField] private string sfxBusPath = "bus:/SFX";
    [SerializeField] private string homeScene = "Home";
    [SerializeField, Min(0f)] private float openDuration = .18f;

    private const string MusicKey = "Audio_MusicVolume";
    private const string SfxKey = "Audio_SFXVolume";
    private const string MusicEnabledKey = "Audio_MusicEnabled";
    private const string SfxEnabledKey = "Audio_SFXEnabled";
    private const string VibrationKey = "FruitJam_VibrationEnabled";

    private FMOD.Studio.Bus musicBus, sfxBus;
    private bool musicEnabled, soundEnabled, vibrationEnabled, returningHome;
    private Vector2 actionsRestPosition;
    private Coroutine opening;
    private Transform settingsButtonParent;
    private int settingsButtonSibling;
    private Vector3 gearRestPosition, gearRestScale;
    private Quaternion gearRestRotation;

    public static bool IsOpen { get; private set; }

    private void Awake()
    {
        IsOpen = false;
        musicEnabled = ReadEnabled(MusicEnabledKey, MusicKey, .7f);
        soundEnabled = ReadEnabled(SfxEnabledKey, SfxKey, .8f);
        vibrationEnabled = PlayerPrefs.GetInt(VibrationKey, 1) != 0;

        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (musicSlider != null) musicSlider.interactable = false;
        if (sfxSlider != null) sfxSlider.interactable = false;
        if (settingsActions != null) actionsRestPosition = settingsActions.anchoredPosition;
        RefreshIcons();

        BoosterPressFeedback.Attach(settingsButton, null, 1.06f);
        BoosterPressFeedback.Attach(soundButton, null, 1.06f);
        BoosterPressFeedback.Attach(musicButton, null, 1.06f);
        BoosterPressFeedback.Attach(vibrationButton, null, 1.06f);
        BoosterPressFeedback.Attach(exitButton, null, 1.06f);
    }

    private IEnumerator Start()
    {
        while (!RuntimeManager.HaveAllBanksLoaded) yield return null;

        RuntimeManager.StudioSystem.getBus(musicBusPath, out musicBus);
        RuntimeManager.StudioSystem.getBus(sfxBusPath, out sfxBus);
        ApplyVolumes();

        if (musicSlider != null)
        {
            musicSlider.SetValueWithoutNotify(musicEnabled ? ReadVolume(MusicKey, .7f) : 0f);
            musicSlider.onValueChanged.AddListener(SetMusicVolume);
            musicSlider.interactable = true;
        }
        if (sfxSlider != null)
        {
            sfxSlider.SetValueWithoutNotify(soundEnabled ? ReadVolume(SfxKey, .8f) : 0f);
            sfxSlider.onValueChanged.AddListener(SetSFXVolume);
            sfxSlider.interactable = true;
        }
    }

    private static float ReadVolume(string key, float fallback) => Mathf.Clamp01(PlayerPrefs.GetFloat(key, fallback));

    private static bool ReadEnabled(string key, string volumeKey, float fallback) =>
        PlayerPrefs.GetInt(key, ReadVolume(volumeKey, fallback) > 0f ? 1 : 0) != 0;

    private void ApplyVolumes()
    {
        if (musicBus.isValid()) musicBus.setVolume(musicEnabled ? ReadVolume(MusicKey, .7f) : 0f);
        if (sfxBus.isValid()) sfxBus.setVolume(soundEnabled ? ReadVolume(SfxKey, .8f) : 0f);
    }

    private void SetMusicVolume(float value)
    {
        PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value));
        musicEnabled = value > 0f;
        SaveSettings();
    }

    private void SetSFXVolume(float value)
    {
        PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value));
        soundEnabled = value > 0f;
        SaveSettings();
    }

    public void ToggleSound()
    {
        soundEnabled = !soundEnabled;
        if (soundEnabled && ReadVolume(SfxKey, .8f) <= 0f) PlayerPrefs.SetFloat(SfxKey, .8f);
        SaveSettings();
    }

    public void ToggleMusic()
    {
        musicEnabled = !musicEnabled;
        if (musicEnabled && ReadVolume(MusicKey, .7f) <= 0f) PlayerPrefs.SetFloat(MusicKey, .7f);
        SaveSettings();
    }

    public void ToggleVibration()
    {
        vibrationEnabled = !vibrationEnabled;
        SaveSettings();
        PlayHaptic();
    }

    public static void PlayHaptic()
    {
#if UNITY_ANDROID || UNITY_IOS
        if (Application.isMobilePlatform && PlayerPrefs.GetInt(VibrationKey, 1) != 0)
            Handheld.Vibrate();
#endif
    }

    private void SaveSettings()
    {
        PlayerPrefs.SetInt(MusicEnabledKey, musicEnabled ? 1 : 0);
        PlayerPrefs.SetInt(SfxEnabledKey, soundEnabled ? 1 : 0);
        PlayerPrefs.SetInt(VibrationKey, vibrationEnabled ? 1 : 0);
        PlayerPrefs.Save();
        ApplyVolumes();
        RefreshIcons();
    }

    private void RefreshIcons()
    {
        if (soundOff != null) soundOff.SetActive(!soundEnabled);
        if (musicOff != null) musicOff.SetActive(!musicEnabled);
        if (vibrationOff != null) vibrationOff.SetActive(!vibrationEnabled);
    }

    public void OpenSettings()
    {
        if (settingsPanel == null || returningHome || JamPackGameplayController.IsRoundOver) return;
        if (IsOpen)
        {
            CloseSettings();
            return;
        }

        JamPackGameplayController.CancelActiveInteraction();
        IsOpen = true;
        settingsPanel.transform.SetAsLastSibling();
        settingsPanel.SetActive(true);

        if (settingsButton != null && settingsActions != null && actionsGroup != null)
        {
            var gear = (RectTransform)settingsButton.transform;
            settingsButtonParent = gear.parent;
            settingsButtonSibling = gear.GetSiblingIndex();
            gearRestPosition = gear.anchoredPosition3D;
            gearRestScale = gear.localScale;
            gearRestRotation = gear.localRotation;
            gear.SetParent(settingsPanel.transform, true);
            gear.SetAsLastSibling();

            var panelRect = (RectTransform)settingsActions.parent;
            Vector3 gearCorner = gear.TransformPoint(new Vector2(gear.rect.xMax, gear.rect.yMin));
            // The authored menu position already includes the default gear's bottom-right offset.
            Vector2 dropdownPosition = (Vector2)panelRect.InverseTransformPoint(gearCorner) - panelRect.rect.max
                + actionsRestPosition + new Vector2(14f, 60f);
            if (opening != null) StopCoroutine(opening);
            opening = StartCoroutine(ShowActions(dropdownPosition));
        }
    }

    private IEnumerator ShowActions(Vector2 destination)
    {
        actionsGroup.alpha = 0f;
        actionsGroup.interactable = false;
        for (float elapsed = 0f; elapsed < openDuration; elapsed += Time.unscaledDeltaTime)
        {
            float progress = Mathf.SmoothStep(0f, 1f, elapsed / openDuration);
            settingsActions.anchoredPosition = destination + Vector2.up * (9f * (1f - progress));
            actionsGroup.alpha = progress;
            yield return null;
        }
        settingsActions.anchoredPosition = destination;
        actionsGroup.alpha = 1f;
        actionsGroup.interactable = true;
    }

    public void CloseSettings()
    {
        if (returningHome) return;
        HideSettings();
    }

    private void HideSettings()
    {
        if (opening != null)
        {
            StopCoroutine(opening);
            opening = null;
        }
        if (settingsButtonParent != null && settingsButton != null)
        {
            var gear = (RectTransform)settingsButton.transform;
            gear.SetParent(settingsButtonParent, false);
            gear.SetSiblingIndex(settingsButtonSibling);
            gear.anchoredPosition3D = gearRestPosition;
            gear.localScale = gearRestScale;
            gear.localRotation = gearRestRotation;
            settingsButtonParent = null;
        }
        IsOpen = false;
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    public void ExitToHome()
    {
        if (returningHome || !Application.CanStreamedLevelBeLoaded(homeScene)) return;
        returningHome = SceneManager.LoadSceneAsync(homeScene) != null;
        if (returningHome && actionsGroup != null) actionsGroup.interactable = false;
    }

    private void OnDisable()
    {
        HideSettings();
        returningHome = false;
        PlayerPrefs.Save();
    }

    private void OnDestroy()
    {
        if (musicSlider != null) musicSlider.onValueChanged.RemoveListener(SetMusicVolume);
        if (sfxSlider != null) sfxSlider.onValueChanged.RemoveListener(SetSFXVolume);
    }
}
