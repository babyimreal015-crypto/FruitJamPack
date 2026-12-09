using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshProUGUI))]
public class LoadingDotsUI : MonoBehaviour
{
    [SerializeField] private string loadingText = "Loading";
    [SerializeField, Min(0.05f)] private float interval = 0.35f;

    private TMP_Text label;
    private float timer;
    private int dots;

    private void Awake()
    {
        label = GetComponent<TMP_Text>();
        label.richText = true;
    }

    private void OnEnable()
    {
        timer = 0f;
        dots = 0;
        RefreshText();
    }

    private void Update()
    {
        timer += Time.unscaledDeltaTime;
        float step = Mathf.Max(0.05f, interval);
        if (timer < step) return;

        int passedSteps = Mathf.FloorToInt(timer / step);
        timer -= passedSteps * step;
        dots = (dots + passedSteps % 4) % 4;
        RefreshText();
    }

    private void RefreshText()
    {
        // Invisible dots keep the total text width constant when centered.
        string visible = new string('.', dots);
        string hidden = new string('.', 3 - dots);
        label.text = loadingText + visible
            + "<color=#00000000>" + hidden + "</color>";
    }
}
