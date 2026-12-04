using UnityEngine;

public enum ProjectileTrailStyle
{
    Gold,
    Energy,
    Laser
}

[RequireComponent(typeof(Rigidbody2D))]
public class ProjectileController : MonoBehaviour
{
    [SerializeField] float speed = 12f;
    [SerializeField] float lifetime = 2f;
    [SerializeField] int damage = 1;
    [SerializeField] Sprite hitSprite;
    [SerializeField] ProjectileTrailStyle trailStyle = ProjectileTrailStyle.Gold;
    [SerializeField] float trailLength = 0.25f;

    public int Damage => damage;
    public float Speed => speed;
    public ProjectileTrailStyle TrailStyle => trailStyle;

    static readonly Collider2D[] ExplosionHits = new Collider2D[32];
    static readonly EnemyHealth[] ExplosionSeen = new EnemyHealth[32];

    float critChance;
    float critMultiplier = 2f;
    bool critRolled;
    bool lastHitWasCritical;
    int rolledDamage = -1;
    int pierceCount;
    int enemiesHit;
    int explosionDamage;
    float explosionRadius;
    float lifeOverride;
    readonly EnemyHealth[] hitEnemies = new EnemyHealth[8];

    Rigidbody2D body;
    SpriteRenderer trailRenderer;
    bool hasHit;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        CreateTrail();
    }

    public void SetDamage(int value)
    {
        damage = value < 1 ? 1 : value;
    }

    public void SetSpeed(float value)
    {
        if (value > 0f)
            speed = value;
    }

    public void SetCrit(float chance, float multiplier)
    {
        critChance = chance < 0f ? 0f : chance;
        critMultiplier = multiplier < 1f ? 1f : multiplier;
    }

    public void SetPierce(int value)
    {
        pierceCount = value < 0 ? 0 : value;
    }

    public void SetExplosion(float radius, int value)
    {
        explosionRadius = radius < 0f ? 0f : radius;
        explosionDamage = value < 0 ? 0 : value;
    }

    public void SetLifetime(float value)
    {
        if (value > 0f)
            lifeOverride = value;
    }

    public void SetTint(Color color)
    {
        SpriteRenderer renderer = GetComponent<SpriteRenderer>();
        if (renderer != null)
            renderer.color = color;
    }

    public void SetTrailStyle(ProjectileTrailStyle style)
    {
        trailStyle = style;
        ApplyTrailColor();
    }

    void FixedUpdate()
    {
        if (GameManager.Instance == null)
            return;

        GameState state = GameManager.Instance.State;
        if (state == GameState.Playing || state == GameState.Paused || state == GameState.LevelUp)
            return;

        body.linearVelocity = Vector2.zero;
    }

    void LateUpdate()
    {
        if (trailRenderer == null)
            return;

        Vector2 velocity = body.linearVelocity;
        if (velocity.sqrMagnitude < 0.04f)
        {
            trailRenderer.enabled = false;
            return;
        }

        trailRenderer.enabled = true;
        trailRenderer.transform.localRotation = Quaternion.identity;
        trailRenderer.transform.localPosition = new Vector3(-trailLength, 0f, 0f);
    }

    public void Launch(Vector2 direction)
    {
        Vector2 normalizedDirection = direction.sqrMagnitude > 0f ? direction.normalized : Vector2.zero;
        body.linearVelocity = normalizedDirection * speed;
        if (normalizedDirection.sqrMagnitude > 0f)
        {
            float angle = Mathf.Atan2(normalizedDirection.y, normalizedDirection.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
        float life = lifeOverride > 0f ? lifeOverride : lifetime;
        Destroy(gameObject, life);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (hasHit)
            return;

        if (other.GetComponentInParent<PlayerController>() != null)
            return;

        if (other.GetComponent<ProjectileController>() != null)
            return;

        if (other.GetComponent<EnemyProjectile>() != null)
            return;

        if (other.GetComponentInParent<PickupItem>() != null)
            return;

        EnemyHealth health = other.GetComponentInParent<EnemyHealth>();
        if (health != null)
        {
            if (AlreadyHit(health))
                return;

            RememberHit(health);
            health.TakeDamage(ResolveDamage(), lastHitWasCritical);
            enemiesHit++;
            if (explosionRadius > 0.01f)
            {
                Explode();
                Finish();
                return;
            }

            if (enemiesHit > pierceCount)
            {
                Finish();
                return;
            }

            Collider2D mine = GetComponent<Collider2D>();
            if (mine != null)
                Physics2D.IgnoreCollision(mine, other);
            return;
        }

        if (explosionRadius > 0.01f)
            Explode();
        else
            PlayHit(transform.position, false);
        Finish();
    }

    bool AlreadyHit(EnemyHealth health)
    {
        for (int i = 0; i < enemiesHit && i < hitEnemies.Length; i++)
        {
            if (hitEnemies[i] == health)
                return true;
        }

        return false;
    }

    void RememberHit(EnemyHealth health)
    {
        if (enemiesHit >= 0 && enemiesHit < hitEnemies.Length)
            hitEnemies[enemiesHit] = health;
    }

    void Explode()
    {
        ContactFilter2D filter = new ContactFilter2D();
        filter.useTriggers = false;
        int count = Physics2D.OverlapCircle(transform.position, explosionRadius, filter, ExplosionHits);
        int marked = 0;
        for (int i = 0; i < count; i++)
        {
            Collider2D col = ExplosionHits[i];
            if (col == null)
                continue;
            EnemyHealth health = col.GetComponentInParent<EnemyHealth>();
            if (health == null)
                continue;
            bool repeat = false;
            for (int n = 0; n < marked; n++)
            {
                if (ExplosionSeen[n] == health)
                {
                    repeat = true;
                    break;
                }
            }

            if (repeat)
                continue;
            if (marked < ExplosionSeen.Length)
                ExplosionSeen[marked] = health;
            marked++;
            health.TakeDamage(Mathf.Max(1, explosionDamage), false);
        }

        for (int n = 0; n < marked && n < ExplosionSeen.Length; n++)
            ExplosionSeen[n] = null;

        Sprite[] frames = EffectSet.Instance != null ? EffectSet.Instance.ExplosionFrames : null;
        if (frames != null && frames.Length > 0)
            OneShotEffect.Play(frames, transform.position, 16f, 1.15f, false, null, new Color(1f, 0.72f, 0.28f, 1f), 12, false);
        else
            PlayHit(transform.position, false);
    }

    void Finish()
    {
        hasHit = true;
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
            col.enabled = false;
        body.linearVelocity = Vector2.zero;
        Destroy(gameObject);
    }

    int ResolveDamage()
    {
        if (critRolled)
            return rolledDamage;

        critRolled = true;
        if (critChance <= 0f || Random.value >= critChance)
        {
            lastHitWasCritical = false;
            rolledDamage = damage;
            return rolledDamage;
        }

        lastHitWasCritical = true;
        rolledDamage = Mathf.Max(damage, Mathf.RoundToInt(damage * critMultiplier));
        return rolledDamage;
    }

    public static void PlayHit(Vector3 position, bool critical)
    {
        if (EffectSet.Instance == null || EffectSet.Instance.HitFrames == null)
            return;
        if (!VisionPresence.IsVisible(position))
            return;

        if (critical)
        {
            OneShotEffect.Play(EffectSet.Instance.HitFrames, position, 18f, 1.05f, false, null, new Color(1f, 0.86f, 0.35f, 1f), 12, false);
            OneShotEffect.Label("치명타!", position, new Color(1f, 0.9f, 0.45f, 1f), 0.35f);
            return;
        }

        OneShotEffect.Play(EffectSet.Instance.HitFrames, position, 28f, 0.48f, false, null, Color.white, 10, false);
    }

    void CreateTrail()
    {
        Sprite sprite = EffectSet.Instance != null ? EffectSet.Instance.TrailSprite : null;
        if (sprite == null)
            return;

        GameObject trail = new GameObject("Trail");
        trail.transform.SetParent(transform, false);
        trailRenderer = trail.AddComponent<SpriteRenderer>();
        trailRenderer.sprite = sprite;
        float width = sprite.bounds.size.x;
        if (width > 0.01f)
            trail.transform.localScale = Vector3.one * (0.28f / width);
        SpriteRenderer projectile = GetComponent<SpriteRenderer>();
        if (projectile != null)
        {
            trailRenderer.sortingLayerID = projectile.sortingLayerID;
            trailRenderer.sortingOrder = projectile.sortingOrder - 1;
            trailRenderer.sharedMaterial = projectile.sharedMaterial;
        }
        ApplyTrailColor();
    }

    void ApplyTrailColor()
    {
        Color color = new Color(1f, 0.78f, 0.28f, 0.85f);
        if (trailStyle == ProjectileTrailStyle.Energy)
            color = new Color(0.35f, 0.85f, 1f, 0.9f);
        else if (trailStyle == ProjectileTrailStyle.Laser)
            color = new Color(1f, 0.35f, 0.9f, 0.9f);

        if (trailRenderer != null)
            trailRenderer.color = color;
    }
}
