using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BossHealthBar : MonoBehaviour
{
    public static BossHealthBar Instance { get; private set; }

    Canvas canvas;
    Image fill;
    TMP_Text nameLabel;
    TMP_Text valueLabel;
    TMP_Text phaseLabel;
    bool built;

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void Show(string bossName, Color color)
    {
        Ensure();
        canvas.gameObject.SetActive(true);
        if (nameLabel != null)
            nameLabel.text = bossName;
        if (fill != null)
            fill.color = color;
        Set(1, 1, false);
    }

    public void Set(int current, int max, bool phase2)
    {
        Ensure();
        if (canvas != null && !canvas.gameObject.activeSelf)
            canvas.gameObject.SetActive(true);
        float ratio = max <= 0 ? 0f : Mathf.Clamp01(current / (float)max);
        if (fill != null)
            fill.rectTransform.anchorMax = new Vector2(ratio, 1f);
        if (valueLabel != null)
            valueLabel.text = Mathf.Max(0, current) + " / " + Mathf.Max(1, max);
        if (phaseLabel != null)
            phaseLabel.text = phase2 ? "2페이즈" : "1페이즈";
    }

    public void Hide()
    {
        if (canvas != null)
            canvas.gameObject.SetActive(false);
    }

    void Ensure()
    {
        if (built)
            return;

        built = true;
        GameObject root = new GameObject("BossHealthBar");
        root.transform.SetParent(transform, false);
        canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30;
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        GameObject panel = new GameObject("Panel");
        panel.transform.SetParent(root.transform, false);
        Image background = panel.AddComponent<Image>();
        background.color = new Color(0.08f, 0.09f, 0.12f, 0.92f);
        background.raycastTarget = false;
        RectTransform panelRect = background.rectTransform;
        panelRect.anchorMin = new Vector2(0.5f, 1f);
        panelRect.anchorMax = new Vector2(0.5f, 1f);
        panelRect.pivot = new Vector2(0.5f, 1f);
        panelRect.anchoredPosition = new Vector2(0f, -148f);
        panelRect.sizeDelta = new Vector2(560f, 64f);

        GameObject fillObject = new GameObject("Fill");
        fillObject.transform.SetParent(panel.transform, false);
        fill = fillObject.AddComponent<Image>();
        fill.color = new Color(0.8f, 0.16f, 0.16f, 1f);
        fill.raycastTarget = false;
        RectTransform fillRect = fill.rectTransform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(8f, 8f);
        fillRect.offsetMax = new Vector2(-8f, -28f);

        nameLabel = Text(panel.transform, 20f, new Vector2(0f, -4f), new Vector2(540f, 24f), TextAlignmentOptions.Left);
        nameLabel.rectTransform.anchorMin = new Vector2(0f, 1f);
        nameLabel.rectTransform.anchorMax = new Vector2(0f, 1f);
        nameLabel.rectTransform.pivot = new Vector2(0f, 1f);
        nameLabel.rectTransform.anchoredPosition = new Vector2(12f, -2f);
        valueLabel = Text(panel.transform, 16f, new Vector2(0f, -30f), new Vector2(180f, 22f), TextAlignmentOptions.Right);
        valueLabel.rectTransform.anchorMin = new Vector2(1f, 1f);
        valueLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
        valueLabel.rectTransform.pivot = new Vector2(1f, 1f);
        valueLabel.rectTransform.anchoredPosition = new Vector2(-12f, -4f);
        phaseLabel = Text(panel.transform, 14f, new Vector2(0f, -30f), new Vector2(120f, 20f), TextAlignmentOptions.Left);
        phaseLabel.rectTransform.anchorMin = new Vector2(0f, 0f);
        phaseLabel.rectTransform.anchorMax = new Vector2(0f, 0f);
        phaseLabel.rectTransform.pivot = new Vector2(0f, 0f);
        phaseLabel.rectTransform.anchoredPosition = new Vector2(12f, 4f);
        root.SetActive(false);
    }

    TMP_Text Text(Transform parent, float size, Vector2 anchored, Vector2 box, TextAlignmentOptions alignment)
    {
        GameObject textObject = new GameObject("Label");
        textObject.transform.SetParent(parent, false);
        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.font = EffectSet.WorldFont != null ? EffectSet.WorldFont : TMP_Settings.defaultFontAsset;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform rect = text.rectTransform;
        rect.sizeDelta = box;
        rect.anchoredPosition = anchored;
        return text;
    }
}
