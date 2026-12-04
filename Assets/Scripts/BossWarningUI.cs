using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BossWarningUI : MonoBehaviour
{
    public static BossWarningUI Instance { get; private set; }

    Canvas canvas;
    Image[] edges;
    TMP_Text headline;
    TMP_Text detail;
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

    public void Show(string title, string message)
    {
        Ensure();
        canvas.gameObject.SetActive(true);
        if (headline != null)
            headline.text = title;
        if (detail != null)
            detail.text = message;
        SetEdge(0.9f);
        if (headline != null)
            headline.alpha = 0f;
        if (detail != null)
            detail.alpha = 0f;
    }

    public void SetMoment(float seconds)
    {
        Ensure();
        SetEdge(seconds < 3.2f ? 0.9f : 0.25f);
        if (headline != null)
            headline.alpha = seconds >= 0.5f ? 1f : 0f;
        if (detail != null)
            detail.alpha = seconds >= 1f ? 1f : 0f;
    }

    public void Hide()
    {
        if (canvas != null)
            canvas.gameObject.SetActive(false);
    }

    void SetEdge(float alpha)
    {
        if (edges == null)
            return;

        for (int i = 0; i < edges.Length; i++)
        {
            if (edges[i] == null)
                continue;
            Color color = edges[i].color;
            color.a = alpha;
            edges[i].color = color;
        }
    }

    void Ensure()
    {
        if (built)
            return;

        built = true;
        GameObject root = new GameObject("BossWarning");
        root.transform.SetParent(transform, false);
        canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        edges = new Image[4];
        edges[0] = Edge(root.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(0f, 36f));
        edges[1] = Edge(root.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(0f, 36f));
        edges[2] = Edge(root.transform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(36f, 0f));
        edges[3] = Edge(root.transform, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-18f, 0f), new Vector2(36f, 0f));

        headline = Label(root.transform, 54f, new Vector2(0f, 80f));
        detail = Label(root.transform, 36f, new Vector2(0f, 10f));
        root.SetActive(false);
    }

    Image Edge(Transform parent, Vector2 min, Vector2 max, Vector2 pivot, Vector2 anchored, Vector2 size)
    {
        GameObject edge = new GameObject("Edge");
        edge.transform.SetParent(parent, false);
        Image image = edge.AddComponent<Image>();
        image.color = new Color(0.75f, 0.08f, 0.08f, 0.9f);
        image.raycastTarget = false;
        RectTransform rect = image.rectTransform;
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.pivot = pivot;
        rect.anchoredPosition = anchored;
        rect.sizeDelta = size;
        return image;
    }

    TMP_Text Label(Transform parent, float size, Vector2 anchored)
    {
        GameObject textObject = new GameObject(size > 40f ? "Headline" : "Detail");
        textObject.transform.SetParent(parent, false);
        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.font = Font();
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(1f, 0.82f, 0.82f, 1f);
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchored;
        rect.sizeDelta = new Vector2(1400f, 80f);
        return text;
    }

    static TMP_FontAsset Font()
    {
        if (EffectSet.WorldFont != null)
            return EffectSet.WorldFont;
        return TMP_Settings.defaultFontAsset;
    }
}
