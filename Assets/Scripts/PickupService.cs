using System.Collections.Generic;
using UnityEngine;

public class PickupService : MonoBehaviour
{
    public static PickupService Instance { get; private set; }

    [SerializeField] PickupItem experiencePrefab;
    [SerializeField] PickupItem goldExperiencePrefab;
    [SerializeField] PickupItem heartPrefab;
    [SerializeField] PickupItem magnetPrefab;
    [SerializeField] PickupItem lanternPrefab;
    [SerializeField] PickupItem lightFragmentPrefab;
    [SerializeField] PickupItem bossChestPrefab;
    [SerializeField] int goldExperienceThreshold = 20;
    [SerializeField] float collectRadius = 1.2f;
    [SerializeField] float fragmentContactRadius = 0.55f;
    [SerializeField] float arriveDistance = 0.18f;
    [SerializeField] float attractSpeed = 16f;
    [SerializeField] int maxExperiencePickups = 80;
    [SerializeField] int maxLightFragments = 30;
    [SerializeField] float lightFragmentLifetime = 15f;
    [SerializeField] float lightFragmentRestoreFraction = 0.1f;
    [SerializeField] float normalLightChance = 0.35f;
    [SerializeField] float fastLightChance = 0.3f;
    [SerializeField] float tankLightChance = 0.5f;
    [SerializeField] float rangedLightChance = 0.4f;

    readonly List<PickupItem> active = new List<PickupItem>();
    Transform player;

    public float CollectRadius => collectRadius;
    public int GoldExperienceThreshold => goldExperienceThreshold;
    public int ActiveCount => active.Count;
    public int ActiveLightFragments => CountKind(PickupKind.LightFragment);

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        if (lightFragmentPrefab == null)
            lightFragmentPrefab = lanternPrefab;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        if (!GameManager.GameplayActive)
            return;

        CachePlayer();
        if (player == null)
            return;

        float radiusSqr = collectRadius * collectRadius;
        float arriveSqr = arriveDistance * arriveDistance;
        float fragmentSqr = fragmentContactRadius * fragmentContactRadius;
        Vector2 playerPosition = player.position;

