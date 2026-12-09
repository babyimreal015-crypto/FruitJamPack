using UnityEngine;
using FMODUnity;

public class LevelResultAudio : MonoBehaviour

   {  // Dung nhac gameplay khi popup win/lose xuat hien
    [SerializeField] private GameObject winPanel;
    [SerializeField] private GameObject losePanel;
    [SerializeField] private StudioEventEmitter gameplayMusic;

    [SerializeField] private string winEventPath = "event:/SFX/Win";
    [SerializeField] private string loseEventPath = "event:/SFX/Lose";

    private FMOD.Studio.EventInstance resultInstance;

    // 0: dang choi, 1: thang, 2: thua.
    private int previousResult;

    //kiem tra pop up va dieu khien am thanh 
    private void LateUpdate()
    {
        int currentResult = 0;

        if (winPanel != null && winPanel.activeInHierarchy)
            currentResult = 1;
        else if (losePanel != null && losePanel.activeInHierarchy)
            currentResult = 2;

        if (currentResult == previousResult)
            return;

        previousResult = currentResult;

        StopResultSound();

        if (currentResult == 0)
        {
            if (gameplayMusic != null)
                gameplayMusic.Play();

            return;
        }

        // Popup xuat hien dung nhac gameplay.
        if (gameplayMusic != null)
            gameplayMusic.Stop();

        string eventPath = currentResult == 1
            ? winEventPath
            : loseEventPath;

        if (string.IsNullOrWhiteSpace(eventPath))
            return;

        resultInstance = RuntimeManager.CreateInstance(eventPath);
        resultInstance.start();
    }
    // Dung nhac pop up
    private void StopResultSound()
    {
        if (!resultInstance.isValid())
            return;

        resultInstance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
        resultInstance.release();
        resultInstance = default;
    }

    private void OnDisable()
    {
        StopResultSound();
    }
}