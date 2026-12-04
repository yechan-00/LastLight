using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class PlayerLight : MonoBehaviour
{
    public static PlayerLight Instance { get; private set; }

    [SerializeField] float maxEnergy = 100f;
    [SerializeField] float drainPerSecond = 1f;
    [SerializeField] float minimumRadius = 2.2f;
    [SerializeField] float baseRadius = 7f;
    [SerializeField] float maximumRadius = 9f;
    [SerializeField] float restoreAmount = 30f;
    [SerializeField] float radiusSmoothTime = 0.28f;
    [SerializeField] float innerRadiusRatio = 0.38f;
    [SerializeField] float pointIntensity = 1.55f;
    [SerializeField] float falloffIntensity = 0.58f;
    [SerializeField] Color pointColor = new Color(0.78f, 0.96f, 0.98f, 1f);

    Light2D visionLight;
    float energy;
    float shownRadius;
    float radiusVelocity;
    int visionRank;
    int publishedEnergy = int.MinValue;
    bool uiVisionSuppressed;

    public float MaxEnergy => maxEnergy;
    public float CurrentEnergy => energy;
    public int DisplayedEnergy => Mathf.RoundToInt(Mathf.Clamp(energy, 0f, maxEnergy));
    public float VisionRadius => shownRadius;
    public float TargetVisionRadius => TargetRadius();
    public int VisionRank => visionRank;
    public bool CanRestore => energy < maxEnergy - 0.01f;
    public float EnergyRatio => maxEnergy <= 0f ? 0f : Mathf.Clamp01(energy / maxEnergy);

    public event Action<int, int> LightChanged;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        if (maxEnergy < 1f)
            maxEnergy = 1f;
        energy = maxEnergy;
        EnsureLight();
        SnapRadius();
        Publish(true);
        if (GameManager.Instance != null)
            GameManager.Instance.StateChanged += OnGameStateChanged;
    }

    void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.StateChanged -= OnGameStateChanged;
            GameManager.Instance.StateChanged += OnGameStateChanged;
            OnGameStateChanged(GameManager.Instance.State);
        }
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.StateChanged -= OnGameStateChanged;
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        bool playing = GameManager.GameplayActive && Time.timeScale > 0f;
        if (playing)
        {
            energy -= Mathf.Max(0f, drainPerSecond) * Time.deltaTime;
            if (energy < 0f)
                energy = 0f;
        }

        // Radius ease only during gameplay so pause/level-up freeze the cone.
        if (playing)
        {
            float smooth = Mathf.Max(0.05f, radiusSmoothTime);
            shownRadius = Mathf.SmoothDamp(shownRadius, TargetRadius(), ref radiusVelocity, smooth, 40f, Time.deltaTime);
            ApplyRadius(shownRadius);
        }

        Publish(false);
        ApplyVisualIntensity();
    }

    public void RestoreFull()
    {
        energy = maxEnergy;
        SnapRadius();
        Publish(true);
    }

    public void SetVisionRank(int rank)
    {
        visionRank = rank < 0 ? 0 : rank;
    }

    public void SetUiVisionSuppressed(bool suppressed)
    {
        uiVisionSuppressed = suppressed;
        ApplyVisualIntensity();
    }

    void OnGameStateChanged(GameState state)
    {
        // Keep energy/radius; only mute the drawn Light2D so Overlay UI stays readable.
        bool suppress = state == GameState.LevelUp || state == GameState.Paused
            || state == GameState.Ready || state == GameState.Victory || state == GameState.Defeat;
        SetUiVisionSuppressed(suppress);
    }

    public bool TryRestore(float amount)
    {
        if (!CanRestore || amount <= 0f)
            return false;

        energy = Mathf.Min(maxEnergy, energy + amount);
        Publish(true);
        return true;
    }

    public bool TryRestoreDefault()
    {
        return TryRestore(restoreAmount);
    }

    public bool TryRestoreFraction(float fraction)
    {
        if (fraction <= 0f)
            return false;
        return TryRestore(maxEnergy * fraction);
    }

    public float FullRadiusForRank(int rank)
    {
        int clamped = rank < 0 ? 0 : rank;
        float scaled = baseRadius * Mathf.Pow(1.1f, clamped);
        return Mathf.Min(maximumRadius, scaled);
    }

    public float FullRadius => FullRadiusForRank(visionRank);

    float TargetRadius()
    {
        return Mathf.Lerp(minimumRadius, FullRadius, EnergyRatio);
    }

    void SnapRadius()
    {
        shownRadius = TargetRadius();
        radiusVelocity = 0f;
        ApplyRadius(shownRadius);
    }

    void Publish(bool force)
    {
        int shown = DisplayedEnergy;
        if (!force && shown == publishedEnergy)
            return;

        publishedEnergy = shown;
        LightChanged?.Invoke(shown, Mathf.RoundToInt(maxEnergy));
    }

    void EnsureLight()
    {
        Transform holder = transform.Find("VisionLight");
        if (holder == null)
        {
            GameObject child = new GameObject("VisionLight");
            child.transform.SetParent(transform, false);
            holder = child.transform;
        }

        visionLight = holder.GetComponent<Light2D>();
        if (visionLight == null)
            visionLight = holder.gameObject.AddComponent<Light2D>();

        visionLight.lightType = Light2D.LightType.Point;
        visionLight.blendStyleIndex = 0;
        visionLight.color = pointColor;
        visionLight.falloffIntensity = Mathf.Clamp01(falloffIntensity);
        visionLight.shadowsEnabled = false;
        visionLight.volumetricEnabled = false;
        visionLight.pointLightInnerAngle = 360f;
        visionLight.pointLightOuterAngle = 360f;
        ApplyVisualIntensity();
        CopySortingLayers();
    }

    void ApplyVisualIntensity()
    {
        if (visionLight == null)
            return;

        visionLight.intensity = uiVisionSuppressed ? 0f : Mathf.Max(0.01f, pointIntensity);
        visionLight.enabled = !uiVisionSuppressed;
    }

    void CopySortingLayers()
    {
        if (visionLight == null)
            return;

        Light2D[] lights = FindObjectsByType<Light2D>(FindObjectsInactive.Exclude);
        for (int i = 0; i < lights.Length; i++)
        {
            Light2D candidate = lights[i];
            if (candidate == null || candidate == visionLight || candidate.lightType != Light2D.LightType.Global)
                continue;

            int[] layers = candidate.targetSortingLayers;
            if (layers != null && layers.Length > 0)
                visionLight.targetSortingLayers = layers;
            visionLight.blendStyleIndex = candidate.blendStyleIndex;
            return;
        }
    }

    void ApplyRadius(float radius)
    {
        if (visionLight == null)
            return;

        float outer = Mathf.Max(0.2f, radius);
        float inner = outer * Mathf.Clamp(innerRadiusRatio, 0.05f, 0.9f);
        if (inner > outer)
            inner = outer;
        visionLight.pointLightOuterRadius = outer;
        visionLight.pointLightInnerRadius = inner;
    }
}
