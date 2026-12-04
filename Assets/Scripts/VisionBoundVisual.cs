using UnityEngine;

/// <summary>
/// Hides SpriteRenderers outside player vision without SetActive on the enemy root.
/// Soft-edge alpha uses a cached natural alpha so polish flashes/glow do not compound.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(200)]
public class VisionBoundVisual : MonoBehaviour
{
    [SerializeField] float hideThreshold = 0.02f;

    SpriteRenderer[] renderers = System.Array.Empty<SpriteRenderer>();
    float[] naturalAlpha = System.Array.Empty<float>();
    bool[] preferEnabled = System.Array.Empty<bool>();
    float lastVisibility = 1f;
    int refreshTimer;

    public float LastVisibility => lastVisibility;
    public bool IsHidden => lastVisibility <= hideThreshold;

    public static VisionBoundVisual Ensure(GameObject host)
    {
        if (host == null)
            return null;

        VisionBoundVisual bound = host.GetComponent<VisionBoundVisual>();
        if (bound == null)
            bound = host.AddComponent<VisionBoundVisual>();
        bound.RefreshRenderers();
        return bound;
    }

    void OnEnable()
    {
        RefreshRenderers();
    }

    void LateUpdate()
    {
        if (++refreshTimer >= 45)
        {
            refreshTimer = 0;
            RefreshRenderers();
        }

        ApplyVisibility(VisionPresence.VisibilityAt(transform.position));
    }

    public void RefreshRenderers()
    {
        renderers = GetComponentsInChildren<SpriteRenderer>(true);
        int count = renderers != null ? renderers.Length : 0;
        if (naturalAlpha == null || naturalAlpha.Length != count)
        {
            naturalAlpha = new float[count];
            preferEnabled = new bool[count];
            for (int i = 0; i < count; i++)
            {
                SpriteRenderer renderer = renderers[i];
                naturalAlpha[i] = renderer != null ? Mathf.Max(0.001f, renderer.color.a) : 1f;
                preferEnabled[i] = renderer == null || renderer.enabled;
            }
        }
        else
        {
            for (int i = 0; i < count; i++)
            {
                if (renderers[i] != null && renderers[i].enabled)
                    preferEnabled[i] = true;
            }
        }
    }

    void ApplyVisibility(float visibility)
    {
        lastVisibility = visibility;
        bool hide = visibility <= hideThreshold;
        if (renderers == null)
            return;

        for (int i = 0; i < renderers.Length; i++)
        {
            SpriteRenderer renderer = renderers[i];
            if (renderer == null)
                continue;

            if (hide)
            {
                if (renderer.enabled)
                    preferEnabled[i] = true;
                renderer.enabled = false;
                continue;
            }

            if (preferEnabled[i] && !renderer.enabled)
                renderer.enabled = true;

            Color color = renderer.color;
            if (visibility >= 0.999f)
            {
                naturalAlpha[i] = Mathf.Max(0.001f, color.a);
                continue;
            }

            float target = naturalAlpha[i] * visibility;
            if (Mathf.Abs(color.a - target) > 0.002f)
            {
                color.a = target;
                renderer.color = color;
            }
        }
    }
}
