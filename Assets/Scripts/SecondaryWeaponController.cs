using UnityEngine;

public abstract class SecondaryWeaponController : MonoBehaviour
{
    protected static readonly Collider2D[] Overlap = new Collider2D[24];
    static readonly RaycastHit2D[] WallHits = new RaycastHit2D[8];

    SecondaryWeaponDefinition definition;
    int level = 1;

    public SecondaryWeaponId Id => definition != null ? definition.id : default;
    public SecondaryWeaponDefinition Definition => definition;
    public int Level => level;

    public void Bind(SecondaryWeaponDefinition source)
    {
        definition = source;
    }

    public void SetLevel(int value)
    {
        level = Mathf.Clamp(value, 1, 3);
        OnLevelChanged();
    }

    protected abstract void OnLevelChanged();

    protected bool CombatActive =>
        GameManager.GameplayActive && Time.timeScale > 0f;

    protected static float VisibleWidth(Sprite sprite)
    {
        if (sprite == null)
            return 1f;

        Vector2[] vertices = sprite.vertices;
        if (vertices == null || vertices.Length == 0)
            return Mathf.Max(0.01f, sprite.bounds.size.x);

        float min = vertices[0].x;
        float max = vertices[0].x;
        for (int i = 1; i < vertices.Length; i++)
        {
            if (vertices[i].x < min)
                min = vertices[i].x;
            if (vertices[i].x > max)
                max = vertices[i].x;
        }

        float width = max - min;
        return width > 0.01f ? width : Mathf.Max(0.01f, sprite.bounds.size.x);
    }

    protected static void ApplySprite(SpriteRenderer renderer, string sortingLayer, int order)
    {
        if (renderer == null)
            return;

        renderer.sortingLayerName = sortingLayer;
        renderer.sortingOrder = order;
        if (EffectSet.LitMaterial != null)
            renderer.sharedMaterial = EffectSet.LitMaterial;
    }

    protected static Vector2 StopAtWall(Vector2 origin, Vector2 desired)
    {
        Vector2 delta = desired - origin;
        float distance = delta.magnitude;
        if (distance < 0.02f)
            return desired;

        Vector2 direction = delta / distance;
        ContactFilter2D filter = new ContactFilter2D();
        filter.useTriggers = false;
        int count = Physics2D.CircleCast(origin, 0.12f, direction, filter, WallHits, distance);
        float blocked = distance;
        for (int i = 0; i < count; i++)
        {
            Collider2D col = WallHits[i].collider;
            if (col == null || col.isTrigger)
                continue;
            if (col.GetComponentInParent<PlayerController>() != null)
                continue;
            if (col.GetComponentInParent<PickupItem>() != null)
                continue;
            if (col.GetComponentInParent<EnemyHealth>() != null)
                continue;
            if (WallHits[i].distance < blocked)
                blocked = WallHits[i].distance;
        }

        if (blocked >= distance - 0.001f)
            return desired;

        return origin + direction * Mathf.Max(0.15f, blocked);
    }
}
