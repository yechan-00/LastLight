using UnityEngine;

/// <summary>
/// Visual-only 2.5D polish for runtime bosses. Combat stats and AI stay in BossAI/BossManager.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(-50)]
public class BossVisualPolish : MonoBehaviour
{
    static Sprite sharedShadow;
    static Sprite sharedGlow;

    BossKind kind;
    BossAI brain;
    BossHealth health;
    EnemyHealth body;
    Rigidbody2D rigidbody;
    Transform visual;
    SpriteRenderer bodySprite;
    SpriteRenderer coreGlow;
    SpriteRenderer shadow;
    Transform shadowTransform;
    Vector3 visualRest = Vector3.zero;
    Vector3 visualScaleRest = Vector3.one;
    Color baseColor = Color.white;
    Color glowColor = Color.cyan;
    Color afterimageTint = new Color(0.62f, 0.28f, 1f, 0.3f);
    Vector2 shadowOffset = new Vector2(0f, -0.55f);
    Vector2 shadowScale = new Vector2(2.2f, 0.7f);
    float shadowAlpha = 0.4f;
    float idleAmount = 0.015f;
    float idleSpeed = 2.2f;
    float moveBob = 0.015f;
    float bobSpeed = 6f;
    float leanDegrees;
    bool useAfterimages;
    float afterimageInterval = 0.12f;
    float afterimageLife = 0.18f;
    float hitSquash = 0.035f;
    float hitFlashSeconds = 0.12f;
    float idlePhase;
    float bobPhase;
    float glowPhase;
    float pulseUntil;
    float pulseStrength;
    Vector2 pulseOffset;
    float nextAfterimage;
    bool wasTelegraphing;
    bool wasActing;
    bool phaseBurstPlayed;
    int deathShards = 8;

    public SpriteRenderer BodySprite => bodySprite;

    public void Setup(BossKind bossKind, SpriteRenderer source)
    {
        kind = bossKind;
        ApplyPreset(bossKind);
        EnsureHierarchy(source);
        brain = GetComponent<BossAI>();
        health = GetComponent<BossHealth>();
        body = GetComponent<EnemyHealth>();
        rigidbody = GetComponent<Rigidbody2D>();
        if (health != null)
        {
            health.PhaseChanged += OnPhaseChanged;
            health.Died += OnDied;
        }

        if (body != null)
            body.HealthChanged += OnHealthChanged;

        VisionBoundVisual.Ensure(gameObject);
    }

    void OnDestroy()
    {
        if (health != null)
        {
            health.PhaseChanged -= OnPhaseChanged;
            health.Died -= OnDied;
        }

        if (body != null)
            body.HealthChanged -= OnHealthChanged;
    }

    void LateUpdate()
    {
        if (shadowTransform != null)
        {
            shadowTransform.position = transform.position + (Vector3)shadowOffset;
            shadowTransform.rotation = Quaternion.identity;
        }

        if (visual == null || bodySprite == null)
            return;

        if (!GameManager.GameplayActive)
        {
            HoldPaused();
            return;
        }

        ApplyPose();
        TickSignals();
        TickGlow();
    }

    public void NotifyRevealed()
    {
        if (bodySprite != null)
            bodySprite.enabled = true;
        if (coreGlow != null)
            coreGlow.enabled = true;
        PlayRing(1.6f, glowColor, 0.45f);
        pulseStrength = 1f;
        pulseUntil = Time.time + 0.25f;
        pulseOffset = Vector2.zero;
    }

    public void NotifyTelegraph()
    {
        pulseStrength = 0.7f;
        pulseUntil = Time.time + 0.2f;
        pulseOffset = Vector2.zero;
        if (coreGlow != null)
        {
            Color bright = glowColor;
            bright.a = 0.85f;
            coreGlow.color = bright;
        }
    }

    public void NotifyAttack()
    {
        Vector2 aim = AimFallback();
        pulseOffset = -aim * (kind == BossKind.ShadowDevourer ? 0.05f : 0.04f);
        pulseStrength = 1f;
        pulseUntil = Time.time + 0.16f;
        PlayBurst(aim);
    }

