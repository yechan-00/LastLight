using UnityEngine;

/// <summary>
/// Shared vision falloff from PlayerLight.VisionRadius. Visual-only; does not touch AI/physics.
/// </summary>
public static class VisionPresence
{
    public const float DefaultSoftEdge = 1.0f;

    public static float SoftEdge { get; set; } = DefaultSoftEdge;

    public static Vector2 Origin
    {
        get
        {
            PlayerLight light = PlayerLight.Instance;
            return light != null ? (Vector2)light.transform.position : Vector2.zero;
        }
    }

    public static float Radius
    {
        get
        {
            PlayerLight light = PlayerLight.Instance;
            return light != null ? Mathf.Max(0.05f, light.VisionRadius) : 99f;
        }
    }

    public static float VisibilityAt(Vector2 worldPosition)
    {
        PlayerLight light = PlayerLight.Instance;
        if (light == null)
            return 1f;

        float radius = Mathf.Max(0.05f, light.VisionRadius);
        float distance = Vector2.Distance(light.transform.position, worldPosition);
        float soft = Mathf.Clamp(SoftEdge, 0.05f, radius);
        float inner = radius - soft;
        if (distance <= inner)
            return 1f;
        if (distance >= radius)
            return 0f;

        float t = (distance - inner) / soft;
        // Smoothstep for softer pop-in at the rim.
        t = Mathf.Clamp01(t);
        return 1f - (t * t * (3f - 2f * t));
    }

    public static bool IsVisible(Vector2 worldPosition, float threshold = 0.02f)
    {
        return VisibilityAt(worldPosition) > threshold;
    }
}
