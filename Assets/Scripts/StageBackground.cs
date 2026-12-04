using UnityEngine;
using UnityEngine.UI;

public class StageBackground : MonoBehaviour
{
    [SerializeField] Sprite[] stageSprites;
    [SerializeField] float arenaWidth = 60f;
    [SerializeField] float arenaHeight = 40f;
    [SerializeField] float stageDuration = 60f;
    [SerializeField] float fadeSeconds = 0.28f;
    [SerializeField] float fadeMaxAlpha = 0.22f;

    SpriteRenderer backdrop;
    Image veil;
    StageEnvironment environment;
    int stageIndex;
    bool fading;
    int fadeTarget;
    float fadeTime;
    bool fadeOut = true;

    public int StageNumber => stageIndex + 1;

    public void SetStageImmediate(int index)
    {
        fading = false;
        SetVeil(0f);
        ShowStage(index);
    }

    public void TransitionTo(int index)
    {
        if (index == stageIndex || fading)
            return;
        BeginFade(index);
    }
    public bool IsFading => fading;

    void Awake()
    {
        backdrop = GetComponent<SpriteRenderer>();
        environment = GetComponent<StageEnvironment>();
        if (environment == null)
            environment = GetComponentInParent<StageEnvironment>();
        if (environment == null)
        {
            Transform arena = transform.parent != null ? transform.parent : transform;
            environment = arena.GetComponent<StageEnvironment>();
            if (environment == null)
                environment = arena.gameObject.AddComponent<StageEnvironment>();
        }

        ShowStage(0);
    }

    void OnDestroy()
    {
        if (veil != null)
            Destroy(veil.canvas.gameObject);
    }

    void Update()
    {
        if (GameManager.Instance == null)
            return;

        TickFade();

        GameState state = GameManager.Instance.State;
        if (state == GameState.Ready)
        {
            if (stageIndex != 0 || fading)
            {
                fading = false;
                SetVeil(0f);
                ShowStage(0);
            }
            return;
        }

        if (state != GameState.Playing && state != GameState.Paused && state != GameState.LevelUp)
            return;

        if (StageManager.Instance != null)
            return;

        int next = stageDuration <= 0.01f
            ? 0
            : Mathf.Clamp(Mathf.FloorToInt(GameManager.Instance.SurvivalTime / stageDuration), 0, LastIndex);
        if (next < stageIndex)
            ShowStage(next);
        else if (next != stageIndex && !fading)
            BeginFade(next);
    }

    void BeginFade(int index)
    {
        EnsureVeil();
        fading = true;
        fadeOut = true;
        fadeTime = 0f;
        fadeTarget = Mathf.Clamp(index, 0, LastIndex);
    }

    void TickFade()
    {
        if (!fading || veil == null)
            return;

        float duration = fadeSeconds <= 0.01f ? 0.01f : fadeSeconds;
        fadeTime += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(fadeTime / duration);
        SetVeil(fadeOut ? t : 1f - t);
        if (t < 1f)
            return;

        if (fadeOut)
        {
            ShowStage(fadeTarget);
            fadeOut = false;
            fadeTime = 0f;
            return;
        }

        fading = false;
        SetVeil(0f);
    }

    void ShowStage(int index)
    {
        stageIndex = Mathf.Clamp(index, 0, LastIndex);
        if (backdrop == null)
            backdrop = GetComponent<SpriteRenderer>();
        if (backdrop == null || stageSprites == null || stageIndex >= stageSprites.Length || stageSprites[stageIndex] == null)
            return;

        backdrop.sprite = stageSprites[stageIndex];
        backdrop.color = Color.white;
        Vector2 size = backdrop.sprite.bounds.size;
        transform.localScale = new Vector3(
            arenaWidth / Mathf.Max(0.01f, size.x),
            arenaHeight / Mathf.Max(0.01f, size.y),
            1f);

        if (environment == null)
            environment = GetComponentInParent<StageEnvironment>();
        if (environment != null)
            environment.ApplyStage(stageIndex);
    }

    void EnsureVeil()
    {
        if (veil != null)
            return;

        GameObject canvasObject = new GameObject("StageFade");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        canvasObject.AddComponent<CanvasScaler>();

        GameObject imageObject = new GameObject("Veil");
        imageObject.transform.SetParent(canvasObject.transform, false);
        veil = imageObject.AddComponent<Image>();
        veil.color = new Color(0f, 0f, 0f, 0f);
        veil.raycastTarget = false;
        RectTransform rect = veil.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    void SetVeil(float alpha)
    {
        if (veil == null)
            return;

        Color color = veil.color;
        float ceiling = fadeMaxAlpha <= 0f ? 0.22f : fadeMaxAlpha;
        color.a = Mathf.Clamp01(alpha) * ceiling;
        veil.color = color;
    }

    int LastIndex => stageSprites == null || stageSprites.Length == 0 ? 0 : stageSprites.Length - 1;
}
