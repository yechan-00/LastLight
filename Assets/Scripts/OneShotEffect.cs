using TMPro;
using UnityEngine;

public class OneShotEffect : MonoBehaviour
{
    const int MaxAlive = 36;
    const int MaxPickupFlashes = 8;

    static int alive;
    static int pickupFlashes;

    Sprite[] frames;
    float frameDuration = 0.05f;
    float elapsed;
    float life;
    bool unscaled;
    bool counted;
    bool pickupLimited;
    bool floating;
    Vector3 floatFrom;
    SpriteRenderer spriteRenderer;
    TextMeshPro label;

    public static int Alive => alive;

    public static void Spawn(Sprite sprite, Vector3 position, float life, float scale)
    {
        if (sprite == null || life <= 0f)
            return;

        Play(new[] { sprite }, position, 1f / life, scale, false, null);
    }

    public static bool Play(Sprite[] frames, Vector3 position, float framesPerSecond, float worldScale, bool unscaled, Transform follow)
    {
        return Play(frames, position, framesPerSecond, worldScale, unscaled, follow, Color.white, 8, false);
    }

    public static bool Play(Sprite[] frames, Vector3 position, float framesPerSecond, float worldScale, bool unscaled, Transform follow, int sortingOrder)
    {
        return Play(frames, position, framesPerSecond, worldScale, unscaled, follow, Color.white, sortingOrder, false);
    }

    public static bool Play(Sprite[] frames, Vector3 position, float framesPerSecond, float worldScale, bool unscaled, Transform follow, Color color, int sortingOrder, bool pickupLimited)
    {
        return Play(frames, position, framesPerSecond, worldScale, unscaled, follow, color, sortingOrder, pickupLimited, float.NaN);
    }

    public static bool Play(Sprite[] frames, Vector3 position, float framesPerSecond, float worldScale, bool unscaled, Transform follow, Color color, int sortingOrder, bool pickupLimited, float worldAngle)
    {
        if (!CanSpawn(position, follow, pickupLimited))
            return false;
        if (frames == null || frames.Length == 0 || framesPerSecond <= 0.01f || frames[0] == null)
            return false;

        OneShotEffect behaviour = Create();
        behaviour.Begin(frames, position, framesPerSecond, worldScale, unscaled, follow, color, sortingOrder, pickupLimited, null, 0f, worldAngle);
        return true;
    }

    public static bool Label(string text, Vector3 position, Color color, float duration)
    {
        if (string.IsNullOrEmpty(text) || duration <= 0f)
            return false;
        if (EffectSet.WorldFont == null)
            return false;
        if (!CanSpawn(position, null, false))
            return false;

        OneShotEffect behaviour = Create();
        behaviour.Begin(null, position, 1f / duration, 1f, true, null, color, 20, false, text, duration, float.NaN);
        return true;
    }

    static bool CanSpawn(Vector3 position, Transform follow, bool pickupLimited)
    {
        if (GameManager.Instance != null)
        {
            GameState state = GameManager.Instance.State;
            if (state != GameState.Playing && state != GameState.LevelUp)
                return false;
        }

        if (alive >= MaxAlive)
            return false;
        if (pickupLimited && pickupFlashes >= MaxPickupFlashes)
            return false;

        if (follow == null)
        {
            Camera camera = Camera.main;
            if (camera != null)
            {
                Vector3 view = camera.WorldToViewportPoint(position);
                if (view.z < 0f || view.x < -0.2f || view.x > 1.2f || view.y < -0.2f || view.y > 1.2f)
                    return false;
            }
        }

        return true;
    }

    static OneShotEffect Create()
    {
        GameObject effect = new GameObject("OneShotEffect");
        return effect.AddComponent<OneShotEffect>();
    }

    void Begin(Sprite[] nextFrames, Vector3 position, float framesPerSecond, float worldScale, bool useUnscaled, Transform follow, Color color, int sortingOrder, bool limitPickup, string text, float textDuration, float worldAngle)
    {
        frames = nextFrames;
        unscaled = useUnscaled;
        pickupLimited = limitPickup;
        elapsed = 0f;
        floating = !string.IsNullOrEmpty(text);
        floatFrom = position + new Vector3(0f, 0.35f, 0f);
        frameDuration = framesPerSecond <= 0.01f ? 0.05f : 1f / framesPerSecond;
        int count = frames != null ? frames.Length : 1;
        life = floating ? textDuration : count * frameDuration;

        if (follow != null)
        {
            transform.SetParent(follow, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            if (!float.IsNaN(worldAngle))
                transform.rotation = Quaternion.Euler(0f, 0f, worldAngle);
            float parentScale = Mathf.Abs(follow.lossyScale.x);
            if (parentScale < 0.01f)
                parentScale = 1f;
            transform.localScale = Vector3.one * (worldScale / parentScale);
        }
        else
        {
            transform.SetParent(null, false);
            transform.position = floating ? floatFrom : position;
            transform.localRotation = Quaternion.identity;
            if (!floating && !float.IsNaN(worldAngle))
                transform.rotation = Quaternion.Euler(0f, 0f, worldAngle);
            transform.localScale = Vector3.one * (floating ? 0.22f : worldScale);
        }

        if (floating)
        {
            if (spriteRenderer != null)
                spriteRenderer.enabled = false;
            if (label == null)
                label = gameObject.AddComponent<TextMeshPro>();
            label.enabled = true;
            label.text = text;
            label.font = EffectSet.WorldFont;
            label.fontSize = 8f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = color;
            label.rectTransform.sizeDelta = new Vector2(6f, 1.4f);
            label.sortingLayerID = SortingLayer.NameToID("Effects");
            label.sortingOrder = sortingOrder;
        }
        else
        {
            if (label != null)
                label.enabled = false;
            if (spriteRenderer == null)
                spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            spriteRenderer.enabled = true;
            spriteRenderer.sprite = frames[0];
            spriteRenderer.color = color;
            spriteRenderer.sortingLayerName = "Effects";
            spriteRenderer.sortingOrder = sortingOrder;
            Material lit = EffectSet.LitMaterial;
            if (lit != null)
                spriteRenderer.sharedMaterial = lit;
        }

        if (!counted)
        {
            counted = true;
            alive++;
            if (pickupLimited)
                pickupFlashes++;
        }
    }

    void OnDestroy()
    {
        ReleaseCount();
    }

    void ReleaseCount()
    {
        if (!counted)
            return;

        counted = false;
        alive = Mathf.Max(0, alive - 1);
        if (pickupLimited)
            pickupFlashes = Mathf.Max(0, pickupFlashes - 1);
    }

    void Update()
    {
        float delta = unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
        elapsed += delta;
        if (!floating && spriteRenderer != null && frames != null && frames.Length > 0)
        {
            int index = Mathf.Min(frames.Length - 1, Mathf.FloorToInt(elapsed / frameDuration));
            if (index >= 0 && frames[index] != null)
                spriteRenderer.sprite = frames[index];
        }

        if (floating)
            transform.position = floatFrom + new Vector3(0f, elapsed * 0.7f, 0f);

        if (elapsed >= life)
            Destroy(gameObject);
    }
}
