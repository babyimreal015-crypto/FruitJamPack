using UnityEngine;
using UnityEngine.SceneManagement;

public class HomeMenu : MonoBehaviour
{
    [SerializeField] private string tutorialSceneName = "JamPackTutorial";
    [SerializeField] private string gameplaySceneName = "JamPackGameplay";

    private bool isLoading;

    public void PlayGame()
    {
        if (isLoading) return;

        bool tutorialDone = PlayerPrefs.GetInt(JamPackTutorialDirector.TutorialDonePrefKey, 0) != 0;
        string targetScene = (!tutorialDone && Application.CanStreamedLevelBeLoaded(tutorialSceneName))
            ? tutorialSceneName
            : gameplaySceneName;

        if (!Application.CanStreamedLevelBeLoaded(targetScene))
        {
            Debug.LogError($"[HomeMenu] Không tìm thấy scene '{targetScene}' trong Build Profiles!", this);
            return;
        }

        isLoading = true;
        FruitJamAudioManager.PlayUiClick();
        SceneManager.LoadSceneAsync(targetScene, LoadSceneMode.Single);
    }
}
