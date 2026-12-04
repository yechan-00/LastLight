using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] float smoothTime = 0.15f;
    [SerializeField] float arenaMinX = -30f;
    [SerializeField] float arenaMaxX = 30f;
    [SerializeField] float arenaMinY = -20f;
    [SerializeField] float arenaMaxY = 20f;

    Camera view;
    Vector3 smoothVelocity;
    bool hasSnap;
    float shakeUntil;
    float shakeMagnitude;

    public void Shake(float magnitude, float duration)
    {
        shakeMagnitude = magnitude > 0f ? magnitude : 0f;
        shakeUntil = Time.unscaledTime + Mathf.Max(0.01f, duration);
    }

    public float ArenaMinX => arenaMinX;
    public float ArenaMaxX => arenaMaxX;
    public float ArenaMinY => arenaMinY;
    public float ArenaMaxY => arenaMaxY;

    void Awake()
    {
        view = GetComponent<Camera>();
        FindTarget();
    }

    void LateUpdate()
    {
        if (target == null)
            FindTarget();
        if (target == null || view == null)
            return;

        Vector3 desired = ClampFocus(target.position, view.orthographicSize, view.aspect);
        if (!hasSnap)
        {
            Apply(desired);
            hasSnap = true;
            return;
        }

        Vector3 current = transform.position;
        Vector3 next = Vector3.SmoothDamp(current, desired, ref smoothVelocity, smoothTime);
        next.z = -10f;
        if (Time.unscaledTime < shakeUntil && shakeMagnitude > 0f)
        {
            Vector2 offset = Random.insideUnitCircle * shakeMagnitude;
            next.x += offset.x;
            next.y += offset.y;
        }

        transform.position = next;
        transform.rotation = Quaternion.identity;
    }

    public void SnapToTarget()
    {
        if (view == null)
            view = GetComponent<Camera>();
        FindTarget();
        if (target == null || view == null)
            return;

        smoothVelocity = Vector3.zero;
        Apply(ClampFocus(target.position, view.orthographicSize, view.aspect));
        hasSnap = true;
    }

    public static Vector3 ClampFocus(Vector3 focus, float orthographicSize, float aspect, float minX, float maxX, float minY, float maxY)
    {
        float halfHeight = Mathf.Max(0.01f, orthographicSize);
        float halfWidth = halfHeight * Mathf.Max(0.01f, aspect);
        float left = minX + halfWidth;
        float right = maxX - halfWidth;
        float bottom = minY + halfHeight;
        float top = maxY - halfHeight;

        float x = left > right ? (minX + maxX) * 0.5f : Mathf.Clamp(focus.x, left, right);
        float y = bottom > top ? (minY + maxY) * 0.5f : Mathf.Clamp(focus.y, bottom, top);
        return new Vector3(x, y, -10f);
    }

    Vector3 ClampFocus(Vector3 focus, float orthographicSize, float aspect)
    {
        return ClampFocus(focus, orthographicSize, aspect, arenaMinX, arenaMaxX, arenaMinY, arenaMaxY);
    }

    void Apply(Vector3 position)
    {
        position.z = -10f;
        transform.position = position;
        transform.rotation = Quaternion.identity;
    }

    void FindTarget()
    {
        if (target != null)
            return;

        GameObject player = GameObject.Find("Player");
        if (player != null)
            target = player.transform;
    }
}
