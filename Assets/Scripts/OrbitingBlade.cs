using UnityEngine;

public class OrbitingBlade : SecondaryWeaponController
{
    const int MaxBlades = 3;

    [SerializeField] float radius = 1.6f;
    [SerializeField] float degreesPerSecond = 120f;
    [SerializeField] int damage = 1;
    [SerializeField] float hitCooldown = 0.6f;
    [SerializeField] float hitRadius = 0.32f;

    readonly EnemyHealth[] recent = new EnemyHealth[MaxBlades * 12];
    readonly float[] readyAt = new float[MaxBlades * 12];
    readonly EnemyHealth[] overlapTargets = new EnemyHealth[8];
    SpriteRenderer[] renderers;
    float angle;

    public float OrbitAngle => angle;
    public float Radius => radius;

    protected override void OnLevelChanged()
    {
        EnsureVisuals();
    }

    void Update()
    {
        if (!CombatActive)
            return;

        EnsureVisuals();
        angle += degreesPerSecond * Time.deltaTime;
        if (angle >= 360f)
            angle -= 360f;

        int count = BladeCount;
        Vector2 origin = transform.position;
        for (int i = 0; i < MaxBlades; i++)
        {
            bool active = i < count;
            if (renderers[i] != null)
                renderers[i].enabled = active;
            if (!active)
                continue;

            float degrees = angle + (360f / count) * i;
            float radians = degrees * Mathf.Deg2Rad;
            Vector2 desired = origin + new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * radius;
            Vector2 placed = StopAtWall(origin, desired);
            Transform blade = renderers[i].transform;
            blade.position = placed;
            blade.rotation = Quaternion.Euler(0f, 0f, degrees);
            DamageAt(placed, i);
        }
    }

    int BladeCount => Mathf.Clamp(Level, 1, MaxBlades);

    void EnsureVisuals()
    {
        if (renderers != null)
            return;

        renderers = new SpriteRenderer[MaxBlades];
        Sprite sprite = Definition != null ? Definition.icon : null;
        for (int i = 0; i < MaxBlades; i++)
        {
            GameObject blade = new GameObject("OrbitBlade" + (i + 1));
            blade.transform.SetParent(transform, false);
            SpriteRenderer renderer = blade.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = Color.white;
            ApplySprite(renderer, "Effects", 13);
            float width = VisibleWidth(sprite);
            float scale = 0.64f / width;
            blade.transform.localScale = new Vector3(scale, scale, 1f);
            renderer.enabled = false;
            renderers[i] = renderer;
        }
    }

    void DamageAt(Vector2 point, int bladeIndex)
    {
        ContactFilter2D filter = new ContactFilter2D();
        filter.useTriggers = false;
        int count = Physics2D.OverlapCircle(point, hitRadius, filter, Overlap);
        int seen = 0;
        for (int i = 0; i < count; i++)
        {
            Collider2D col = Overlap[i];
            if (col == null)
                continue;

            EnemyHealth health = col.GetComponentInParent<EnemyHealth>();
            if (health == null || health.IsDefeated || Contains(overlapTargets, seen, health))
                continue;
            if (seen < overlapTargets.Length)
                overlapTargets[seen] = health;
            seen++;
            if (Cooling(bladeIndex, health))
                continue;

            Remember(bladeIndex, health);
            health.TakeDamage(Mathf.Max(1, damage), false);
        }

        for (int i = 0; i < overlapTargets.Length; i++)
            overlapTargets[i] = null;
    }

    static bool Contains(EnemyHealth[] list, int count, EnemyHealth health)
    {
        for (int i = 0; i < count && i < list.Length; i++)
        {
            if (list[i] == health)
                return true;
        }

        return false;
    }

    bool Cooling(int bladeIndex, EnemyHealth health)
    {
        int start = bladeIndex * 12;
        for (int i = start; i < start + 12; i++)
        {
            if (recent[i] == health)
                return Time.time < readyAt[i];
        }

        return false;
    }

    void Remember(int bladeIndex, EnemyHealth health)
    {
        int start = bladeIndex * 12;
        int slot = start;
        for (int i = start; i < start + 12; i++)
        {
            if (recent[i] == health || recent[i] == null)
            {
                slot = i;
                break;
            }

            if (readyAt[i] < readyAt[slot])
                slot = i;
        }

        recent[slot] = health;
        readyAt[slot] = Time.time + hitCooldown;
    }

    void OnDestroy()
    {
        if (renderers == null)
            return;

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
                Destroy(renderers[i].gameObject);
        }
    }
}
