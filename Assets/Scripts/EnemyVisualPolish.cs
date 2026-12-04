using UnityEngine;

public enum EnemyVisualKind
{
    Normal,
    Fast,
    Tank,
    Ranged
}

/// <summary>
/// Visual-only 2.5D polish for normal enemies. Does not alter AI, HP, or colliders.
/// Bosses must not receive this component.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(-100)]
public class EnemyVisualPolish : MonoBehaviour
{
    static Sprite sharedShadowSprite;
    static Sprite sharedShardSprite;

    [SerializeField] EnemyVisualKind kind = EnemyVisualKind.Normal;
    [SerializeField] Transform visual;
    [SerializeField] SpriteRenderer spriteRenderer;
    [SerializeField] Vector2 shadowOffset = new Vector2(0f, -0.34f);
    [SerializeField] Vector2 shadowScale = new Vector2(1.05f, 0.38f);
    [SerializeField] float shadowAlpha = 0.36f;
    [SerializeField] float bobAmount = 0.018f;
    [SerializeField] float bobSpeed = 9f;
    [SerializeField] float leanDegrees = 0f;
    [SerializeField] bool useAfterimages;
    [SerializeField] float afterimageInterval = 0.1f;
    [SerializeField] float afterimageLife = 0.16f;
    [SerializeField] Color afterimageTint = new Color(0.45f, 0.85f, 0.9f, 0.35f);
    [SerializeField] float hitFlashSeconds = 0.1f;
    [SerializeField] float hitSquash = 0f;
    [SerializeField] float attackLunge = 0.03f;
    [SerializeField] float rangedRecoil = 0.04f;
    [SerializeField] int deathShardCount = 4;

    Rigidbody2D body;
    EnemyHealth health;
    SpriteRenderer shadow;
    Transform shadowTransform;
    Vector3 visualRest = Vector3.zero;
    Vector3 visualScaleRest = Vector3.one;
    Color baseColor = Color.white;
    float bobPhase;
    float hitUntil;
    float pulseUntil;
    float pulseStrength;
    Vector2 pulseOffset;
    float nextAfterimageTime;
    bool flashOwned;
    Color colorBeforeFlash = Color.white;

    public EnemyVisualKind Kind => kind;
    public Transform Visual => visual;
    public SpriteRenderer BodySprite => spriteRenderer;

