using System;
using UnityEngine;

public class PlayerExperience : MonoBehaviour
{
    public static PlayerExperience Instance { get; private set; }

    [SerializeField] int normalEnemyExperience = 10;
    [SerializeField] int baseRequiredExperience = 30;
    [SerializeField] float requirementGrowth = 1.25f;

    int level = 1;
    int currentExp;
    int requiredExp;
    int pendingLevelUps;

    public int Level => level;
    public int CurrentExp => currentExp;
    public int RequiredExp => requiredExp;
    public int PendingLevelUps => pendingLevelUps;
    public int NormalEnemyExperience => normalEnemyExperience;

    public event Action<int, int, int> ExperienceChanged;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        ResetProgress();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public static int RequiredForLevel(int currentLevel, int baseRequired, float growth)
    {
        if (currentLevel < 1)
            currentLevel = 1;
        if (baseRequired < 1)
            baseRequired = 1;
        if (growth < 1f)
            growth = 1f;

        return Mathf.RoundToInt(baseRequired * Mathf.Pow(growth, currentLevel - 1));
    }

    public void ResetProgress()
    {
        level = 1;
        currentExp = 0;
        pendingLevelUps = 0;
        requiredExp = RequiredForLevel(level, baseRequiredExperience, requirementGrowth);
        ExperienceChanged?.Invoke(level, currentExp, requiredExp);
    }

    public bool AddExperience(int amount)
    {
        if (amount <= 0 || GameManager.Instance == null)
            return false;

        if (GameManager.Instance.State != GameState.Playing)
            return false;

        currentExp += amount;
        int gainedLevels = 0;
        int guard = 0;
        while (currentExp >= requiredExp && guard < 100)
        {
            currentExp -= requiredExp;
            level++;
            requiredExp = RequiredForLevel(level, baseRequiredExperience, requirementGrowth);
            gainedLevels++;
            guard++;
        }

        ExperienceChanged?.Invoke(level, currentExp, requiredExp);

        if (gainedLevels <= 0)
            return true;

        pendingLevelUps += gainedLevels;
        if (GameManager.Instance.State == GameState.Playing)
            GameManager.Instance.EnterLevelUp();
        return true;
    }

    public void ConsumePendingLevelUp()
    {
        if (pendingLevelUps > 0)
            pendingLevelUps--;
    }
}
