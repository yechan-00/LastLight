using UnityEngine;

public enum BossKind
{
    RuinSentinel,
    ShadowDevourer,
    LastGuardian
}

public class BossManager : MonoBehaviour
{
    public static BossManager Instance { get; private set; }
    public static bool CrowdHeld { get; private set; }

    BossAI active;
    BossKind pendingKind;
    Vector2 spawnPoint;
    float introTime = -1f;
    bool spriteShown;
    bool barShown;
    bool combatStarted;
    bool shook;

    public BossAI Active => active;
    public bool IntroRunning => introTime >= 0f;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
        CrowdHeld = false;
    }

    void Update()
    {
        if (introTime < 0f || !GameManager.GameplayActive)
            return;

        introTime += Time.deltaTime;
        if (BossWarningUI.Instance != null)
            BossWarningUI.Instance.SetMoment(introTime);

        if (!shook && introTime >= 1.5f)
        {
            shook = true;
            CameraFollow camera = FindAnyObjectByType<CameraFollow>();
            if (camera != null)
                camera.Shake(0.06f, 0.16f);
        }

        if (introTime >= 2f && active == null)
        {
            SummonMark();
            CreateBoss(false);
        }

        if (introTime >= 2.5f && !spriteShown && active != null)
        {
            spriteShown = true;
            active.RevealSprite();
        }

        if (introTime >= 3f && !barShown && active != null)
        {
            barShown = true;
            ShowBar();
        }

        if (introTime >= 3.5f && !combatStarted)
            FinishIntro();
    }

    public void BeginIntro(BossKind kind)
    {
        if (active != null || introTime >= 0f)
            return;

        pendingKind = kind;
        Transform player = Player();
        spawnPoint = player != null ? SpawnNear(player.position) : Vector2.zero;
        introTime = 0f;
        spriteShown = false;
        barShown = false;
        combatStarted = false;
        CrowdHeld = true;
        shook = false;
        if (BossWarningUI.Instance != null)
            BossWarningUI.Instance.Show(WarningTitle(kind), WarningDetail(kind));
    }

    public void ClearAll()
    {
        introTime = -1f;
        combatStarted = false;
        CrowdHeld = false;
        if (active != null)
            Destroy(active.gameObject);
        active = null;
        BossClone[] clones = FindObjectsByType<BossClone>(FindObjectsInactive.Include);
        for (int i = 0; i < clones.Length; i++)
        {
            if (clones[i] != null)
                Destroy(clones[i].gameObject);
        }

        BossShot[] shots = FindObjectsByType<BossShot>(FindObjectsInactive.Include);
        for (int i = 0; i < shots.Length; i++)
        {
            if (shots[i] != null)
                Destroy(shots[i].gameObject);
        }

        if (BossWarningUI.Instance != null)
            BossWarningUI.Instance.Hide();
        if (BossHealthBar.Instance != null)
            BossHealthBar.Instance.Hide();
        BossRewardChest.Clear();
    }

    void FinishIntro()
    {
        combatStarted = true;
        introTime = -1f;
        CrowdHeld = false;
        if (BossWarningUI.Instance != null)
            BossWarningUI.Instance.Hide();
        if (active != null)
        {
            active.BeginCombat();
            ShowBar();
        }
    }

    void ShowBar()
    {
        if (BossHealthBar.Instance == null || active == null)
            return;

        BossHealth health = active.GetComponent<BossHealth>();
        BossHealthBar.Instance.Show(BossName(pendingKind), BarColor(pendingKind));
        if (health != null)
            BossHealthBar.Instance.Set(health.Current, health.Max, health.Phase2);
    }

    void CreateBoss(bool fighting)
    {
        Sprite sprite = LoadSprite(pendingKind);
        GameObject boss = new GameObject(BossName(pendingKind));
        boss.transform.position = new Vector3(spawnPoint.x, spawnPoint.y, 0f);
        SpriteRenderer renderer = boss.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerName = "Characters";
        renderer.sortingOrder = 2;
        Material lit = EffectSet.LitMaterial;
        if (lit != null)
            renderer.sharedMaterial = lit;
        Rigidbody2D body = boss.AddComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        BoxCollider2D collider = boss.AddComponent<BoxCollider2D>();
        if (sprite != null)
        {
            Vector2 size = sprite.bounds.size;
            if (pendingKind == BossKind.ShadowDevourer)
                collider.size = new Vector2(size.x * 0.34f, size.y * 0.4f);
            else if (pendingKind == BossKind.LastGuardian)
                collider.size = new Vector2(size.x * 0.28f, size.y * 0.46f);
            else
                collider.size = new Vector2(size.x * 0.42f, size.y * 0.48f);
        }

        EnemyHealth enemy = boss.AddComponent<EnemyHealth>();
        BossHealth health = boss.AddComponent<BossHealth>();
        health.Setup(enemy, HealthFor(pendingKind), pendingKind == BossKind.LastGuardian ? 0.4f : 0.5f);
        health.Lock(true);
        BossAI brain = boss.AddComponent<BossAI>();
        boss.AddComponent<BossAttack>();
        BossVisualPolish polish = boss.AddComponent<BossVisualPolish>();
        polish.Setup(pendingKind, renderer);
        SpriteRenderer bodySprite = polish.BodySprite != null ? polish.BodySprite : renderer;
        brain.Bind(pendingKind, health, enemy, bodySprite, collider, SpeedFor(pendingKind), Accent(pendingKind), PhaseTint(pendingKind), ScoreFor(pendingKind));
        brain.RetargetSprite(bodySprite);
        brain.SetPlayer(Player());
        health.PhaseChanged += () =>
        {
            if (BossHealthBar.Instance != null)
                BossHealthBar.Instance.Set(health.Current, health.Max, true);
        };
        enemy.HealthChanged += (current, max) =>
        {
            if (BossHealthBar.Instance != null)
                BossHealthBar.Instance.Set(current, max, health.Phase2);
            if (current <= 0 && BossHealthBar.Instance != null)
                BossHealthBar.Instance.Hide();
        };
        EnemySpawner spawner = FindAnyObjectByType<EnemySpawner>();
        if (spawner != null)
            spawner.Register(enemy);
        active = brain;
        if (fighting)
            brain.BeginCombat();
    }

    void SummonMark()
    {
        if (EffectSet.Instance != null && EffectSet.Instance.WarningFrames != null && EffectSet.Instance.WarningFrames.Length > 0)
        {
            float fps = EffectSet.Instance.WarningFrames.Length / 0.45f;
            OneShotEffect.Play(EffectSet.Instance.WarningFrames, spawnPoint, fps, 1.4f, false, null, Accent(pendingKind), 8, false);
        }
    }

    static Sprite LoadSprite(BossKind kind)
    {
        string name = kind == BossKind.ShadowDevourer
            ? "Bosses/Boss_ShadowDevourer"
            : kind == BossKind.LastGuardian ? "Bosses/Boss_LastGuardian" : "Bosses/Boss_RuinSentinel";
        return Resources.Load<Sprite>(name);
    }

    static Transform Player()
    {
        PlayerHealth health = PlayerHealth.FindPlayer();
        return health != null ? health.transform : null;
    }

    static Vector2 SpawnNear(Vector2 origin)
    {
        CameraFollow camera = FindAnyObjectByType<CameraFollow>();
        float minX = camera != null ? camera.ArenaMinX + 1.8f : -28f;
        float maxX = camera != null ? camera.ArenaMaxX - 1.8f : 28f;
        float minY = camera != null ? camera.ArenaMinY + 1.8f : -18f;
        float maxY = camera != null ? camera.ArenaMaxY - 1.8f : 18f;
        Vector2 best = origin + Vector2.right * 7f;
        float bestDistance = 0f;
        for (int i = 0; i < 16; i++)
        {
            float angle = (22.5f * i) * Mathf.Deg2Rad;
            float distance = i % 2 == 0 ? 7f : 6.2f;
            Vector2 point = origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
            point.x = Mathf.Clamp(point.x, minX, maxX);
            point.y = Mathf.Clamp(point.y, minY, maxY);
            float gap = (point - origin).magnitude;
            if (gap >= 6f)
                return point;
            if (gap > bestDistance)
            {
                bestDistance = gap;
                best = point;
            }
        }

        return best;
    }

    public static string BossName(BossKind kind)
    {
        if (kind == BossKind.ShadowDevourer)
            return "그림자 포식자";
        if (kind == BossKind.LastGuardian)
            return "최후의 수호자";
        return "폐허의 파수꾼";
    }

    static string WarningTitle(BossKind kind)
    {
        if (kind == BossKind.ShadowDevourer)
            return "위험";
        if (kind == BossKind.LastGuardian)
            return "최종 위협";
        return "경고";
    }

    static string WarningDetail(BossKind kind)
    {
        if (kind == BossKind.ShadowDevourer)
            return "그림자 포식자가 깨어났습니다";
        if (kind == BossKind.LastGuardian)
            return "최후의 수호자가 모습을 드러냅니다";
        return "폐허의 파수꾼이 다가옵니다";
    }

    static int HealthFor(BossKind kind)
    {
        if (kind == BossKind.ShadowDevourer)
            return 180;
        if (kind == BossKind.LastGuardian)
            return 300;
        return 100;
    }

    static float SpeedFor(BossKind kind)
    {
        if (kind == BossKind.ShadowDevourer)
            return 2.2f;
        if (kind == BossKind.LastGuardian)
            return 1.6f;
        return 1.5f;
    }

    static int ScoreFor(BossKind kind)
    {
        if (kind == BossKind.ShadowDevourer)
            return 800;
        if (kind == BossKind.LastGuardian)
            return 1200;
        return 500;
    }

    static Color Accent(BossKind kind)
    {
        if (kind == BossKind.ShadowDevourer)
            return new Color(0.62f, 0.28f, 1f, 1f);
        if (kind == BossKind.LastGuardian)
            return new Color(0.4f, 0.95f, 1f, 1f);
        return new Color(1f, 0.28f, 0.22f, 1f);
    }

    static Color PhaseTint(BossKind kind)
    {
        if (kind == BossKind.ShadowDevourer)
            return new Color(0.85f, 0.45f, 1f, 1f);
        if (kind == BossKind.LastGuardian)
            return new Color(0.7f, 1f, 0.95f, 1f);
        return new Color(1f, 0.46f, 0.42f, 1f);
    }

    static Color BarColor(BossKind kind)
    {
        if (kind == BossKind.ShadowDevourer)
            return new Color(0.62f, 0.28f, 1f, 1f);
        if (kind == BossKind.LastGuardian)
            return new Color(0.95f, 0.78f, 0.28f, 1f);
        return new Color(0.86f, 0.16f, 0.16f, 1f);
    }
}
