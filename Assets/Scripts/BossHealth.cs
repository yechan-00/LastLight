using System;
using UnityEngine;

public class BossHealth : MonoBehaviour
{
    EnemyHealth body;
    int maxHealth = 1;
    float phaseAt = 0.5f;
    bool phase2;

    public bool Phase2 => phase2;
    public int Current => body != null ? body.CurrentHealth : 0;
    public int Max => maxHealth;
    public event Action PhaseChanged;
    public event Action Died;

    public void Setup(EnemyHealth health, int hp, float threshold)
    {
        body = health;
        maxHealth = hp < 1 ? 1 : hp;
        phaseAt = threshold;
        body.KeepOnDeath = true;
        body.SetHealth(maxHealth);
        body.SetRewards(0, 0);
        body.HealthChanged += OnHealth;
        body.Defeated += OnDied;
    }

    public void Lock(bool locked)
    {
        if (body != null)
            body.DamageLocked = locked;
    }

    void OnHealth(int current, int maximum)
    {
        if (!phase2 && current > 0 && maximum > 0 && current <= maximum * phaseAt)
        {
            phase2 = true;
            PhaseChanged?.Invoke();
        }
    }

    void OnDied()
    {
        Lock(true);
        Died?.Invoke();
    }
}
