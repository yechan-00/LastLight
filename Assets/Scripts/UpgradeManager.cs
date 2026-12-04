using UnityEngine;

public enum UpgradeId
{
    Power,
    Swift,
    Rapid,
    Vitality,
    Critical,
    Armor,
    BulletSpeed,
    LightRadius
}

public struct UpgradeOffer
{
    public UpgradeId Id;
    public string Title;
    public string Description;
    public string ChangeText;
    public Sprite Icon;
    public bool PlaceholderIcon;
    public bool Secondary;
    public SecondaryWeaponId SecondaryId;
    public bool InstantHeal;
    public bool InstantLight;
}

public class UpgradeManager : MonoBehaviour
{
    public static UpgradeManager Instance { get; private set; }

    static readonly UpgradeId[] AllUpgrades =
    {
        UpgradeId.Power,
        UpgradeId.Swift,
        UpgradeId.Rapid,
        UpgradeId.Vitality,
        UpgradeId.Critical,
        UpgradeId.Armor,
        UpgradeId.BulletSpeed,
        UpgradeId.LightRadius
    };

    [SerializeField] Sprite powerIcon;
    [SerializeField] Sprite swiftIcon;
    [SerializeField] Sprite rapidIcon;
    [SerializeField] Sprite vitalityIcon;
    [SerializeField] Sprite criticalIcon;
    [SerializeField] Sprite armorIcon;
    [SerializeField] Sprite bulletSpeedIcon;
    [SerializeField] Sprite lightRadiusIcon;

    readonly int[] ranks = new int[8];
    PlayerController movement;
    PlayerAttack attack;
    PlayerHealth health;
    PlayerLight light;
    bool choosing;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        movement = GetComponent<PlayerController>();
        attack = GetComponent<PlayerAttack>();
        health = GetComponent<PlayerHealth>();
        light = GetComponent<PlayerLight>();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public int Rank(UpgradeId id)
    {
        return ranks[(int)id];
    }

    public void ResetUpgrades()
    {
        choosing = false;
        for (int i = 0; i < ranks.Length; i++)
            ranks[i] = 0;

        if (movement != null)
            movement.SetMoveSpeed(movement.BaseMoveSpeed);
        if (attack != null)
            attack.ResetCombat();
        if (health != null)
            health.SetArmor(0);
        if (light != null)
            light.SetVisionRank(0);

        SecondaryWeaponManager secondary = SecondaryWeaponManager.Instance;
        if (secondary == null)
            secondary = GetComponent<SecondaryWeaponManager>();
        if (secondary != null)
            secondary.ResetAll();
    }

    public void BeginChoice()
    {
        choosing = true;
    }

    public UpgradeOffer[] RollOffers()
    {
        var pool = new System.Collections.Generic.List<UpgradeOffer>(12);
        for (int i = 0; i < AllUpgrades.Length; i++)
        {
            if (CanOffer(AllUpgrades[i]))
                pool.Add(Describe(AllUpgrades[i]));
        }

        bool unlocked = PlayerExperience.Instance != null && PlayerExperience.Instance.Level >= SecondaryWeaponManager.UnlockPlayerLevel;
        SecondaryWeaponManager secondary = SecondaryWeaponManager.Instance;
        if (unlocked && secondary != null && secondary.Definitions != null)
        {
            SecondaryWeaponDefinition[] definitions = secondary.Definitions;
            for (int i = 0; i < definitions.Length; i++)
            {
                SecondaryWeaponDefinition definition = definitions[i];
                if (definition != null && secondary.CanOffer(definition.id))
                    pool.Add(DescribeSecondary(definition, secondary));
            }
        }

        if (pool.Count <= 0)
            return new UpgradeOffer[0];

        for (int i = pool.Count - 1; i > 0; i--)
        {
            int swap = Random.Range(0, i + 1);
            UpgradeOffer held = pool[i];
            pool[i] = pool[swap];
            pool[swap] = held;
        }

        int count = Mathf.Min(3, pool.Count);
        var offers = new UpgradeOffer[count];
        for (int i = 0; i < count; i++)
            offers[i] = pool[i];
        return offers;
    }

