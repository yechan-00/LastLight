using UnityEngine;

public class WeaponBeam : MonoBehaviour
{
    static readonly RaycastHit2D[] Hits = new RaycastHit2D[24];
    static readonly EnemyHealth[] TickTargets = new EnemyHealth[24];
    static Sprite beamSprite;

    SpriteRenderer beamRenderer;
    PlayerAttack attack;
    float activeUntil;
    float nextTick;
    float readyAt;
    Vector2 direction = Vector2.right;
    bool running;

    public bool IsRunning => running;

    void Awake()
    {
        attack = GetComponent<PlayerAttack>();
        EnsureVisual();
    }

    public bool TryStart(Vector2 aimDirection, float duration, float cooldown)
    {
        if (running || Time.time < readyAt || aimDirection.sqrMagnitude <= 0.0001f)
            return false;

        direction = aimDirection.normalized;
        activeUntil = Time.time + Mathf.Max(0.05f, duration);
        nextTick = Time.time;
        running = true;
        readyAt = activeUntil + Mathf.Max(0.05f, cooldown);
        return true;
    }

    void Update()
    {
        if (!running)
            return;

        if (!GameManager.GameplayActive || Time.timeScale <= 0f)
        {
            if (beamRenderer != null)
                beamRenderer.enabled = false;
            return;
        }

        if (Time.time >= activeUntil)
        {
            running = false;
            if (beamRenderer != null)
                beamRenderer.enabled = false;
            return;
        }

        float range = attack != null ? attack.BeamRange : 11f;
        Vector2 origin = attack != null ? attack.MuzzlePosition(direction) : (Vector2)transform.position;
        float end = range;
        if (Time.time >= nextTick)
        {
            nextTick = Time.time + (attack != null ? attack.BeamTick : 0.15f);
            end = DamageAlong(origin, direction, range);
        }
        else
        {
            end = MeasureEnd(origin, direction, range);
        }

        Draw(origin, direction, end);
    }

    float DamageAlong(Vector2 origin, Vector2 direction, float range)
    {
        float end = MeasureEnd(origin, direction, range);
        int count = Cast(origin, direction, end);
        int damage = attack != null ? attack.Damage : 1;
        float crit = attack != null ? attack.CritChance : 0f;
        int marked = 0;
        for (int i = 0; i < count; i++)
        {
            if (Hits[i].distance > end)
                continue;
            EnemyHealth health = Hits[i].collider != null ? Hits[i].collider.GetComponentInParent<EnemyHealth>() : null;
            if (health == null || TickSeen(health, marked))
                continue;
            if (marked < TickTargets.Length)
                TickTargets[marked] = health;
            marked++;
            bool critical = crit > 0f && Random.value < crit;
            int amount = critical ? Mathf.Max(damage, damage * 2) : damage;
            health.TakeDamage(amount, critical);
        }

        for (int i = 0; i < marked && i < TickTargets.Length; i++)
            TickTargets[i] = null;

        return end;
    }

    static bool TickSeen(EnemyHealth health, int marked)
    {
        for (int i = 0; i < marked && i < TickTargets.Length; i++)
        {
            if (TickTargets[i] == health)
                return true;
        }

        return false;
    }

    float MeasureEnd(Vector2 origin, Vector2 direction, float range)
    {
        int count = Cast(origin, direction, range);
        float end = range;
        for (int i = 0; i < count; i++)
        {
            Collider2D col = Hits[i].collider;
            if (col == null || col.isTrigger)
                continue;
            if (col.GetComponentInParent<PlayerController>() != null)
                continue;
            if (col.GetComponentInParent<PickupItem>() != null)
                continue;
            if (col.GetComponentInParent<EnemyHealth>() != null)
                continue;
            if (Hits[i].distance < end)
                end = Hits[i].distance;
        }

        return end;
    }

    int Cast(Vector2 origin, Vector2 direction, float range)
    {
        ContactFilter2D filter = new ContactFilter2D();
        filter.useTriggers = false;
        int count = Physics2D.Raycast(origin, direction, filter, Hits, range);
        for (int i = 1; i < count; i++)
        {
            RaycastHit2D held = Hits[i];
            int j = i - 1;
            while (j >= 0 && Hits[j].distance > held.distance)
            {
                Hits[j + 1] = Hits[j];
                j--;
            }

            Hits[j + 1] = held;
        }

        return count;
    }

    void Draw(Vector2 origin, Vector2 direction, float length)
    {
        EnsureVisual();
        if (beamRenderer == null)
            return;

        float span = Mathf.Max(0.2f, length);
        Vector2 mid = origin + direction * (span * 0.5f);
        beamRenderer.enabled = true;
        beamRenderer.transform.position = mid;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        beamRenderer.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        float width = beamRenderer.sprite != null ? beamRenderer.sprite.bounds.size.x : 1f;
        if (width < 0.01f)
            width = 1f;
        beamRenderer.transform.localScale = new Vector3(span / width, 0.18f, 1f);
    }

    void EnsureVisual()
    {
        if (beamRenderer != null)
            return;

        Transform existing = transform.Find("WeaponBeam");
        GameObject beam = existing != null ? existing.gameObject : new GameObject("WeaponBeam");
        if (existing == null)
            beam.transform.SetParent(transform, false);
        beamRenderer = beam.GetComponent<SpriteRenderer>();
        if (beamRenderer == null)
            beamRenderer = beam.AddComponent<SpriteRenderer>();
        beamRenderer.sprite = SharedBeamSprite();
        beamRenderer.color = new Color(0.35f, 0.85f, 1f, 0.9f);
        beamRenderer.sortingLayerName = "Effects";
        beamRenderer.sortingOrder = 14;
        if (EffectSet.LitMaterial != null)
            beamRenderer.sharedMaterial = EffectSet.LitMaterial;
        beamRenderer.enabled = false;
    }

    static Sprite SharedBeamSprite()
    {
        if (beamSprite != null)
            return beamSprite;

        Texture2D texture = new Texture2D(4, 4);
        Color[] pixels = new Color[16];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Color.white;
        texture.SetPixels(pixels);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.Apply();
        beamSprite = Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
        return beamSprite;
    }
}
