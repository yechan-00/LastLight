using UnityEngine;

public class ProtectiveAura : SecondaryWeaponController
{
    [SerializeField] int damage = 1;
    [SerializeField] float tickInterval = 1.5f;
    [SerializeField] float[] radii = { 1.8f, 2.2f, 2.6f };

    readonly EnemyHealth[] tickTargets = new EnemyHealth[16];
    SpriteRenderer auraRenderer;
    float nextTick;

    public float Radius => RadiusFor(Level);
    public float TickInterval => tickInterval;

    protected override void OnLevelChanged()
    {
        EnsureVisual();
        FitVisual();
    }

    void Update()
    {
        if (!CombatActive)
            return;

        EnsureVisual();
        auraRenderer.transform.position = transform.position;
        FitVisual();
        if (Time.time < nextTick)
            return;

        nextTick = Time.time + tickInterval;
        DamageInside();
    }

    float RadiusFor(int weaponLevel)
    {
        int index = Mathf.Clamp(weaponLevel - 1, 0, radii.Length - 1);
        return radii[index];
    }

    void DamageInside()
    {
        ContactFilter2D filter = new ContactFilter2D();
        filter.useTriggers = false;
        int count = Physics2D.OverlapCircle(transform.position, Radius, filter, Overlap);
        int marked = 0;
        for (int i = 0; i < count; i++)
        {
            Collider2D col = Overlap[i];
            if (col == null)
                continue;

            EnemyHealth health = col.GetComponentInParent<EnemyHealth>();
            if (health == null || health.IsDefeated || Contains(tickTargets, marked, health))
                continue;
            if (marked < tickTargets.Length)
                tickTargets[marked] = health;
            marked++;
            health.TakeDamage(Mathf.Max(1, damage), false);
        }

        for (int i = 0; i < tickTargets.Length; i++)
            tickTargets[i] = null;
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

    void EnsureVisual()
    {
        if (auraRenderer != null)
            return;

        GameObject aura = new GameObject("ProtectiveAura");
        aura.transform.SetParent(transform, false);
        auraRenderer = aura.AddComponent<SpriteRenderer>();
        Sprite sprite = Definition != null ? Definition.icon : null;
        if (sprite == null && EffectSet.Instance != null && EffectSet.Instance.LightAuraFrames != null && EffectSet.Instance.LightAuraFrames.Length > 0)
            sprite = EffectSet.Instance.LightAuraFrames[0];
        auraRenderer.sprite = sprite;
        auraRenderer.color = new Color(1f, 1f, 1f, 0.4f);
        ApplySprite(auraRenderer, "Environment", 8);
    }

    void FitVisual()
    {
        if (auraRenderer == null || auraRenderer.sprite == null)
            return;

        float width = Mathf.Max(0.01f, auraRenderer.sprite.bounds.size.x);
        float diameter = Radius * 2f;
        float scale = diameter / width;
        float pulse = 1f + Mathf.Sin(Time.time * 2.2f) * 0.035f;
        auraRenderer.transform.localScale = new Vector3(scale, scale, 1f) * pulse;
        auraRenderer.transform.rotation = Quaternion.Euler(0f, 0f, Time.time * 10f);
    }

    void OnDestroy()
    {
        if (auraRenderer != null)
            Destroy(auraRenderer.gameObject);
    }
}
