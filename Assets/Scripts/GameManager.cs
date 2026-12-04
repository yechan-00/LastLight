using System;
using UnityEngine;

public enum GameState
{
    Ready,
    Playing,
    Paused,
    LevelUp,
    Victory,
    Defeat
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public static bool GameplayActive =>
        Instance == null || Instance.State == GameState.Playing;

    const string BestSurvivalKey = "LastLight.BestSurvivalSeconds";

    [SerializeField] float timeLimit = 120f;
    [SerializeField] int scorePerEnemy = 100;
    [SerializeField] bool startOnPlay = false;
    [SerializeField] PlayerHealth playerHealth;
    [SerializeField] EnemySpawner enemySpawner;

    int displayedSecond = -1;
    float survivalTime;
    Vector3 playerStartPosition;
    bool hasStartPosition;

    public GameState State { get; private set; } = GameState.Ready;
    public int Score { get; private set; }
    public int EnemiesDefeated { get; private set; }
    public float RemainingTime { get; private set; }
    public float SurvivalTime => survivalTime;
    public float BestSurvivalTime { get; private set; }
    public bool RewardChoicePending { get; private set; }
    public int PlayerCurrentHealth => playerHealth != null ? playerHealth.CurrentHealth : 0;
    public int PlayerMaxHealth => playerHealth != null ? playerHealth.MaxHealth : 0;

