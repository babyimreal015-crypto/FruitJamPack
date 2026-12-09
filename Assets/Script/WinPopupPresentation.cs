using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class WinPopupPresentation : MonoBehaviour
{
    private const float Width = 352f;
    private const float Height = 760f;
    private const float ContentDelay = .54f;

    [Header("Editable UI Layers")]
    [SerializeField] private Image backdrop, rays, glow, bear, reward;
    [SerializeField] private CanvasGroup frame, continueGroup;
    [SerializeField] private Image[] letters;
    [SerializeField] private Button continueButton, closeButton, replayButton;

    [Header("Golden Halo")]
    [SerializeField, Range(0f, 90f)] private float raysSpeed = 21.2f;
    [SerializeField, Range(0f, .25f)] private float haloPulse = .095f;

    [Header("Entrance Animation")]
    [SerializeField, Range(.5f, 2f)] private float entranceSpeed = 1f;
    [SerializeField, Range(.8f, 3f)] private float fruitFallTime = 1.64f;
    [SerializeField] private RectTransform burstOrigin;
    [SerializeField] private Sprite[] fruitSprites = System.Array.Empty<Sprite>();
    [SerializeField] private Sprite leafSprite, starSprite;
    [SerializeField, Range(.25f, 2.5f)] private float fruitSize = 1f, leafSize = 1f, starSize = 1f;

    private struct Pose
    {
        private readonly RectTransform rect;
        private readonly Vector2 position;
        private readonly Vector3 scale;
        private readonly Quaternion rotation;

        public Pose(RectTransform rect)
        {
            this.rect = rect;
            position = rect.anchoredPosition;
            scale = rect.localScale;
            rotation = rect.localRotation;
        }

        public void Apply(float zoom = 1f, float yOffset = 0f, float angle = 0f)
        {
            rect.anchoredPosition = position + Vector2.up * yOffset;
            rect.localScale = scale * zoom;
            rect.localRotation = rotation * Quaternion.Euler(0f, 0f, angle);
        }
    }

    private struct Layer
    {
        private readonly Image image;
        private readonly Pose pose;
        private readonly Color color;

        public Layer(Image image)
        {
            this.image = image;
            pose = new Pose(image.rectTransform);
            color = image.color;
        }

        public void Apply(float alpha = 1f, float scale = 1f, float yOffset = 0f, float angle = 0f)
        {
            pose.Apply(scale, yOffset, angle);
            image.color = WithAlpha(color, color.a * alpha);
        }
    }

    private struct Piece
    {
        public Image Image;
        public float Start, ExtraDuration, From, Lane, Rise, Drop, Size, Angle;
        public bool IsLeaf;
    }

    private Layer backdropLayer, rayLayer, glowLayer, bearLayer, rewardLayer;
    private Layer[] letterLayers;
    private Pose framePose, continuePose;
    private Button levelNext, levelBack, levelReplay;
    private RectTransform burst;
    private readonly Image[] stars = new Image[7];
    private readonly Piece[] fruit = new Piece[36];
    private float shownAt;
    private bool initialized, loadingHome, entranceFinished;

    private void OnEnable()
    {
        if (!Application.isPlaying) return;
        Initialize();
        loadingHome = false;
        closeButton.interactable = true;
        if (transform.parent != null) transform.parent.SetAsLastSibling();
        ReplayEntrance();
    }

    private void Initialize()
    {
        if (initialized) return;
        initialized = true;
        CaptureLayout();

        // The level keeps its existing navigation and audio callbacks.
        Transform levelPanel = transform.parent;
        levelNext = levelPanel?.Find("NextButton")?.GetComponent<Button>();
        levelBack = levelPanel?.Find("Back")?.GetComponent<Button>();
        levelReplay = levelPanel?.Find("ReplayButton")?.GetComponent<Button>();
        continueButton.onClick.AddListener(() => levelNext?.onClick.Invoke());
        if (replayButton != null) replayButton.onClick.AddListener(() => levelReplay?.onClick.Invoke());
        CreateBurst();
    }

    private void CaptureLayout()
    {
        backdropLayer = new Layer(backdrop);
        rayLayer = new Layer(rays);
        glowLayer = new Layer(glow);
        bearLayer = new Layer(bear);
        rewardLayer = new Layer(reward);
        framePose = new Pose((RectTransform)frame.transform);
        continuePose = new Pose((RectTransform)continueGroup.transform);
        letterLayers = new Layer[letters.Length];
        for (int i = 0; i < letters.Length; i++) letterLayers[i] = new Layer(letters[i]);
    }

    private void CreateBurst()
    {
        var particles = new GameObject("Fruit Particles", typeof(RectTransform));
        if (!Application.isPlaying) particles.hideFlags = HideFlags.HideAndDontSave;
        burst = (RectTransform)particles.transform;
        burst.SetParent(burstOrigin, false);
        for (int i = 0; i < fruit.Length; i++)
        {
            int branch = i / 18, index = i % 18;
            bool isLeaf = index % 2 == 1;
            float lane = 27f + (index * 11 + branch * 18) % 36 * 8.5f;
            Sprite sprite = isLeaf ? leafSprite : FruitSprite(index / 2 + branch * 3);
            fruit[i] = new Piece
            {
                Image = CreateParticle(sprite),
                Start = .79f + index * .044f + branch * .029f,
                ExtraDuration = (isLeaf ? .24f : 0f) + i % 3 * .045f,
                From = Mathf.Lerp(176f, lane, .40f),
                Lane = lane,
                Rise = 105f + (index * 31 + branch * 12) % 98,
                Drop = 470f + (index * 29 + branch * 7) % 133,
                Size = (isLeaf ? 8f + index * 3 % 5 : 10f + index * 3 % 5) * (64f / 26f),
                Angle = -(i % 7 - 3) * .16f * Mathf.Rad2Deg,
                IsLeaf = isLeaf,
            };
        }
        for (int i = 0; i < stars.Length; i++) stars[i] = CreateParticle(starSprite);
    }

    [ContextMenu("Replay Win Animation")]
    private void ReplayEntrance()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            PreviewEntrance();
            return;
        }
