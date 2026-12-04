using System.Collections.Generic;
using UnityEngine;

public class BossClone : MonoBehaviour
{
    float life = 6f;

    void Update()
    {
        if (!GameManager.GameplayActive)
            return;

        life -= Time.deltaTime;
        if (life <= 0f)
            Destroy(gameObject);
    }
}

public class BossAI : MonoBehaviour
{
    enum Step
    {
        Chase,
        Telegraph,
        Act,
        Recover,
        Dead
    }

    const int CloneCapPhase1 = 1;
    const int CloneCapPhase2 = 2;

    BossKind kind;
    BossHealth health;
    BossAttack attack;
    EnemyHealth body;
    Rigidbody2D rigidbody;
    SpriteRenderer renderer;
    Collider2D solid;
    Transform player;
    Color accent = Color.red;
    Color phaseColor = Color.white;
    float moveSpeed = 1.5f;
    int score = 500;
    Step step = Step.Chase;
    float stepTime;
    float chaseTime = 1.1f;
    int patternIndex;
    string pattern = "Chase";
    bool phase2;
    bool dying;
    bool chestSpawned;
    Vector2 lockedAim = Vector2.right;
    GameObject telegraph;
    float actDuration = 0.5f;
    float recoverDuration = 1f;
    readonly List<BossClone> clones = new List<BossClone>();
    readonly List<Vector2> zonePoints = new List<Vector2>();
    float zoneRadius = 1.15f;
    float laserAngle;
    float laserSweep;
    bool laserHit;
    bool explosionPlayed;

    public string Pattern => pattern;
    public BossKind Kind => kind;
    public bool Fighting { get; private set; }
    public bool Dying => dying;
    public bool Telegraphing => step == Step.Telegraph;
    public bool Acting => step == Step.Act;

    public void Bind(BossKind bossKind, BossHealth bossHealth, EnemyHealth enemy, SpriteRenderer spriteRenderer, Collider2D collider, float speed, Color accentColor, Color phaseTint, int scoreReward)
    {
        kind = bossKind;
        health = bossHealth;
        body = enemy;
        renderer = spriteRenderer;
        solid = collider;
        moveSpeed = speed;
        accent = accentColor;
        phaseColor = phaseTint;
        score = scoreReward;
        attack = GetComponent<BossAttack>();
        if (attack == null)
            attack = gameObject.AddComponent<BossAttack>();
        rigidbody = GetComponent<Rigidbody2D>();
        health.PhaseChanged += OnPhase;
        health.Died += BeginDeath;
        Fighting = false;
        if (solid != null)
            solid.enabled = false;
        if (renderer != null)
            renderer.enabled = false;
    }

    public void RetargetSprite(SpriteRenderer spriteRenderer)
    {
        if (spriteRenderer != null)
            renderer = spriteRenderer;
    }

    public void SetPlayer(Transform target)
    {
        player = target;
    }

    public void RevealSprite()
    {
        if (renderer != null)
            renderer.enabled = true;
        BossVisualPolish polish = GetComponent<BossVisualPolish>();
        if (polish != null)
            polish.NotifyRevealed();
    }

    public void BeginCombat()
    {
        Fighting = true;
        if (solid != null)
            solid.enabled = true;
        if (health != null)
            health.Lock(false);
        step = Step.Chase;
        stepTime = 0f;
        pattern = "Chase";
    }

    void Update()
    {
        if (!GameManager.GameplayActive)
            return;

        if (dying)
        {
            TickDeath();
            return;
        }

        if (!Fighting || player == null)
            return;

        stepTime += Time.deltaTime;
        if (step == Step.Chase && (stepTime >= chaseTime || NearPlayer()))
            StartPattern();
        else if (step == Step.Telegraph)
            TickTelegraph();
        else if (step == Step.Act)
            TickAct();
        else if (step == Step.Recover && stepTime >= recoverDuration)
            BeginChase();
    }

