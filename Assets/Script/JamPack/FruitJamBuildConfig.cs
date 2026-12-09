using System;
using UnityEngine;

/// <summary>
/// Runtime build configuration loaded from Assets/Resources/FruitJamBuildConfig.json.
/// Lets the developer tune starting Booster/Coin counts and toggle the in-APK Booster/Demo Tool
/// right before building the Android .apk without editing scenes.
/// </summary>
[Serializable]
public sealed class FruitJamBuildConfigData
{
    public int startShuffleCount = 5;
    public int startBroomCount = 5;
    public int startSwapCount = 5;
    public int startCoins = 120;

    public bool enableApkDevTool = true;
    public bool showFloatingDevButton = false;

    public int targetFrameRate = 60;
    public bool preventScreenSleep = true;
    public bool disableMultiTouch = true;
    public bool lockPortraitOnMobile = true;
}

public static class FruitJamBuildConfig
{
    public const string ResourceName = "FruitJamBuildConfig";
    public const string AssetPath = "Assets/Resources/FruitJamBuildConfig.json";

    private static FruitJamBuildConfigData cached;

    public static FruitJamBuildConfigData Current
    {
        get
        {
            if (cached != null) return cached;

            TextAsset asset = Resources.Load<TextAsset>(ResourceName);
            if (asset != null && !string.IsNullOrWhiteSpace(asset.text))
            {
                try
                {
                    cached = JsonUtility.FromJson<FruitJamBuildConfigData>(asset.text);
                }
                catch
                {
                    cached = null;
                }
            }

            if (cached == null)
                cached = new FruitJamBuildConfigData();

            ClampValues(cached);
            return cached;
        }
    }

    public static void InvalidateCache()
    {
        cached = null;
    }

    public static void ClampValues(FruitJamBuildConfigData data)
    {
        if (data == null) return;
        data.startShuffleCount = Mathf.Clamp(data.startShuffleCount, 0, 999);
        data.startBroomCount = Mathf.Clamp(data.startBroomCount, 0, 999);
        data.startSwapCount = Mathf.Clamp(data.startSwapCount, 0, 999);
        data.startCoins = Mathf.Clamp(data.startCoins, 0, 999999);
        data.targetFrameRate = Mathf.Clamp(data.targetFrameRate, 30, 120);
    }
}

/// <summary>
/// Automatically optimizes mobile runtime settings (60 FPS, VSync off, Portrait lock,
/// single-touch safety, screen wake lock) on startup before the first scene loads.
/// </summary>
public static class FruitJamMobileBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplyMobileRuntimeOptimizations()
    {
        FruitJamBuildConfigData cfg = FruitJamBuildConfig.Current;

        // Android defaults to 30 FPS unless vSyncCount=0 and targetFrameRate=60 are set explicitly.
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = cfg.targetFrameRate;

        if (cfg.preventScreenSleep)
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

        if (cfg.disableMultiTouch)
            Input.multiTouchEnabled = false;

        if (cfg.lockPortraitOnMobile && Application.isMobilePlatform)
        {
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = false;
            Screen.autorotateToLandscapeRight = false;
            Screen.orientation = ScreenOrientation.Portrait;
        }
    }
}
