using System.Collections.Generic;
using UnityEngine;

public class BossShot : MonoBehaviour
{
    Rigidbody2D body;
    float life = 3.4f;
    int damage = 1;
    bool spent;

    public void Launch(Vector2 direction, float speed, int shotDamage)
    {
        body = GetComponent<Rigidbody2D>();
        damage = shotDamage < 1 ? 1 : shotDamage;
        Vector2 aim = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
        body.linearVelocity = aim * speed;
    }

    void Update()
    {
        if (body == null)
            return;

        if (!GameManager.GameplayActive || BossManager.CrowdHeld)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        life -= Time.deltaTime;
        if (life <= 0f)
            Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (spent || other == null)
            return;
        if (other.GetComponentInParent<EnemyHealth>() != null || other.GetComponent<BossShot>() != null)
            return;
        if (other.GetComponentInParent<PickupItem>() != null)
            return;

        spent = true;
        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (player != null)
            player.TakeDamage(damage);
        Destroy(gameObject);
    }
}

public class BossAttack : MonoBehaviour
{
    const int ShotCap = 16;

    readonly List<GameObject> hazards = new List<GameObject>();
    readonly List<BossShot> shots = new List<BossShot>();
    static Sprite dot;
    static Sprite ring;

    public int HazardCount => hazards.Count + shots.Count;

    public static Sprite Dot()
    {
        if (dot != null)
            return dot;

        var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[16];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Color.white;
        texture.SetPixels(pixels);
        texture.Apply();
        dot = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        return dot;
    }

    public static Sprite Ring()
    {
        if (ring != null)
            return ring;

        const int size = 48;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[size * size];
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                pixels[y * size + x] = distance >= 16f && distance <= 22f ? Color.white : Color.clear;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        ring = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
        return ring;
    }

    public GameObject Line(Vector2 origin, Vector2 direction, float length, float width, Color color)
    {
        GameObject line = Quad(color, 8);
        Point(line, origin, direction, length, width);
        hazards.Add(line);
        return line;
    }

    public GameObject Circle(Vector2 center, float radius, Color color)
    {
        GameObject mark = new GameObject("BossCircle");
        SpriteRenderer renderer = mark.AddComponent<SpriteRenderer>();
        renderer.sprite = Ring();
        renderer.color = color;
        renderer.sortingLayerName = "Effects";
        renderer.sortingOrder = 6;
        ApplyLit(renderer);
        float diameter = Mathf.Max(0.2f, radius * 2f);
        mark.transform.position = new Vector3(center.x, center.y, 0f);
        mark.transform.localScale = new Vector3(diameter, diameter, 1f);
        hazards.Add(mark);
        return mark;
    }

    public static void Point(GameObject line, Vector2 origin, Vector2 direction, float length, float width)
    {
        if (line == null)
            return;

        Vector2 aim = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
        line.transform.position = origin + aim * (length * 0.5f);
        line.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);
        line.transform.localScale = new Vector3(Mathf.Max(0.2f, length), Mathf.Max(0.05f, width), 1f);
    }

    public BossShot Fire(Vector2 origin, Vector2 direction, float speed, Color color)
    {
        PruneShots();
        if (shots.Count >= ShotCap)
            return null;

        GameObject shot = new GameObject("BossShot");
        SpriteRenderer renderer = shot.AddComponent<SpriteRenderer>();
        renderer.sprite = Dot();
        renderer.color = color;
        renderer.sortingLayerName = "Projectiles";
        renderer.sortingOrder = 4;
        ApplyLit(renderer);
        shot.transform.position = new Vector3(origin.x, origin.y, 0f);
        shot.transform.localScale = new Vector3(0.28f, 0.28f, 1f);
        Rigidbody2D body = shot.AddComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.bodyType = RigidbodyType2D.Kinematic;
        CircleCollider2D collider = shot.AddComponent<CircleCollider2D>();
        collider.isTrigger = true;
        collider.radius = 0.18f;
        BossShot behaviour = shot.AddComponent<BossShot>();
        behaviour.Launch(direction, speed, 1);
        shots.Add(behaviour);
        return behaviour;
    }

    public void Clear()
    {
        for (int i = 0; i < hazards.Count; i++)
        {
            if (hazards[i] != null)
                Destroy(hazards[i]);
        }

        hazards.Clear();
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            if (shots[i] != null)
                Destroy(shots[i].gameObject);
        }

        shots.Clear();
    }

    void PruneShots()
    {
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            if (shots[i] == null)
                shots.RemoveAt(i);
        }
    }

    GameObject Quad(Color color, int order)
    {
        GameObject mark = new GameObject("BossLine");
        SpriteRenderer renderer = mark.AddComponent<SpriteRenderer>();
        renderer.sprite = Dot();
        renderer.color = color;
        renderer.sortingLayerName = "Effects";
        renderer.sortingOrder = order;
        ApplyLit(renderer);
        return mark;
    }

    static void ApplyLit(SpriteRenderer renderer)
    {
        Material lit = EffectSet.LitMaterial;
        if (lit != null)
            renderer.sharedMaterial = lit;
    }
}
