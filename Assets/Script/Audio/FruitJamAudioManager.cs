using System;
using System.Collections;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Centralized FMOD Studio Audio Manager for FruitJam Pack.
/// Auto-bootstraps on startup (DontDestroyOnLoad) and wires all 18 FMOD events,
/// 3 Mixer Buses (bus:/Music, bus:/SFX, bus:/UI), the "Combo" continuous parameter
/// on jarhop_sound, and snapshot:/ResultDuck for Win/Lose music ducking.
/// </summary>
[DisallowMultipleComponent]
public sealed class FruitJamAudioManager : MonoBehaviour
{
    public const string MusicVolKey     = "Audio_MusicVolume";
    public const string SfxVolKey       = "Audio_SFXVolume";
    public const string MusicEnabledKey = "Audio_MusicEnabled";
    public const string SfxEnabledKey   = "Audio_SFXEnabled";

    // Exact FMOD Studio Mixer Bus paths (from FruitJamAudio.fspro)
    public const string MusicBusPath = "bus:/Music";
    public const string SfxBusPath   = "bus:/SFX";
    public const string UiBusPath    = "bus:/UI";

    // Exact FMOD Studio Snapshot path
    public const string ResultDuckSnapshotPath = "snapshot:/ResultDuck";

    // Exact FMOD Studio Event paths (verified directly from FruitJamAudio.fspro)
    public const string EvMusicLoadingStart = "event:/Music/loadingstart_sound";
    public const string EvMusicHome         = "event:/Music/BG_homegameplay";
    public const string EvMusicGameplay    = "event:/Music/BG_gameplay[rebalanced]";
    public const string EvUiClick          = "event:/UI/click_sound";
    public const string EvUiToggle         = "event:/UI/toggleUI";
    public const string EvTrayPickup       = "event:/SFX/pickuptray_sound";
    public const string EvShelfRefill      = "event:/SFX/trayslide_sound";
    public const string EvJarHop           = "event:/SFX/jarhop_sound";
    public const string EvCapClose         = "event:/SFX/corkpopclose_sound";
    public const string EvBasketPack       = "event:/SFX/basketclose_sound";
    public const string EvOrderGoalTick    = "event:/SFX/completetarget_sound";
    public const string EvTargetHit        = "event:/SFX/targethit_sound";
    public const string EvCrateBreak       = "event:/SFX/blockbreak_sound";
    public const string EvFruitSliceCollect = "event:/SFX/fruitslicepickup_sound";
    public const string EvRibbonUnlock     = "event:/SFX/ribbonunlock_sound";
    public const string EvBoosterShuffle   = "event:/SFX/shufflebosster_sound";
    public const string EvBoosterBroom     = "event:/SFX/broombooster_sound";
    public const string EvBoosterSwap      = "event:/SFX/swapbooster_glassclink_sound";
    public const string EvWinPopup         = "event:/SFX/winpopup_sound";
    public const string EvLosePopup        = "event:/SFX/losepoup_sound";

    public const string ComboParamName     = "Combo";

    public static FruitJamAudioManager Instance { get; private set; }

    private Bus musicBus;
    private Bus sfxBus;
    private Bus uiBus;

    private EventInstance bgmInstance;
    private string currentBgmPath = string.Empty;

