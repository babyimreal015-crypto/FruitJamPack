using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Sprites;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class PaperLabelUnroll : MonoBehaviour
{
    [SerializeField] private Material rollMaterial = null;

    [Header("Animation")]
    [SerializeField] private bool autoPlay = true;
    [SerializeField, Min(0.1f)] private float duration = 1.2f;
    [SerializeField, Min(0f)] private float delay = 0f;
    [SerializeField, Range(0f, 1f)] private float progress = 0f;

    [Header("Rolled paper")]
    [SerializeField, Range(0.05f, 0.45f)] private float rollWidth = 0.22f;
    [SerializeField, Range(0f, 1f)] private float shadowStrength = 0.25f;
    [SerializeField] private Color paperBackColor = new Color(1f, 0.95f, 0.82f, 1f);

    [Header("Label area inside the PNG")]
    [Tooltip("Left, Bottom, Right, Top. Defaults match labelorange.png (1586 x 992), including its transparent padding.")]
    [SerializeField] private Vector4 labelArea = new Vector4(0.098f, 0.21f, 0.903f, 0.79f);

    [Header("When label finishes")]
    [SerializeField] private UnityEvent onFinished = new UnityEvent();

    private Image label;
    private Material runtimeMaterial;
    private Material originalMaterial;
    private float elapsed;
    private bool finishedRaised;

    private static readonly int ProgressId = Shader.PropertyToID("_Progress");
    private static readonly int WidthId = Shader.PropertyToID("_RollWidth");
    private static readonly int ShadowId = Shader.PropertyToID("_ShadowStrength");
    private static readonly int BackId = Shader.PropertyToID("_PaperBackColor");
    private static readonly int AreaId = Shader.PropertyToID("_ContentRect");
    private static readonly int UvId = Shader.PropertyToID("_UVRect");

    private void Awake()
    {
        label = GetComponent<Image>();
        if (rollMaterial == null || !rollMaterial.HasProperty(WidthId))
        {
            Debug.LogError("PaperLabelUnroll: gan material dung shader UI/PaperLabelRoll vao Roll Material.", this);
            enabled = false;
            return;
        }

        originalMaterial = label.material;
        runtimeMaterial = new Material(rollMaterial);
        label.type = Image.Type.Simple;
        label.useSpriteMesh = false;
        label.material = runtimeMaterial;
        if (autoPlay) progress = 0f;
        RefreshMaterial();
    }

    private void OnEnable()
    {
        elapsed = 0f;
        finishedRaised = false;
        if (autoPlay) progress = 0f;
        if (runtimeMaterial != null) RefreshMaterial();
    }

    private void Update()
    {
        if (autoPlay)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01((elapsed - delay) / Mathf.Max(0.1f, duration));
            progress = Mathf.SmoothStep(0f, 1f, t);
        }
        RefreshMaterial();
        if (autoPlay && !finishedRaised && progress >= 1f)
        {
            finishedRaised = true;
            onFinished.Invoke();
        }
    }

    public void Replay()
    {
        elapsed = 0f;
        finishedRaised = false;
        progress = 0f;
        autoPlay = true;
        if (runtimeMaterial != null) RefreshMaterial();
    }

    private void RefreshMaterial()
    {
        // Hide the rolled label during the delay; keep this script running.
        label.enabled = !autoPlay || elapsed >= delay;

        ApplyParameters(runtimeMaterial);
        Material rendered = label.materialForRendering;
        if (rendered != null && rendered != runtimeMaterial)
            ApplyParameters(rendered);
    }

    private void ApplyParameters(Material material)
    {
        material.SetFloat(ProgressId, Mathf.Clamp01(progress));
        material.SetFloat(WidthId, rollWidth);
        material.SetFloat(ShadowId, shadowStrength);
        material.SetColor(BackId, paperBackColor);
        material.SetVector(AreaId, labelArea);
        material.SetVector(UvId, label.sprite != null
            ? DataUtility.GetOuterUV(label.sprite)
            : new Vector4(0f, 0f, 1f, 1f));
    }

    private void OnDestroy()
    {
        if (runtimeMaterial == null) return;
        if (label != null) label.material = originalMaterial;
        Destroy(runtimeMaterial);
    }
}
