using UnityEngine;

public class BottomMenu : MonoBehaviour
{
    [SerializeField] private RectTransform[] visuals;
    [SerializeField] private GameObject[] selectedFrames;

    [SerializeField] private float liftHeight = 10f;
    [SerializeField] private float selectedScale = 1.2f;
    [SerializeField] private int defaultTab = 0;
    [SerializeField] private Vector2 selectedBackgroundScale =
    new Vector2(1.05f, 1.15f);

    private Vector3[] originalBackgroundScales;
    private RectTransform[] icons;
    private Vector2[] originalPositions;
    private Vector3[] originalScales;
    private bool ready;

    private void Awake()
    {
        if (visuals == null || selectedFrames == null ||
            visuals.Length == 0 ||
            visuals.Length != selectedFrames.Length)
        {
            Debug.LogError(
                "Visuals và Selected Frames phải có cùng số phần tử.",
                this);
            return;
        }

        icons = new RectTransform[visuals.Length];
        originalPositions = new Vector2[visuals.Length];
        originalScales = new Vector3[visuals.Length];
        originalBackgroundScales = new Vector3[visuals.Length];

        for (int i = 0; i < visuals.Length; i++)
        {
            if (visuals[i] == null || selectedFrames[i] == null)
            {
                Debug.LogError("Chưa gán đủ các ô menu.", this);
                return;
            }
            originalBackgroundScales[i] =
            selectedFrames[i].transform.localScale;
            icons[i] = visuals[i].Find("Icon") as RectTransform;

            if (icons[i] == null)
            {
                Debug.LogError(
                    "Mỗi Visual cần có đối tượng con tên Icon.",
                    visuals[i]);
                return;
            }

            originalPositions[i] = icons[i].anchoredPosition;
            originalScales[i] = icons[i].localScale;
        }

        ready = true;
    }

    private void Start()
    {
        SelectTab(defaultTab);
    }

    public void SelectTab(int index)
    {
        if (!ready || index < 0 || index >= visuals.Length)
            return;

        for (int i = 0; i < visuals.Length; i++)
        {
            bool selected = i == index;

            // Chỉ hiện nền be của ô được chọn.
            selectedFrames[i].SetActive(selected);
            Vector3 backgroundScale = originalBackgroundScales[i];

            if (selected)
{
                backgroundScale.x *= selectedBackgroundScale.x;
                backgroundScale.y *= selectedBackgroundScale.y;
}

            selectedFrames[i].transform.localScale = backgroundScale;

            // Chỉ nâng và phóng to icon.
            icons[i].anchoredPosition =
                originalPositions[i] +
                Vector2.up * (selected ? liftHeight : 0f);

            icons[i].localScale =
                originalScales[i] *
                (selected ? selectedScale : 1f);
        }
    }
}