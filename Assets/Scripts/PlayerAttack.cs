using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class PlayerAttack : MonoBehaviour
{
    [SerializeField] GameObject projectilePrefab;
    [SerializeField] Transform firePoint;
    [SerializeField] float spawnDistance = 0.9f;
    [SerializeField] float fireInterval = 0.3f;
    [SerializeField] float minimumFireInterval = 0.08f;
    [SerializeField] Sprite muzzleSprite;
    [SerializeField] PlayerSpriteAnimator spriteAnimator;

    Camera mainCamera;
    WeaponManager weapons;
    WeaponBeam beam;
    WeaponDefinition activeWeapon;
    float baseFireInterval;
    float baseProjectileSpeed = 12f;
    float projectileSpeedMultiplier = 1f;
    float critChance;
    int baseDamage = 1;
    int damageBonus;
    int currentDamage = 1;
    int rapidRank;
    float nextFireTime;

    public int Damage => currentDamage;
    public int BaseDamage => baseDamage;
    public float CritChance => critChance;
    public float ProjectileSpeedMultiplier => projectileSpeedMultiplier;
    public GameObject ProjectilePrefab => projectilePrefab;
    public float FireInterval => fireInterval;
    public float BaseFireInterval => baseFireInterval;
    public float MinimumFireInterval => minimumFireInterval;
    public bool UsesProjectileSpeed => activeWeapon == null || !activeWeapon.beam;
    public float BeamRange => activeWeapon != null && activeWeapon.range > 0f ? activeWeapon.range : 11f;
    public float BeamTick => activeWeapon != null && activeWeapon.beamTick > 0f ? activeWeapon.beamTick : 0.15f;

    void Awake()
    {
        mainCamera = Camera.main;
        weapons = GetComponent<WeaponManager>();
        beam = GetComponent<WeaponBeam>();
        baseFireInterval = fireInterval;
        if (minimumFireInterval < 0.01f)
            minimumFireInterval = 0.01f;

        if (projectilePrefab != null)
        {
            ProjectileController source = projectilePrefab.GetComponent<ProjectileController>();
            if (source != null)
            {
                baseDamage = source.Damage;
                baseProjectileSpeed = source.Speed;
            }
        }

        currentDamage = baseDamage;
    }

    public void ResetCombat()
    {
        damageBonus = 0;
        rapidRank = 0;
        projectileSpeedMultiplier = 1f;
        critChance = 0f;
        nextFireTime = 0f;
        ApplyWeapon(activeWeapon);
        WeaponAim aim = GetComponentInChildren<WeaponAim>();
        if (aim != null)
            aim.ResetPresentation();
    }

    public void IncreaseCritChance(float amount)
    {
        if (amount > 0f)
            critChance += amount;
    }

    public void IncreaseProjectileSpeed()
    {
        projectileSpeedMultiplier *= 1.1f;
    }

    public void IncreaseDamage()
    {
        damageBonus++;
        ApplyWeapon(activeWeapon);
    }

    public void ReduceFireInterval()
    {
        rapidRank++;
        ApplyWeapon(activeWeapon);
    }

    public void ApplyWeapon(WeaponDefinition weapon)
    {
        if (weapon == null)
        {
            fireInterval = Mathf.Max(minimumFireInterval, baseFireInterval * RapidMultiplier());
            currentDamage = baseDamage + damageBonus;
            return;
        }

        activeWeapon = weapon;
        float floor = weapon.beam ? 0.4f : minimumFireInterval;
        fireInterval = Mathf.Max(floor, weapon.fireInterval * RapidMultiplier());
        currentDamage = Mathf.Max(1, weapon.damage + damageBonus);
    }

    float RapidMultiplier()
    {
        return Mathf.Pow(0.9f, Mathf.Max(0, rapidRank));
    }

    void Update()
    {
        if (!GameManager.GameplayActive)
            return;

        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.isPressed)
            return;

        if (PointerOverUi())
            return;

        if (activeWeapon != null && activeWeapon.beam)
        {
            TryStartBeam();
            return;
        }

        if (Time.time < nextFireTime)
            return;

        if (projectilePrefab == null || mainCamera == null)
            return;

        WeaponAim weaponAim = GetComponentInChildren<WeaponAim>();
        if (weaponAim != null)
            weaponAim.AimNow();

        Vector2 aimDirection;
        if (weaponAim != null && weaponAim.HasAim)
            aimDirection = weaponAim.AimDirection;
        else
        {
            Vector2 mouseWorldPosition = ScreenToWorld(mouse.position.ReadValue());
            aimDirection = mouseWorldPosition - (Vector2)transform.position;
            if (aimDirection.sqrMagnitude <= Mathf.Epsilon)
                return;
            aimDirection.Normalize();
        }

        Fire(aimDirection);
    }

    public void Fire(Vector2 aimDirection)
    {
        if (!GameManager.GameplayActive)
            return;

        if (activeWeapon != null && activeWeapon.beam)
        {
            StartBeam(aimDirection);
            return;
        }

        if (aimDirection.sqrMagnitude <= Mathf.Epsilon || projectilePrefab == null)
            return;

        aimDirection.Normalize();
        Vector2 playerPosition = transform.position;
        bool weaponMounted = firePoint != null && firePoint.parent != transform;
        Vector2 muzzle = weaponMounted
            ? (Vector2)firePoint.position
            : playerPosition + aimDirection * spawnDistance;
        if (firePoint != null && !weaponMounted)
            firePoint.position = muzzle;

        Vector2 spawnPosition = ResolveMuzzlePosition(playerPosition, muzzle, aimDirection);
        bool muzzleClear = (spawnPosition - muzzle).sqrMagnitude <= 0.0004f;

        if (spriteAnimator != null)
            spriteAnimator.NotifyShot();

        WeaponAim recoilAim = GetComponentInChildren<WeaponAim>();
        if (recoilAim != null)
            recoilAim.Kick();

        PlayMuzzle(spawnPosition, muzzleClear, aimDirection);

        nextFireTime = Time.time + fireInterval;
        int count = activeWeapon != null ? Mathf.Max(1, activeWeapon.projectileCount) : 1;
        float spread = activeWeapon != null ? activeWeapon.spreadAngle : 0f;
        for (int i = 0; i < count; i++)
        {
            float offset = count == 1 ? 0f : Mathf.Lerp(-spread * 0.5f, spread * 0.5f, i / (float)(count - 1));
            SpawnProjectile(spawnPosition, Rotate(aimDirection, offset));
        }
    }

    public Vector2 MuzzlePosition(Vector2 aimDirection)
    {
        if (aimDirection.sqrMagnitude <= 0.0001f)
            aimDirection = Vector2.right;
        aimDirection.Normalize();
        Vector2 playerPosition = transform.position;
        bool weaponMounted = firePoint != null && firePoint.parent != transform;
        Vector2 muzzle = weaponMounted
            ? (Vector2)firePoint.position
            : playerPosition + aimDirection * spawnDistance;
        return ResolveMuzzlePosition(playerPosition, muzzle, aimDirection);
    }

    void TryStartBeam()
    {
        WeaponAim weaponAim = GetComponentInChildren<WeaponAim>();
        if (weaponAim != null)
            weaponAim.AimNow();
        Vector2 aimDirection = weaponAim != null && weaponAim.HasAim ? weaponAim.AimDirection : Vector2.right;
        StartBeam(aimDirection);
    }

    void StartBeam(Vector2 aimDirection)
    {
        if (!GameManager.GameplayActive)
            return;

        if (beam == null)
            beam = GetComponent<WeaponBeam>();
        if (beam == null || aimDirection.sqrMagnitude <= 0.0001f)
            return;

        aimDirection.Normalize();
        float duration = activeWeapon != null ? activeWeapon.beamDuration : 0.45f;
        if (!beam.TryStart(aimDirection, duration, fireInterval))
            return;

        if (spriteAnimator != null)
            spriteAnimator.NotifyShot();
        WeaponAim recoilAim = GetComponentInChildren<WeaponAim>();
        if (recoilAim != null)
            recoilAim.Kick();
        PlayMuzzle(MuzzlePosition(aimDirection), true, aimDirection);
    }

    void SpawnProjectile(Vector2 spawnPosition, Vector2 direction)
    {
        GameObject projectile = Instantiate(projectilePrefab, spawnPosition, Quaternion.identity);
        ProjectileController controller = projectile.GetComponent<ProjectileController>();
        WeaponDefinition weapon = activeWeapon;
        float speed = (weapon != null ? weapon.projectileSpeed : baseProjectileSpeed) * projectileSpeedMultiplier;
        if (controller != null)
        {
            controller.SetDamage(currentDamage);
            controller.SetSpeed(speed);
            controller.SetCrit(critChance, 2f);
            controller.SetPierce(weapon != null ? weapon.pierceCount : 0);
            controller.SetExplosion(weapon != null ? weapon.explosionRadius : 0f, weapon != null ? weapon.explosionDamage + damageBonus : 0);
            controller.SetTrailStyle(weapon != null ? weapon.trailStyle : ProjectileTrailStyle.Gold);
            controller.SetTint(weapon != null ? weapon.projectileColor : Color.white);
            if (weapon != null && weapon.range > 0.1f && speed > 0.1f)
                controller.SetLifetime(weapon.range / speed);
            controller.Launch(direction);
        }

        Collider2D projectileCollider = projectile.GetComponent<Collider2D>();
        Collider2D playerCollider = GetComponent<Collider2D>();
        if (projectileCollider != null && playerCollider != null)
            Physics2D.IgnoreCollision(projectileCollider, playerCollider);
    }

    void PlayMuzzle(Vector2 spawnPosition, bool clear, Vector2 direction)
    {
        Color tint = activeWeapon != null ? activeWeapon.muzzleColor : Color.white;
        float scale = activeWeapon != null ? activeWeapon.muzzleScale : 0.46f;
        float spin = activeWeapon != null ? activeWeapon.muzzleRotationOffset : 0f;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + spin;
        const float life = 0.08f;
        Transform follow = clear ? firePoint : null;
        if (EffectSet.Instance != null && EffectSet.Instance.MuzzleFrames != null && EffectSet.Instance.MuzzleFrames.Length > 0)
        {
            float fps = EffectSet.Instance.MuzzleFrames.Length / life;
            if (OneShotEffect.Play(EffectSet.Instance.MuzzleFrames, spawnPosition, fps, scale, false, follow, tint, 16, false, angle))
                return;
        }

        if (muzzleSprite != null)
            OneShotEffect.Play(new[] { muzzleSprite }, spawnPosition, 1f / life, scale * 0.74f, false, follow, tint, 16, false, angle);
    }

    static Vector2 Rotate(Vector2 direction, float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(radians);
        float sin = Mathf.Sin(radians);
        return new Vector2(direction.x * cos - direction.y * sin, direction.x * sin + direction.y * cos);
    }

    static bool PointerOverUi()
    {
        if (EventSystem.current == null || Mouse.current == null)
            return false;
        if (EventSystem.current.IsPointerOverGameObject(Mouse.current.deviceId))
            return true;
        return EventSystem.current.IsPointerOverGameObject();
    }

    public Vector2 ResolveMuzzlePosition(Vector2 origin, Vector2 muzzle, Vector2 direction)
    {
        Vector2 delta = muzzle - origin;
        float distance = delta.magnitude;
        if (distance < 0.001f || direction.sqrMagnitude <= 0.0001f)
            return muzzle;

        direction.Normalize();
        float radius = ProjectileWorldRadius();
        ContactFilter2D filter = new ContactFilter2D();
        filter.useTriggers = false;
        RaycastHit2D[] hits = new RaycastHit2D[8];
        int count = Physics2D.CircleCast(origin, radius, direction, filter, hits, distance);
        float blocked = distance;
        for (int i = 0; i < count; i++)
        {
            Collider2D col = hits[i].collider;
            if (col == null || col.isTrigger)
                continue;
            if (col.GetComponentInParent<PlayerController>() != null)
                continue;
            if (col.GetComponentInParent<PickupItem>() != null)
                continue;
            if (hits[i].distance < blocked)
                blocked = hits[i].distance;
        }

        if (blocked >= distance - 0.001f)
            return muzzle;

        return origin + direction * Mathf.Max(0f, blocked);
    }

    float ProjectileWorldRadius()
    {
        if (projectilePrefab == null)
            return 0.12f;

        CircleCollider2D circle = projectilePrefab.GetComponent<CircleCollider2D>();
        float scale = Mathf.Abs(projectilePrefab.transform.lossyScale.x);
        if (scale < 0.01f)
            scale = 1f;
        return (circle != null ? circle.radius : 0.2f) * scale;
    }

    Vector2 ScreenToWorld(Vector2 screenPosition)
    {
        float depth = Mathf.Abs(mainCamera.transform.position.z - transform.position.z);
        Vector3 world = mainCamera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, depth));
        return world;
    }
}