    void ApplyPreset(BossKind bossKind)
    {
        switch (bossKind)
        {
            case BossKind.ShadowDevourer:
                shadowOffset = new Vector2(0f, -0.48f);
                shadowScale = new Vector2(2.0f, 0.62f);
                shadowAlpha = 0.34f;
                idleAmount = 0.018f;
                idleSpeed = 3.4f;
                moveBob = 0.012f;
                bobSpeed = 10f;
                leanDegrees = 6.5f;
                useAfterimages = true;
                afterimageInterval = 0.12f;
                afterimageLife = 0.18f;
                afterimageTint = new Color(0.62f, 0.28f, 1f, 0.32f);
                glowColor = new Color(0.72f, 0.4f, 1f, 0.55f);
                hitSquash = 0.03f;
                hitFlashSeconds = 0.1f;
                deathShards = 7;
                break;
            case BossKind.LastGuardian:
                shadowOffset = new Vector2(0f, -0.62f);
                shadowScale = new Vector2(2.55f, 0.78f);
                shadowAlpha = 0.4f;
                idleAmount = 0.016f;
                idleSpeed = 1.8f;
                moveBob = 0.012f;
                bobSpeed = 5f;
                leanDegrees = 0f;
                useAfterimages = false;
                glowColor = new Color(0.95f, 0.82f, 0.35f, 0.5f);
                hitSquash = 0.04f;
                hitFlashSeconds = 0.14f;
                deathShards = 10;
                break;
            default:
                shadowOffset = new Vector2(0f, -0.55f);
                shadowScale = new Vector2(2.35f, 0.72f);
                shadowAlpha = 0.42f;
                idleAmount = 0.014f;
                idleSpeed = 2f;
                moveBob = 0.015f;
                bobSpeed = 5.5f;
                leanDegrees = 0f;
                useAfterimages = false;
                glowColor = new Color(0.35f, 0.95f, 0.9f, 0.5f);
                hitSquash = 0.035f;
                hitFlashSeconds = 0.12f;
                deathShards = 8;
                break;
        }
    }

    void EnsureHierarchy(SpriteRenderer source)
    {
        Transform visualTransform = transform.Find("BossVisual");
        if (visualTransform == null)
        {
            GameObject visualObject = new GameObject("BossVisual");
            visualTransform = visualObject.transform;
            visualTransform.SetParent(transform, false);
        }

        visual = visualTransform;
        visual.localPosition = Vector3.zero;
        visual.localRotation = Quaternion.identity;
        visual.localScale = Vector3.one;

        SpriteRenderer rootSprite = source != null ? source : GetComponent<SpriteRenderer>();
        bodySprite = visual.GetComponent<SpriteRenderer>();
        if (bodySprite == null && rootSprite != null && rootSprite.transform == transform)
        {
            bodySprite = visual.gameObject.AddComponent<SpriteRenderer>();
            CopySprite(rootSprite, bodySprite);
            if (Application.isPlaying)
                Destroy(rootSprite);
            else
                DestroyImmediate(rootSprite, true);
        }
        else if (bodySprite == null)
            bodySprite = rootSprite != null ? rootSprite : visual.GetComponentInChildren<SpriteRenderer>();

        if (bodySprite != null)
        {
            baseColor = bodySprite.color;
            bodySprite.sortingLayerName = "Characters";
            bodySprite.sortingOrder = 2;
        }

        Transform glowTransform = visual.Find("CoreGlow");
        GameObject glowObject = glowTransform != null ? glowTransform.gameObject : null;
        if (glowObject == null)
        {
            glowObject = new GameObject("CoreGlow");
            glowObject.transform.SetParent(visual, false);
        }

        coreGlow = glowObject.GetComponent<SpriteRenderer>();
        if (coreGlow == null)
            coreGlow = glowObject.AddComponent<SpriteRenderer>();
        coreGlow.sprite = SharedGlow();
        coreGlow.color = glowColor;
        coreGlow.sortingLayerName = "Characters";
        coreGlow.sortingOrder = 3;
        glowObject.transform.localPosition = new Vector3(0f, 0.08f, 0f);
        glowObject.transform.localScale = Vector3.one * (kind == BossKind.LastGuardian ? 0.95f : 0.75f);
        coreGlow.enabled = bodySprite != null && bodySprite.enabled;

        Transform shadowFound = transform.Find("GroundShadow");
        GameObject shadowObject = shadowFound != null ? shadowFound.gameObject : null;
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
        shadow.sprite = SharedShadow();
        shadow.color = new Color(0.02f, 0.04f, 0.1f, shadowAlpha);
        shadow.sortingLayerName = "Characters";
        shadow.sortingOrder = -6;
        shadowTransform.localPosition = shadowOffset;
        shadowTransform.localRotation = Quaternion.identity;
        shadowTransform.localScale = new Vector3(shadowScale.x, shadowScale.y, 1f);

        visualRest = visual.localPosition;
        visualScaleRest = visual.localScale;
    }

