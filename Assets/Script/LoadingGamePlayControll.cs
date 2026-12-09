using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LoadingGameplayController : MonoBehaviour
{
    [SerializeField] private string gameplayScene = "JamPackGameplay";
    [SerializeField, Min(0f)] private float minimumDisplayTime = 2.5f;

    private IEnumerator Start()
    {
        if (string.IsNullOrWhiteSpace(gameplayScene)
            || gameplayScene == SceneManager.GetActiveScene().name
            || !Application.CanStreamedLevelBeLoaded(gameplayScene))
        {
            Debug.LogError("LoadingGameplayController: kiem tra Gameplay Scene va them scene do vao Scene List cua build.", this);
            yield break;
        }

        AsyncOperation loading = SceneManager.LoadSceneAsync(gameplayScene, LoadSceneMode.Single);
        if (loading == null) yield break;

        loading.allowSceneActivation = false;
        float elapsed = 0f;

        while (loading.progress < 0.9f || elapsed < minimumDisplayTime)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        loading.allowSceneActivation = true;
    }
}
