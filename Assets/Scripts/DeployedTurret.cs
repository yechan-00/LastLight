using UnityEngine;

public class DeployedTurret : MonoBehaviour
{
    const float DeployDuration = 0.3f;
    const float DestroyDuration = 0.3f;
    const float HeadVisualWidth = 1.2f;
    const float BaseVisualWidth = 1.05f;
    const float RecoilDistance = 0.06f;
    const float RecoilRecover = 0.12f;
    // Final art faces +X (right). Visual aim offset only; shot direction stays world aim.
    const float AimFacingOffset = 0f;
    static readonly Vector3 MuzzleLocal = new Vector3(3.574f, 1.224f, 0f);
    static readonly Vector3 RecoilAxis = new Vector3(-1f, 0f, 0f);

    enum Phase
    {
        Deploy,
        Attack,
        Destroy
    }

    static Sprite ringSprite;
    static Sprite sparkSprite;
    static Sprite shadowSprite;
    static Sprite fallbackBaseSprite;
    static Sprite fallbackHeadSprite;

    AutoTurret owner;
    Transform headPivot;
    Transform firePoint;
    SpriteRenderer shadow;
    SpriteRenderer turretBase;
    SpriteRenderer turretHead;
    SpriteRenderer ring;
    SpriteRenderer column;
    SpriteRenderer[] sparks;
    SpriteRenderer[] shards;
    SpriteRenderer[] deploySparks;
    Vector3[] sparkDirections;
    Vector3[] shardDirections;
    Vector3 headRestLocal;
    float baseScale = 1f;
    float headScale = 1f;
    float recoil;
    Phase phase;
    float spawnedAt;
    float lifetime;
    float nextShotAt;
    float damageBank;
    bool finished;
    bool usingDedicatedSprites;

    public string PhaseName => phase.ToString();
    public bool UsingDedicatedSprites => usingDedicatedSprites;
    public Transform HeadPivot => headPivot;
    public Transform FirePoint => firePoint;

    public void Begin(AutoTurret source, float combatTime)
    {
        owner = source;
        spawnedAt = combatTime;
        lifetime = source.TurretLifetime;
        nextShotAt = combatTime + DeployDuration;
        CreateVisuals();
        phase = Phase.Deploy;
        ApplyDeployPose(0f);
    }

    public void Tick(float combatTime)
    {
        if (finished || owner == null)
            return;

        float age = combatTime - spawnedAt;
        if (phase == Phase.Deploy)
        {
            ApplyDeployPose(Mathf.Clamp01(age / DeployDuration));
            if (age >= DeployDuration)
            {
                phase = Phase.Attack;
                HideDeployFx();
                SettleCombatPose();
            }
        }

        if (phase == Phase.Attack)
        {
            UpdateRecoil();
            if (age >= lifetime)
                BeginDestroy(combatTime);
            else
                AimAndFire(combatTime);
        }

        if (phase == Phase.Destroy)
        {
            float destroyAge = age - lifetime;
            ApplyDestroyPose(Mathf.Clamp01(destroyAge / DestroyDuration));
            if (destroyAge >= DestroyDuration)
                Finish();
        }
    }

    void BeginDestroy(float combatTime)
    {
        phase = Phase.Destroy;
        nextShotAt = float.MaxValue;
        if (headPivot != null)
            headPivot.localRotation = Quaternion.identity;
        recoil = 0f;
        if (turretHead != null)
            turretHead.transform.localPosition = headRestLocal;
    }

    void AimAndFire(float combatTime)
    {
        EnemyHealth target = owner.FindTarget(transform.position);
        if (target == null)
        {
            nextShotAt = Mathf.Max(nextShotAt, combatTime + 0.25f);
            return;
        }

        Vector2 aimOrigin = firePoint != null ? (Vector2)firePoint.position : (Vector2)transform.position;
        Vector2 direction = (Vector2)target.transform.position - aimOrigin;
        if (direction.sqrMagnitude <= 0.0001f)
            return;

        direction.Normalize();
        float facing = usingDedicatedSprites ? AimFacingOffset : 180f;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + facing;
        if (headPivot != null)
            headPivot.rotation = Quaternion.Euler(0f, 0f, angle);

        if (combatTime < nextShotAt)
            return;

        if (Fire(direction))
        {
            nextShotAt = combatTime + owner.FireEvery;
            KickRecoil();
            PlayMuzzle(direction);
        }
    }

