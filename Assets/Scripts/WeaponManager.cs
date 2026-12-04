using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponManager : MonoBehaviour
{
    [SerializeField] WeaponDefinition[] weapons;
    [SerializeField] WeaponId startingWeapon = WeaponId.Pistol;
    [SerializeField] bool enableDevWeaponSwap;

    WeaponDefinition current;
    WeaponAim aim;
    PlayerAttack attack;

    public WeaponDefinition Current => current;
    public WeaponDefinition[] Weapons => weapons;
    public bool DevWeaponSwapEnabled => enableDevWeaponSwap;

    void Awake()
    {
        aim = GetComponentInChildren<WeaponAim>();
        attack = GetComponent<PlayerAttack>();
        Equip(startingWeapon);
    }

    void Update()
    {
        if (!enableDevWeaponSwap || !GameManager.GameplayActive)
            return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard.digit1Key.wasPressedThisFrame)
            Equip(WeaponId.Pistol);
        else if (keyboard.digit2Key.wasPressedThisFrame)
            Equip(WeaponId.Rifle);
        else if (keyboard.digit3Key.wasPressedThisFrame)
            Equip(WeaponId.Shotgun);
        else if (keyboard.digit4Key.wasPressedThisFrame)
            Equip(WeaponId.EnergyRifle);
        else if (keyboard.digit5Key.wasPressedThisFrame)
            Equip(WeaponId.Laser);
        else if (keyboard.digit6Key.wasPressedThisFrame)
            Equip(WeaponId.Explosive);
    }

    public WeaponDefinition Find(WeaponId id)
    {
        if (weapons == null)
            return null;

        for (int i = 0; i < weapons.Length; i++)
        {
            if (weapons[i] != null && weapons[i].id == id)
                return weapons[i];
        }

        return null;
    }

    public void Equip(WeaponId id)
    {
        WeaponDefinition next = Find(id);
        if (next == null)
            return;

        current = next;
        if (aim != null)
            aim.ApplyWeapon(next);
        if (attack != null)
            attack.ApplyWeapon(next);
    }
}