    void ApplyPose()
    {
        Vector2 velocity = rigidbody != null ? rigidbody.linearVelocity : Vector2.zero;
        float speed = velocity.magnitude;
        bool moving = speed > 0.12f && brain != null && brain.Fighting && !brain.Dying;

        idlePhase += Time.deltaTime * idleSpeed;
        float idle = Mathf.Sin(idlePhase) * idleAmount;

        float bob = 0f;
        if (moving && moveBob > 0.0001f)
        {
            bobPhase += Time.deltaTime * bobSpeed;
            bob = Mathf.Sin(bobPhase) * moveBob;
        }

        float lean = 0f;
        if (leanDegrees > 0.01f && moving)
        {
            float side = Mathf.Clamp(velocity.x / Mathf.Max(speed, 0.01f), -1f, 1f);
            lean = -side * leanDegrees;
        }

        float pulse = 0f;
        if (Time.time < pulseUntil)
            pulse = Mathf.Clamp01((pulseUntil - Time.time) / 0.16f) * pulseStrength;
        else
        {
            pulseStrength = 0f;
            pulseOffset = Vector2.zero;
        }

        Vector3 scale = visualScaleRest;
        if (hitSquash > 0.001f && pulse > 0.001f && pulseOffset.sqrMagnitude < 0.0001f)
        {
            float compress = Mathf.Lerp(1f, 1f - hitSquash, pulse);
            float stretch = Mathf.Lerp(1f, 1f + hitSquash * 0.55f, pulse);
            scale = new Vector3(visualScaleRest.x * stretch, visualScaleRest.y * compress, 1f);
        }

        if (brain != null && brain.Telegraphing)
        {
            float compress = 0.97f;
            scale = new Vector3(visualScaleRest.x * 1.02f, visualScaleRest.y * compress, 1f);
        }

        visual.localRotation = Quaternion.Euler(0f, 0f, lean);
        visual.localScale = scale;
        visual.localPosition = visualRest + new Vector3(pulseOffset.x * pulse, idle + bob + pulseOffset.y * pulse, 0f);

        if (useAfterimages && moving && speed > 1.6f && Time.time >= nextAfterimage
            && VisionPresence.IsVisible(transform.position))
        {
            nextAfterimage = Time.time + afterimageInterval;
            EnemyAfterimagePool.Spawn(bodySprite, afterimageTint, afterimageLife);
        }
    }

    void TickGlow()
    {
        if (coreGlow == null || !coreGlow.enabled)
            return;

        glowPhase += Time.deltaTime * (brain != null && brain.Telegraphing ? 6f : 2.4f);
        float wave = 0.45f + 0.35f * (0.5f + 0.5f * Mathf.Sin(glowPhase));
        if (brain != null && brain.Telegraphing)
            wave = Mathf.Max(wave, 0.8f);
        if (phaseBurstPlayed && health != null && health.Phase2)
            wave = Mathf.Max(wave, 0.7f);
        Color color = glowColor;
        color.a = glowColor.a * wave;
        coreGlow.color = color;
    }

    void TickSignals()
    {
        if (brain == null)
            return;

        bool telegraphing = brain.Telegraphing;
        bool acting = brain.Acting;
        if (telegraphing && !wasTelegraphing)
            NotifyTelegraph();
        if (acting && !wasActing)
            NotifyAttack();
        wasTelegraphing = telegraphing;
        wasActing = acting;
    }

    void OnHealthChanged(int current, int max)
    {
        if (current <= 0 || current >= max)
            return;

        pulseStrength = 1f;
        pulseUntil = Time.time + hitFlashSeconds;
        pulseOffset = Vector2.zero;
    }

    void OnPhaseChanged()
    {
        if (phaseBurstPlayed)
            return;

        phaseBurstPlayed = true;
        PlayRing(kind == BossKind.LastGuardian ? 2.4f : 2f, glowColor, 0.55f);
        pulseStrength = 1f;
        pulseUntil = Time.time + 0.35f;
        pulseOffset = Vector2.zero;
        if (coreGlow != null)
        {
            Color bright = glowColor;
            bright.a = 0.95f;
            coreGlow.color = bright;
        }
    }

