using UnityEngine;

public class PlayerSpriteAnimator : MonoBehaviour
{
    [SerializeField] SpriteRenderer target;
    [SerializeField] Sprite[] idleFrames;
    [SerializeField] Sprite[] moveFrames;
    [SerializeField] Sprite[] shootFrames;
    [SerializeField] Sprite[] hurtFrames;
    [SerializeField] Sprite[] deathFrames;
    [SerializeField] float framesPerSecond = 10f;

    PlayerHealth health;
    Rigidbody2D body;
    WeaponAim aim;
    float timer;
    int frame;
    float shootUntil;
    int deathFrame;
    int facing;

    public int Facing => facing;

    public void NotifyShot()
    {
        if (IsMoving)
            return;

        shootUntil = Time.time + 0.16f;
        frame = 0;
        timer = 0f;
    }

    void Awake()
    {
        health = GetComponent<PlayerHealth>();
        body = GetComponent<Rigidbody2D>();
        aim = GetComponentInChildren<WeaponAim>();
        if (target == null)
        {
            Transform visual = transform.Find("Visual/CharacterSprite");
            if (visual != null)
                target = visual.GetComponent<SpriteRenderer>();
        }
    }

    void LateUpdate()
    {
        if (target == null)
            return;

        bool playing = GameManager.Instance != null && GameManager.Instance.State == GameState.Playing;
        bool dead = health != null && health.CurrentHealth <= 0;
        if (!playing && !dead)
        {
            Show(idleFrames, 0);
            return;
        }

        if (dead)
        {
            if (deathFrames == null || deathFrames.Length == 0)
                return;

            timer += Time.deltaTime;
            if (timer >= FrameTime && deathFrame < deathFrames.Length - 1)
            {
                timer = 0f;
                deathFrame++;
            }

            target.sprite = deathFrames[deathFrame];
            ApplyFacing();
            return;
        }

        Sprite[] clip = ChooseClip();
        if (clip == null || clip.Length == 0)
            return;

        timer += Time.deltaTime;
        if (timer >= FrameTime)
        {
            timer = 0f;
            frame++;
        }

        target.sprite = clip[frame % clip.Length];
        ApplyFacing();
    }

    void ApplyFacing()
    {
        Vector2 direction = Vector2.zero;
        if (aim != null && aim.HasAim)
            direction = aim.AimDirection;
        else if (body != null && body.linearVelocity.sqrMagnitude > 0.05f)
            direction = body.linearVelocity;

        if (direction.sqrMagnitude <= 0.0001f)
            return;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        if (angle < 0f)
            angle += 360f;

        facing = Mathf.RoundToInt(angle / 45f) % 8;
        if (facing == 2 || facing == 6 || target == null)
            return;

        target.flipX = facing >= 3 && facing <= 5;
    }

    Sprite[] ChooseClip()
    {
        if (health != null && health.IsInvincible && hurtFrames != null && hurtFrames.Length > 0)
            return hurtFrames;
        if (IsMoving && moveFrames != null && moveFrames.Length > 0)
            return moveFrames;
        if (Time.time < shootUntil && shootFrames != null && shootFrames.Length > 0)
            return shootFrames;
        return idleFrames;
    }

    bool IsMoving => body != null && body.linearVelocity.sqrMagnitude > 0.05f;

    void Show(Sprite[] clip, int index)
    {
        if (clip == null || clip.Length == 0)
            return;
        target.sprite = clip[Mathf.Clamp(index, 0, clip.Length - 1)];
    }

    float FrameTime => framesPerSecond <= 0f ? 0.1f : 1f / framesPerSecond;
}
