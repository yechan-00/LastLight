using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StageTransitionUI : MonoBehaviour
{
    public static StageTransitionUI Instance { get; private set; }

    const float FadeIn = 0.25f;
    const float Hold = 1.3f;
    const float FadeOut = 0.4f;
    const float BannerWidth = 380f;
    const float BannerHeight = 78f;
    const float TopMargin = 168f;

    Canvas canvas;
    CanvasGroup group;
    Image background;
    TMP_Text title;
    TMP_Text subtitle;
    float elapsed = -1f;
    float duration;

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        if (elapsed < 0f || group == null)
            return;

        elapsed += Time.unscaledDeltaTime;
        group.alpha = AlphaAt(elapsed);
        if (elapsed >= duration)
            Hide();
    }

    public void Show(string headline, string message)
    {
        Ensure();
        canvas.gameObject.SetActive(true);
        if (title != null)
            title.text = headline;
        if (subtitle != null)
            subtitle.text = message;
        elapsed = 0f;
        duration = FadeIn + Hold + FadeOut;
        group.alpha = 0f;
    }

    public void Hide()
    {
        elapsed = -1f;
        if (group != null)
            group.alpha = 0f;
        if (canvas != null)
            canvas.gameObject.SetActive(false);
    }

    float AlphaAt(float time)
    {
        if (time <= FadeIn)
            return Mathf.Clamp01(time / Mathf.Max(0.01f, FadeIn));
        if (time <= FadeIn + Hold)
            return 1f;
        float outT = (time - FadeIn - Hold) / Mathf.Max(0.01f, FadeOut);
        return 1f - Mathf.Clamp01(outT);
    }

    void Ensure()
    {
        if (canvas != null)
            return;

        GameObject root = new GameObject("StageBanner");
        root.transform.SetParent(transform, false);
        canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 45;
        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        group = root.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        group.ignoreParentGroups = true;

        GameObject panel = new GameObject("Panel");
        panel.transform.SetParent(root.transform, false);
        background = panel.AddComponent<Image>();
        background.color = new Color(0.05f, 0.08f, 0.14f, 0.3f);
        background.raycastTarget = false;
        Outline outline = panel.AddComponent<Outline>();
        outline.effectColor = new Color(0.35f, 0.9f, 1f, 0.5f);
        outline.effectDistance = new Vector2(1.2f, -1.2f);
        outline.useGraphicAlpha = true;
        RectTransform panelRect = background.rectTransform;
        panelRect.anchorMin = new Vector2(0.5f, 1f);
        panelRect.anchorMax = new Vector2(0.5f, 1f);
        panelRect.pivot = new Vector2(0.5f, 1f);
        panelRect.sizeDelta = new Vector2(BannerWidth, BannerHeight);
        panelRect.anchoredPosition = new Vector2(0f, -TopMargin);

        title = Line(panel.transform, 15f, 16f);
        subtitle = Line(panel.transform, 21f, -12f);
        root.SetActive(false);
    }

    TMP_Text Line(Transform parent, float size, float y)
    {
        GameObject textObject = new GameObject("Line");
        textObject.transform.SetParent(parent, false);
        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.font = EffectSet.WorldFont != null ? EffectSet.WorldFont : TMP_Settings.defaultFontAsset;
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(BannerWidth - 24f, 34f);
        rect.anchoredPosition = new Vector2(0f, y);
        return text;
    }
}