    public event Action<GameState> StateChanged;
    public event Action<int> ScoreChanged;
    public event Action<float> RemainingTimeChanged;
    public event Action<int, int> PlayerHealthChanged;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        Time.timeScale = 1f;
        RemainingTime = timeLimit;
        survivalTime = 0f;
        BestSurvivalTime = PlayerPrefs.GetFloat(BestSurvivalKey, 0f);
        State = GameState.Ready;
        BindReferences();
        CapturePlayerStart();
    }

    void Start()
    {
        if (startOnPlay)
            StartGame();
    }

    void Update()
    {
        if (State != GameState.Playing)
            return;

        survivalTime += Time.deltaTime;
        PublishTime();
    }

    void OnDestroy()
    {
        UnbindPlayer();

        if (Instance == this)
            Instance = null;

        Time.timeScale = 1f;
    }

    public void StartGame()
    {
        if (State == GameState.Playing || State == GameState.Paused || State == GameState.LevelUp)
            return;

        if (State == GameState.Victory || State == GameState.Defeat)
            return;

        BeginPlaying();
    }

    public void PauseGame()
    {
        if (State != GameState.Playing)
            return;

        State = GameState.Paused;
        Time.timeScale = 0f;
        StateChanged?.Invoke(State);
    }

    public void ResumeGame()
    {
        if (State != GameState.Paused)
            return;

        Time.timeScale = 1f;
        State = GameState.Playing;
        StateChanged?.Invoke(State);
    }

    public void EnterLevelUp()
    {
        if (State != GameState.Playing)
            return;

        Time.timeScale = 0f;
        State = GameState.LevelUp;
        StateChanged?.Invoke(State);
        if (!RewardChoicePending && EffectSet.Instance != null && playerHealth != null && EffectSet.Instance.LevelUpFrames != null)
            OneShotEffect.Play(EffectSet.Instance.LevelUpFrames, playerHealth.transform.position, 14f, 1.35f, true, null, 6);
    }

    public bool BeginRewardChoice()
    {
        if (State != GameState.Playing)
            return false;

        RewardChoicePending = true;
        EnterLevelUp();
        return true;
    }

    public void ClearRewardFlag()
    {
        RewardChoicePending = false;
    }

    public void CompleteLevelUp()
    {
        if (State != GameState.LevelUp)
            return;

        RewardChoicePending = false;
        Time.timeScale = 1f;
        State = GameState.Playing;
        StateChanged?.Invoke(State);
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        State = GameState.Ready;
        BeginPlaying();
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        CleanupWorld();
        ResetPlayer();
        ResetProgression();
        Score = 0;
        EnemiesDefeated = 0;
        survivalTime = 0f;
        RemainingTime = timeLimit;
        displayedSecond = -1;

        if (enemySpawner != null)
            enemySpawner.ResetRun();

        RestorePlayerLight();
        SnapCamera();

        if (State == GameState.Ready)
        {
            ScoreChanged?.Invoke(Score);
            PublishTime();
            PublishHealth();
            return;
        }

        State = GameState.Ready;
        StateChanged?.Invoke(State);
        ScoreChanged?.Invoke(Score);
        PublishTime();
        PublishHealth();
    }

    public void ReturnToReady()
    {
        ReturnToMainMenu();
    }

    public void AddScoreForEnemy(int amount)
    {
        if (State != GameState.Playing)
            return;

        int grant = amount > 0 ? amount : scorePerEnemy;
        Score += grant;
        EnemiesDefeated++;
        Debug.Log("Score: " + Score);
        ScoreChanged?.Invoke(Score);
    }

    void BeginPlaying()
    {
        Time.timeScale = 1f;
        BindReferences();
        CapturePlayerStart();
        CleanupWorld();
        ResetPlayer();
        ResetProgression();

        Score = 0;
        EnemiesDefeated = 0;
        survivalTime = 0f;
        RemainingTime = timeLimit;
        displayedSecond = -1;

        if (enemySpawner != null)
            enemySpawner.ResetRun();

        RestorePlayerLight();
        SnapCamera();

        State = GameState.Playing;
        Debug.Log("Game Started");
        StateChanged?.Invoke(State);
        ScoreChanged?.Invoke(Score);
        PublishTime();
        PublishHealth();
    }

    void BindReferences()
    {
        if (playerHealth == null)
        {
            GameObject player = GameObject.Find("Player");
            if (player != null)
                playerHealth = player.GetComponent<PlayerHealth>();
        }

        if (enemySpawner == null)
            enemySpawner = FindAnyObjectByType<EnemySpawner>();

        if (playerHealth == null)
            return;

        if (playerHealth.GetComponent<PlayerShadow>() == null)
            playerHealth.gameObject.AddComponent<PlayerShadow>();

        playerHealth.Died -= HandlePlayerDied;
        playerHealth.HealthChanged -= HandleHealthChanged;
        playerHealth.Died += HandlePlayerDied;
        playerHealth.HealthChanged += HandleHealthChanged;
    }

    void UnbindPlayer()
    {
        if (playerHealth == null)
            return;

        playerHealth.Died -= HandlePlayerDied;
        playerHealth.HealthChanged -= HandleHealthChanged;
    }

    void CapturePlayerStart()
    {
        if (hasStartPosition || playerHealth == null)
            return;

        playerStartPosition = playerHealth.transform.position;
        hasStartPosition = true;
    }

    void ResetProgression()
    {
        if (PlayerExperience.Instance != null)
            PlayerExperience.Instance.ResetProgress();
        if (UpgradeManager.Instance != null)
            UpgradeManager.Instance.ResetUpgrades();
    }

    void ResetPlayer()
    {
        if (playerHealth == null)
            return;

        playerHealth.Restore();
        if (playerHealth.GetComponent<PlayerShadow>() == null)
            playerHealth.gameObject.AddComponent<PlayerShadow>();

        Transform playerTransform = playerHealth.transform;
        if (hasStartPosition)
            playerTransform.position = playerStartPosition;

        Rigidbody2D body = playerHealth.GetComponent<Rigidbody2D>();
        if (body == null)
            return;

        body.position = playerTransform.position;
        body.linearVelocity = Vector2.zero;
        body.angularVelocity = 0f;
    }

    void RestorePlayerLight()
    {
        if (playerHealth == null)
            return;

        PlayerLight light = playerHealth.GetComponent<PlayerLight>();
        if (light != null)
            light.RestoreFull();
    }

    void SnapCamera()
    {
        CameraFollow follow = FindAnyObjectByType<CameraFollow>();
        if (follow != null)
            follow.SnapToTarget();
    }

    void CleanupWorld()
    {
        EnsureStageDirector();
        if (StageManager.Instance != null)
            StageManager.Instance.ResetRun();

        EnemyHealth[] enemies = FindObjectsByType<EnemyHealth>();
        for (int i = 0; i < enemies.Length; i++)
        {
            if (enemies[i] != null)
                Destroy(enemies[i].gameObject);
        }

        ProjectileController[] shots = FindObjectsByType<ProjectileController>();
        for (int i = 0; i < shots.Length; i++)
        {
            if (shots[i] != null)
                Destroy(shots[i].gameObject);
        }

        EnemyProjectile[] enemyShots = FindObjectsByType<EnemyProjectile>();
        for (int i = 0; i < enemyShots.Length; i++)
        {
            if (enemyShots[i] != null)
                Destroy(enemyShots[i].gameObject);
        }

        OneShotEffect[] effects = FindObjectsByType<OneShotEffect>(FindObjectsInactive.Include);
        for (int i = 0; i < effects.Length; i++)
        {
            if (effects[i] != null)
                Destroy(effects[i].gameObject);
        }

        PickupService.ClearAll();
    }

    void EnsureStageDirector()
    {
        if (!Application.isPlaying || StageManager.Instance != null)
            return;

        GameObject director = new GameObject("StageDirector");
        director.AddComponent<BossWarningUI>();
        director.AddComponent<BossHealthBar>();
        director.AddComponent<StageTransitionUI>();
        director.AddComponent<BossManager>();
        director.AddComponent<StageManager>();
    }

    void HandlePlayerDied()
    {
        EndGame(GameState.Defeat);
    }

    void HandleHealthChanged(int current, int max)
    {
        PlayerHealthChanged?.Invoke(current, max);
    }

    void EndGame(GameState result)
    {
        if (State != GameState.Playing)
            return;

        if (result != GameState.Victory && result != GameState.Defeat)
            return;

        if (result == GameState.Defeat && survivalTime > BestSurvivalTime)
        {
            BestSurvivalTime = survivalTime;
            PlayerPrefs.SetFloat(BestSurvivalKey, BestSurvivalTime);
            PlayerPrefs.Save();
        }

        Time.timeScale = 1f;
        State = result;
        Debug.Log(result == GameState.Victory ? "Victory" : "Defeat");
        StateChanged?.Invoke(State);
        PublishTime();
    }

    void PublishTime()
    {
        int second = Mathf.FloorToInt(Mathf.Max(0f, survivalTime));
        if (second == displayedSecond)
            return;

        displayedSecond = second;
        RemainingTimeChanged?.Invoke(survivalTime);
    }

    void PublishHealth()
    {
        if (playerHealth == null)
            return;

        PlayerHealthChanged?.Invoke(playerHealth.CurrentHealth, playerHealth.MaxHealth);
    }
}
