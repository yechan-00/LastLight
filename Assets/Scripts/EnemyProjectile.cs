using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyProjectile : MonoBehaviour
{
    [SerializeField] float speed = 6f;
    [SerializeField] float lifetime = 4f;
    [SerializeField] int damage = 1;

    Rigidbody2D body;
    bool hasHit;
    bool holding;
    Vector2 heldVelocity;

    public int Damage => damage;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    void FixedUpdate()
    {
        if (body == null)
            return;

        if (BossManager.CrowdHeld)
        {
            if (!holding)
            {
                heldVelocity = body.linearVelocity;
                holding = true;
            }

            body.linearVelocity = Vector2.zero;
            return;
        }

        if (holding)
        {
            body.linearVelocity = heldVelocity;
            holding = false;
        }

        if (GameManager.Instance == null)
            return;

        GameState state = GameManager.Instance.State;
        if (state == GameState.Playing || state == GameState.Paused || state == GameState.LevelUp)
            return;

        body.linearVelocity = Vector2.zero;
    }

    public void Launch(Vector2 direction)
    {
        Vector2 normalized = direction.sqrMagnitude > 0f ? direction.normalized : Vector2.right;
        body.linearVelocity = normalized * speed;
        Destroy(gameObject, lifetime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (hasHit || other == null)
            return;

        if (other.GetComponentInParent<EnemyHealth>() != null)
            return;

        if (other.GetComponent<EnemyProjectile>() != null)
            return;

        if (other.GetComponent<ProjectileController>() != null)
            return;

        if (other.GetComponentInParent<PickupItem>() != null)
            return;

        hasHit = true;

        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
            col.enabled = false;

        body.linearVelocity = Vector2.zero;

        PlayerHealth player = other.GetComponent<PlayerHealth>();
        if (player == null)
            player = other.GetComponentInParent<PlayerHealth>();
        if (player != null)
            player.TakeDamage(damage);

        Destroy(gameObject);
    }
}
