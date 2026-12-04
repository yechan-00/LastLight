using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Visual-only stage decor/particles. No colliders, no gameplay impact.
/// </summary>
[DisallowMultipleComponent]
public class StageEnvironment : MonoBehaviour
{
    static Sprite sharedShadow;
    static Sprite sharedFog;
    static Sprite sharedParticle;

    [SerializeField] Sprite[] propSprites;
    [SerializeField] Sprite[] tileSprites;
    [SerializeField] int[] stageSeeds = { 1101, 2202, 3303 };
    [SerializeField] float arenaMinX = -28.5f;
    [SerializeField] float arenaMaxX = 28.5f;
    [SerializeField] float arenaMinY = -18.5f;
    [SerializeField] float arenaMaxY = 18.5f;
    [SerializeField] float playerSafeRadius = 4.5f;
    [SerializeField] float combatClearRadius = 6.5f;

    Transform root;
    Transform floorRoot;
    Transform decorRoot;
    Transform shadowRoot;
    Transform ambientRoot;
    Transform fogTransform;
    SpriteRenderer fogRenderer;
    readonly List<AmbientParticle> particles = new List<AmbientParticle>();
    int currentStage = -1;
    Color particleA = Color.cyan;
    Color particleB = Color.white;
    float fogDrift;
    bool fogEnabled;

    public int CurrentStage => currentStage;
    public int DecorCount => decorRoot != null ? decorRoot.childCount : 0;
    public int FloorMarkCount => floorRoot != null ? floorRoot.childCount : 0;
    public int ParticleCount => particles.Count;

    public void SetSprites(Sprite[] props, Sprite[] tiles)
    {
        if (props != null && props.Length > 0)
            propSprites = props;
        if (tiles != null && tiles.Length > 0)
            tileSprites = tiles;
    }

    public void ApplyStage(int index)
    {
        index = Mathf.Clamp(index, 0, 2);
        if (index == currentStage && root != null)
            return;

        EnsureRoots();
        ClearContents();
        currentStage = index;
        int seed = stageSeeds != null && stageSeeds.Length > index ? stageSeeds[index] : 1000 + index * 111;
        var rng = new System.Random(seed);
        BuildFloorMarks(index, rng);
        BuildDecor(index, rng);
        BuildAmbient(index, rng);
    }

    public void ClearAll()
    {
        ClearContents();
        currentStage = -1;
    }

    void LateUpdate()
    {
        if (!GameManager.GameplayActive && (GameManager.Instance == null || GameManager.Instance.State == GameState.Ready))
            return;

        float dt = GameManager.GameplayActive ? Time.deltaTime : 0f;
        if (fogEnabled && fogTransform != null)
        {
            fogDrift += dt * 0.05f;
            fogTransform.localPosition = new Vector3(Mathf.Sin(fogDrift) * 1.2f, Mathf.Cos(fogDrift * 0.7f) * 0.8f, 0f);
        }

        for (int i = 0; i < particles.Count; i++)
            particles[i].Tick(dt);
    }

    void EnsureRoots()
    {
        if (root != null)
            return;

        Transform existing = transform.Find("StageEnvironment");
        GameObject rootObject = existing != null ? existing.gameObject : new GameObject("StageEnvironment");
        root = rootObject.transform;
        if (existing == null)
            root.SetParent(transform, false);

        floorRoot = EnsureChild(root, "FloorDetails");
        shadowRoot = EnsureChild(root, "EnvironmentShadows");
        decorRoot = EnsureChild(root, "EnvironmentDecor");
        ambientRoot = EnsureChild(root, "AmbientEffects");
    }

