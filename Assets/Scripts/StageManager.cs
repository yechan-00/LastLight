using UnityEngine;

public class StageManager : MonoBehaviour
{
    public static StageManager Instance { get; private set; }

    int stage = 1;
    bool endless;
    float elapsed;
    bool bossCalled;

    public int Stage => stage;
    public bool Endless => endless;
    public float Elapsed => elapsed;
    public string StageLabel => endless ? "무한" : "스테이지 " + stage;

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

    void Update()
    {
        if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
            return;
        if (BossManager.CrowdHeld)
            return;

        elapsed += Time.deltaTime;
        if (endless || bossCalled || BossManager.Instance == null)
            return;
        if (BossManager.Instance.Active != null || BossManager.Instance.IntroRunning)
            return;
        if (elapsed < BossTime())
            return;

        bossCalled = true;
        BossManager.Instance.BeginIntro(KindFor(stage));
    }

    public void ResetRun()
    {
        stage = 1;
        endless = false;
        elapsed = 0f;
        bossCalled = false;
        if (BossManager.Instance != null)
            BossManager.Instance.ClearAll();
        else
            BossRewardChest.Clear();

        StageBackground background = FindAnyObjectByType<StageBackground>();
        if (background != null)
            background.SetStageImmediate(0);

        EnemySpawner spawner = FindAnyObjectByType<EnemySpawner>();
        if (spawner != null)
            spawner.ApplyStageProfile(1, false);

        if (StageTransitionUI.Instance != null)
            StageTransitionUI.Instance.Hide();
    }

    public void AdvanceAfterReward()
    {
        if (!BossRewardChest.Claim())
            return;

        if (stage >= 3)
        {
            endless = true;
            bossCalled = true;
            EnemySpawner spawner = FindAnyObjectByType<EnemySpawner>();
            if (spawner != null)
                spawner.ApplyStageProfile(3, true);
            if (StageTransitionUI.Instance != null)
                StageTransitionUI.Instance.Show("무한 생존", "어둠 속에서 살아남으세요");
            return;
        }

        stage++;
        elapsed = 0f;
        bossCalled = false;
        StageBackground background = FindAnyObjectByType<StageBackground>();
        if (background != null)
            background.TransitionTo(stage - 1);
        EnemySpawner spawnerNext = FindAnyObjectByType<EnemySpawner>();
        if (spawnerNext != null)
            spawnerNext.ApplyStageProfile(stage, false);
        if (StageTransitionUI.Instance != null)
            StageTransitionUI.Instance.Show(BannerTitle(stage), Subtitle(stage));
    }

    public UpgradeOffer[] BuildRewards()
    {
        UpgradeManager upgrades = UpgradeManager.Instance;
        var offers = new UpgradeOffer[3];
        offers[0] = upgrades != null ? upgrades.MakeOffer(UpgradeId.Power) : default;
        UpgradeOffer secondary;
        if (upgrades != null && upgrades.TryMakeSecondary(out secondary))
            offers[1] = secondary;
        else
            offers[1] = upgrades != null ? upgrades.MakeOffer(UpgradeId.Rapid) : default;

        PlayerHealth health = PlayerHealth.FindPlayer();
        if (health != null && health.CanHeal && upgrades != null)
            offers[2] = upgrades.MakeHeal();
        else if (PlayerLight.Instance != null && PlayerLight.Instance.CanRestore && upgrades != null)
            offers[2] = upgrades.MakeLight();
        else
            offers[2] = upgrades != null ? upgrades.MakeOffer(UpgradeId.Critical) : default;
        return offers;
    }

    float BossTime()
    {
        return stage >= 3 ? 150f : 120f;
    }

    static BossKind KindFor(int number)
    {
        if (number == 2)
            return BossKind.ShadowDevourer;
        if (number >= 3)
            return BossKind.LastGuardian;
        return BossKind.RuinSentinel;
    }

    static string BannerTitle(int number)
    {
        return "스테이지 " + number.ToString("00");
    }

    static string Subtitle(int number)
    {
        if (number == 2)
            return "그림자의 숲";
        if (number >= 3)
            return "최후의 성역";
        return "잊혀진 거리";
    }
}
