using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class RangedEnemyController : MonoBehaviour
{
    [SerializeField] Transform player;
    [SerializeField] GameObject projectilePrefab;
    [SerializeField] float moveSpeed = 2f;
    [SerializeField] float preferredDistance = 5f;
    [SerializeField] float tooCloseDistance = 3.5f;
    [SerializeField] float tooFarDistance = 6.5f;
    [SerializeField] float fireInterval = 2f;
    [SerializeField] float strafeSpeedMultiplier = 0.55f;
    [SerializeField] float spawnClearance = 0.95f;

    Rigidbody2D body;
    float fireTimer;
    float strafeTimer;
    int strafeSign = 1;

    public float MoveSpeed => moveSpeed;
    public float FireInterval => fireInterval;
    public float DistanceToPlayer
    {
        get
        {
            if (player == null || body == null)
                return 0f;
            return Vector2.Distance(body.position, player.position);
        }
    }

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        strafeSign = Random.value < 0.5f ? -1 : 1;
        FindPlayer();
    }

    void Update()
    {
        if (!GameManager.GameplayActive || BossManager.CrowdHeld)
            return;

        if (player == null)
            FindPlayer();
        if (player == null || projectilePrefab == null)
            return;

        fireTimer += Time.deltaTime;
        if (fireTimer < fireInterval)
            return;

        fireTimer = 0f;
        Fire();
    }

    void FixedUpdate()
    {
        if (!GameManager.GameplayActive || BossManager.CrowdHeld)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        if (player == null)
            FindPlayer();
        if (player == null)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 position = body.position;
        Vector2 toPlayer = (Vector2)player.position - position;
        float distance = toPlayer.magnitude;
        if (distance <= Mathf.Epsilon)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 toward = toPlayer / distance;
        if (distance <= tooCloseDistance)
        {
            body.linearVelocity = -toward * moveSpeed;
            return;
        }

        if (distance >= tooFarDistance)
        {
            body.linearVelocity = toward * moveSpeed;
            return;
        }

        strafeTimer += Time.fixedDeltaTime;
        if (strafeTimer >= 1.4f)
        {
            strafeTimer = 0f;
            strafeSign = -strafeSign;
        }

        Vector2 side = new Vector2(-toward.y, toward.x) * strafeSign;
        float drift = distance - preferredDistance;
        Vector2 adjust = -toward * Mathf.Clamp(drift, -0.35f, 0.35f);
        body.linearVelocity = (side * strafeSpeedMultiplier + adjust).normalized * moveSpeed * strafeSpeedMultiplier;
    }

    void Fire()
    {
        Vector2 origin = body.position;
        Vector2 target = player.position;
        Vector2 direction = target - origin;
        if (direction.sqrMagnitude <= Mathf.Epsilon)
            direction = Vector2.right;
        direction.Normalize();

        Vector2 spawnPosition = origin + direction * spawnClearance;
        GameObject shot = Instantiate(projectilePrefab, spawnPosition, Quaternion.identity);
        EnemyProjectile projectile = shot.GetComponent<EnemyProjectile>();
        if (projectile != null)
            projectile.Launch(direction);

        EnemyVisualPolish visual = GetComponent<EnemyVisualPolish>();
        if (visual != null)
            visual.NotifyRangedFire(direction);

        Collider2D shotCollider = shot.GetComponent<Collider2D>();
        Collider2D[] ownColliders = GetComponents<Collider2D>();
        if (shotCollider != null)
        {
            for (int i = 0; i < ownColliders.Length; i++)
            {
                if (ownColliders[i] != null)
                    Physics2D.IgnoreCollision(shotCollider, ownColliders[i]);
            }
        }
    }

    void FindPlayer()
    {
        if (player != null)
            return;

        GameObject playerObject = GameObject.Find("Player");
        if (playerObject != null)
            player = playerObject.transform;
    }
}