    bool Fire(Vector2 direction)
    {
        GameObject prefab = owner.ProjectilePrefab;
        if (prefab == null)
            return false;

        Vector3 origin = firePoint != null
            ? firePoint.position
            : transform.position + (Vector3)(direction * 0.42f);
        origin.z = 0f;
        GameObject projectile = Instantiate(prefab, origin, Quaternion.identity);
        projectile.AddComponent<TurretShot>();
        ProjectileController controller = projectile.GetComponent<ProjectileController>();
        if (controller != null)
        {
            controller.SetDamage(owner.NextDamage(ref damageBank));
            controller.SetSpeed(owner.ShotSpeed);
            controller.SetPierce(0);
            controller.SetExplosion(0f, 0);
            controller.SetTrailStyle(ProjectileTrailStyle.Gold);
            controller.SetTint(new Color(0.45f, 0.95f, 1f, 1f));
            controller.SetLifetime(owner.Range / Mathf.Max(0.1f, owner.ShotSpeed));
            controller.Launch(direction);
        }

        Collider2D projectileCollider = projectile.GetComponent<Collider2D>();
        Collider2D[] playerColliders = owner.PlayerColliders;
        if (projectileCollider != null && playerColliders != null)
        {
            for (int i = 0; i < playerColliders.Length; i++)
            {
                if (playerColliders[i] != null)
                    Physics2D.IgnoreCollision(projectileCollider, playerColliders[i]);
            }
        }

        return true;
    }

    void PlayMuzzle(Vector2 direction)
    {
        if (firePoint == null)
            return;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        Color tint = new Color(0.55f, 1f, 1f, 1f);
        if (EffectSet.Instance != null && EffectSet.Instance.MuzzleFrames != null && EffectSet.Instance.MuzzleFrames.Length > 0)
        {
            float fps = EffectSet.Instance.MuzzleFrames.Length / 0.08f;
            OneShotEffect.Play(EffectSet.Instance.MuzzleFrames, firePoint.position, fps, 0.42f, false, firePoint, tint, 16, false, angle);
            return;
        }

        OneShotEffect.Play(new[] { SparkSprite() }, firePoint.position, 1f / 0.08f, 0.28f, false, firePoint, tint, 16, false, angle);
    }

    Vector3 RecoilOffset()
    {
        Vector3 axis = usingDedicatedSprites ? RecoilAxis : Vector3.right;
        return axis * recoil;
    }

    void KickRecoil()
    {
        recoil = RecoilDistance;
        if (turretHead != null)
            turretHead.transform.localPosition = headRestLocal + RecoilOffset();
    }

    void UpdateRecoil()
    {
        if (turretHead == null || recoil <= 0f)
            return;

        recoil = Mathf.MoveTowards(recoil, 0f, RecoilDistance * (Time.deltaTime / Mathf.Max(0.01f, RecoilRecover)));
        turretHead.transform.localPosition = headRestLocal + RecoilOffset();
    }