    private EventInstance resultInstance;
    private EventInstance resultDuckSnapshot;
    private bool bgmPausedForResult;
    private bool banksReady;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        EnsureInstance();
    }

    public static FruitJamAudioManager EnsureInstance()
    {
        if (Instance != null) return Instance;
        var existing = FindAnyObjectByType<FruitJamAudioManager>();
        if (existing != null)
        {
            Instance = existing;
            return Instance;
        }

        var go = new GameObject("FruitJamAudioManager");
        Instance = go.AddComponent<FruitJamAudioManager>();
        DontDestroyOnLoad(go);
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private IEnumerator Start()
    {
        // Wait cleanly for FMOD Master.bank + Master.strings.bank to finish loading
        float waited = 0f;
        while (!RuntimeManager.HaveAllBanksLoaded && waited < 6f)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }

        if (!RuntimeManager.HaveAllBanksLoaded)
            yield break;

        banksReady = true;
        CacheBuses();
        ApplySavedBusSettingsInternal();
        SyncMusicForScene(SceneManager.GetActiveScene().name);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            StopResultPopupAudioInternal(immediate: true);
            StopBgmInternal(immediate: true);
            Instance = null;
        }
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!banksReady) return;
        StopResultPopupAudioInternal(immediate: false);
        ApplySavedBusSettingsInternal();
        SyncMusicForScene(scene.name);
    }

    private void CacheBuses()
    {
        try
        {
            RuntimeManager.StudioSystem.getBus(MusicBusPath, out musicBus);
            RuntimeManager.StudioSystem.getBus(SfxBusPath, out sfxBus);
            RuntimeManager.StudioSystem.getBus(UiBusPath, out uiBus);
        }
        catch (Exception)
        {
            // Keep silent if FMOD Studio banks are not refreshed yet in Editor
        }
    }

    private void SyncMusicForScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return;

        string targetBgm;
        if (sceneName.IndexOf("Loading", StringComparison.OrdinalIgnoreCase) >= 0)
            targetBgm = EvMusicLoadingStart;
        else if (sceneName.IndexOf("Home", StringComparison.OrdinalIgnoreCase) >= 0)
            targetBgm = EvMusicHome;
        else
            targetBgm = EvMusicGameplay;

        PlayBgmInternal(targetBgm);
    }

    private void PlayBgmInternal(string eventPath)
    {
        if (!banksReady || string.IsNullOrEmpty(eventPath)) return;
        if (currentBgmPath == eventPath && bgmInstance.isValid())
        {
            if (!bgmPausedForResult)
            {
                try { bgmInstance.setPaused(false); } catch (Exception) { }
            }
            bgmInstance.getPlaybackState(out PLAYBACK_STATE state);
            if (state == PLAYBACK_STATE.PLAYING || state == PLAYBACK_STATE.STARTING)
                return;
        }

        StopBgmInternal(immediate: false);

        try
        {
            bgmInstance = RuntimeManager.CreateInstance(eventPath);
            bgmInstance.start();
            if (bgmPausedForResult)
                bgmInstance.setPaused(true);
            currentBgmPath = eventPath;
        }
        catch (Exception)
        {
            currentBgmPath = string.Empty;
        }
    }

    private void StopBgmInternal(bool immediate)
    {
        if (!bgmInstance.isValid()) return;
        try
        {
            bgmInstance.stop(immediate ? FMOD.Studio.STOP_MODE.IMMEDIATE : FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
            bgmInstance.release();
        }
        catch (Exception) { }
        bgmInstance = default;
        currentBgmPath = string.Empty;
    }

    private void ApplySavedBusSettingsInternal()
    {
        if (!banksReady) return;
        if (!musicBus.isValid() || !sfxBus.isValid() || !uiBus.isValid())
            CacheBuses();

        bool musicOn = PlayerPrefs.GetInt(MusicEnabledKey, 1) != 0;
        bool sfxOn = PlayerPrefs.GetInt(SfxEnabledKey, 1) != 0;
        float mLinear = musicOn ? Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolKey, 0.7f)) : 0f;
        float sLinear = sfxOn ? Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolKey, 0.8f)) : 0f;
        float musicGain = mLinear * mLinear;
        float sfxGain = sLinear * sLinear;

        if (musicBus.isValid()) musicBus.setVolume(musicGain);
        if (sfxBus.isValid()) sfxBus.setVolume(sfxGain);
        if (uiBus.isValid()) uiBus.setVolume(sfxGain);
    }

    private void PlayOneShotInternal(string eventPath, float pitch = 1f)
    {
        if (!banksReady || string.IsNullOrEmpty(eventPath)) return;
        try
        {
            if (Mathf.Approximately(pitch, 1f))
            {
                RuntimeManager.PlayOneShot(eventPath);
            }
            else
            {
                EventInstance inst = RuntimeManager.CreateInstance(eventPath);
                inst.setPitch(Mathf.Clamp(pitch, 0.5f, 2f));
                inst.start();
                inst.release();
            }
        }
        catch (Exception) { }
    }

    private void PlayJarHopInternal(int comboStep)
    {
        if (!banksReady) return;
        try
        {
            EventInstance inst = RuntimeManager.CreateInstance(EvJarHop);
            inst.setParameterByName(ComboParamName, Mathf.Clamp(comboStep, 0, 7));
            inst.start();
            inst.release();
        }
        catch (Exception) { }
    }

    private void PlayResultPopupInternal(string eventPath)
    {
        if (!banksReady) return;
        StopResultPopupAudioInternal(immediate: true, resumeBgm: false);

        // Immediately mute/pause gameplay BGM while Win/Lose popup is open
        bgmPausedForResult = true;
        if (bgmInstance.isValid())
        {
            try { bgmInstance.setPaused(true); } catch (Exception) { }
        }

        try
        {
            // Keep FMOD Mixer Snapshot "ResultDuck" active while popup is open
            resultDuckSnapshot = RuntimeManager.CreateInstance(ResultDuckSnapshotPath);
            resultDuckSnapshot.start();
        }
        catch (Exception) { }

        try
        {
            resultInstance = RuntimeManager.CreateInstance(eventPath);
            resultInstance.start();
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[FruitJamAudioManager] Failed to play '{eventPath}': {ex.Message}");
        }
    }

    private void StopResultPopupAudioInternal(bool immediate, bool resumeBgm = true)
    {
        FMOD.Studio.STOP_MODE mode = immediate ? FMOD.Studio.STOP_MODE.IMMEDIATE : FMOD.Studio.STOP_MODE.ALLOWFADEOUT;

        if (resultInstance.isValid())
        {
            try
            {
                resultInstance.stop(mode);
                resultInstance.release();
            }
            catch (Exception) { }
            resultInstance = default;
        }

        if (resultDuckSnapshot.isValid())
        {
            try
            {
                resultDuckSnapshot.stop(mode);
                resultDuckSnapshot.release();
            }
            catch (Exception) { }
            resultDuckSnapshot = default;
        }

        if (resumeBgm && bgmPausedForResult)
        {
            bgmPausedForResult = false;
            if (bgmInstance.isValid())
            {
                try { bgmInstance.setPaused(false); } catch (Exception) { }
            }
            else
            {
                SyncMusicForScene(SceneManager.GetActiveScene().name);
            }
        }
    }

    // -------------------------------------------------------------------------
    // Clean Static API (Safe to call from any scene/script at any time)
    // -------------------------------------------------------------------------
    public static void ApplySavedBusSettings()
    {
        if (Instance != null) Instance.ApplySavedBusSettingsInternal();
    }

    public static void PlayUiClick() => Instance?.PlayOneShotInternal(EvUiClick);
    public static void PlayUiToggle() => Instance?.PlayOneShotInternal(EvUiToggle);

    public static void PlayTrayPickup() => Instance?.PlayOneShotInternal(EvTrayPickup, 1.04f);
    public static void PlayTrayPlace() => Instance?.PlayOneShotInternal(EvTrayPickup, 1.0f);
    public static void PlayShelfRefill() => Instance?.PlayOneShotInternal(EvShelfRefill);
    public static void PlayJarHop(int comboStep) => Instance?.PlayJarHopInternal(comboStep);
    public static void PlayCapClose() => Instance?.PlayOneShotInternal(EvCapClose);
    public static void PlayWinLetterSlam(int letterIndex) => Instance?.PlayOneShotInternal(EvCapClose, 0.94f + Mathf.Clamp(letterIndex, 0, 10) * 0.045f);
    public static void PlayBasketPack() => Instance?.PlayOneShotInternal(EvBasketPack);
    public static void PlayOrderGoalTick() => Instance?.PlayOneShotInternal(EvOrderGoalTick);
    public static void PlayTargetHit() => Instance?.PlayOneShotInternal(EvTargetHit);

    public static void PlayCrateBreak() => Instance?.PlayOneShotInternal(EvCrateBreak);
    public static void PlayFruitSliceCollect() => Instance?.PlayOneShotInternal(EvFruitSliceCollect);
    public static void PlayRibbonUnlock() => Instance?.PlayOneShotInternal(EvRibbonUnlock);

    public static void PlayBoosterShuffle() => Instance?.PlayOneShotInternal(EvBoosterShuffle);
    public static void PlayBoosterBroom() => Instance?.PlayOneShotInternal(EvBoosterBroom);
    public static void PlayBoosterSwap() => Instance?.PlayOneShotInternal(EvBoosterSwap);

    public static void PlayWinPopup() => Instance?.PlayResultPopupInternal(EvWinPopup);
    public static void PlayLosePopup() => Instance?.PlayResultPopupInternal(EvLosePopup);
    public static void StopResultPopupAudio() => Instance?.StopResultPopupAudioInternal(immediate: false);
}
