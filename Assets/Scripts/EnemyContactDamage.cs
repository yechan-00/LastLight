using UnityEngine;

public class EnemyContactDamage : MonoBehaviour
{
    [SerializeField] int contactDamage = 1;

    void OnCollisionEnter2D(Collision2D collision)
    {
        TryDamage(collision.collider);
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        TryDamage(collision.collider);
    }

    void TryDamage(Collider2D other)
    {
        if (!GameManager.GameplayActive || BossManager.CrowdHeld || other == null)
            return;

        PlayerHealth health = other.GetComponent<PlayerHealth>();
        if (health == null)
            return;

        health.TakeDamage(contactDamage);

        EnemyVisualPolish visual = GetComponent<EnemyVisualPolish>();
        if (visual != null)
        {
            Vector2 toward = (Vector2)other.transform.position - (Vector2)transform.position;
            visual.NotifyContactBump(toward);
        }
    }
}
