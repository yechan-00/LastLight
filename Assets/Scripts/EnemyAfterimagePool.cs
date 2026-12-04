using System.Collections.Generic;
using UnityEngine;

public static class EnemyAfterimagePool
{
    const int MaxActive = 18;
    const int Prewarm = 8;

    static readonly Queue<Ghost> pool = new Queue<Ghost>();
    static readonly List<Ghost> active = new List<Ghost>();
    static Transform root;
    static bool hooked;

    public static void Spawn(SpriteRenderer source, Color tint, float life)
    {
        if (source == null || source.sprite == null || life <= 0.01f)
            return;
        if (!VisionPresence.IsVisible(source.transform.position))
            return;
        if (active.Count >= MaxActive)
            return;

        Ensure();
        Ghost ghost = pool.Count > 0 ? pool.Dequeue() : CreateGhost();
        ghost.Begin(source, tint, life);
        active.Add(ghost);
    }

    static void Ensure()
    {
        if (root != null)
            return;

        GameObject host = new GameObject("EnemyAfterimagePool");
        Object.DontDestroyOnLoad(host);
        root = host.transform;
        for (int i = 0; i < Prewarm; i++)
            pool.Enqueue(CreateGhost());

        if (!hooked)
        {
            hooked = true;
            var driver = host.AddComponent<EnemyVfxDriver>();
            driver.Bind(Tick);
        }
    }

    static void Tick()
    {
        float dt = Time.deltaTime;
        if (!GameManager.GameplayActive)
            dt = 0f;

        for (int i = active.Count - 1; i >= 0; i--)
        {
            Ghost ghost = active[i];
            if (!ghost.Advance(dt))
            {
                active.RemoveAt(i);
                pool.Enqueue(ghost);
            }
        }
    }

    static Ghost CreateGhost()
    {
        Ensure();
        GameObject go = new GameObject("Afterimage");
        go.transform.SetParent(root, false);
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sortingLayerName = "Characters";
        renderer.sortingOrder = -1;
        go.SetActive(false);
        return new Ghost(go, renderer);
    }

    sealed class Ghost
    {
        readonly GameObject go;
        readonly SpriteRenderer renderer;
        float life;
        float age;
        Color tint;

        public Ghost(GameObject gameObject, SpriteRenderer spriteRenderer)
        {
            go = gameObject;
            renderer = spriteRenderer;
        }

        public void Begin(SpriteRenderer source, Color color, float duration)
        {
            life = duration;
            age = 0f;
            tint = color;
            go.transform.position = source.transform.position;
            go.transform.rotation = source.transform.rotation;
            go.transform.localScale = source.transform.lossyScale;
            renderer.sprite = source.sprite;
            renderer.flipX = source.flipX;
            renderer.flipY = source.flipY;
            renderer.sharedMaterial = source.sharedMaterial;
            renderer.sortingLayerID = source.sortingLayerID;
            renderer.sortingOrder = source.sortingOrder - 1;
            renderer.color = tint;
            go.SetActive(true);
        }

        public bool Advance(float dt)
        {
            age += dt;
            float t = life <= 0.01f ? 1f : age / life;
            if (t >= 1f)
            {
                go.SetActive(false);
                return false;
            }

            Color c = tint;
            c.a = tint.a * (1f - t);
            renderer.color = c;
            return true;
        }
    }
}

public static class EnemyShardPool
{
    const int MaxActive = 40;
    const int Prewarm = 12;

    static readonly Queue<Shard> pool = new Queue<Shard>();
    static readonly List<Shard> active = new List<Shard>();
    static Transform root;
    static bool hooked;

    public static void Spawn(Sprite sprite, Vector3 position, Vector2 direction, Color tint, float scale, float life)
    {
        if (sprite == null || life <= 0.01f)
            return;
        if (!VisionPresence.IsVisible(position))
            return;
        if (active.Count >= MaxActive)
            return;

        Ensure();
        Shard shard = pool.Count > 0 ? pool.Dequeue() : CreateShard();
        shard.Begin(sprite, position, direction, tint, scale, life);
        active.Add(shard);
    }

    static void Ensure()
    {
        if (root != null)
            return;

        GameObject host = GameObject.Find("EnemyAfterimagePool");
        if (host == null)
        {
            host = new GameObject("EnemyAfterimagePool");
            Object.DontDestroyOnLoad(host);
        }

        root = host.transform;
        for (int i = 0; i < Prewarm; i++)
            pool.Enqueue(CreateShard());

        if (!hooked)
        {
            hooked = true;
            var driver = host.GetComponent<EnemyVfxDriver>();
            if (driver == null)
                driver = host.AddComponent<EnemyVfxDriver>();
            driver.Bind(Tick);
        }
    }

    static void Tick()
    {
        float dt = GameManager.GameplayActive ? Time.deltaTime : 0f;
        for (int i = active.Count - 1; i >= 0; i--)
        {
            Shard shard = active[i];
            if (!shard.Advance(dt))
            {
                active.RemoveAt(i);
                pool.Enqueue(shard);
            }
        }
    }

    static Shard CreateShard()
    {
        Ensure();
        GameObject go = new GameObject("EnemyShard");
        go.transform.SetParent(root, false);
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sortingLayerName = "Effects";
        renderer.sortingOrder = 8;
        go.SetActive(false);
        return new Shard(go, renderer);
    }

    sealed class Shard
    {
        readonly GameObject go;
        readonly SpriteRenderer renderer;
        Vector2 velocity;
        float life;
        float age;
        Color tint;
        float baseScale;

        public Shard(GameObject gameObject, SpriteRenderer spriteRenderer)
        {
            go = gameObject;
            renderer = spriteRenderer;
        }

        public void Begin(Sprite sprite, Vector3 position, Vector2 direction, Color color, float scale, float duration)
        {
            life = duration;
            age = 0f;
            tint = color;
            baseScale = scale;
            velocity = direction.normalized * Random.Range(1.6f, 3.4f);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            go.transform.localScale = Vector3.one * scale;
            renderer.sprite = sprite;
            renderer.color = tint;
            go.SetActive(true);
        }

        public bool Advance(float dt)
        {
            age += dt;
            float t = life <= 0.01f ? 1f : age / life;
            if (t >= 1f)
            {
                go.SetActive(false);
                return false;
            }

            go.transform.position += (Vector3)(velocity * dt);
            velocity *= 1f - (2.5f * dt);
            go.transform.localScale = Vector3.one * (baseScale * (1f - t * 0.55f));
            Color c = tint;
            c.a = tint.a * (1f - t);
            renderer.color = c;
            return true;
        }
    }
}

public class EnemyVfxDriver : MonoBehaviour
{
    System.Action tick;

    public void Bind(System.Action callback)
    {
        tick += callback;
    }

    void LateUpdate()
    {
        tick?.Invoke();
    }
}
