using UnityEngine;

public enum SecondaryWeaponId
{
    OrbitingBlade,
    AutoTurret,
    ChainLightning,
    ProtectiveAura
}

[CreateAssetMenu(fileName = "SecondaryWeapon", menuName = "Last Light/Secondary Weapon")]
public class SecondaryWeaponDefinition : ScriptableObject
{
    public SecondaryWeaponId id;
    public string displayName;
    public string shortName;
    public string summary;
    public Sprite icon;
}
