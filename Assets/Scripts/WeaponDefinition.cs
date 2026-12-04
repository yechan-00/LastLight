using UnityEngine;

public enum WeaponId
{
    Pistol,
    Rifle,
    Shotgun,
    EnergyRifle,
    Laser,
    Explosive
}

[CreateAssetMenu(fileName = "Weapon", menuName = "Last Light/Weapon")]
public class WeaponDefinition : ScriptableObject
{
    public WeaponId id;
    public string displayName;
    public string attackStyle;
    public string abilityText;
    public Sprite weaponSprite;
    public int damage = 1;
    public float fireInterval = 0.3f;
    public float projectileSpeed = 12f;
    public int projectileCount = 1;
    public float spreadAngle;
    public int pierceCount;
    public float explosionRadius;
    public int explosionDamage;
    public float range = 16f;
    public bool beam;
    public float beamDuration = 0.45f;
    public float beamTick = 0.15f;
    public ProjectileTrailStyle trailStyle = ProjectileTrailStyle.Gold;
    public Color projectileColor = Color.white;
    public float muzzleScale = 0.46f;
    public Color muzzleColor = Color.white;
    public Vector2 gripOffset;
    public float aimRotationOffset;
    public Vector2 muzzleOffset;
    public float recoilDistance = 0.08f;
    public float muzzleRotationOffset;
    [Tooltip("Extra visual scale after fitting weapons to the pistol reference width.")]
    public float weaponVisualScale = 1f;
}