    void OnDied()
    {
        SpawnDeathShards();
        PlayRing(2.2f, glowColor, 0.5f);
        if (VisionPresence.IsVisible(transform.position)
            && EffectSet.Instance != null
            && EffectSet.Instance.HitFrames != null)
            OneShotEffect.Play(EffectSet.Instance.HitFrames, transform.position, 18f, 1.2f, false, null, glowColor, 12, false);
    }

    void PlayBurst(Vector2 aim)
    {
        Vector3 point = transform.position + (Vector3)(aim * 0.7f);
        float angle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
        if (VisionPresence.IsVisible(point)
            && EffectSet.Instance != null
            && EffectSet.Instance.MuzzleFrames != null
            && EffectSet.Instance.MuzzleFrames.Length > 0)
        {
            float fps = EffectSet.Instance.MuzzleFrames.Length / 0.1f;
            OneShotEffect.Play(EffectSet.Instance.MuzzleFrames, point, fps, kind == BossKind.LastGuardian ? 0.7f : 0.55f, false, null, glowColor, 14, false, angle);
        }
    }

    void PlayRing(float scale, Color color, float life)
    {
        if (!VisionPresence.IsVisible(transform.position))
            return;

        if (EffectSet.Instance != null && EffectSet.Instance.WarningFrames != null && EffectSet.Instance.WarningFrames.Length > 0)
        {
            float fps = EffectSet.Instance.WarningFrames.Length / Mathf.Max(0.2f, life);
            OneShotEffect.Play(EffectSet.Instance.WarningFrames, transform.position, fps, scale, false, null, color, 8, false);
            return;
        }

        GameObject ring = new GameObject("BossPhaseRing");
        SpriteRenderer renderer = ring.AddComponent<SpriteRenderer>();
        renderer.sprite = BossAttack.Ring();
        renderer.color = color;
        renderer.sortingLayerName = "Effects";
        renderer.sortingOrder = 7;
        ring.transform.position = transform.position;
        ring.transform.localScale = Vector3.one * scale;
        Destroy(ring, life);
    }

    void SpawnDeathShards()
    {
        int count = Mathf.Clamp(deathShards, 0, 12);
        Sprite shard = bodySprite != null && bodySprite.sprite != null
            ? bodySprite.sprite
            : (EffectSet.Instance != null && EffectSet.Instance.HitFrames != null && EffectSet.Instance.HitFrames.Length > 0
                ? EffectSet.Instance.HitFrames[0]
                : SharedGlow());
        float scale = kind == BossKind.LastGuardian ? 0.28f : 0.2f;
        for (int i = 0; i < count; i++)
        {
            float angle = (360f / count) * i + Random.Range(-10f, 10f);
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            Vector3 pos = transform.position + (Vector3)(dir * Random.Range(0.1f, 0.35f));
            EnemyShardPool.Spawn(shard, pos, dir, glowColor, scale, kind == BossKind.ShadowDevourer ? 0.22f : 0.35f);
        }
    }

    Vector2 AimFallback()
    {
        PlayerHealth player = PlayerHealth.FindPlayer();
        if (player == null)
            return Vector2.right;
        Vector2 aim = (Vector2)player.transform.position - (Vector2)transform.position;
        return aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.right;
    }

    void HoldPaused()
    {
        if (visual == null)
            return;
        visual.localRotation = Quaternion.identity;
        visual.localScale = visualScaleRest;
        visual.localPosition = visualRest;
    }

    static void CopySprite(SpriteRenderer from, SpriteRenderer to)
    {
        to.sprite = from.sprite;
        to.color = from.color;
        to.flipX = from.flipX;
        to.flipY = from.flipY;
        to.sharedMaterial = from.sharedMaterial;
        to.sortingLayerID = from.sortingLayerID;
        to.sortingOrder = from.sortingOrder;
    }

    static Sprite SharedShadow()
    {
        if (sharedShadow != null)
            return sharedShadow;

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
        sharedShadow = UnityEngine.Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 32f);
        return sharedShadow;
    }

    static Sprite SharedGlow()
    {
        if (sharedGlow != null)
            return sharedGlow;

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
                float nx = (x - center.x) / (size * 0.5f);
                float ny = (y - center.y) / (size * 0.5f);
                float d = Mathf.Sqrt(nx * nx + ny * ny);
                float alpha = Mathf.Clamp01(1f - d);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha * alpha * alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, true);
        sharedGlow = UnityEngine.Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 32f);
        return sharedGlow;
    }
}
