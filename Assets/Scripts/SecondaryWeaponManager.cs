using System;
using UnityEngine;

public class SecondaryWeaponManager : MonoBehaviour
{
    public const int MaxEquipped = 2;
    public const int MaxLevel = 3;
    public const int UnlockPlayerLevel = 3;

    public static SecondaryWeaponManager Instance { get; private set; }
    public static event Action LoadoutChanged;

    [SerializeField] SecondaryWeaponDefinition[] weapons;

    readonly SecondaryWeaponId[] equippedIds = new SecondaryWeaponId[MaxEquipped];
    readonly int[] equippedLevels = new int[MaxEquipped];
    readonly SecondaryWeaponController[] equipped = new SecondaryWeaponController[MaxEquipped];
    int count;

    public int EquippedCount => count;
    public SecondaryWeaponDefinition[] Definitions => weapons;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public int LevelOf(SecondaryWeaponId id)
    {
        int index = IndexOf(id);
        return index >= 0 ? equippedLevels[index] : 0;
    }

    public bool CanOffer(SecondaryWeaponId id)
    {
        int level = LevelOf(id);
        if (level >= MaxLevel)
            return false;
        if (level <= 0 && count >= MaxEquipped)
            return false;
        return Find(id) != null;
    }

    public bool TryAcquire(SecondaryWeaponId id)
    {
        if (!CanOffer(id))
            return false;

        int index = IndexOf(id);
        if (index >= 0)
        {
            equippedLevels[index] = Mathf.Min(MaxLevel, equippedLevels[index] + 1);
            if (equipped[index] != null)
                equipped[index].SetLevel(equippedLevels[index]);
        }
        else
        {
            SecondaryWeaponController created = Create(id);
            if (created == null)
                return false;

            equippedIds[count] = id;
            equippedLevels[count] = 1;
            equipped[count] = created;
            created.SetLevel(1);
            count++;
        }

        LoadoutChanged?.Invoke();
        return true;
    }

    public void ResetAll()
    {
        for (int i = 0; i < count; i++)
        {
            if (equipped[i] != null)
                Destroy(equipped[i]);
            equipped[i] = null;
            equippedLevels[i] = 0;
        }

        count = 0;
        LoadoutChanged?.Invoke();
    }

    public bool SlotFilled(int index)
    {
        return index >= 0 && index < count && equipped[index] != null;
    }

    public string SlotName(int index)
    {
        if (!SlotFilled(index))
            return "비어 있음";

        SecondaryWeaponDefinition definition = Find(equippedIds[index]);
        if (definition != null && !string.IsNullOrEmpty(definition.shortName))
            return definition.shortName;
        return equippedIds[index].ToString();
    }

    public int SlotLevel(int index)
    {
        return SlotFilled(index) ? equippedLevels[index] : 0;
    }

    public string SlotStatus(int index)
    {
        if (!SlotFilled(index))
            return "";

        AutoTurret turret = equipped[index] as AutoTurret;
        return turret != null ? turret.StatusLabel : "";
    }

    public Sprite SlotIcon(int index)
    {
        if (!SlotFilled(index))
            return null;

        SecondaryWeaponDefinition definition = Find(equippedIds[index]);
        return definition != null ? definition.icon : null;
    }

    public SecondaryWeaponDefinition Find(SecondaryWeaponId id)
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

    int IndexOf(SecondaryWeaponId id)
    {
        for (int i = 0; i < count; i++)
        {
            if (equippedIds[i] == id)
                return i;
        }

        return -1;
    }

    SecondaryWeaponController Create(SecondaryWeaponId id)
    {
        SecondaryWeaponDefinition definition = Find(id);
        if (definition == null)
            return null;

        SecondaryWeaponController created;
        switch (id)
        {
            case SecondaryWeaponId.OrbitingBlade:
                created = gameObject.AddComponent<OrbitingBlade>();
                break;
            case SecondaryWeaponId.AutoTurret:
                created = gameObject.AddComponent<AutoTurret>();
                break;
            case SecondaryWeaponId.ChainLightning:
                created = gameObject.AddComponent<ChainLightning>();
                break;
            default:
                created = gameObject.AddComponent<ProtectiveAura>();
                break;
        }

        created.Bind(definition);
        return created;
    }
}
