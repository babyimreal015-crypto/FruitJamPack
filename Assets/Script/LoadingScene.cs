using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LoadingScene : MonoBehaviour
{
    [SerializeField]
    private string gameplayScene = "Home";

    [SerializeField]
    private string tutorialScene = "JamPackTutorial";

    [SerializeField]
    private bool openTutorialOnFirstLaunch = true;

    [Tooltip("Bật nếu muốn LẦN NÀO chạy từ LoadingStart cũng vào JamPackTutorial trước (tiện quay demo / test).")]
    [SerializeField]
    private bool alwaysOpenTutorial = false;

    [SerializeField]
    private Slider loadingBar;

    [SerializeField]
    private TMP_Text progressText;

    [SerializeField, Min(0.1f)]
    private float minimumDisplayTime = 3f;

    private RectTransform slidingFillRect;
    private RectTransform slidingMaskRect;
    private bool useMaskedSlideFill;

    private IEnumerator Start()
    {
        if (loadingBar == null)
        {
            Debug.LogError("Chưa gắn LoadingBar vào LoadingScene.");
            yield break;
        }

        loadingBar.transition = Selectable.Transition.None;
        loadingBar.minValue = 0f;
        loadingBar.maxValue = 1f;
        loadingBar.wholeNumbers = false;
        loadingBar.interactable = false;

        // Wrap Fill in an exact pill-shaped Mask so the 9-sliced bar stays full-size
        // and slides smoothly from 0% -> 100% with ZERO stretching or corner distortion!
        SetupDistortionFreeSlideFill();
        ApplyVisualProgress(0f);

        bool tutorialDone = PlayerPrefs.GetInt(JamPackTutorialDirector.TutorialDonePrefKey, 0) != 0;
        bool shouldOpenTutorial = alwaysOpenTutorial || (openTutorialOnFirstLaunch && !tutorialDone);
        string targetScene = (shouldOpenTutorial &&
                              !string.IsNullOrWhiteSpace(tutorialScene) &&
                              Application.CanStreamedLevelBeLoaded(tutorialScene))
            ? tutorialScene
            : gameplayScene;

        Debug.Log($"[LoadingScene] tutorialDone={tutorialDone}, alwaysOpenTutorial={alwaysOpenTutorial} -> targetScene='{targetScene}'");

        if (string.IsNullOrWhiteSpace(targetScene) ||
            !Application.CanStreamedLevelBeLoaded(targetScene))
        {
            Debug.LogError(
                "Không tìm thấy scene đích để chuyển sau LoadingStart. " +
                "Kiểm tra tên scene và Scene List."
            );

            yield break;
        }

        // Hiển thị màn Loading trước khi bắt đầu tải.
        yield return null;

        float startTime = Time.realtimeSinceStartup;
        float displayedProgress = 0f;

        AsyncOperation loading = SceneManager.LoadSceneAsync(
            targetScene,
            LoadSceneMode.Single
        );

        if (loading == null)
            yield break;

        loading.allowSceneActivation = false;

        while (loading.progress < 0.9f ||
               displayedProgress < 1f)
        {
            // Unity dừng ở 0.9 khi đang chờ kích hoạt scene.
            float actualProgress =
                Mathf.Clamp01(loading.progress / 0.9f);

            float timeProgress = Mathf.Clamp01(
                (Time.realtimeSinceStartup - startTime) /
                Mathf.Max(0.1f, minimumDisplayTime)
            );

            // Thanh không chạy vượt tiến độ tải.
            float targetProgress =
                Mathf.Min(actualProgress, timeProgress);

            displayedProgress = Mathf.MoveTowards(
                displayedProgress,
                targetProgress,
                Time.unscaledDeltaTime
            );

            ApplyVisualProgress(displayedProgress);

            yield return null;
        }

        // Cho người chơi thấy thanh đầy trước khi chuyển màn.
        ApplyVisualProgress(1f);
        yield return new WaitForSecondsRealtime(0.2f);

        loading.allowSceneActivation = true;
    }

    private void SetupDistortionFreeSlideFill()
    {
        if (loadingBar == null || loadingBar.fillRect == null)
            return;

        RectTransform fillRt = loadingBar.fillRect;
        Image fillImg = fillRt.GetComponent<Image>();
        if (fillImg == null)
            return;

        // Force full-size layout first so we capture the exact full bar dimensions
        loadingBar.SetValueWithoutNotify(1f);
        if (fillImg.sprite != null && fillImg.sprite.border.sqrMagnitude > 0.01f)
            fillImg.type = Image.Type.Sliced;
        fillImg.fillAmount = 1f;
        Canvas.ForceUpdateCanvases();

        Transform parentTr = fillRt.parent;
        if (parentTr == null)
            return;

        int sibIdx = fillRt.GetSiblingIndex();

        // Create an exact pill-shaped Mask wrapper at Fill's exact full rect
        var maskGo = new GameObject("FillPillMask", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask));
        maskGo.layer = fillRt.gameObject.layer;
        RectTransform maskRt = maskGo.GetComponent<RectTransform>();
        maskRt.SetParent(parentTr, false);
        maskRt.SetSiblingIndex(sibIdx);
        maskRt.anchorMin = fillRt.anchorMin;
        maskRt.anchorMax = fillRt.anchorMax;
        maskRt.pivot = fillRt.pivot;
        maskRt.anchoredPosition = fillRt.anchoredPosition;
        maskRt.sizeDelta = fillRt.sizeDelta;
        maskRt.localScale = fillRt.localScale;
        maskRt.localRotation = fillRt.localRotation;

        Image maskImg = maskGo.GetComponent<Image>();
        maskImg.sprite = fillImg.sprite;
        maskImg.type = fillImg.type;
        maskImg.pixelsPerUnitMultiplier = fillImg.pixelsPerUnitMultiplier;
        maskImg.color = Color.white;
        maskImg.raycastTarget = false;

        Mask maskComp = maskGo.GetComponent<Mask>();
        maskComp.showMaskGraphic = false;

        // Detach Slider from Fill so Slider never shrinks/distorts Fill's RectTransform
        loadingBar.fillRect = null;

        // Reparent Fill cleanly inside the pill mask at constant full size
        fillRt.SetParent(maskRt, false);
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.pivot = new Vector2(0.5f, 0.5f);
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;
        fillRt.localScale = Vector3.one;
        fillRt.localRotation = Quaternion.identity;

        slidingMaskRect = maskRt;
        slidingFillRect = fillRt;
        useMaskedSlideFill = true;
    }

    private void ApplyVisualProgress(float progress01)
    {
        float p = Mathf.Clamp01(progress01);

        if (useMaskedSlideFill && slidingFillRect != null && slidingMaskRect != null)
        {
            float width = slidingMaskRect.rect.width;
            if (width <= 0.01f)
            {
                Canvas.ForceUpdateCanvases();
                width = slidingMaskRect.rect.width;
            }
            float slideX = -width * (1f - p);
            slidingFillRect.offsetMin = new Vector2(slideX, 0f);
            slidingFillRect.offsetMax = new Vector2(slideX, 0f);
        }
        else if (loadingBar != null)
        {
            loadingBar.SetValueWithoutNotify(p);
        }

        if (progressText != null)
            progressText.text = $"Loading... {Mathf.RoundToInt(p * 100f)}%";
    }

    [ContextMenu("Reset Tutorial (Để lần Play tới vào lại Tutorial)")]
    public void ResetTutorialFlag()
    {
        PlayerPrefs.DeleteKey(JamPackTutorialDirector.TutorialDonePrefKey);
        PlayerPrefs.Save();
        Debug.Log("[LoadingScene] Đã xóa cờ FruitJam_TutorialDone -> Lần chạy tới LoadingStart sẽ nhảy vào JamPackTutorial!");
    }

#if UNITY_EDITOR
    [UnityEditor.MenuItem("FruitJam/Reset Tutorial (Chạy lại màn hướng dẫn)", false, 5)]
    private static void ResetTutorialMenu()
    {
        PlayerPrefs.DeleteKey(JamPackTutorialDirector.TutorialDonePrefKey);
        PlayerPrefs.Save();
        Debug.Log("[LoadingScene] Đã reset TutorialDone = 0. Ấn Play ở LoadingStart để vào JamPackTutorial!");
    }
#endif
}