#endif
        if (!isActiveAndEnabled) return;
        shownAt = Time.unscaledTime;
        entranceFinished = false;
        Animate(0f);
    }

    private void Update()
    {
        if (initialized) Animate(Time.unscaledTime - shownAt);
    }

    private void Animate(float time)
    {
        if (Application.isPlaying)
        {
            bool canContinue = levelNext != null && levelNext.interactable;
            if (continueButton.interactable != canContinue) continueButton.interactable = canContinue;
        }

        float haloAlpha = Smooth(Phase(time, .14f, .42f));
        float pulse = 1f + haloPulse * Mathf.Sin(time * (2f * Mathf.PI / 2.8f));
        glowLayer.Apply(haloAlpha, pulse);
        rayLayer.Apply(haloAlpha, pulse, angle: -time * raysSpeed);
        if (entranceFinished) return;

        float entrance = time * entranceSpeed;
        float unit = ((RectTransform)frame.transform.parent).rect.height / Height;
        backdropLayer.Apply(Smooth(Phase(entrance, 0f, .28f)));

        float panel = Phase(entrance, 0f, .38f);
        SetGroup(frame, Smooth(panel * 4f), panel >= 1f);
        framePose.Apply(Pop(panel, .58f, .14f), -23f * unit * (1f - Ease(panel)));

        float bearPop = Phase(entrance, .38f, .36f);
        bearLayer.Apply(Smooth(bearPop * 4f), Pop(bearPop, .48f, .16f), -13f * unit * (1f - Ease(bearPop)));

        float content = entrance - ContentDelay;
        for (int i = 0; i < letterLayers.Length; i++)
        {
            float p = Phase(content, .12f + i * .080f, .22f);
            float approachPhase = Phase(p, 0f, .66f);
            float approach = Ease(approachPhase);
            float settle = Phase(p, .66f, .34f);
            float scale = p < .66f ? Mathf.Lerp(2.85f, .96f, approach) :
                Mathf.Lerp(.96f, 1f, Ease(settle)) + .085f * Mathf.Sin(Mathf.PI * settle);
            float angle = (i % 2 == 0 ? .09f : -.09f) * (1f - approachPhase) * Mathf.Rad2Deg;
            letterLayers[i].Apply(Smooth(p * 13f), scale, 19f * unit * (1f - approach), angle);
        }
        float rewardPop = Phase(content, .93f, .37f);
        rewardLayer.Apply(Smooth(rewardPop * 4f), Pop(rewardPop, .34f, .18f));

        float button = Phase(content, 1.32f, .31f);
        SetGroup(continueGroup, Smooth(button * 4f), button >= 1f);
        continuePose.Apply(Pop(button, .34f, .18f));
        bool showReplay = button >= 1f && levelReplay != null;
#if UNITY_EDITOR
        if (previewing) showReplay = button >= 1f && previewReplayVisible;
#endif
        if (replayButton != null && replayButton.gameObject.activeSelf != showReplay)
            replayButton.gameObject.SetActive(showReplay);

        AnimateBurst(entrance);
        entranceFinished = entrance >= fruitFallTime + 2f;
    }

    private void AnimateBurst(float time)
    {
        float unit = ((RectTransform)burstOrigin.parent).rect.width / Width;
        for (int i = 0; i < fruit.Length; i++)
        {
            Piece piece = fruit[i];
            float p = Phase(time, piece.Start, fruitFallTime + piece.ExtraDuration);
            float x = Mathf.Lerp(piece.From, piece.Lane, Ease(p));
            float y = 164f + i % 3 * 11f - piece.Rise * 4f * p * (1f - p) + piece.Drop * p * p;
            float size = piece.Size * (piece.IsLeaf ? leafSize : fruitSize) * Mathf.Lerp(.52f, 1f, Ease(Mathf.Clamp01(p * 6f)));
            float alpha = Smooth(p * 19f) * (1f - Smooth(Phase(p, .83f, .17f)));
            PoseParticle(piece.Image, x, y, size, alpha, piece.Angle, unit);
        }
        for (int i = 0; i < stars.Length; i++)
        {
            float p = Phase(time, .88f + i * .03f, .69f);
            float side = i % 2 == 0 ? -1f : 1f;
            float x = 176f + side * (93f + (18f + i * 5f) * Ease(p));
            float y = 166f - i * 8f - 53f * Ease(p) + p * p * 51f;
            float flash = p > 0f && p < 1f ? Mathf.Sin(Mathf.PI * p) : 0f;
            PoseParticle(stars[i], x, y, (5f + i % 3 * 1.4f) * flash * (64f / 25f) * starSize,
                .86f * flash, -i * .42f * Mathf.Rad2Deg, unit);
        }
    }

    public void ExitToHome()
    {
        if (!Application.isPlaying || loadingHome) return;
        if (levelBack != null && levelBack.onClick.GetPersistentEventCount() > 0)
        {
            levelBack.onClick.Invoke();
            return;
        }
        if (loadingHome || !Application.CanStreamedLevelBeLoaded("Home")) return;
        loadingHome = SceneManager.LoadSceneAsync("Home") != null;
        if (loadingHome) closeButton.interactable = false;
    }

    private Sprite FruitSprite(int index) => fruitSprites.Length > 0 ? fruitSprites[index % fruitSprites.Length] : null;

    private Image CreateParticle(Sprite sprite)
    {
        var obj = new GameObject("Particle", typeof(RectTransform), typeof(Image));
        obj.hideFlags = burst.gameObject.hideFlags;
        obj.layer = gameObject.layer;
        obj.transform.SetParent(burst, false);
        Image image = obj.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    private static void PoseParticle(Image image, float x, float y, float size, float alpha, float angle, float unit)
    {
        image.enabled = alpha > 0f && image.sprite != null;
        if (!image.enabled) return;
        RectTransform rect = image.rectTransform;
        rect.sizeDelta = Vector2.one * (size * unit);
        rect.anchoredPosition = new Vector2(x - 176f, 175f - y) * unit;
        rect.localRotation = Quaternion.Euler(0f, 0f, angle);
        image.color = WithAlpha(Color.white, alpha);
    }

    private static void SetGroup(CanvasGroup group, float alpha, bool interactive)
    {
        group.alpha = alpha;
        group.blocksRaycasts = group.interactable = interactive;
    }

    private static Color WithAlpha(Color color, float alpha) { color.a = alpha; return color; }
    private static float Phase(float time, float start, float duration) => Mathf.Clamp01((time - start) / duration);
    private static float Smooth(float p) => Mathf.SmoothStep(0f, 1f, p);
    private static float Ease(float p) { float inverse = 1f - p; return 1f - inverse * inverse * inverse; }
    private static float Pop(float p, float initial, float overshoot)
    {
        float wave = Mathf.Sin(Mathf.PI * p);
        return Mathf.Lerp(initial, 1f, Ease(p)) + overshoot * wave * wave;
    }

#if UNITY_EDITOR
    private double previewStart;
    private bool previewing;
    private bool previewReplayVisible;
    private (float alpha, bool blocksRaycasts, bool interactable) previewFrameGroup, previewContinueGroup;

    private void PreviewEntrance()
    {
        if (!CanPreview()) return;
        if (!previewing)
        {
            CaptureLayout();
            previewFrameGroup = CaptureGroup(frame);
            previewContinueGroup = CaptureGroup(continueGroup);
            previewReplayVisible = replayButton != null && replayButton.gameObject.activeSelf;
            CreateBurst();
            previewing = true;
            UnityEditor.EditorApplication.update += UpdatePreview;
            UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeChanged;
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += StopPreview;
            UnityEditor.Selection.selectionChanged += StopPreview;
            UnityEditor.SceneManagement.PrefabStage.prefabSaving += OnPrefabSaving;
            UnityEditor.SceneManagement.PrefabStage.prefabStageClosing += OnPrefabStageClosing;
            UnityEditor.SceneManagement.EditorSceneManager.sceneSaving += OnSceneSaving;
            UnityEditor.SceneManagement.EditorSceneManager.sceneClosing += OnSceneClosing;
        }
        previewStart = UnityEditor.EditorApplication.timeSinceStartup;
        entranceFinished = false;
        Animate(0f);
        UnityEditor.SceneView.RepaintAll();
    }

    private bool CanPreview() => isActiveAndEnabled && gameObject.scene.IsValid() && !UnityEditor.EditorUtility.IsPersistent(this);

    private void UpdatePreview()
    {
        float elapsed = (float)(UnityEditor.EditorApplication.timeSinceStartup - previewStart);
        if (!this || !CanPreview() || elapsed >= (fruitFallTime + 2f) / entranceSpeed + .75f)
        {
            StopPreview();
            return;
        }
        Animate(elapsed);
        UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
        UnityEditor.SceneView.RepaintAll();
    }

    private void StopPreview()
    {
        if (!previewing) return;
        previewing = false;
        UnityEditor.EditorApplication.update -= UpdatePreview;
        UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        UnityEditor.AssemblyReloadEvents.beforeAssemblyReload -= StopPreview;
        UnityEditor.Selection.selectionChanged -= StopPreview;
        UnityEditor.SceneManagement.PrefabStage.prefabSaving -= OnPrefabSaving;
        UnityEditor.SceneManagement.PrefabStage.prefabStageClosing -= OnPrefabStageClosing;
        UnityEditor.SceneManagement.EditorSceneManager.sceneSaving -= OnSceneSaving;
        UnityEditor.SceneManagement.EditorSceneManager.sceneClosing -= OnSceneClosing;

        if (!this) return;
        backdropLayer.Apply();
        rayLayer.Apply();
        glowLayer.Apply();
        bearLayer.Apply();
        rewardLayer.Apply();
        foreach (Layer letter in letterLayers) letter.Apply();
        framePose.Apply();
        continuePose.Apply();
        (frame.alpha, frame.blocksRaycasts, frame.interactable) = previewFrameGroup;
        (continueGroup.alpha, continueGroup.blocksRaycasts, continueGroup.interactable) = previewContinueGroup;
        if (replayButton != null) replayButton.gameObject.SetActive(previewReplayVisible);
        if (burst != null)
        {
            DestroyImmediate(burst.gameObject);
            burst = null;
        }
        UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
        UnityEditor.SceneView.RepaintAll();
    }

    private static (float, bool, bool) CaptureGroup(CanvasGroup group) => (group.alpha, group.blocksRaycasts, group.interactable);

    private void OnDisable() => StopPreview();
    private void OnPlayModeChanged(UnityEditor.PlayModeStateChange state) => StopPreview();
    private void OnPrefabSaving(GameObject root) => StopPreview();
    private void OnPrefabStageClosing(UnityEditor.SceneManagement.PrefabStage stage) => StopPreview();
    private void OnSceneSaving(Scene scene, string path) => StopPreview();
    private void OnSceneClosing(Scene scene, bool removingScene) => StopPreview();

    [UnityEditor.CustomEditor(typeof(WinPopupPresentation))]
    private sealed class Inspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var popup = (WinPopupPresentation)target;
            using (new UnityEditor.EditorGUI.DisabledScope(popup.previewing)) DrawDefaultInspector();
            if (Application.isPlaying) return;

            using (new UnityEditor.EditorGUI.DisabledScope(!popup.CanPreview()))
            {
                if (GUILayout.Button("Preview Win Animation")) popup.PreviewEntrance();
            }
            if (popup.previewing && GUILayout.Button("Stop Preview")) popup.StopPreview();
            if (!popup.CanPreview())
                UnityEditor.EditorGUILayout.HelpBox("Open the WinPopup prefab, or enable Win Panel in the scene, to preview the animation.", UnityEditor.MessageType.Info);
        }
    }
#endif
}
