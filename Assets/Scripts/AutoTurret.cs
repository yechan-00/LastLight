using UnityEngine;

public class AutoTurret : SecondaryWeaponController
{
    const float FireInterval = 1.2f;
    const float AttackRadius = 7f;
    const float ProjectileSpeed = 10f;
    const int BaseDamage = 1;

    static readonly float[] DeployIntervals = { 10f, 8f, 6f };
    static readonly float[] Lifetimes = { 5f, 6f, 7f };
    static readonly float[] DamageMultipliers = { 1f, 1.25f, 1.5f };

    DeployedTurret active;
    EnemySpawner spawner;
    float combatTime;
    float lastDeployAt;
    bool deployedOnce;

    public bool HasTurret => active != null;
    public float CombatTime => combatTime;
    public float DeploymentInterval => ValueFor(DeployIntervals);
    public float TurretLifetime => ValueFor(Lifetimes);
    public float DamageMultiplier => ValueFor(DamageMultipliers);
    public float ShotInterval => FireInterval;
    public float Range => AttackRadius;
    public Vector3 TurretPosition => active != null ? active.transform.position : Vector3.zero;

    public string StatusLabel
    {
        get
        {
            if (active != null)
                return "작동 중";
            if (!deployedOnce || combatTime >= lastDeployAt + DeploymentInterval)
                return "준비됨";
            return "재사용 대기";
        }
    }

    protected override void OnLevelChanged()
    {
    }

    void Update()
    {
        if (!CombatActive)
            return;

        combatTime += Time.deltaTime;
        if (active != null)
            active.Tick(combatTime);

        if (active != null)
            return;

        if (!deployedOnce || combatTime >= lastDeployAt + DeploymentInterval)
            Deploy();
    }

    void Deploy()
    {
        if (active != null)
            return;

        lastDeployAt = combatTime;
        deployedOnce = true;
        GameObject turret = new GameObject("DeployedTurret");
        turret.transform.position = DeployPosition();
        active = turret.AddComponent<DeployedTurret>();
        active.Begin(this, combatTime);
    }

    Vector3 DeployPosition()
    {
        Vector2 point = transform.position;
        CameraFollow cameraFollow = FindAnyObjectByType<CameraFollow>();
        if (cameraFollow != null)
        {
            point.x = Mathf.Clamp(point.x, cameraFollow.ArenaMinX, cameraFollow.ArenaMaxX);
            point.y = Mathf.Clamp(point.y, cameraFollow.ArenaMinY, cameraFollow.ArenaMaxY);
        }

        return new Vector3(point.x, point.y, 0f);
    }

    public void NotifyFinished(DeployedTurret turret)
    {
        if (active == turret)
            active = null;
    }

    public EnemyHealth FindTarget(Vector2 origin)
    {
        if (spawner == null)
            spawner = FindAnyObjectByType<EnemySpawner>();
        return SecondaryTargeting.Nearest(spawner, origin, AttackRadius, null);
    }

    public int NextDamage(ref float bank)
    {
        bank += BaseDamage * DamageMultiplier;
        int dealt = Mathf.FloorToInt(bank + 0.0001f);
        if (dealt < 1)
            dealt = 1;
        bank -= dealt;
        return dealt;
    }

    public GameObject ProjectilePrefab
    {
        get
        {
            PlayerAttack attack = GetComponent<PlayerAttack>();
            return attack != null ? attack.ProjectilePrefab : null;
        }
    }

    public Collider2D[] PlayerColliders => GetComponents<Collider2D>();

    public Sprite TurretSprite => Definition != null ? Definition.icon : null;

    public float FireEvery => FireInterval;

    public float ShotSpeed => ProjectileSpeed;

    void OnDestroy()
    {
        if (active != null)
            Destroy(active.gameObject);

        TurretShot[] shots = FindObjectsByType<TurretShot>(FindObjectsInactive.Include);
        for (int i = 0; i < shots.Length; i++)
        {
            if (shots[i] != null)
                Destroy(shots[i].gameObject);
        }
    }

    float ValueFor(float[] table)
    {
        int index = Mathf.Clamp(Level - 1, 0, table.Length - 1);
        return table[index];
    }
}