    static Transform EnsureChild(Transform parent, string name)
    {
        Transform found = parent.Find(name);
        if (found != null)
            return found;
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent, false);
        return child.transform;
    }

    void ClearContents()
    {
        ClearChildren(floorRoot);
        ClearChildren(shadowRoot);
        ClearChildren(decorRoot);
        ClearChildren(ambientRoot);
        particles.Clear();
        fogTransform = null;
        fogRenderer = null;
        fogEnabled = false;
    }

    static void ClearChildren(Transform parent)
    {
        if (parent == null)
            return;
        for (int i = parent.childCount - 1; i >= 0; i--)
            Destroy(parent.GetChild(i).gameObject);
    }

    void BuildFloorMarks(int stage, System.Random rng)
    {
        if (tileSprites == null || tileSprites.Length == 0)
            return;

        int count = stage == 0 ? 42 : stage == 1 ? 38 : 36;
        Color tint = stage == 0
            ? new Color(0.55f, 0.7f, 0.78f, 0.22f)
            : stage == 1
                ? new Color(0.55f, 0.4f, 0.75f, 0.2f)
                : new Color(0.75f, 0.7f, 0.45f, 0.18f);

        for (int i = 0; i < count; i++)
        {
            Vector2 point = RandomPoint(rng, playerSafeRadius * 0.65f);
            Sprite sprite = tileSprites[rng.Next(tileSprites.Length)];
            if (sprite == null)
                continue;
            float scale = 0.55f + (float)rng.NextDouble() * 0.7f;
            CreateSprite("FloorMark", floorRoot, sprite, point, scale, tint, "Background", 1, false);
        }
    }

    void BuildDecor(int stage, System.Random rng)
    {
        if (propSprites == null || propSprites.Length == 0)
            return;

        Color tint = stage == 0
            ? new Color(0.78f, 0.88f, 0.92f, 0.92f)
            : stage == 1
                ? new Color(0.72f, 0.58f, 0.92f, 0.9f)
                : new Color(0.92f, 0.86f, 0.62f, 0.92f);

        int small = stage == 0 ? 26 : stage == 1 ? 22 : 20;
        int medium = stage == 0 ? 10 : stage == 1 ? 12 : 10;
        int large = stage == 0 ? 4 : stage == 1 ? 5 : 6;

        PlaceProps(rng, small, 0.45f, 0.75f, tint, false, playerSafeRadius);
        PlaceProps(rng, medium, 0.8f, 1.15f, tint, true, combatClearRadius * 0.85f);
        PlaceProps(rng, large, 1.2f, 1.65f, tint, true, combatClearRadius);
    }

    void PlaceProps(System.Random rng, int count, float minScale, float maxScale, Color tint, bool edgeBias, float clearRadius)
    {
        int attempts = count * 10;
        int placed = 0;
        while (placed < count && attempts-- > 0)
        {
            Vector2 point = edgeBias ? RandomEdgePoint(rng, clearRadius) : RandomPoint(rng, clearRadius);
            if (TooCloseToDecor(point, 1.1f))
                continue;

            Sprite sprite = propSprites[rng.Next(propSprites.Length)];
            if (sprite == null)
                continue;

            float scale = minScale + (float)rng.NextDouble() * (maxScale - minScale);
            float alpha = tint.a;
            if (edgeBias && scale > 1.25f)
                alpha *= 0.82f;

            Color color = tint;
            color.a = alpha;
            CreateDecor(sprite, point, scale, color);
            placed++;
        }
    }

    void CreateDecor(Sprite sprite, Vector2 point, float scale, Color tint)
    {
        GameObject decor = new GameObject("Decor");
        decor.transform.SetParent(decorRoot, false);
        decor.transform.position = new Vector3(point.x, point.y, 0f);

        GameObject visualObject = new GameObject("ObjectVisual");
        visualObject.transform.SetParent(decor.transform, false);
        visualObject.transform.localPosition = new Vector3(0f, 0.08f * scale, 0f);
        SpriteRenderer visual = visualObject.AddComponent<SpriteRenderer>();
        visual.sprite = sprite;
        visual.color = tint;
        visual.sortingLayerName = "Environment";
        visual.sortingOrder = 0;
        visualObject.transform.localScale = Vector3.one * scale;

        float shadowScaleX = Mathf.Clamp(sprite.bounds.size.x * scale * 1.15f, 0.55f, 2.4f);
        float shadowScaleY = Mathf.Clamp(shadowScaleX * 0.34f, 0.2f, 0.85f);
        GameObject shadowObject = new GameObject("GroundShadow");
        shadowObject.transform.SetParent(shadowRoot, false);
        shadowObject.transform.position = new Vector3(point.x, point.y - 0.12f * scale, 0f);
        SpriteRenderer shadow = shadowObject.AddComponent<SpriteRenderer>();
        shadow.sprite = SharedShadow();
        shadow.color = new Color(0.02f, 0.04f, 0.1f, Mathf.Clamp(0.22f + scale * 0.08f, 0.22f, 0.38f));
        shadow.sortingLayerName = "Environment";
        shadow.sortingOrder = -2;
        shadowObject.transform.localScale = new Vector3(shadowScaleX, shadowScaleY, 1f);
    }

    void BuildAmbient(int stage, System.Random rng)
    {
        if (stage == 1)
        {
            fogEnabled = true;
            GameObject fogObject = new GameObject("Fog");
            fogTransform = fogObject.transform;
            fogTransform.SetParent(ambientRoot, false);
            fogRenderer = fogObject.AddComponent<SpriteRenderer>();
            fogRenderer.sprite = SharedFog();
            fogRenderer.color = new Color(0.35f, 0.18f, 0.48f, 0.07f);
            fogRenderer.sortingLayerName = "Environment";
            fogRenderer.sortingOrder = 2;
            fogTransform.localScale = new Vector3(38f, 26f, 1f);
        }

        if (stage == 0)
        {
            particleA = new Color(0.35f, 0.9f, 0.88f, 0.45f);
            particleB = new Color(0.7f, 0.75f, 0.8f, 0.28f);
        }
        else if (stage == 1)
        {
            particleA = new Color(0.7f, 0.4f, 1f, 0.4f);
            particleB = new Color(0.45f, 0.3f, 0.7f, 0.25f);
        }
        else
        {
            particleA = new Color(0.95f, 0.82f, 0.4f, 0.4f);
            particleB = new Color(0.4f, 0.9f, 0.9f, 0.32f);
        }

        int count = stage == 0 ? 14 : stage == 1 ? 16 : 18;
        for (int i = 0; i < count; i++)
        {
            Vector2 point = RandomPoint(rng, 2.5f);
            Color color = rng.NextDouble() < 0.55 ? particleA : particleB;
            float size = 0.08f + (float)rng.NextDouble() * 0.12f;
            GameObject mote = new GameObject("AmbientParticle");
            mote.transform.SetParent(ambientRoot, false);
            SpriteRenderer renderer = mote.AddComponent<SpriteRenderer>();
            renderer.sprite = SharedParticle();
            renderer.color = color;
            renderer.sortingLayerName = "Effects";
            renderer.sortingOrder = -1;
            mote.transform.position = new Vector3(point.x, point.y, 0f);
            mote.transform.localScale = Vector3.one * size;
            var particle = new AmbientParticle(mote.transform, renderer, color, (float)rng.NextDouble() * 10f, 0.2f + (float)rng.NextDouble() * 0.35f);
            particles.Add(particle);
        }
    }

    bool TooCloseToDecor(Vector2 point, float minDistance)
    {
        if (decorRoot == null)
            return false;
        float minSqr = minDistance * minDistance;
        for (int i = 0; i < decorRoot.childCount; i++)
        {
            Vector2 other = decorRoot.GetChild(i).position;
            if ((other - point).sqrMagnitude < minSqr)
                return true;
        }

        return false;
    }

    Vector2 RandomPoint(System.Random rng, float clearRadius)
    {
        for (int i = 0; i < 24; i++)
        {
            float x = Mathf.Lerp(arenaMinX, arenaMaxX, (float)rng.NextDouble());
            float y = Mathf.Lerp(arenaMinY, arenaMaxY, (float)rng.NextDouble());
            Vector2 point = new Vector2(x, y);
            if (point.sqrMagnitude >= clearRadius * clearRadius)
                return point;
        }

        return new Vector2(arenaMaxX * 0.7f, arenaMinY * 0.5f);
    }

    Vector2 RandomEdgePoint(System.Random rng, float clearRadius)
    {
        for (int i = 0; i < 30; i++)
        {
            float side = (float)rng.NextDouble();
            float x;
            float y;
            if (side < 0.25f)
            {
                x = Mathf.Lerp(arenaMinX, arenaMinX + 8f, (float)rng.NextDouble());
                y = Mathf.Lerp(arenaMinY, arenaMaxY, (float)rng.NextDouble());
            }
            else if (side < 0.5f)
            {
                x = Mathf.Lerp(arenaMaxX - 8f, arenaMaxX, (float)rng.NextDouble());
                y = Mathf.Lerp(arenaMinY, arenaMaxY, (float)rng.NextDouble());
            }
            else if (side < 0.75f)
            {
                x = Mathf.Lerp(arenaMinX, arenaMaxX, (float)rng.NextDouble());
                y = Mathf.Lerp(arenaMinY, arenaMinY + 6f, (float)rng.NextDouble());
            }
            else
            {
                x = Mathf.Lerp(arenaMinX, arenaMaxX, (float)rng.NextDouble());
                y = Mathf.Lerp(arenaMaxY - 6f, arenaMaxY, (float)rng.NextDouble());
            }

            Vector2 point = new Vector2(x, y);
            if (point.sqrMagnitude >= clearRadius * clearRadius)
                return point;
        }

        return new Vector2(arenaMaxX - 3f, arenaMaxY - 3f);
    }

    static SpriteRenderer CreateSprite(string name, Transform parent, Sprite sprite, Vector2 point, float scale, Color color, string layer, int order, bool lit)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(point.x, point.y, 0f);
        go.transform.localScale = Vector3.one * scale;
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingLayerName = layer;
        renderer.sortingOrder = order;
        if (lit && EffectSet.LitMaterial != null)
            renderer.sharedMaterial = EffectSet.LitMaterial;
        return renderer;
    }

    static Sprite SharedShadow()
    {
        if (sharedShadow != null)
            return sharedShadow;
        sharedShadow = MakeSoftCircle(32, true);
        return sharedShadow;
    }

    static Sprite SharedFog()
    {
        if (sharedFog != null)
            return sharedFog;
        sharedFog = MakeSoftCircle(64, true);
        return sharedFog;
    }

    static Sprite SharedParticle()
    {
        if (sharedParticle != null)
            return sharedParticle;
        sharedParticle = MakeSoftCircle(8, false);
        return sharedParticle;
    }

    static Sprite MakeSoftCircle(int size, bool squareFalloff)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[size * size];
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float radius = size * 0.48f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x - center.x) / radius;
                float ny = (y - center.y) / radius;
                float d = Mathf.Sqrt(nx * nx + ny * ny);
                float alpha = Mathf.Clamp01(1f - d);
                if (squareFalloff)
                    alpha *= alpha;
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return UnityEngine.Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
    }

    sealed class AmbientParticle
    {
        readonly Transform transform;
        readonly SpriteRenderer renderer;
        readonly Color baseColor;
        readonly float phase;
        readonly float speed;
        readonly Vector3 origin;

        public AmbientParticle(Transform target, SpriteRenderer spriteRenderer, Color color, float startPhase, float riseSpeed)
        {
            transform = target;
            renderer = spriteRenderer;
            baseColor = color;
            phase = startPhase;
            speed = riseSpeed;
            origin = target.position;
        }

        public void Tick(float dt)
        {
            if (transform == null || dt <= 0f)
                return;

            float t = Time.time * speed + phase;
            float y = Mathf.Repeat(t * 0.35f, 2.4f);
            float x = Mathf.Sin(t * 0.9f) * 0.35f;
            transform.position = origin + new Vector3(x, y - 0.6f, 0f);
            Color c = baseColor;
            c.a = baseColor.a * (0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin(t * 1.4f)));
            renderer.color = c;
        }
    }
}
