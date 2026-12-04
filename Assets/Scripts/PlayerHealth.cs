using System;
using System.Collections;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] int maxHealth = 5;
    [SerializeField] float invincibilityDuration = 1f;
    [SerializeField] float flashSpeed = 8f;
    [SerializeField] Color hitFlashColor = new Color(1f, 0.28f, 0.28f, 1f);

    int currentHealth;
    int baseMaxHealth;
    int armor;
    bool defeated;
    float invincibleUntil;
    SpriteRenderer spriteRenderer;
    Color originalColor = Color.white;
    Coroutine flashRoutine;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public int Armor => armor;
    public bool CanHeal => !defeated && currentHealth > 0 && currentHealth < maxHealth;
    public bool IsInvincible => Time.time < invincibleUntil;

    public static PlayerHealth FindPlayer()
    {
        if (Instance != null)
            return Instance;

        GameObject player = GameObject.Find("Player");
        if (player == null)
            return null;
        return player.GetComponent<PlayerHealth>();
    }

    public static PlayerHealth Instance { get; private set; }

    public event Action Died;
    public event Action<int, int> HealthChanged;

    void Awake()
    {
        Instance = this;
        Transform visual = transform.Find("Visual/CharacterSprite");
        if (visual != null)
            spriteRenderer = visual.GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
            originalColor = spriteRenderer.color;

        baseMaxHealth = maxHealth;
        Restore();
    }

    public void SetArmor(int value)
    {
        armor = value < 0 ? 0 : value;
    }

    public bool TryHeal(int amount)
    {
        if (amount <= 0 || !CanHeal)
            return false;

        currentHealth += amount;
        if (currentHealth > maxHealth)
            currentHealth = maxHealth;

        HealthChanged?.Invoke(currentHealth, maxHealth);
        return true;
    }

    public void IncreaseMaxAndHeal(int amount)
    {
        if (amount <= 0 || defeated)
            return;

        maxHealth += amount;
        currentHealth += amount;
        if (currentHealth > maxHealth)
            currentHealth = maxHealth;

        HealthChanged?.Invoke(currentHealth, maxHealth);
    }

    void OnDisable()
    {
        StopFlash();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void Restore()
    {
        defeated = false;
        armor = 0;
        maxHealth = baseMaxHealth > 0 ? baseMaxHealth : maxHealth;
        currentHealth = maxHealth;
        invincibleUntil = 0f;
        StopFlash();
        HealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void TakeDamage(int damage)
    {
        if (damage <= 0 || defeated || currentHealth <= 0)
            return;

        if (!GameManager.GameplayActive)
            return;

        if (Time.time < invincibleUntil)
            return;

        int applied = damage;
        if (armor > 0)
            applied = Mathf.Max(1, damage - armor);

        currentHealth -= applied;
        if (currentHealth < 0)
            currentHealth = 0;

        invincibleUntil = Time.time + invincibilityDuration;
        StartFlash();
        HealthChanged?.Invoke(currentHealth, maxHealth);

        if (currentHealth > 0)
            return;

        defeated = true;
        Died?.Invoke();
    }

    void StartFlash()
    {
        if (!isActiveAndEnabled || spriteRenderer == null)
            return;

        StopFlash();
        flashRoutine = StartCoroutine(Flash());
    }

    IEnumerator Flash()
    {
        float elapsed = 0f;
        while (elapsed < invincibilityDuration)
        {
            if (spriteRenderer == null)
                yield break;

            float wave = Mathf.PingPong(elapsed * flashSpeed, 1f);
            spriteRenderer.color = Color.Lerp(originalColor, hitFlashColor, wave);
            elapsed += Time.deltaTime;
            yield return null;
        }

        flashRoutine = null;
        RestoreColor();
    }

    void StopFlash()
    {
        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }

        RestoreColor();
    }

    void RestoreColor()
    {
        if (spriteRenderer != null)
            spriteRenderer.color = originalColor;
    }
}