    public static void ApplyPreset(EnemyVisualPolish polish, EnemyVisualKind visualKind)
    {
        if (polish == null)
            return;

        polish.kind = visualKind;
        switch (visualKind)
        {
            case EnemyVisualKind.Fast:
                polish.shadowOffset = new Vector2(0f, -0.3f);
                polish.shadowScale = new Vector2(0.85f, 0.3f);
                polish.shadowAlpha = 0.32f;
                polish.bobAmount = 0.012f;
                polish.bobSpeed = 12f;
                polish.leanDegrees = 7f;
                polish.useAfterimages = true;
                polish.afterimageInterval = 0.1f;
                polish.afterimageLife = 0.15f;
                polish.afterimageTint = new Color(0.55f, 0.75f, 1f, 0.32f);
                polish.hitFlashSeconds = 0.08f;
                polish.hitSquash = 0f;
                polish.attackLunge = 0.02f;
                polish.rangedRecoil = 0f;
                polish.deathShardCount = 3;
                break;
            case EnemyVisualKind.Tank:
                polish.shadowOffset = new Vector2(0f, -0.42f);
                polish.shadowScale = new Vector2(1.45f, 0.5f);
                polish.shadowAlpha = 0.44f;
                polish.bobAmount = 0.014f;
                polish.bobSpeed = 5.5f;
                polish.leanDegrees = 0f;
                polish.useAfterimages = false;
                polish.hitFlashSeconds = 0.12f;
                polish.hitSquash = 0.04f;
                polish.attackLunge = 0.035f;
                polish.rangedRecoil = 0f;
                polish.deathShardCount = 6;
                break;
            case EnemyVisualKind.Ranged:
                polish.shadowOffset = new Vector2(0f, -0.34f);
                polish.shadowScale = new Vector2(1.05f, 0.36f);
                polish.shadowAlpha = 0.36f;
                polish.bobAmount = 0.014f;
                polish.bobSpeed = 7.5f;
                polish.leanDegrees = 0f;
                polish.useAfterimages = false;
                polish.hitFlashSeconds = 0.1f;
                polish.hitSquash = 0.015f;
                polish.attackLunge = 0f;
                polish.rangedRecoil = 0.04f;
                polish.deathShardCount = 4;
                break;
            default:
                polish.shadowOffset = new Vector2(0f, -0.34f);
                polish.shadowScale = new Vector2(1.05f, 0.38f);
                polish.shadowAlpha = 0.36f;
                polish.bobAmount = 0.02f;
                polish.bobSpeed = 9f;
                polish.leanDegrees = 0f;
                polish.useAfterimages = false;
                polish.hitFlashSeconds = 0.1f;
                polish.hitSquash = 0.02f;
                polish.attackLunge = 0.03f;
                polish.rangedRecoil = 0f;
                polish.deathShardCount = 4;
                break;
        }
    }

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        health = GetComponent<EnemyHealth>();
        EnsureHierarchy();
        VisionBoundVisual.Ensure(gameObject);
        CacheBaseColor();
        if (health != null)
        {
            health.HealthChanged += OnHealthChanged;
            health.Defeated += OnDefeated;
        }
    }

    void OnDestroy()
    {
        if (health != null)
        {
            health.HealthChanged -= OnHealthChanged;
            health.Defeated -= OnDefeated;
        }
    }

    void OnDisable()
    {
        ResetVisualState();
    }

    void LateUpdate()
    {
        if (shadowTransform != null)
        {
            shadowTransform.position = transform.position + (Vector3)shadowOffset;
            shadowTransform.rotation = Quaternion.identity;
        }

        if (visual == null || spriteRenderer == null)
            return;

        if (!GameManager.GameplayActive)
        {
            HoldWhilePaused();
            return;
        }

        AdvanceFlash();
        ApplyMotionPose();
    }

    public void NotifyContactBump(Vector2 towardTarget)
    {
        if (attackLunge <= 0.001f || kind == EnemyVisualKind.Ranged || kind == EnemyVisualKind.Fast)
            return;

        Vector2 dir = towardTarget.sqrMagnitude > 0.0001f ? towardTarget.normalized : Vector2.right;
        pulseOffset = dir * attackLunge;
        pulseStrength = 1f;
        pulseUntil = Time.time + 0.1f;
    }

    public void NotifyRangedFire(Vector2 fireDirection)
    {
        if (kind != EnemyVisualKind.Ranged)
            return;

        Vector2 dir = fireDirection.sqrMagnitude > 0.0001f ? fireDirection.normalized : Vector2.right;
        pulseOffset = -dir * rangedRecoil;
        pulseStrength = 1f;
        pulseUntil = Time.time + 0.14f;

        BeginOwnedFlash(new Color(0.72f, 0.55f, 1f, 1f), 0.08f);

        Vector3 muzzle = transform.position + (Vector3)(dir * 0.55f);
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        if (VisionPresence.IsVisible(muzzle)
            && EffectSet.Instance != null
            && EffectSet.Instance.MuzzleFrames != null
            && EffectSet.Instance.MuzzleFrames.Length > 0)
        {
            float fps = EffectSet.Instance.MuzzleFrames.Length / 0.08f;
            OneShotEffect.Play(EffectSet.Instance.MuzzleFrames, muzzle, fps, 0.38f, false, null, new Color(0.75f, 0.55f, 1f, 1f), 14, false, angle);
        }
    }

    public void EnsureHierarchy()
    {
        Transform visualTransform = transform.Find("Visual");
        SpriteRenderer rootSprite = GetComponent<SpriteRenderer>();
        SpriteRenderer childSprite = visualTransform != null ? visualTransform.GetComponent<SpriteRenderer>() : null;

        if (visualTransform == null)
        {
            GameObject visualObject = new GameObject("Visual");
            visualTransform = visualObject.transform;
            visualTransform.SetParent(transform, false);
            visualTransform.localPosition = Vector3.zero;
            visualTransform.localRotation = Quaternion.identity;
            visualTransform.localScale = Vector3.one;
        }

        visual = visualTransform;

        if (childSprite == null && rootSprite != null)
        {
            childSprite = visual.gameObject.AddComponent<SpriteRenderer>();
            CopySpriteRenderer(rootSprite, childSprite);
            if (Application.isPlaying)
                Object.Destroy(rootSprite);
            else
                Object.DestroyImmediate(rootSprite, true);
        }
        else if (childSprite == null)
            childSprite = visual.GetComponentInChildren<SpriteRenderer>();

        spriteRenderer = childSprite;
        if (spriteRenderer != null)
        {
            if (spriteRenderer.sortingOrder < 0)
                spriteRenderer.sortingOrder = 0;
            if (string.IsNullOrEmpty(spriteRenderer.sortingLayerName))
                spriteRenderer.sortingLayerName = "Characters";
        }

        EnemySpriteAnimator animator = GetComponent<EnemySpriteAnimator>();
        if (animator != null && spriteRenderer != null)
            animator.SetTarget(spriteRenderer);

        visualRest = visual.localPosition;
        visualScaleRest = visual.localScale;

        EnsureShadow();
        VisionBoundVisual.Ensure(gameObject);
    }

    void EnsureShadow()
    {
        Transform found = transform.Find("GroundShadow");
        GameObject shadowObject = found != null ? found.gameObject : null;
        if (shadowObject == null)
        {
            shadowObject = new GameObject("GroundShadow");
            shadowTransform = shadowObject.transform;
            shadowTransform.SetParent(transform, false);
        }
        else
            shadowTransform = shadowObject.transform;

        shadow = shadowObject.GetComponent<SpriteRenderer>();
        if (shadow == null)
            shadow = shadowObject.AddComponent<SpriteRenderer>();

        shadow.sprite = SharedShadowSprite();
        shadow.color = new Color(0.02f, 0.04f, 0.1f, shadowAlpha);
        shadow.sortingLayerName = "Characters";
        shadow.sortingOrder = -6;
        shadowTransform.localPosition = shadowOffset;
        shadowTransform.localRotation = Quaternion.identity;
        shadowTransform.localScale = new Vector3(shadowScale.x, shadowScale.y, 1f);
    }

    void OnHealthChanged(int current, int max)
    {
        if (current <= 0 || current >= max)
            return;

        // Color flash stays in EnemyHealth; this only adds a visual squash/pulse.
        if (hitSquash > 0.001f)
        {
            pulseStrength = 1f;
            pulseUntil = Time.time + hitFlashSeconds;
            pulseOffset = Vector2.zero;
        }
    }

    void OnDefeated()
    {
        SpawnDeathShards();
    }

    void BeginOwnedFlash(Color color, float seconds)
    {
        if (spriteRenderer == null)
            return;

        if (!flashOwned)
            colorBeforeFlash = spriteRenderer.color;
        spriteRenderer.color = color;
        hitUntil = Time.time + Mathf.Max(0.04f, seconds);
        flashOwned = true;
    }

    void AdvanceFlash()
    {
        if (!flashOwned || spriteRenderer == null)
            return;
        if (Time.time < hitUntil)
            return;

        flashOwned = false;
        spriteRenderer.color = colorBeforeFlash;
    }

    void ApplyMotionPose()
    {
        Vector2 velocity = body != null ? body.linearVelocity : Vector2.zero;
        float speed = velocity.magnitude;
        bool moving = speed > 0.08f;

        float bob = 0f;
        if (moving && bobAmount > 0.0001f)
        {
            bobPhase += Time.deltaTime * bobSpeed;
            bob = Mathf.Sin(bobPhase) * bobAmount;
        }
        else
            bobPhase = 0f;

        float lean = 0f;
        if (leanDegrees > 0.01f && moving)
        {
            float side = Mathf.Clamp(velocity.x / Mathf.Max(speed, 0.01f), -1f, 1f);
            lean = -side * leanDegrees;
        }

        float pulse = 0f;
        if (Time.time < pulseUntil)
            pulse = Mathf.Clamp01((pulseUntil - Time.time) / 0.12f) * pulseStrength;
        else
        {
            pulseOffset = Vector2.zero;
            pulseStrength = 0f;
        }

        Vector3 squash = visualScaleRest;
        if (hitSquash > 0.001f && pulse > 0.001f && pulseOffset.sqrMagnitude < 0.0001f)
        {
            float compress = Mathf.Lerp(1f, 1f - hitSquash, pulse);
            float stretch = Mathf.Lerp(1f, 1f + hitSquash * 0.6f, pulse);
            squash = new Vector3(visualScaleRest.x * stretch, visualScaleRest.y * compress, visualScaleRest.z);
        }

        visual.localRotation = Quaternion.Euler(0f, 0f, lean);
        visual.localScale = squash;
        visual.localPosition = visualRest + new Vector3(pulseOffset.x * pulse, bob + pulseOffset.y * pulse, 0f);

        if (useAfterimages && moving && speed > 2.2f && Time.time >= nextAfterimageTime
            && VisionPresence.IsVisible(transform.position))
        {
            nextAfterimageTime = Time.time + afterimageInterval;
            EnemyAfterimagePool.Spawn(spriteRenderer, afterimageTint, afterimageLife);
        }
    }

    void HoldWhilePaused()
    {
        if (visual == null)
            return;
        visual.localRotation = Quaternion.identity;
        visual.localScale = visualScaleRest;
        visual.localPosition = visualRest;
    }

    void ResetVisualState()
    {
        flashOwned = false;
        pulseStrength = 0f;
        pulseOffset = Vector2.zero;
        if (spriteRenderer != null)
            spriteRenderer.color = baseColor;
        if (visual != null)
        {
            visual.localRotation = Quaternion.identity;
            visual.localScale = visualScaleRest;
            visual.localPosition = visualRest;
        }
    }

    void CacheBaseColor()
    {
        if (spriteRenderer != null)
            baseColor = spriteRenderer.color;
        colorBeforeFlash = baseColor;
    }

    void SpawnDeathShards()
    {
        int count = Mathf.Clamp(deathShardCount, 0, 8);
        if (count <= 0)
            return;

        Color tint = kind switch
        {
            EnemyVisualKind.Fast => new Color(0.55f, 0.8f, 1f, 1f),
            EnemyVisualKind.Ranged => new Color(0.78f, 0.5f, 1f, 1f),
            EnemyVisualKind.Tank => new Color(0.85f, 0.85f, 0.9f, 1f),
            _ => new Color(0.9f, 0.9f, 0.95f, 1f)
        };

        float scale = kind == EnemyVisualKind.Tank ? 0.22f : kind == EnemyVisualKind.Fast ? 0.12f : 0.16f;
        float life = kind == EnemyVisualKind.Fast ? 0.18f : 0.28f;
        Sprite shard = SharedShardSprite();
        for (int i = 0; i < count; i++)
        {
            float angle = (360f / count) * i + Random.Range(-12f, 12f);
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            Vector3 pos = transform.position + (Vector3)(dir * Random.Range(0.05f, 0.18f));
            EnemyShardPool.Spawn(shard, pos, dir, tint, scale, life);
        }
    }

    static void CopySpriteRenderer(SpriteRenderer from, SpriteRenderer to)
    {
        to.sprite = from.sprite;
        to.color = from.color;
        to.flipX = from.flipX;
        to.flipY = from.flipY;
        to.sharedMaterial = from.sharedMaterial;
        to.sortingLayerID = from.sortingLayerID;
        to.sortingOrder = from.sortingOrder;
        to.drawMode = from.drawMode;
        to.maskInteraction = from.maskInteraction;
    }

    static Sprite SharedShadowSprite()
    {
        if (sharedShadowSprite != null)
            return sharedShadowSprite;

        const int size = 32;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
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
        sharedShadowSprite = UnityEngine.Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 32f);
        return sharedShadowSprite;
    }

    static UnityEngine.Sprite SharedShardSprite()
    {
        if (sharedShardSprite != null)
            return sharedShardSprite;

        if (EffectSet.Instance != null && EffectSet.Instance.HitFrames != null && EffectSet.Instance.HitFrames.Length > 0 && EffectSet.Instance.HitFrames[0] != null)
        {
            sharedShardSprite = EffectSet.Instance.HitFrames[0];
            return sharedShardSprite;
        }

        Texture2D texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        Color[] pixels = new Color[16];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Color.white;
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        sharedShardSprite = UnityEngine.Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 32f);
        return sharedShardSprite;
    }
}