    public bool TryApply(UpgradeOffer offer)
    {
        if (!choosing || GameManager.Instance == null || GameManager.Instance.State != GameState.LevelUp)
            return false;

        if (offer.InstantHeal)
        {
            choosing = false;
            PlayerHealth target = health != null ? health : PlayerHealth.FindPlayer();
            return target != null && target.TryHeal(2);
        }

        if (offer.InstantLight)
        {
            choosing = false;
            PlayerLight lamp = light != null ? light : PlayerLight.Instance;
            return lamp != null && lamp.TryRestore(30f);
        }

        if (offer.Secondary)
        {
            if (PlayerExperience.Instance == null || PlayerExperience.Instance.Level < SecondaryWeaponManager.UnlockPlayerLevel)
                return false;

            SecondaryWeaponManager secondary = SecondaryWeaponManager.Instance;
            if (secondary == null || !secondary.CanOffer(offer.SecondaryId))
                return false;

            choosing = false;
            return secondary.TryAcquire(offer.SecondaryId);
        }

        if (!CanOffer(offer.Id))
            return false;

        choosing = false;
        return ApplyStat(offer.Id);
    }

    bool ApplyStat(UpgradeId id)
    {
        ranks[(int)id]++;
        switch (id)
        {
            case UpgradeId.Power:
                if (attack != null)
                    attack.IncreaseDamage();
                break;
            case UpgradeId.Swift:
                if (movement != null)
                    movement.SetMoveSpeed(movement.MoveSpeed * 1.1f);
                break;
            case UpgradeId.Rapid:
                if (attack != null)
                    attack.ReduceFireInterval();
                break;
            case UpgradeId.Vitality:
                if (health != null)
                    health.IncreaseMaxAndHeal(1);
                break;
            case UpgradeId.Critical:
                if (attack != null)
                    attack.IncreaseCritChance(0.05f);
                break;
            case UpgradeId.Armor:
                if (health != null)
                    health.SetArmor(ranks[(int)id]);
                break;
            case UpgradeId.BulletSpeed:
                if (attack != null)
                    attack.IncreaseProjectileSpeed();
                break;
            case UpgradeId.LightRadius:
                if (light != null)
                    light.SetVisionRank(ranks[(int)id]);
                break;
        }

        return true;
    }

    UpgradeOffer DescribeSecondary(SecondaryWeaponDefinition definition, SecondaryWeaponManager secondary)
    {
        int level = secondary.LevelOf(definition.id);
        Sprite icon = definition.icon;
        var offer = new UpgradeOffer
        {
            Secondary = true,
            SecondaryId = definition.id,
            Title = definition.displayName,
            Icon = icon,
            PlaceholderIcon = icon == null
        };

        string next = SecondaryNextText(definition.id, level + 1);
        offer.Description = definition.summary;
        offer.ChangeText = level <= 0
            ? "신규  Lv.1   " + next
            : "Lv." + level + " → " + (level + 1) + "   " + next;
        return offer;
    }

    static string SecondaryNextText(SecondaryWeaponId id, int nextLevel)
    {
        int index = Mathf.Clamp(nextLevel - 1, 0, 2);
        switch (id)
        {
            case SecondaryWeaponId.OrbitingBlade:
                int blades = index + 1;
                return blades == 1 ? "칼날 1개" : "칼날 " + blades + "개";
            case SecondaryWeaponId.AutoTurret:
                float[] deploy = { 10f, 8f, 6f };
                float[] life = { 5f, 6f, 7f };
                float[] multipliers = { 1f, 1.25f, 1.5f };
                return deploy[index].ToString("0") + "s/" + life[index].ToString("0") + "s x" + multipliers[index].ToString("0.##");
            case SecondaryWeaponId.ChainLightning:
                int[] targets = { 2, 3, 4 };
                return "대상 " + targets[index] + "명";
            default:
                float[] radii = { 1.8f, 2.2f, 2.6f };
                return "반경 " + radii[index].ToString("0.00");
        }
    }

    bool CanOffer(UpgradeId id)
    {
        if (id == UpgradeId.BulletSpeed && attack != null && !attack.UsesProjectileSpeed)
            return false;

        int max = MaxRank(id);
        if (max <= 0)
            return true;
        return ranks[(int)id] < max;
    }

    static int MaxRank(UpgradeId id)
    {
        if (id == UpgradeId.Critical || id == UpgradeId.BulletSpeed)
            return 5;
        if (id == UpgradeId.Armor)
            return 2;
        if (id == UpgradeId.LightRadius)
            return 3;
        return 0;
    }

