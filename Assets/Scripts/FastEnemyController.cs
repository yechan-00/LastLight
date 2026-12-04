using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class FastEnemyController : MonoBehaviour
{
    public enum Phase
    {
        Chase,
        Windup,
        Dash,
        Recovery
    }

    [SerializeField] Transform player;
    [SerializeField] float moveSpeed = 3.5f;
    [SerializeField] float dashRange = 4f;
    [SerializeField] float dashSpeed = 8f;
    [SerializeField] float dashDuration = 0.35f;
    [SerializeField] float dashCooldown = 3f;
    [SerializeField] float windupDuration = 0.25f;
    [SerializeField] float recoveryDuration = 0.5f;
    [SerializeField] float recoverySpeedMultiplier = 0.45f;
    [SerializeField] Color windupColor = new Color(1f, 0.72f, 0.28f, 1f);

    Rigidbody2D body;
    SpriteRenderer spriteRenderer;
    Color baseColor = Color.white;
    Phase phase = Phase.Chase;
    float phaseTime;
    float nextDashTime;
    Vector2 dashDirection = Vector2.right;

    public Phase CurrentPhase => phase;
    public float MoveSpeed => moveSpeed;
    public float DashSpeed => dashSpeed;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null)
            baseColor = spriteRenderer.color;
        FindPlayer();
    }

    void OnDisable()
    {
        RestoreColor();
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
        Vector2 toward = distance > Mathf.Epsilon ? toPlayer / distance : Vector2.zero;

        if (phase == Phase.Chase && Time.time >= nextDashTime && distance <= dashRange && toward.sqrMagnitude > 0f)
            BeginWindup();

        if (phase == Phase.Windup)
        {
            body.linearVelocity = Vector2.zero;
            phaseTime += Time.fixedDeltaTime;
            if (phaseTime >= windupDuration)
                BeginDash(toward.sqrMagnitude > 0f ? toward : dashDirection);
            return;
        }

        if (phase == Phase.Dash)
        {
            body.linearVelocity = dashDirection * dashSpeed;
            phaseTime += Time.fixedDeltaTime;
            if (phaseTime >= dashDuration)
                BeginRecovery();
            return;
        }

        if (phase == Phase.Recovery)
        {
            body.linearVelocity = toward * (moveSpeed * recoverySpeedMultiplier);
            phaseTime += Time.fixedDeltaTime;
            if (phaseTime >= recoveryDuration)
                phase = Phase.Chase;
            return;
        }

        body.linearVelocity = toward * moveSpeed;
    }

    void BeginWindup()
    {
        phase = Phase.Windup;
        phaseTime = 0f;
        if (spriteRenderer != null)
            spriteRenderer.color = windupColor;
        if (EffectSet.Instance != null)
            OneShotEffect.Play(EffectSet.Instance.WarningFrames, transform.position, 8f, 1.25f, false, null);
    }

    void BeginDash(Vector2 direction)
    {
        dashDirection = direction.sqrMagnitude > 0f ? direction.normalized : Vector2.right;
        phase = Phase.Dash;
        phaseTime = 0f;
        nextDashTime = Time.time + dashCooldown;
        body.linearVelocity = dashDirection * dashSpeed;
        RestoreColor();
    }

    void BeginRecovery()
    {
        phase = Phase.Recovery;
        phaseTime = 0f;
        RestoreColor();
    }

    void RestoreColor()
    {
        if (spriteRenderer != null)
            spriteRenderer.color = baseColor;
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
