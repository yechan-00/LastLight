using System.Collections.Generic;
using UnityEngine;

public class ChainLightning : SecondaryWeaponController
{
    [SerializeField] float searchRadius = 6f;
    [SerializeField] float jumpRadius = 3f;
    [SerializeField] int damage = 1;
    [SerializeField] float interval = 4f;
    [SerializeField] int[] targetCounts = { 2, 3, 4 };

    readonly List<EnemyHealth> living = new List<EnemyHealth>(64);
    readonly EnemyHealth[] struck = new EnemyHealth[8];
    ChainBolt[] bolts;
    EnemySpawner spawner;
    float nextAttack;

    public float Interval => interval;
    public int TargetCount => TargetCountFor(Level);

    protected override void OnLevelChanged()
    {
        EnsureBolts();
    }

    void Update()
    {
        if (!CombatActive)
            return;

        EnsureBolts();
        HideExpired();
        if (Time.time < nextAttack)
            return;

        if (spawner == null)
            spawner = FindAnyObjectByType<EnemySpawner>();
        if (SecondaryTargeting.Collect(spawner, living) <= 0)
        {
            nextAttack = Time.time + 0.25f;
            return;
        }

        EnemyHealth current = Nearest(transform.position, searchRadius, null);
        if (current == null)
        {
            nextAttack = Time.time + 0.25f;
            return;
        }

        int maximum = TargetCount;
        int hits = 0;
        Vector2 previous = transform.position;
        while (current != null && hits < maximum && hits < struck.Length)
        {
            struck[hits] = current;
            hits++;
            ShowBolt(previous, current.transform.position);
            Spark(current.transform.position);
            current.TakeDamage(Mathf.Max(1, damage), false);
            previous = current.transform.position;
            current = hits < maximum ? Nearest(previous, jumpRadius, current) : null;
        }

        for (int i = 0; i < hits; i++)
            struck[i] = null;
        nextAttack = Time.time + interval;
    }

    int TargetCountFor(int weaponLevel)
    {
        int index = Mathf.Clamp(weaponLevel - 1, 0, targetCounts.Length - 1);
        return targetCounts[index];
    }

    EnemyHealth Nearest(Vector2 origin, float radius, EnemyHealth previous)
    {
        float limit = radius * radius;
        EnemyHealth best = null;
        float bestDistance = limit;
        for (int i = 0; i < living.Count; i++)
        {
            EnemyHealth health = living[i];
            if (health == null || health.IsDefeated || AlreadyStruck(health))
                continue;

            float distance = ((Vector2)health.transform.position - origin).sqrMagnitude;
            if (distance > bestDistance)
                continue;

            bestDistance = distance;
            best = health;
        }

        return best == previous ? null : best;
    }

    bool AlreadyStruck(EnemyHealth health)
    {
        for (int i = 0; i < struck.Length; i++)
        {
            if (struck[i] == health)
                return true;
        }

        return false;
    }

    void EnsureBolts()
    {
        if (bolts != null)
            return;

        bolts = new ChainBolt[6];
        for (int i = 0; i < bolts.Length; i++)
        {
            GameObject line = new GameObject("ChainBolt");
            line.transform.SetParent(transform, false);
            bolts[i] = line.AddComponent<ChainBolt>();
            bolts[i].Hide();
        }
    }

    static void Spark(Vector3 position)
    {
        if (EffectSet.Instance == null || EffectSet.Instance.HitFrames == null)
            return;

        OneShotEffect.Play(
            EffectSet.Instance.HitFrames,
            position,
            24f,
            0.28f,
            false,
            null,
            new Color(0.55f, 0.95f, 1f, 0.85f),
            16,
            false);
    }

    void ShowBolt(Vector2 from, Vector2 to)
    {
        if (bolts == null)
            return;

        for (int i = 0; i < bolts.Length; i++)
        {
            if (bolts[i] != null && !bolts[i].Visible)
            {
                bolts[i].Show(from, to, 0.16f);
                return;
            }
        }
    }

    void HideExpired()
    {
        if (bolts == null)
            return;

        for (int i = 0; i < bolts.Length; i++)
        {
            if (bolts[i] != null)
                bolts[i].Tick();
        }
    }

    void OnDestroy()
    {
        if (bolts == null)
            return;

        for (int i = 0; i < bolts.Length; i++)
        {
            if (bolts[i] != null)
                Destroy(bolts[i].gameObject);
        }
    }
}

public class ChainBolt : MonoBehaviour
{
    static Sprite lineSprite;

    SpriteRenderer glow;
    SpriteRenderer core;
    float hideAt;

    public bool Visible => core != null && core.enabled;

    void Awake()
    {
        glow = CreateLine("Glow", new Color(0.5f, 0.25f, 1f, 0.32f), 14);
        core = CreateLine("Core", new Color(0.62f, 0.95f, 1f, 0.82f), 15);
    }

    SpriteRenderer CreateLine(string name, Color color, int order)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(transform, false);
        SpriteRenderer renderer = child.AddComponent<SpriteRenderer>();
        renderer.sprite = SharedLineSprite();
        renderer.color = color;
        renderer.sortingLayerName = "Effects";
        renderer.sortingOrder = order;
        if (EffectSet.LitMaterial != null)
            renderer.sharedMaterial = EffectSet.LitMaterial;
        renderer.enabled = false;
        return renderer;
    }

    public void Show(Vector2 from, Vector2 to, float duration)
    {
        if (core == null || core.sprite == null)
            return;

        Vector2 delta = to - from;
        float length = delta.magnitude;
        if (length < 0.05f)
            return;

        transform.position = (from + to) * 0.5f;
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        float width = core.sprite.bounds.size.x;
        if (width < 0.01f)
            width = 1f;
        float stretch = length / width;
        glow.transform.localScale = new Vector3(stretch, 0.14f, 1f);
        core.transform.localScale = new Vector3(stretch, 0.05f, 1f);
        glow.enabled = true;
        core.enabled = true;
        hideAt = Time.time + duration;
    }

    public void Tick()
    {
        if (core != null && core.enabled && Time.time >= hideAt)
            Hide();
    }

    public void Hide()
    {
        if (glow != null)
            glow.enabled = false;
        if (core != null)
            core.enabled = false;
    }

    static Sprite SharedLineSprite()
    {
        if (lineSprite != null)
            return lineSprite;

        Texture2D texture = new Texture2D(4, 4);
        Color[] pixels = new Color[16];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Color.white;
        texture.SetPixels(pixels);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.Apply();
        lineSprite = Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
        return lineSprite;
    }
}
