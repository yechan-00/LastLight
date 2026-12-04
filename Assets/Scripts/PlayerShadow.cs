using UnityEngine;

public class PlayerShadow : MonoBehaviour
{
    static Sprite oval;

    SpriteRenderer shadow;
    Transform follow;
    Vector3 localOffset = new Vector3(0f, -0.4f, 0f);

    void Awake()
    {
        Ensure();
    }

    void LateUpdate()
    {
        if (shadow == null)
            return;

        if (follow == null)
            follow = transform;

        // Keep shadow planted under the feet; never rotate with aim.
        shadow.transform.position = follow.position + localOffset;
        shadow.transform.rotation = Quaternion.identity;
    }

    void Ensure()
    {
        follow = transform;
        Transform visual = transform.Find("Visual");
        Transform parent = visual != null ? visual : transform;

        GameObject existing = null;
        Transform found = parent.Find("PlayerShadow");
        if (found != null)
            existing = found.gameObject;
        if (existing == null)
        {
            existing = new GameObject("PlayerShadow");
            existing.transform.SetParent(parent, false);
        }

        shadow = existing.GetComponent<SpriteRenderer>();
        if (shadow == null)
            shadow = existing.AddComponent<SpriteRenderer>();
        shadow.sprite = Oval();
        // Match DeployedTurret ground shadow: dark navy, soft alpha.
        shadow.color = new Color(0.02f, 0.04f, 0.1f, 0.4f);
        shadow.sortingLayerName = "Characters";
        shadow.sortingOrder = -6;
        existing.transform.localPosition = localOffset;
        existing.transform.localRotation = Quaternion.identity;
        existing.transform.localScale = new Vector3(1.15f, 0.42f, 1f);
    }

    static Sprite Oval()
    {
        if (oval != null)
            return oval;

        const int size = 32;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[size * size];
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x - center.x) / (size * 0.48f);
                float ny = (y - center.y) / (size * 0.48f);
                float d = nx * nx + ny * ny;
                float alpha = Mathf.Clamp01(1f - d);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha * alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, true);
        oval = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 32f);
        return oval;
    }
}
