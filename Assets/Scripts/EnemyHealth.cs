using System;
using UnityEngine;

public enum EnemyDeathStyle
{
    Normal,
    Fast,
    Tank,
    Ranged
}

public class EnemyHealth : MonoBehaviour
{
    [SerializeField] int maxHealth = 3;
    [SerializeField] int experienceReward = 10;
    [SerializeField] int scoreReward = 100;
    [SerializeField] float heartDropChance = 0.01f;
    [SerializeField] float magnetDropChance = 0.002f;
    [SerializeField] float lanternDropChance = 0.01f;
    [SerializeField] Sprite deathSprite;
    [SerializeField] EnemyDeathStyle deathStyle = EnemyDeathStyle.Normal;

    int currentHealth;
    bool defeated;
    bool flashing;
    float flashUntil;
    Color colorBeforeFlash = Color.white;
    SpriteRenderer spriteRenderer;

    public bool DamageLocked { get; set; }
    public bool KeepOnDeath { get; set; }
    public event Action<int, int> HealthChanged;
    public event Action Defeated;

    public int CurrentHealth => currentHealth;
    public bool IsDefeated => defeated || currentHealth <= 0;
    public int MaxHealth => maxHealth;
    public int ExperienceReward => experienceReward;
    public float HeartDropChance => heartDropChance;
    public float MagnetDropChance => magnetDropChance;
    public float LanternDropChance => lanternDropChance;
    public EnemyDeathStyle DeathStyle => deathStyle;

    void Awake()
    {
        currentHealth = maxHealth;
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null)
            colorBeforeFlash = spriteRenderer.color;
    }

    void Update()
    {
        if (!flashing || spriteRenderer == null)
            return;

        if (Time.time < flashUntil)
            return;

        flashing = false;
        spriteRenderer.color = colorBeforeFlash;
    }

    public void TakeDamage(int damage)
    {
        TakeDamage(damage, false);
    }

    public void SetHealth(int value)
    {
        maxHealth = value < 1 ? 1 : value;
        currentHealth = maxHealth;
        defeated = false;
        DamageLocked = false;
    }

    public void SetRewards(int experience, int score)
    {
        experienceReward = experience < 0 ? 0 : experience;
        scoreReward = score < 0 ? 0 : score;
        heartDropChance = 0f;
        magnetDropChance = 0f;
        lanternDropChance = 0f;
    }

    public void SetDisplayColor(Color color)
    {
        colorBeforeFlash = color;
        if (spriteRenderer != null && !flashing)
            spriteRenderer.color = color;
    }

    public void TakeDamage(int damage, bool critical)
    {
        if (damage <= 0 || defeated || currentHealth <= 0 || DamageLocked)
            return;

        currentHealth -= damage;
        if (currentHealth < 0)
            currentHealth = 0;

        HealthChanged?.Invoke(currentHealth, maxHealth);

        if (currentHealth <= 0)
        {
            defeated = true;
            Defeated?.Invoke();
            if (KeepOnDeath)
                return;

            Debug.Log("Enemy defeated");
            if (critical)
                ProjectileController.PlayHit(transform.position, true);
            if (GameManager.Instance != null)
                GameManager.Instance.AddScoreForEnemy(scoreReward);
            if (GameManager.Instance != null && GameManager.Instance.State == GameState.Playing)
                PickupService.SpawnEnemyDrops(this);
            PlayDeath();
            Destroy(gameObject);
            return;
        }

        BeginFlash();
        ProjectileController.PlayHit(transform.position, critical);
        Debug.Log("Enemy HP: " + currentHealth + " / " + maxHealth);
    }

    void BeginFlash()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer == null)
                return;
        }

        if (!flashing)
            colorBeforeFlash = spriteRenderer.color;
        spriteRenderer.color = new Color(1f, 0.78f, 0.78f, 1f);
        float duration = 0.1f;
        switch (deathStyle)
        {
            case EnemyDeathStyle.Fast:
                duration = 0.08f;
                break;
            case EnemyDeathStyle.Tank:
                duration = 0.12f;
                break;
            case EnemyDeathStyle.Ranged:
                duration = 0.1f;
                break;
        }

        flashUntil = Time.time + duration;
        flashing = true;
    }

    void PlayDeath()
    {
        float duration = 0.32f;
        float scale = 0.9f;
        Color color = Color.white;
        switch (deathStyle)
        {
            case EnemyDeathStyle.Fast:
                duration = 0.22f;
                scale = 0.62f;
                color = new Color(1f, 0.55f, 0.45f, 1f);
                break;
            case EnemyDeathStyle.Tank:
                duration = 0.38f;
                scale = 1.45f;
                break;
            case EnemyDeathStyle.Ranged:
                duration = 0.28f;
                scale = 0.72f;
                color = new Color(0.78f, 0.45f, 1f, 1f);
                break;
        }

        bool deathPlayed = false;
        if (EffectSet.Instance != null && EffectSet.Instance.DeathFrames != null && EffectSet.Instance.DeathFrames.Length > 0)
        {
            float fps = EffectSet.Instance.DeathFrames.Length / duration;
            deathPlayed = OneShotEffect.Play(EffectSet.Instance.DeathFrames, transform.position, fps, scale, false, null, color, 9, false);
        }

        if (!deathPlayed)
            OneShotEffect.Spawn(deathSprite, transform.position, duration, scale);
    }
}
