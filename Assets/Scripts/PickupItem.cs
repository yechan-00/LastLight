using UnityEngine;

public enum PickupKind
{
    Experience,
    Heart,
    Magnet,
    Lantern,
    BossChest,
    LightFragment
}

public class PickupItem : MonoBehaviour
{
    static Sprite sharedShadow;

    [SerializeField] PickupKind kind = PickupKind.Experience;
    [SerializeField] int experienceAmount = 10;
    [SerializeField] bool goldVisual;
    [SerializeField] Sprite basicExperienceSprite;
    [SerializeField] Sprite goldExperienceSprite;
    [SerializeField] float lifetime = 0f;
    [SerializeField] float lightRestoreFraction = 0.1f;
    [SerializeField] float hintOutsideRange = 1f;

    bool collected;
    bool attracting;
    SpriteRenderer spriteRenderer;
    SpriteRenderer shadow;
    SpriteRenderer hintGlow;
    Transform shadowTransform;
    Transform hintTransform;
    Vector3 restLocal;
    Color baseColor = Color.white;
    float age;
    float bobPhase;
    static Sprite sharedHintGlow;

    public PickupKind Kind => kind;
    public int ExperienceAmount => experienceAmount;
    public bool Attracting => attracting;
    public float Lifetime => lifetime;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
            baseColor = spriteRenderer.color;
        restLocal = transform.localPosition;
        bobPhase = Random.Range(0f, Mathf.PI * 2f);
        ApplyVisual();
        if (kind == PickupKind.LightFragment)
            EnsureFragmentPresentation();
    }

    void Update()
    {
        if (collected)
            return;

        if (kind == PickupKind.LightFragment)
            AnimateFragment();

        if (lifetime <= 0.01f)
            return;
        if (!GameManager.GameplayActive)
            return;

        age += Time.deltaTime;
        if (age < lifetime)
            return;

        Destroy(gameObject);
    }

    public void ConfigureExperience(int amount, int goldThreshold)
    {
        kind = PickupKind.Experience;
        experienceAmount = amount < 1 ? 1 : amount;
        goldVisual = experienceAmount >= goldThreshold;
        ApplyVisual();
    }

    public void ConfigureLightFragment(float seconds, float restoreFraction)
    {
        kind = PickupKind.LightFragment;
        lifetime = seconds > 0.01f ? seconds : 15f;
        lightRestoreFraction = restoreFraction > 0.001f ? restoreFraction : 0.1f;
        age = 0f;
        attracting = false;
        restLocal = transform.position;
        EnsureFragmentPresentation();
    }

    public void AddExperienceAmount(int amount, int goldThreshold)
    {
        if (amount <= 0 || kind != PickupKind.Experience || collected)
            return;

        experienceAmount += amount;
        goldVisual = experienceAmount >= goldThreshold;
        ApplyVisual();
    }

    public void BeginAttract()
    {
        // Light fragments are walk-to collect only (magnet / attract radius ignored).
        if (collected || kind == PickupKind.LightFragment)
            return;
        attracting = true;
    }

    public bool CanApproach()
    {
        if (collected)
            return false;

        if (kind == PickupKind.Lantern || kind == PickupKind.LightFragment)
        {
            PlayerLight light = PlayerLight.Instance;
            return light != null && light.CanRestore;
        }

        if (kind == PickupKind.Heart)
        {
            PlayerHealth health = PlayerHealth.FindPlayer();
            return health != null && health.CanHeal;
        }

        return true;
    }

    public bool TryCollect()
    {
        if (collected || !CanApproach())
            return false;

        if (!GameManager.GameplayActive)
            return false;

        collected = true;
        attracting = false;

        bool granted = Grant();
        if (!granted)
        {
            collected = false;
            return false;
        }

        PlayCollectEffect(transform.position);
        Destroy(gameObject);
        return true;
    }

    bool Grant()
    {
        switch (kind)
        {
            case PickupKind.Experience:
                if (PlayerExperience.Instance == null)
                    return false;
                return PlayerExperience.Instance.AddExperience(experienceAmount);
            case PickupKind.Heart:
                PlayerHealth health = PlayerHealth.FindPlayer();
                return health != null && health.TryHeal(1);
            case PickupKind.Magnet:
                PickupService.AttractAllExperience();
                return true;
            case PickupKind.BossChest:
                return GameManager.Instance != null && GameManager.Instance.BeginRewardChoice();
            case PickupKind.Lantern:
                PlayerLight lantern = PlayerLight.Instance;
                return lantern != null && lantern.TryRestoreDefault();
            case PickupKind.LightFragment:
                PlayerLight fragment = PlayerLight.Instance;
                return fragment != null && fragment.TryRestoreFraction(lightRestoreFraction);
            default:
                return false;
        }
    }

    void PlayCollectEffect(Vector3 position)
    {
        if (EffectSet.Instance == null)
            return;

        if (kind == PickupKind.Experience)
        {
            Color color = goldVisual ? new Color(1f, 0.82f, 0.35f, 1f) : new Color(0.45f, 0.75f, 1f, 1f);
            float scale = goldVisual ? 0.62f : 0.4f;
            float duration = goldVisual ? 0.22f : 0.16f;
            Sprite[] frames = EffectSet.Instance.HitFrames;
            if (frames == null || frames.Length == 0)
                return;
            OneShotEffect.Play(frames, position, frames.Length / duration, scale, false, null, color, 11, true);
            return;
        }

        if (kind == PickupKind.Heart)
        {
            Sprite[] frames = EffectSet.Instance.HitFrames;
            if (frames != null && frames.Length > 0)
                OneShotEffect.Play(frames, position, frames.Length / 0.2f, 0.5f, false, null, new Color(1f, 0.45f, 0.62f, 1f), 11, true);
            OneShotEffect.Label("+1", position, new Color(1f, 0.55f, 0.7f, 1f), 0.35f);
            return;
        }

        if (kind == PickupKind.Lantern)
        {
            Sprite[] aura = EffectSet.Instance.LightAuraFrames;
            if (aura != null && aura.Length > 0)
                OneShotEffect.Play(aura, position, 12f, 1.1f, false, null, new Color(1f, 0.9f, 0.55f, 1f), 12, true);
            OneShotEffect.Label("+30", position, new Color(1f, 0.86f, 0.4f, 1f), 0.4f);
            return;
        }

        if (kind == PickupKind.LightFragment)
        {
            Color tint = new Color(0.22f, 0.91f, 0.84f, 1f);
            Sprite[] aura = EffectSet.Instance.LightAuraFrames;
            if (aura != null && aura.Length > 0)
                OneShotEffect.Play(aura, position, 14f, 0.7f, false, null, tint, 12, true);
            else if (EffectSet.Instance.HitFrames != null)
                OneShotEffect.Play(EffectSet.Instance.HitFrames, position, 18f, 0.45f, false, null, tint, 11, true);

            int amount = PlayerLight.Instance != null
                ? Mathf.RoundToInt(PlayerLight.Instance.MaxEnergy * lightRestoreFraction)
                : 10;
            OneShotEffect.Label("+" + amount, position, new Color(0.72f, 1f, 0.96f, 1f), 0.35f);
            return;
        }

        if (kind == PickupKind.BossChest || EffectSet.Instance.PickupFrames == null)
            return;

        OneShotEffect.Play(EffectSet.Instance.PickupFrames, position, 18f, 0.55f, false, null);
    }

    void OnDestroy()
    {
        if (PickupService.Instance != null)
            PickupService.Instance.Unregister(this);
    }

    void ApplyVisual()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null || kind != PickupKind.Experience)
            return;

        Sprite next = goldVisual ? goldExperienceSprite : basicExperienceSprite;
        if (next != null)
            spriteRenderer.sprite = next;
        spriteRenderer.color = Color.white;
    }

    void EnsureFragmentPresentation()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            // Core #B9FFF4 / Main #38E8D5 style on existing crystal art.
            spriteRenderer.color = new Color(0.725f, 1f, 0.957f, 1f);
            baseColor = spriteRenderer.color;
            spriteRenderer.sortingLayerName = "Effects";
            spriteRenderer.sortingOrder = 4;
        }

        if (shadowTransform == null)
        {
            GameObject shadowObject = new GameObject("GroundShadow");
            shadowTransform = shadowObject.transform;
            shadowTransform.SetParent(transform, false);
            shadowTransform.localPosition = new Vector3(0f, -0.18f, 0f);
            shadowTransform.localScale = new Vector3(0.55f, 0.22f, 1f);
            shadow = shadowObject.AddComponent<SpriteRenderer>();
            shadow.sprite = SharedSoftCircle(16);
            shadow.color = new Color(0.02f, 0.04f, 0.1f, 0.3f);
            shadow.sortingLayerName = "Effects";
            shadow.sortingOrder = 3;
        }

        if (hintTransform != null)
            return;

        GameObject hintObject = new GameObject("HintGlow");
        hintTransform = hintObject.transform;
        hintTransform.SetParent(transform, false);
        hintTransform.localPosition = Vector3.zero;
        hintTransform.localScale = new Vector3(0.85f, 0.85f, 1f);
        hintGlow = hintObject.AddComponent<SpriteRenderer>();
        hintGlow.sprite = SharedSoftCircle(32);
        hintGlow.color = new Color(0.22f, 0.91f, 0.84f, 0.35f);
        hintGlow.sortingLayerName = "Effects";
        hintGlow.sortingOrder = 5;
        hintGlow.enabled = false;
    }

    void AnimateFragment()
    {
        float vision = VisionPresence.VisibilityAt(transform.position);
        float radius = VisionPresence.Radius;
        float distance = Vector2.Distance(VisionPresence.Origin, transform.position);
        float hintRange = Mathf.Max(0.1f, hintOutsideRange);
        bool inHintBand = vision <= 0.02f && distance <= radius + hintRange;
        bool playing = GameManager.GameplayActive;

        if (playing)
        {
            bobPhase += Time.deltaTime * 3.2f;
            float bob = Mathf.Sin(bobPhase) * 0.05f;
            Vector3 position = transform.position;
            position.y = restLocal.y + bob;
            transform.position = position;
        }

        float blink = 1f;
        if (lifetime > 0.01f)
        {
            float remaining = lifetime - age;
            if (remaining <= 3f)
                blink = (Mathf.Sin(Time.unscaledTime * 18f) * 0.5f + 0.5f) > 0.35f ? 1f : 0.15f;
            else if (remaining <= 6f)
                blink = (Mathf.Sin(Time.unscaledTime * 7f) * 0.5f + 0.5f) > 0.4f ? 1f : 0.35f;
        }

        if (spriteRenderer != null)
        {
            float glow = 0.85f + 0.15f * (0.5f + 0.5f * Mathf.Sin(bobPhase * 1.4f));
            Color color = baseColor;
            color.a = baseColor.a * glow * blink * vision;
            spriteRenderer.color = color;
            spriteRenderer.enabled = vision > 0.02f && color.a > 0.02f;
        }

        if (shadow != null)
        {
            Color shadowColor = new Color(0.02f, 0.04f, 0.1f, 0.3f * blink * vision);
            shadow.color = shadowColor;
            shadow.enabled = vision > 0.02f;
        }

        if (hintGlow != null)
        {
            if (inHintBand)
            {
                float edge = 1f - Mathf.Clamp01((distance - radius) / hintRange);
                float pulse = 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(bobPhase * 2.2f));
                Color hint = new Color(0.22f, 0.91f, 0.84f, 0.18f + 0.22f * edge * pulse * blink);
                hintGlow.color = hint;
                hintGlow.enabled = hint.a > 0.02f;
                hintTransform.localScale = Vector3.one * (0.7f + 0.25f * edge);
            }
            else
                hintGlow.enabled = false;
        }

        if (shadowTransform != null)
        {
            shadowTransform.position = new Vector3(transform.position.x, transform.position.y - 0.18f, 0f);
            shadowTransform.rotation = Quaternion.identity;
        }
    }

    static Sprite SharedSoftCircle(int size)
    {
        if (size <= 16)
        {
            if (sharedShadow != null)
                return sharedShadow;
            sharedShadow = BuildSoftCircle(16);
            return sharedShadow;
        }

        if (sharedHintGlow != null)
            return sharedHintGlow;
        sharedHintGlow = BuildSoftCircle(size);
        return sharedHintGlow;
    }

    static Sprite BuildSoftCircle(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[size * size];
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x - center.x) / (size * 0.48f);
                float ny = (y - center.y) / (size * 0.48f);
                float d = nx * nx + ny * ny;
                float alpha = Mathf.Clamp01(1f - d);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha * alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
