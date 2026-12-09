using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class WaterRiseUI : MonoBehaviour
{
    [Header("Material")]
    [SerializeField] private Material waveMaterial;

    [Header("Water rise")]
    [SerializeField, Min(0.1f)] private float duration = 2f;
    [SerializeField, Range(0f, 1f)] private float startFill = 0f;
    [SerializeField, Range(0f, 1f)] private float endFill = 1f;

    [Header("Waves")]
    [SerializeField, Range(0f, 0.025f)] private float waveHeight = 0.006f;
    [SerializeField, Range(0f, 5f)] private float waveSpeed = 1.2f;
    [SerializeField, Range(0.3f, 4f)] private float waveCount = 1.5f;

    [Header("Water area in the PNG")]
    [Tooltip("Full water height, measured from the bottom of the entire PNG. Calibrated for orangejuice.png.")]
    [SerializeField, Range(0.05f, 1f)] private float fullLevel = 0.68f;
    [SerializeField, Range(0f, 0.2f)] private float bottomLevel = 0.015f;

    private Image liquidImage;
    private Material runtimeMaterial;
    private Material originalMaterial;
    private float elapsed;

    private static readonly int FillId = Shader.PropertyToID("_Fill");
    private static readonly int HeightId = Shader.PropertyToID("_WaveHeight");
    private static readonly int SpeedId = Shader.PropertyToID("_WaveSpeed");
    private static readonly int CountId = Shader.PropertyToID("_WaveCount");
    private static readonly int TimeId = Shader.PropertyToID("_WaveTime");
    private static readonly int TopId = Shader.PropertyToID("_FullLevel");
    private static readonly int BottomId = Shader.PropertyToID("_BottomLevel");
    private static readonly int UvId = Shader.PropertyToID("_UVRect");

    private void Awake()
    {
        liquidImage = GetComponent<Image>();

        if (waveMaterial == null || !waveMaterial.HasProperty(HeightId))
        {
            Debug.LogError("WaterRiseUI: gan material dung shader UI/JuiceWaterWave vao Wave Material.", this);
            enabled = false;
            return;
        }

        originalMaterial = liquidImage.material;
        runtimeMaterial = new Material(waveMaterial);
        liquidImage.type = Image.Type.Simple;
        liquidImage.useSpriteMesh = false;
        liquidImage.material = runtimeMaterial;
        elapsed = 0f;
        RefreshMaterial();
    }

    private void OnEnable()
    {
        elapsed = 0f;
        if (runtimeMaterial != null) RefreshMaterial();
    }

    private void Update()
    {
        elapsed += Time.unscaledDeltaTime;
        RefreshMaterial();
    }

    private void RefreshMaterial()
    {
        ApplyParameters(runtimeMaterial);

        // A parent UI Mask can use a stencil copy of our material.
        Material rendered = liquidImage.materialForRendering;
        if (rendered != null && rendered != runtimeMaterial)
            ApplyParameters(rendered);
    }

    private void ApplyParameters(Material material)
    {
        float progress = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, duration));
        material.SetFloat(FillId, Mathf.Lerp(startFill, endFill, progress));
        material.SetFloat(HeightId, waveHeight);
        material.SetFloat(SpeedId, waveSpeed);
        material.SetFloat(CountId, waveCount);
        material.SetFloat(TimeId, elapsed);
        material.SetFloat(BottomId, Mathf.Min(bottomLevel, fullLevel - 0.001f));
        material.SetFloat(TopId, fullLevel);
        material.SetVector(UvId, liquidImage.sprite != null
            ? DataUtility.GetOuterUV(liquidImage.sprite)
            : new Vector4(0f, 0f, 1f, 1f));
    }

    private void OnDestroy()
    {
        if (runtimeMaterial == null) return;
        if (liquidImage != null) liquidImage.material = originalMaterial;
        Destroy(runtimeMaterial);
    }
}
