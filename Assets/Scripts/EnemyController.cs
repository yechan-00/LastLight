using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyController : MonoBehaviour
{
    [SerializeField] Transform player;
    [SerializeField] float moveSpeed = 2.5f;

    Rigidbody2D body;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    public void SetMoveSpeed(float value)
    {
        moveSpeed = value < 0f ? 0f : value;
    }

    void FindPlayer()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.Find("Player");
            if (playerObject != null)
                player = playerObject.transform;
        }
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

        Vector2 enemyPosition = body.position;
        Vector2 playerPosition = player.position;
        Vector2 direction = playerPosition - enemyPosition;

        if (direction.sqrMagnitude <= Mathf.Epsilon)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 normalizedDirection = direction.normalized;
        Vector2 velocity = normalizedDirection * moveSpeed;
        body.linearVelocity = velocity;
    }
}
