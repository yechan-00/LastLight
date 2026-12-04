using System;
using System.Collections.Generic;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [SerializeField] GameObject enemyPrefab;
    [SerializeField] GameObject normalPrefab;
    [SerializeField] GameObject fastPrefab;
    [SerializeField] GameObject tankPrefab;
    [SerializeField] GameObject rangedPrefab;

    [SerializeField] float initialSpawnInterval = 0.9f;
    [SerializeField] float minimumSpawnInterval = 0.32f;
    [SerializeField] float timeToReachMinimumInterval = 180f;

    [SerializeField] float doubleSpawnStartTime = 60f;
    [SerializeField] int earlySpawnCount = 1;
    [SerializeField] int lateSpawnCountMin = 1;
    [SerializeField] int lateSpawnCountMax = 2;
    [SerializeField] float pressureSpawnStartTime = 120f;
    [SerializeField] int pressureSpawnCount = 2;
    [SerializeField] float swarmSpawnStartTime = 180f;
    [SerializeField] int swarmSpawnCountMin = 2;
    [SerializeField] int swarmSpawnCountMax = 3;

    [SerializeField] int maxEnemies = 60;
    [SerializeField] int capEarly = 10;
    [SerializeField] int capMid = 16;
    [SerializeField] int capLate = 26;
    [SerializeField] int capPressure = 38;
    [SerializeField] int capMaximum = 55;
    [SerializeField] int wave2FastPercent = 18;
    [SerializeField] int wave3FastPercent = 28;
    [SerializeField] int wave3TankPercent = 14;
    [SerializeField] int wave4FastPercent = 28;
    [SerializeField] int wave4TankPercent = 20;
    [SerializeField] int wave4RangedPercent = 14;

    [SerializeField] float innerMinX = -30f;
    [SerializeField] float innerMaxX = 30f;
    [SerializeField] float innerMinY = -20f;
    [SerializeField] float innerMaxY = 20f;
    [SerializeField] float edgeInset = 0.55f;
    [SerializeField] float minDistanceFromPlayer = 7f;
    [SerializeField] float minSeparation = 1.2f;
    [SerializeField] float offscreenMarginMin = 2f;
    [SerializeField] float offscreenMarginMax = 4f;
    [SerializeField] int spawnAttempts = 12;

    readonly List<EnemyHealth> alive = new List<EnemyHealth>();
    Transform player;
    Camera view;
    float elapsed;
    float timer;
    float nextMissLogTime;
    int currentWave = 1;

    public int CurrentWave => currentWave;
    public float Elapsed => elapsed;
    public int MaxEnemies => CurrentEnemyCap();

    public event Action<int, bool> WaveChanged;

    public static int WaveAtTime(float seconds)
    {
        if (seconds < 30f)
            return 1;
        if (seconds < 60f)
            return 2;
        if (seconds < 90f)
            return 3;
        return 4;
    }

    public GameObject SelectEnemyPrefab(int wave, int roll)
    {
        if (roll < 0)
            roll = 0;
        if (roll > 99)
            roll = 99;
        if (wave < 1)
            wave = 1;
        if (wave > 4)
            wave = 4;

        if (wave == 1)
            return NormalSource();

        if (wave == 2)
        {
            int fast = Mathf.Clamp(wave2FastPercent, 0, 100);
            return roll < 100 - fast ? NormalSource() : FastSource();
        }

        if (wave == 3)
        {
            int tank = Mathf.Clamp(wave3TankPercent, 0, 100);
            int fast = Mathf.Clamp(wave3FastPercent, 0, 100 - tank);
            int normalEnd = 100 - fast - tank;
            if (roll < normalEnd)
                return NormalSource();
            if (roll < normalEnd + fast)
                return FastSource();
            return TankSource();
        }

        int rangedShare = Mathf.Clamp(wave4RangedPercent, 0, 100);
        int tankShare = Mathf.Clamp(wave4TankPercent, 0, 100 - rangedShare);
        int fastShare = Mathf.Clamp(wave4FastPercent, 0, 100 - rangedShare - tankShare);
        int normalShare = 100 - fastShare - tankShare - rangedShare;
        if (roll < normalShare)
            return NormalSource();
        if (roll < normalShare + fastShare)
            return FastSource();
        if (roll < normalShare + fastShare + tankShare)
            return TankSource();
        return RangedSource();
    }

    public void ApplyStageProfile(int stage, bool endless)
    {
        if (!endless)
        {
            if (stage <= 1)
                elapsed = 0f;
            else if (stage == 2)
                elapsed = 60f;
            else
                elapsed = 120f;
        }
        else if (elapsed < 150f)
            elapsed = 150f;

        currentWave = WaveAtTime(elapsed);
        WaveChanged?.Invoke(currentWave, false);
    }

    public void ResetRun()
    {
        elapsed = 0f;
        timer = 0f;
        currentWave = 1;
        nextMissLogTime = 0f;
        alive.Clear();
        WaveChanged?.Invoke(currentWave, false);
    }

    public int CurrentEnemyCap()
    {
        int cap = capEarly;
        if (elapsed >= 30f)
            cap = capMid;
        if (elapsed >= 60f)
            cap = capLate;
        if (elapsed >= 120f)
            cap = capPressure;
        if (elapsed >= 180f)
            cap = capMaximum;

        int ceiling = Mathf.Max(1, maxEnemies);
        if (cap > ceiling)
            cap = ceiling;
        if (cap < 1)
            cap = 1;
        return cap;
    }

    void Update()
    {
        if (!GameManager.GameplayActive || BossManager.CrowdHeld)
            return;

        elapsed += Time.deltaTime;
        RefreshWave(true);

        float interval = CurrentInterval();
        timer += Time.deltaTime;
        if (timer < interval)
            return;

        if (AliveCount() >= CurrentEnemyCap())
        {
            timer = interval;
            return;
        }

        timer = 0f;
        SpawnWave();
    }

    void RefreshWave(bool announce)
    {
        int wave = WaveAtTime(elapsed);
        if (wave == currentWave)
            return;

        currentWave = wave;
        WaveChanged?.Invoke(currentWave, announce);
    }

    float CurrentInterval()
    {
        float duration = Mathf.Max(0.01f, timeToReachMinimumInterval);
        float t = Mathf.Clamp01(elapsed / duration);
        return Mathf.Lerp(initialSpawnInterval, minimumSpawnInterval, t);
    }

    int AliveCount()
    {
        for (int i = 0; i < alive.Count; i++)
        {
            if (alive[i] == null)
            {
                alive.RemoveAt(i);
                i--;
            }
        }

        return alive.Count;
    }

    public int CopyLiving(System.Collections.Generic.List<EnemyHealth> destination)
    {
        if (destination == null)
            return 0;

        destination.Clear();
        for (int i = 0; i < alive.Count; i++)
        {
            if (alive[i] == null)
            {
                alive.RemoveAt(i);
                i--;
                continue;
            }

            if (!alive[i].IsDefeated)
                destination.Add(alive[i]);
        }

        return destination.Count;
    }

    public void Register(EnemyHealth health)
    {
        if (health != null && !alive.Contains(health))
            alive.Add(health);
    }

    void SpawnWave()
    {
        int count = SpawnCount();
        var used = new List<Vector2>(count);

        for (int i = 0; i < count; i++)
        {
            if (AliveCount() >= CurrentEnemyCap())
                return;

            GameObject prefab = SelectEnemyPrefab(currentWave, UnityEngine.Random.Range(0, 100));
            if (prefab == null)
                continue;

            float halfExtent = SpawnInset(prefab);
            if (!TryOffscreenPosition(used, halfExtent, out Vector2 position))
            {
                LogSpawnMiss();
                continue;
            }

            used.Add(position);

            GameObject enemy = Instantiate(prefab, position, Quaternion.identity);
            EnemyHealth health = enemy.GetComponent<EnemyHealth>();
            if (health != null)
                alive.Add(health);
        }
    }

    int SpawnCount()
    {
        if (elapsed >= swarmSpawnStartTime)
        {
            int swarmMin = Mathf.Max(1, Mathf.Min(swarmSpawnCountMin, swarmSpawnCountMax));
            int swarmMax = Mathf.Max(swarmMin, swarmSpawnCountMax);
            return UnityEngine.Random.Range(swarmMin, swarmMax + 1);
        }

        if (elapsed >= pressureSpawnStartTime)
            return Mathf.Max(1, pressureSpawnCount);

        if (elapsed < doubleSpawnStartTime)
            return Mathf.Max(1, earlySpawnCount);

        int min = Mathf.Max(1, Mathf.Min(lateSpawnCountMin, lateSpawnCountMax));
        int max = Mathf.Max(min, lateSpawnCountMax);
        return UnityEngine.Random.Range(min, max + 1);
    }

    float SpawnInset(GameObject prefab)
    {
        float reach = edgeInset;
        BoxCollider2D box = prefab.GetComponent<BoxCollider2D>();
        if (box != null)
        {
            Vector3 scale = prefab.transform.localScale;
            float halfWidth = box.size.x * Mathf.Abs(scale.x) * 0.5f;
            float halfHeight = box.size.y * Mathf.Abs(scale.y) * 0.5f;
            reach = Mathf.Max(halfWidth, halfHeight) + 0.2f;
        }

        return Mathf.Max(edgeInset, reach);
    }

    bool TryOffscreenPosition(List<Vector2> used, float halfExtent, out Vector2 position)
    {
        position = Vector2.zero;
        CacheLookups();
        if (view == null)
            return false;

        float halfHeight = view.orthographicSize;
        float halfWidth = halfHeight * Mathf.Max(0.01f, view.aspect);
        Vector3 focus = view.transform.position;
        float viewMinX = focus.x - halfWidth;
        float viewMaxX = focus.x + halfWidth;
        float viewMinY = focus.y - halfHeight;
        float viewMaxY = focus.y + halfHeight;

        float inset = Mathf.Max(edgeInset, halfExtent);
        float xMin = innerMinX + inset;
        float xMax = innerMaxX - inset;
        float yMin = innerMinY + inset;
        float yMax = innerMaxY - inset;
        if (xMin > xMax || yMin > yMax)
            return false;

        int attempts = Mathf.Max(1, spawnAttempts);
        for (int attempt = 0; attempt < attempts; attempt++)
        {
            float margin = UnityEngine.Random.Range(offscreenMarginMin, offscreenMarginMax) + halfExtent;
            int side = UnityEngine.Random.Range(0, 4);
            Vector2 candidate;
            if (side == 0)
                candidate = new Vector2(UnityEngine.Random.Range(viewMinX, viewMaxX), viewMaxY + margin);
            else if (side == 1)
                candidate = new Vector2(UnityEngine.Random.Range(viewMinX, viewMaxX), viewMinY - margin);
            else if (side == 2)
                candidate = new Vector2(viewMinX - margin, UnityEngine.Random.Range(viewMinY, viewMaxY));
            else
                candidate = new Vector2(viewMaxX + margin, UnityEngine.Random.Range(viewMinY, viewMaxY));

            candidate.x = Mathf.Clamp(candidate.x, xMin, xMax);
            candidate.y = Mathf.Clamp(candidate.y, yMin, yMax);

            if (OverlapsView(candidate, halfExtent, viewMinX, viewMaxX, viewMinY, viewMaxY))
                continue;
            if (!IsClear(candidate, used))
                continue;

            position = candidate;
            return true;
        }

        return false;
    }

    static bool OverlapsView(Vector2 candidate, float halfExtent, float viewMinX, float viewMaxX, float viewMinY, float viewMaxY)
    {
        float left = candidate.x - halfExtent;
        float right = candidate.x + halfExtent;
        float bottom = candidate.y - halfExtent;
        float top = candidate.y + halfExtent;
        if (right < viewMinX || left > viewMaxX || top < viewMinY || bottom > viewMaxY)
            return false;
        return true;
    }

    bool IsClear(Vector2 candidate, List<Vector2> used)
    {
        if (player != null)
        {
            Vector2 playerPosition = player.position;
            if ((candidate - playerPosition).sqrMagnitude < minDistanceFromPlayer * minDistanceFromPlayer)
                return false;
        }

        for (int i = 0; i < used.Count; i++)
        {
            if ((candidate - used[i]).sqrMagnitude < minSeparation * minSeparation)
                return false;
        }

        return true;
    }

    void LogSpawnMiss()
    {
        if (Time.unscaledTime < nextMissLogTime)
            return;

        nextMissLogTime = Time.unscaledTime + 3f;
        Debug.Log("Enemy spawn skipped: no valid point outside the camera and inside the arena.");
    }

    GameObject NormalSource()
    {
        return normalPrefab != null ? normalPrefab : enemyPrefab;
    }

    GameObject FastSource()
    {
        return fastPrefab != null ? fastPrefab : NormalSource();
    }

    GameObject TankSource()
    {
        return tankPrefab != null ? tankPrefab : NormalSource();
    }

    GameObject RangedSource()
    {
        return rangedPrefab != null ? rangedPrefab : NormalSource();
    }

    void CacheLookups()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.Find("Player");
            if (playerObject != null)
                player = playerObject.transform;
        }

        if (view == null)
            view = Camera.main;
    }

    void OnDrawGizmos()
    {
        float xMin = innerMinX + edgeInset;
        float xMax = innerMaxX - edgeInset;
        float yMin = innerMinY + edgeInset;
        float yMax = innerMaxY - edgeInset;

        Gizmos.color = new Color(1f, 0.82f, 0.2f, 0.9f);
        Gizmos.DrawLine(new Vector3(xMin, yMax, 0f), new Vector3(xMax, yMax, 0f));
        Gizmos.DrawLine(new Vector3(xMin, yMin, 0f), new Vector3(xMax, yMin, 0f));
        Gizmos.DrawLine(new Vector3(xMin, yMin, 0f), new Vector3(xMin, yMax, 0f));
        Gizmos.DrawLine(new Vector3(xMax, yMin, 0f), new Vector3(xMax, yMax, 0f));
    }
}