    void CreateVisuals()
    {
        Sprite baseSprite = LoadSprite("SecondaryWeapons/Turret/SW_TurretBase");
        Sprite headSprite = LoadSprite("SecondaryWeapons/Turret/SW_TurretHead");
        usingDedicatedSprites = baseSprite != null && headSprite != null;
        if (baseSprite == null)
            baseSprite = FallbackBaseSprite();
        if (headSprite == null)
            headSprite = owner != null && owner.TurretSprite != null ? owner.TurretSprite : FallbackHeadSprite();

        shadow = CreateRenderer("GroundShadow", ShadowSprite(), "Effects", 1);
        shadow.color = new Color(0.02f, 0.04f, 0.1f, 0.42f);
        shadow.transform.localPosition = new Vector3(0f, -0.28f, 0f);
        shadow.transform.localScale = new Vector3(1.2f, 0.45f, 1f);
        shadow.enabled = false;

        turretBase = CreateRenderer("TurretBase", baseSprite, "Weapons", 5);
        baseScale = BaseVisualWidth / Mathf.Max(0.01f, VisibleWidth(baseSprite));
        turretBase.transform.localPosition = Vector3.zero;
        turretBase.transform.localScale = Vector3.zero;
        turretBase.color = Color.white;
        turretBase.enabled = false;

        GameObject pivotObject = new GameObject("TurretHeadPivot");
        pivotObject.transform.SetParent(transform, false);
        headPivot = pivotObject.transform;
        // Base/head sprite pivots already sit on the mount socket.
        headPivot.localPosition = Vector3.zero;

        turretHead = CreateRenderer("TurretHead", headSprite, "Weapons", 6);
        turretHead.transform.SetParent(headPivot, false);
        headScale = HeadVisualWidth / Mathf.Max(0.01f, VisibleWidth(headSprite));
        headRestLocal = Vector3.zero;
        turretHead.transform.localPosition = headRestLocal;
        turretHead.transform.localScale = Vector3.zero;
        turretHead.color = Color.white;
        turretHead.enabled = false;

        GameObject muzzle = new GameObject("FirePoint");
        muzzle.transform.SetParent(turretHead.transform, false);
        muzzle.transform.localPosition = usingDedicatedSprites ? MuzzleLocal : new Vector3(0.42f, 0.04f, 0f);
        firePoint = muzzle.transform;

        GameObject deployFx = new GameObject("DeploymentFX");
        deployFx.transform.SetParent(transform, false);
        ring = CreateRenderer("DeployRing", RingSprite(), "Effects", 12);
        ring.transform.SetParent(deployFx.transform, false);
        ring.color = new Color(0.35f, 0.95f, 1f, 0.85f);
        column = CreateRenderer("DeployColumn", SparkSprite(), "Effects", 13);
        column.transform.SetParent(deployFx.transform, false);
        column.color = new Color(0.55f, 1f, 1f, 0.55f);
        deploySparks = new SpriteRenderer[6];
        for (int i = 0; i < deploySparks.Length; i++)
        {
            deploySparks[i] = CreateRenderer("DeploySpark" + i, SparkSprite(), "Effects", 13);
            deploySparks[i].transform.SetParent(deployFx.transform, false);
            deploySparks[i].enabled = false;
        }

        GameObject destroyFx = new GameObject("DestructionFX");
        destroyFx.transform.SetParent(transform, false);
        sparks = new SpriteRenderer[4];
        sparkDirections = new Vector3[4];
        for (int i = 0; i < sparks.Length; i++)
        {
            sparks[i] = CreateRenderer("Spark" + i, SparkSprite(), "Effects", 14);
            sparks[i].transform.SetParent(destroyFx.transform, false);
            sparks[i].enabled = false;
            float angle = 90f * i + 20f;
            sparkDirections[i] = new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad), 0f);
        }

        shards = new SpriteRenderer[5];
        shardDirections = new Vector3[5];
        for (int i = 0; i < shards.Length; i++)
        {
            shards[i] = CreateRenderer("Shard" + i, SparkSprite(), "Effects", 15);
            shards[i].transform.SetParent(destroyFx.transform, false);
            shards[i].color = new Color(0.55f, 0.7f, 0.8f, 1f);
            shards[i].enabled = false;
            float angle = 55f * i - 20f;
            shardDirections[i] = new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad), 0f);
        }
    }

    SpriteRenderer CreateRenderer(string name, Sprite sprite, string layer, int order)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(transform, false);
        SpriteRenderer renderer = child.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerName = layer;
        renderer.sortingOrder = order;
        if (EffectSet.LitMaterial != null)
            renderer.sharedMaterial = EffectSet.LitMaterial;
        return renderer;
    }

    void ApplyDeployPose(float progress)
    {
        ring.enabled = true;
        column.enabled = true;
        float ringScale = Mathf.Lerp(0.15f, 1.15f, progress);
        ring.transform.localScale = new Vector3(ringScale, ringScale, 1f);
        ring.color = new Color(0.35f, 0.95f, 1f, Mathf.Lerp(0.9f, 0.15f, progress));
        column.transform.localScale = new Vector3(0.12f, Mathf.Lerp(0.2f, 1.4f, progress), 1f);
        column.color = new Color(0.6f, 1f, 1f, Mathf.Lerp(0.75f, 0f, progress));

        if (progress >= 0.08f && deploySparks != null)
        {
            for (int i = 0; i < deploySparks.Length; i++)
            {
                float spin = progress * 6.5f + i * 1.1f;
                float radius = Mathf.Lerp(0.15f, 0.7f, progress);
                deploySparks[i].enabled = true;
                deploySparks[i].transform.localPosition = new Vector3(Mathf.Cos(spin) * radius, Mathf.Sin(spin) * radius * 0.55f, 0f);
                deploySparks[i].transform.localScale = Vector3.one * Mathf.Lerp(0.12f, 0.04f, progress);
                deploySparks[i].color = new Color(0.45f, 1f, 1f, Mathf.Lerp(0.9f, 0f, progress));
            }
        }

        if (progress >= 0.12f)
        {
            shadow.enabled = true;
            float shadowAlpha = Mathf.Lerp(0f, 0.4f, Mathf.Clamp01((progress - 0.12f) / 0.25f));
            shadow.color = new Color(0.02f, 0.04f, 0.1f, shadowAlpha);
        }

        if (progress >= 0.28f)
        {
            turretBase.enabled = true;
            float baseT = Mathf.Clamp01((progress - 0.28f) / 0.35f);
            float pop = baseT < 0.7f ? Mathf.Lerp(0.2f, 1.12f, baseT / 0.7f) : Mathf.Lerp(1.12f, 1f, (baseT - 0.7f) / 0.3f);
            turretBase.transform.localScale = new Vector3(baseScale * pop, baseScale * pop, 1f);
            turretBase.color = Color.white;
        }

        if (progress >= 0.58f)
        {
            turretHead.enabled = true;
            float headT = Mathf.Clamp01((progress - 0.58f) / 0.35f);
            float pop = Mathf.Lerp(0.15f, 1f, headT);
            turretHead.transform.localScale = new Vector3(headScale * pop, headScale * pop, 1f);
            turretHead.color = Color.white;
        }
    }

    void HideDeployFx()
    {
        ring.enabled = false;
        column.enabled = false;
        if (deploySparks == null)
            return;
        for (int i = 0; i < deploySparks.Length; i++)
        {
            if (deploySparks[i] != null)
                deploySparks[i].enabled = false;
        }
    }

    void SettleCombatPose()
    {
        shadow.enabled = true;
        shadow.color = new Color(0.02f, 0.04f, 0.1f, 0.4f);
        turretBase.enabled = true;
        turretBase.color = Color.white;
        turretBase.transform.localScale = new Vector3(baseScale, baseScale, 1f);
        turretHead.enabled = true;
        turretHead.color = Color.white;
        turretHead.transform.localScale = new Vector3(headScale, headScale, 1f);
        turretHead.transform.localPosition = headRestLocal;
        recoil = 0f;
    }

    void ApplyDestroyPose(float progress)
    {
        if (headPivot != null)
        {
            float shake = Mathf.Sin(progress * 48f) * Mathf.Lerp(4.5f, 0f, progress);
            headPivot.localRotation = Quaternion.Euler(0f, 0f, shake);
        }

        float scale = Mathf.Lerp(1f, 0.15f, progress);
        if (turretBase != null)
        {
            turretBase.enabled = true;
            turretBase.transform.localScale = new Vector3(baseScale * scale, baseScale * scale, 1f);
            turretBase.color = new Color(0.6f, 1f, 1f, Mathf.Lerp(1f, 0f, progress));
        }

        if (turretHead != null)
        {
            turretHead.enabled = true;
            turretHead.transform.localScale = new Vector3(headScale * scale, headScale * scale, 1f);
            turretHead.color = new Color(0.6f, 1f, 1f, Mathf.Lerp(1f, 0f, progress));
        }

        if (shadow != null)
            shadow.color = new Color(0.02f, 0.04f, 0.1f, Mathf.Lerp(0.4f, 0f, progress));

        for (int i = 0; i < sparks.Length; i++)
        {
            sparks[i].enabled = true;
            sparks[i].transform.localPosition = sparkDirections[i] * Mathf.Lerp(0.05f, 0.55f, progress);
            sparks[i].transform.localScale = Vector3.one * Mathf.Lerp(0.18f, 0.05f, progress);
            sparks[i].color = new Color(0.45f, 0.95f, 1f, Mathf.Lerp(1f, 0f, progress));
        }

        if (shards != null)
        {
            for (int i = 0; i < shards.Length; i++)
            {
                shards[i].enabled = true;
                shards[i].transform.localPosition = shardDirections[i] * Mathf.Lerp(0.08f, 0.7f, progress);
                shards[i].transform.localRotation = Quaternion.Euler(0f, 0f, progress * (120f + i * 40f));
                shards[i].transform.localScale = new Vector3(Mathf.Lerp(0.16f, 0.05f, progress), Mathf.Lerp(0.08f, 0.03f, progress), 1f);
                shards[i].color = new Color(0.55f, 0.75f, 0.85f, Mathf.Lerp(1f, 0f, progress));
            }
        }
    }

    void Finish()
    {
        if (finished)
            return;

        finished = true;
        if (owner != null)
            owner.NotifyFinished(this);
        DestroyImmediate(gameObject);
    }

    static Sprite LoadSprite(string resourcePath)
    {
        Sprite sprite = Resources.Load<Sprite>(resourcePath);
        return sprite;
    }

    static float VisibleWidth(Sprite sprite)
    {
        if (sprite == null)
            return 1f;

        Vector2[] vertices = sprite.vertices;
        if (vertices == null || vertices.Length == 0)
            return Mathf.Max(0.01f, sprite.bounds.size.x);

        float min = vertices[0].x;
        float max = vertices[0].x;
        for (int i = 1; i < vertices.Length; i++)
        {
            if (vertices[i].x < min)
                min = vertices[i].x;
            if (vertices[i].x > max)
                max = vertices[i].x;
        }

        float width = max - min;
        return width > 0.01f ? width : Mathf.Max(0.01f, sprite.bounds.size.x);
    }

    static Sprite RingSprite()
    {
        if (ringSprite != null)
            return ringSprite;

        const int size = 48;
        Texture2D texture = new Texture2D(size, size);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[size * size];
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                pixels[y * size + x] = distance >= 16f && distance <= 20f ? Color.white : Color.clear;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        ringSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 32f);
        return ringSprite;
    }

    static Sprite SparkSprite()
    {
        if (sparkSprite != null)
            return sparkSprite;

        Texture2D texture = new Texture2D(4, 4);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[16];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Color.white;
        texture.SetPixels(pixels);
        texture.Apply();
        sparkSprite = Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
        return sparkSprite;
    }

    static Sprite ShadowSprite()
    {
        if (shadowSprite != null)
            return shadowSprite;

        const int size = 32;
        Texture2D texture = new Texture2D(size, size);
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
        texture.Apply();
        shadowSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 32f);
        return shadowSprite;
    }

    static Sprite FallbackBaseSprite()
    {
        if (fallbackBaseSprite != null)
            return fallbackBaseSprite;

        const int width = 48;
        const int height = 24;
        Texture2D texture = new Texture2D(width, height);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                bool plate = y >= 8 && y <= 18 && x >= 8 && x <= 39;
                bool legL = x >= 6 && x <= 12 && y <= 12;
                bool legR = x >= 35 && x <= 41 && y <= 12;
                bool legC = x >= 20 && x <= 27 && y <= 10;
                bool glow = (x >= 14 && x <= 17 && y >= 11 && y <= 15) || (x >= 30 && x <= 33 && y >= 11 && y <= 15);
                Color color = Color.clear;
                if (legL || legR || legC)
                    color = new Color(0.18f, 0.22f, 0.26f, 1f);
                if (plate)
                    color = new Color(0.28f, 0.34f, 0.4f, 1f);
                if (glow)
                    color = new Color(0.35f, 0.95f, 1f, 1f);
                pixels[y * width + x] = color;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        fallbackBaseSprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.35f), 32f);
        return fallbackBaseSprite;
    }

    static Sprite FallbackHeadSprite()
    {
        if (fallbackHeadSprite != null)
            return fallbackHeadSprite;

        const int size = 32;
        Texture2D texture = new Texture2D(size, size);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool body = x >= 10 && x <= 24 && y >= 10 && y <= 22;
                bool barrel = x >= 2 && x <= 12 && y >= 14 && y <= 18;
                bool glow = x >= 18 && x <= 21 && y >= 13 && y <= 19;
                Color color = Color.clear;
                if (body || barrel)
                    color = new Color(0.32f, 0.38f, 0.44f, 1f);
                if (glow)
                    color = new Color(0.4f, 0.95f, 1f, 1f);
                pixels[y * size + x] = color;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        fallbackHeadSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 32f);
        return fallbackHeadSprite;
    }
}

public class TurretShot : MonoBehaviour
{
}