        for (int i = active.Count - 1; i >= 0; i--)
        {
            if (!GameManager.GameplayActive)
                return;

            PickupItem item = active[i];
            if (item == null)
            {
                active.RemoveAt(i);
                continue;
            }

            Vector2 position = item.transform.position;
            float distanceSqr = (position - playerPosition).sqrMagnitude;

            // Light fragments require walking onto them — no magnet / auto-attract.
            if (item.Kind == PickupKind.LightFragment)
            {
                if (distanceSqr <= fragmentSqr && item.CanApproach())
                    item.TryCollect();
                continue;
            }

            if (!item.Attracting && distanceSqr > radiusSqr)
                continue;

            if (!item.CanApproach())
                continue;

            item.BeginAttract();
            if (distanceSqr <= arriveSqr)
            {
                item.TryCollect();
                continue;
            }

            Vector2 next = Vector2.MoveTowards(position, playerPosition, attractSpeed * Time.deltaTime);
            item.transform.position = next;
        }
    }

    public static void SpawnEnemyDrops(EnemyHealth enemy)
    {
        if (enemy == null || Instance == null)
            return;

        if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
            return;

        Vector3 origin = enemy.transform.position;
        Instance.SpawnExperience(origin, enemy.ExperienceReward);
        if (Random.value < enemy.HeartDropChance)
            Instance.Spawn(Instance.heartPrefab, origin + new Vector3(0.35f, 0.1f, 0f));
        if (Random.value < enemy.MagnetDropChance)
            Instance.Spawn(Instance.magnetPrefab, origin + new Vector3(-0.35f, 0.1f, 0f));

        Instance.TrySpawnLightFragment(enemy, origin + new Vector3(0.15f, -0.35f, 0f));
    }

    public static void AttractAllExperience()
    {
        if (Instance == null)
            return;

        List<PickupItem> items = Instance.active;
        for (int i = 0; i < items.Count; i++)
        {
            PickupItem item = items[i];
            if (item != null && item.Kind == PickupKind.Experience)
                item.BeginAttract();
        }
    }

    public static void ClearAll()
    {
        if (Instance == null)
            return;

        for (int i = Instance.active.Count - 1; i >= 0; i--)
        {
            PickupItem item = Instance.active[i];
            if (item != null)
                Destroy(item.gameObject);
        }

        Instance.active.Clear();
    }

    public PickupItem SpawnExperience(Vector3 position, int amount)
    {
        if (amount <= 0)
            return null;

        int experienceCount = CountKind(PickupKind.Experience);
        if (experienceCount >= maxExperiencePickups)
        {
            PickupItem nearest = NearestExperience(position);
            if (nearest != null)
            {
                nearest.AddExperienceAmount(amount, goldExperienceThreshold);
                return nearest;
            }
        }

        bool gold = amount >= goldExperienceThreshold;
        PickupItem prefab = gold && goldExperiencePrefab != null ? goldExperiencePrefab : experiencePrefab;
        PickupItem spawned = Spawn(prefab, position);
        if (spawned != null)
            spawned.ConfigureExperience(amount, goldExperienceThreshold);
        return spawned;
    }

    public void Unregister(PickupItem item)
    {
        active.Remove(item);
    }

    public PickupItem SpawnBossChest(Vector3 position)
    {
        return Spawn(bossChestPrefab, position);
    }

    public PickupItem Spawn(PickupItem prefab, Vector3 position)
    {
        if (prefab == null)
            return null;

        PickupItem item = Instantiate(prefab, position, Quaternion.identity);
        active.Add(item);
        return item;
    }

    void TrySpawnLightFragment(EnemyHealth enemy, Vector3 position)
    {
        PickupItem prefab = lightFragmentPrefab != null ? lightFragmentPrefab : lanternPrefab;
        if (prefab == null || enemy == null)
            return;

        if (CountKind(PickupKind.LightFragment) >= Mathf.Max(1, maxLightFragments))
            return;

        float chance = BaseLightChance(enemy.DeathStyle) * CrisisMultiplier();
        chance = Mathf.Clamp01(chance);
        if (Random.value >= chance)
            return;

        PickupItem item = Spawn(prefab, position);
        if (item != null)
            item.ConfigureLightFragment(lightFragmentLifetime, lightFragmentRestoreFraction);
    }

    float BaseLightChance(EnemyDeathStyle style)
    {
        switch (style)
        {
            case EnemyDeathStyle.Fast:
                return Mathf.Clamp01(fastLightChance);
            case EnemyDeathStyle.Tank:
                return Mathf.Clamp01(tankLightChance);
            case EnemyDeathStyle.Ranged:
                return Mathf.Clamp01(rangedLightChance);
            default:
                return Mathf.Clamp01(normalLightChance);
        }
    }

    static float CrisisMultiplier()
    {
        PlayerLight light = PlayerLight.Instance;
        if (light == null)
            return 1f;

        float ratio = light.EnergyRatio;
        if (ratio < 0.3f)
            return 1.8f;
        if (ratio < 0.6f)
            return 1.3f;
        return 1f;
    }

    void CachePlayer()
    {
        if (player != null)
            return;

        GameObject playerObject = GameObject.Find("Player");
        if (playerObject != null)
            player = playerObject.transform;
    }

    int CountKind(PickupKind kind)
    {
        int count = 0;
        for (int i = 0; i < active.Count; i++)
        {
            if (active[i] != null && active[i].Kind == kind)
                count++;
        }

        return count;
    }

    PickupItem NearestExperience(Vector3 position)
    {
        PickupItem nearest = null;
        float best = float.MaxValue;
        for (int i = 0; i < active.Count; i++)
        {
            PickupItem item = active[i];
            if (item == null || item.Kind != PickupKind.Experience)
                continue;

            float distance = (item.transform.position - position).sqrMagnitude;
            if (distance < best)
            {
                best = distance;
                nearest = item;
            }
        }

        return nearest;
    }
}
