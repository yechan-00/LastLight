using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] float moveSpeed = 5f;

    Rigidbody2D body;
    Vector2 moveDirection;
    float baseMoveSpeed;

    public float MoveSpeed => moveSpeed;
    public float BaseMoveSpeed => baseMoveSpeed;

    public void SetMoveSpeed(float value)
    {
        moveSpeed = value < 0f ? 0f : value;
    }

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        baseMoveSpeed = moveSpeed;
    }

    void Update()
    {
        if (!GameManager.GameplayActive)
        {
            moveDirection = Vector2.zero;
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            moveDirection = Vector2.zero;
            return;
        }

        float x = 0f;
        float y = 0f;

        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
        {
            x -= 1f;
        }

        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
        {
            x += 1f;
        }

        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
        {
            y -= 1f;
        }

        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
        {
            y += 1f;
        }

        Vector2 input = new Vector2(x, y);
        moveDirection = input.sqrMagnitude > 0f ? input.normalized : Vector2.zero;
    }

    void FixedUpdate()
    {
        if (!GameManager.GameplayActive)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        body.linearVelocity = moveDirection * moveSpeed;
    }
}