    UpgradeOffer Describe(UpgradeId id)
    {
        Sprite icon = IconFor(id);
        var offer = new UpgradeOffer
        {
            Id = id,
            Icon = icon,
            PlaceholderIcon = icon == null
        };

        switch (id)
        {
            case UpgradeId.Power:
                int damage = attack != null ? attack.Damage : 0;
                offer.Title = "화력 강화";
                offer.Description = "발사체 공격력 +1";
                offer.ChangeText = damage + " → " + (damage + 1);
                break;
            case UpgradeId.Swift:
                float speed = movement != null ? movement.MoveSpeed : 0f;
                offer.Title = "빠른 발걸음";
                offer.Description = "이동 속도 +10%";
                offer.ChangeText = speed.ToString("0.00") + " → " + (speed * 1.1f).ToString("0.00");
                break;
            case UpgradeId.Rapid:
                float interval = attack != null ? attack.FireInterval : 0f;
                float minimum = attack != null ? attack.MinimumFireInterval : 0.08f;
                float next = Mathf.Max(minimum, interval * 0.9f);
                offer.Title = "속사";
                offer.Description = "발사 간격 -10%";
                offer.ChangeText = interval.ToString("0.000") + "s → " + next.ToString("0.000") + "s";
                break;
            case UpgradeId.Vitality:
                int current = health != null ? health.CurrentHealth : 0;
                int max = health != null ? health.MaxHealth : 0;
                offer.Title = "활력";
                offer.Description = "최대 체력 +1, 체력 1 회복";
                offer.ChangeText = current + " / " + max + " → " + (current + 1) + " / " + (max + 1);
                break;
            case UpgradeId.Critical:
                int crit = Mathf.RoundToInt((attack != null ? attack.CritChance : 0f) * 100f);
                offer.Title = "치명타";
                offer.Description = "치명타 확률 +5%";
                offer.ChangeText = crit + "% → " + (crit + 5) + "%";
                break;
            case UpgradeId.Armor:
                int armor = health != null ? health.Armor : 0;
                offer.Title = "방어";
                offer.Description = "받는 피해 -1 (최소 1)";
                offer.ChangeText = armor + " → " + (armor + 1);
                break;
            case UpgradeId.LightRadius:
                int lightRank = ranks[(int)UpgradeId.LightRadius];
                float currentRadius = light != null ? light.FullRadiusForRank(lightRank) : 6.5f;
                float nextRadius = light != null ? light.FullRadiusForRank(lightRank + 1) : 7.15f;
                offer.Title = "더 밝은 빛";
                offer.Description = "시야 반경 +10%";
                offer.ChangeText = currentRadius.ToString("0.00") + " → " + nextRadius.ToString("0.00");
                break;
            default:
                float multiplier = attack != null ? attack.ProjectileSpeedMultiplier : 1f;
                offer.Title = "탄속";
                offer.Description = "발사체 속도 +10%";
                offer.ChangeText = multiplier.ToString("0.00") + "x → " + (multiplier * 1.1f).ToString("0.00") + "x";
                break;
        }

        return offer;
    }

    public UpgradeOffer MakeOffer(UpgradeId id)
    {
        return Describe(id);
    }

    public UpgradeOffer MakeHeal()
    {
        UpgradeOffer offer = Describe(UpgradeId.Vitality);
        offer.InstantHeal = true;
        offer.Title = "회복";
        offer.Description = "체력 2 회복";
        int current = health != null ? health.CurrentHealth : 0;
        int max = health != null ? health.MaxHealth : 0;
        offer.ChangeText = current + " → " + Mathf.Min(max, current + 2);
        return offer;
    }

    public UpgradeOffer MakeLight()
    {
        UpgradeOffer offer = Describe(UpgradeId.LightRadius);
        offer.InstantLight = true;
        offer.Title = "랜턴 충전";
        offer.Description = "빛 에너지 +30";
        int energy = PlayerLight.Instance != null ? PlayerLight.Instance.DisplayedEnergy : 0;
        offer.ChangeText = energy + " → " + Mathf.Min(100, energy + 30);
        return offer;
    }

    public bool TryMakeSecondary(out UpgradeOffer offer)
    {
        offer = default;
        if (PlayerExperience.Instance == null || PlayerExperience.Instance.Level < SecondaryWeaponManager.UnlockPlayerLevel)
            return false;

        SecondaryWeaponManager secondary = SecondaryWeaponManager.Instance;
        if (secondary == null || secondary.Definitions == null)
            return false;

        SecondaryWeaponDefinition[] definitions = secondary.Definitions;
        for (int i = 0; i < definitions.Length; i++)
        {
            SecondaryWeaponDefinition definition = definitions[i];
            if (definition != null && secondary.CanOffer(definition.id))
            {
                offer = DescribeSecondary(definition, secondary);
                return true;
            }
        }

        return false;
    }

    Sprite IconFor(UpgradeId id)
    {
        switch (id)
        {
            case UpgradeId.Power: return powerIcon;
            case UpgradeId.Swift: return swiftIcon;
            case UpgradeId.Rapid: return rapidIcon;
            case UpgradeId.Vitality: return vitalityIcon;
            case UpgradeId.Critical: return criticalIcon;
            case UpgradeId.Armor: return armorIcon;
            case UpgradeId.LightRadius: return lightRadiusIcon;
            default: return bulletSpeedIcon;
        }
    }
}