    void FixedUpdate()
    {
        if (rigidbody == null)
            return;

        if (!Fighting || dying || !GameManager.GameplayActive || player == null)
        {
            rigidbody.linearVelocity = Vector2.zero;
            return;
        }

        if (step == Step.Act && (pattern == "Charge" || pattern == "ShadowCharge"))
        {
            rigidbody.linearVelocity = lockedAim * (kind == BossKind.ShadowDevourer ? 9f : 7f);
            if (solid != null)
                HitPlayerOnce(0.7f);
            return;
        }

        if (step == Step.Act && pattern == "Laser")
        {
            rigidbody.linearVelocity = Vector2.zero;
            return;
        }

        if (step != Step.Chase)
        {
            rigidbody.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 offset = (Vector2)player.position - rigidbody.position;
        float distance = offset.magnitude;
        if (distance <= HoldRange() || distance <= 0.05f)
        {
            rigidbody.linearVelocity = Vector2.zero;
            return;
        }

        rigidbody.linearVelocity = offset / distance * moveSpeed;
    }

    void StartPattern()
    {
        patternIndex++;
        if (kind == BossKind.RuinSentinel)
            pattern = patternIndex % 2 == 0 ? "Shockwave" : "Charge";
        else if (kind == BossKind.ShadowDevourer)
        {
            int slot = patternIndex % 3;
            pattern = slot == 0 ? "ShadowCharge" : slot == 1 ? "Clone" : "Blink";
        }
        else
        {
            int slot = patternIndex % 3;
            pattern = slot == 0 ? "Barrage" : slot == 1 ? "Laser" : "Zones";
        }

        step = Step.Telegraph;
        stepTime = 0f;
        lockedAim = AimAtPlayer();
        PrepareTelegraph();
    }

    void PrepareTelegraph()
    {
        attack.Clear();
        zonePoints.Clear();
        if (pattern == "Charge" || pattern == "ShadowCharge")
        {
            telegraph = attack.Line(rigidbody.position, lockedAim, 6.5f, 0.16f, LineColor(0.45f));
            actDuration = 0.5f;
            recoverDuration = pattern == "ShadowCharge" ? 1.2f : 1f;
        }
        else if (pattern == "Shockwave")
        {
            telegraph = attack.Circle(rigidbody.position, ShockRadius(), LineColor(0.4f));
            actDuration = 0.3f;
            recoverDuration = 0.9f;
        }
        else if (pattern == "Clone")
        {
            telegraph = attack.Circle(rigidbody.position, 1.1f, LineColor(0.55f));
            actDuration = 0.2f;
            recoverDuration = 0.7f;
        }
        else if (pattern == "Blink")
        {
            lockedAim = BlinkPoint();
            telegraph = attack.Circle(lockedAim, 0.8f, LineColor(0.6f));
            actDuration = 0.15f;
            recoverDuration = 0.55f;
            if (renderer != null)
                renderer.enabled = false;
            if (solid != null)
                solid.enabled = false;
        }
        else if (pattern == "Barrage")
        {
            telegraph = attack.Circle(rigidbody.position, 1.3f, LineColor(0.45f));
            actDuration = 0.15f;
            recoverDuration = 1.05f;
        }
        else if (pattern == "Laser")
        {
            laserAngle = Mathf.Atan2(lockedAim.y, lockedAim.x) * Mathf.Rad2Deg;
            laserSweep = phase2 ? 110f : 80f;
            laserHit = false;
            telegraph = attack.Line(rigidbody.position, lockedAim, 8f, 0.12f, LineColor(0.4f));
            actDuration = phase2 ? 0.85f : 1.2f;
            recoverDuration = 0.85f;
        }
        else
        {
            BuildZones();
            zoneRadius = phase2 ? 1.35f : 1.15f;
            for (int i = 0; i < zonePoints.Count; i++)
                attack.Circle(zonePoints[i], zoneRadius, LineColor(0.42f));
            actDuration = 0.25f;
            recoverDuration = 0.9f;
        }
    }

    void TickTelegraph()
    {
        float duration = TelegraphTime();
        if (pattern == "Charge" || pattern == "ShadowCharge")
        {
            lockedAim = AimAtPlayer();
            BossAttack.Point(telegraph, rigidbody.position, lockedAim, 6.5f, 0.16f);
        }
        else if (pattern == "Shockwave" && telegraph != null)
        {
            telegraph.transform.position = rigidbody.position;
        }

        if (stepTime < duration)
            return;

        if (pattern == "Charge" || pattern == "ShadowCharge")
            lockedAim = AimAtPlayer();
        step = Step.Act;
        stepTime = 0f;
        attack.Clear();
        telegraph = null;
        BeginActVisual();
    }

    void BeginActVisual()
    {
        if (pattern == "Shockwave")
        {
            attack.Circle(rigidbody.position, ShockRadius(), LineColor(0.9f));
            DamageRadius(rigidbody.position, ShockRadius());
        }
        else if (pattern == "Clone")
        {
            SpawnClone();
        }
        else if (pattern == "Blink")
        {
            Vector2 point = lockedAim;
            rigidbody.position = point;
            transform.position = point;
            if (renderer != null)
                renderer.enabled = true;
            if (solid != null)
                solid.enabled = true;
            attack.Circle(point, 0.7f, LineColor(0.85f));
        }
        else if (pattern == "Barrage")
        {
            FireBarrage();
        }
        else if (pattern == "Laser")
        {
            telegraph = attack.Line(rigidbody.position, AngleVector(laserAngle), 8f, 0.22f, LineColor(0.95f));
        }
        else if (pattern == "Zones")
        {
            for (int i = 0; i < zonePoints.Count; i++)
            {
                attack.Circle(zonePoints[i], zoneRadius, LineColor(0.92f));
                DamageRadius(zonePoints[i], zoneRadius);
            }
        }
    }

    void TickAct()
    {
        if (pattern == "Laser")
        {
            float duration = Mathf.Max(0.05f, actDuration);
            float t = Mathf.Clamp01(stepTime / duration);
            float angle = laserAngle + laserSweep * t;
            Vector2 direction = AngleVector(angle);
            BossAttack.Point(telegraph, rigidbody.position, direction, 8f, 0.22f);
            Vector2 end = rigidbody.position + direction * 8f;
            if (!laserHit && DistanceToSegment(player.position, rigidbody.position, end) <= 0.42f)
            {
                PlayerHealth victim = player.GetComponent<PlayerHealth>();
                if (victim != null)
                    victim.TakeDamage(1);
                laserHit = true;
            }
        }

        if (stepTime < actDuration)
            return;

        attack.Clear();
        telegraph = null;
        step = Step.Recover;
        stepTime = 0f;
        pattern = "Recover";
    }

    void BeginChase()
    {
        step = Step.Chase;
        stepTime = 0f;
        pattern = "Chase";
        chaseTime = kind == BossKind.ShadowDevourer && phase2 ? 0.55f : 0.9f;
    }

    float TelegraphTime()
    {
        if (pattern == "Charge")
            return phase2 ? 1f : 1.2f;
        if (pattern == "ShadowCharge")
            return 1f;
        if (pattern == "Shockwave" || pattern == "Laser")
            return 1.5f;
        if (pattern == "Zones")
            return 1.2f;
        if (pattern == "Blink")
            return 0.8f;
        if (pattern == "Barrage")
            return 0.7f;
        return 0.6f;
    }

    float ShockRadius()
    {
        return phase2 ? 3.5f : 3f;
    }

    float HoldRange()
    {
        if (kind == BossKind.LastGuardian)
            return 4.6f;
        return 2.3f;
    }

    bool NearPlayer()
    {
        if (kind == BossKind.LastGuardian)
            return false;
        return ((Vector2)player.position - rigidbody.position).sqrMagnitude <= HoldRange() * HoldRange();
    }

    void FireBarrage()
    {
        int count = phase2 ? 12 : 8;
        float gap = 90f;
        float aim = Mathf.Atan2(lockedAim.y, lockedAim.x) * Mathf.Rad2Deg;
        float gapCenter = aim + 70f;
        float span = 360f - gap;
        Color color = new Color(0.35f, 0.95f, 1f, 1f);
        for (int i = 0; i < count; i++)
        {
            float angle = (gapCenter + gap * 0.5f + span * (i / (float)count)) * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            attack.Fire(rigidbody.position + direction * 1.15f, direction, 5.5f, color);
        }
    }

    void SpawnClone()
    {
        PruneClones();
        int cap = phase2 ? CloneCapPhase2 : CloneCapPhase1;
        if (renderer == null || renderer.sprite == null)
            return;

        while (clones.Count < cap)
            CreateClone(clones.Count);
    }

    void CreateClone(int index)
    {
        Vector2 offset = index % 2 == 0 ? Vector2.right * 1.6f : Vector2.left * 1.6f;
        GameObject clone = new GameObject("BossClone");
        clone.transform.position = rigidbody.position + offset;
        clone.transform.localScale = Vector3.one * 0.62f;
        SpriteRenderer cloneRenderer = clone.AddComponent<SpriteRenderer>();
        cloneRenderer.sprite = renderer.sprite;
        cloneRenderer.color = new Color(0.65f, 0.4f, 1f, 0.85f);
        cloneRenderer.sortingLayerName = "Characters";
        cloneRenderer.sortingOrder = 1;
        Material lit = EffectSet.LitMaterial;
        if (lit != null)
            cloneRenderer.sharedMaterial = lit;
        Rigidbody2D cloneBody = clone.AddComponent<Rigidbody2D>();
        cloneBody.gravityScale = 0f;
        cloneBody.constraints = RigidbodyConstraints2D.FreezeRotation;
        CircleCollider2D collider = clone.AddComponent<CircleCollider2D>();
        collider.radius = 0.45f;
        EnemyHealth cloneHealth = clone.AddComponent<EnemyHealth>();
        cloneHealth.SetHealth(20);
        cloneHealth.SetRewards(0, 0);
        EnemyController controller = clone.AddComponent<EnemyController>();
        controller.SetMoveSpeed(1.6f);
        BossClone marker = clone.AddComponent<BossClone>();
        clones.Add(marker);
        EnemySpawner spawner = FindAnyObjectByType<EnemySpawner>();
        if (spawner != null)
            spawner.Register(cloneHealth);
    }

    Vector2 BlinkPoint()
    {
        Vector2 origin = player.position;
        for (int i = 0; i < 8; i++)
        {
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            Vector2 point = origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(4.2f, 6f);
            point = ClampArena(point);
            if ((point - origin).sqrMagnitude >= 1.8f * 1.8f)
                return point;
        }

        return ClampArena(origin + Vector2.left * 4.5f);
    }

    void BuildZones()
    {
        zonePoints.Clear();
        Vector2 origin = player.position;
        if (!phase2)
        {
            float[] angles = { 80f, 160f, 240f };
            for (int i = 0; i < angles.Length; i++)
                zonePoints.Add(ClampArena(origin + AngleVector(angles[i]) * 2.35f));
            return;
        }

        float[] tight = { -60f, -20f, 20f, 60f };
        for (int i = 0; i < tight.Length; i++)
            zonePoints.Add(ClampArena(origin + AngleVector(tight[i]) * 2.5f));
    }

    void DamageRadius(Vector2 center, float radius)
    {
        if (player == null)
            return;
        if (((Vector2)player.position - center).sqrMagnitude > radius * radius)
            return;
        PlayerHealth victim = player.GetComponent<PlayerHealth>();
        if (victim != null)
            victim.TakeDamage(1);
    }

    bool HitPlayerOnce(float radius)
    {
        if (player == null)
            return false;
        if (((Vector2)player.position - rigidbody.position).sqrMagnitude > radius * radius)
            return false;
        PlayerHealth victim = player.GetComponent<PlayerHealth>();
        if (victim == null)
            return false;
        victim.TakeDamage(1);
        return true;
    }

    void OnPhase()
    {
        phase2 = true;
        if (body != null)
            body.SetDisplayColor(phaseColor);
    }

    void BeginDeath()
    {
        if (dying)
            return;

        dying = true;
        Fighting = false;
        step = Step.Dead;
        stepTime = 0f;
        pattern = "Dead";
        if (rigidbody != null)
            rigidbody.linearVelocity = Vector2.zero;
        if (solid != null)
            solid.enabled = false;
        if (attack != null)
            attack.Clear();
        DestroyClones();
        CameraFollow camera = FindAnyObjectByType<CameraFollow>();
        if (camera != null)
            camera.Shake(0.12f, 0.22f);
    }

    void TickDeath()
    {
        stepTime += Time.deltaTime;
        if (renderer != null && stepTime > 0.15f && stepTime < 0.45f)
            renderer.color = Color.white;
        if (!explosionPlayed && stepTime >= 0.35f && EffectSet.Instance != null && EffectSet.Instance.ExplosionFrames != null)
        {
            explosionPlayed = true;
            float fps = EffectSet.Instance.ExplosionFrames.Length / 0.45f;
            OneShotEffect.Play(EffectSet.Instance.ExplosionFrames, transform.position, fps, 1.7f, false, null, accent, 12, false);
        }

        if (stepTime < 1.25f)
            return;

        if (renderer != null)
            renderer.enabled = false;
        if (!chestSpawned)
        {
            chestSpawned = true;
            if (GameManager.Instance != null)
                GameManager.Instance.AddScoreForEnemy(score);
            BossRewardChest.Spawn(transform.position);
        }

        if (stepTime >= 1.45f)
            Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (attack != null)
            attack.Clear();
        DestroyClones();
    }

    void DestroyClones()
    {
        for (int i = 0; i < clones.Count; i++)
        {
            if (clones[i] != null)
                Destroy(clones[i].gameObject);
        }

        clones.Clear();
    }

    void PruneClones()
    {
        for (int i = clones.Count - 1; i >= 0; i--)
        {
            if (clones[i] == null)
                clones.RemoveAt(i);
        }
    }

    Vector2 AimAtPlayer()
    {
        if (player == null || rigidbody == null)
            return Vector2.right;
        Vector2 aim = (Vector2)player.position - rigidbody.position;
        return aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.right;
    }

    Color LineColor(float alpha)
    {
        Color color = accent;
        color.a = alpha;
        return color;
    }

    static Vector2 AngleVector(float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
    }

    static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        Vector2 span = b - a;
        float length = span.sqrMagnitude;
        if (length <= 0.0001f)
            return Vector2.Distance(point, a);
        float t = Mathf.Clamp01(Vector2.Dot(point - a, span) / length);
        return Vector2.Distance(point, a + span * t);
    }

    static Vector2 ClampArena(Vector2 point)
    {
        CameraFollow camera = FindAnyObjectByType<CameraFollow>();
        float minX = camera != null ? camera.ArenaMinX + 1.4f : -28.5f;
        float maxX = camera != null ? camera.ArenaMaxX - 1.4f : 28.5f;
        float minY = camera != null ? camera.ArenaMinY + 1.4f : -18.5f;
        float maxY = camera != null ? camera.ArenaMaxY - 1.4f : 18.5f;
        point.x = Mathf.Clamp(point.x, minX, maxX);
        point.y = Mathf.Clamp(point.y, minY, maxY);
        return point;
    }
}
