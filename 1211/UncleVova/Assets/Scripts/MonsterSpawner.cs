using UnityEngine;

// Sends groups of monsters at the hero from around the city, out of sight (#29).
// The longer you survive, the faster the groups come, the bigger they are and the more reds appear.
public class MonsterSpawner : MonoBehaviour
{
    public GameObject blueMonster;
    public GameObject redMonster;

    [Header("Waves")]
    public float spawnMinDistance = 22f;  // meters from the hero (far: they walk out of the mist)
    public float spawnMaxDistance = 30f;
    public float groupRadius = 2.5f;      // monsters of one wave come from the same spot
    public float firstWaveDelay = 2f;
    public float waveInterval = 3.2f;
    public float minWaveInterval = 1.3f;
    public float intervalShrinkPerSecond = 0.01f;
    public int minPerWave = 2;
    public int maxPerWave = 3;
    public float secondsPerExtraMonster = 40f;
    public int maxAlive = 16;             // at the start ...
    public float extraAlivePerSecond = 0.1f;
    public int maxAliveCap = 45;          // ... and at most

    [Header("Red monsters")]
    public float redChanceStart = 0.15f;
    public float redChanceMax = 0.5f;
    public float redChancePerSecond = 0.003f;

    [Header("Zombies (night city)")]
    public GameObject zombieMonster;
    public float zombieFromSeconds = 8f;      // the first waves are slimes only
    public float zombieChanceStart = 0.25f;
    public float zombieChanceMax = 0.45f;
    public float zombieChancePerSecond = 0.002f;

    [Header("Turtles (#26)")]
    public GameObject turtleMonster;
    public float turtleFromSeconds = 45f;     // no turtles before this time
    public float turtleChancePerSecond = 0.002f;
    public float turtleChanceMax = 0.25f;

    [Header("Boss (#23)")]
    public GameObject boss;
    public float firstBossAt = 120f;      // seconds
    public float bossEvery = 150f;
    public int bossBaseHp = 40;
    public int bossHpPerNumber = 30;      // each next boss is tougher
    public int bossBaseCoins = 12;
    public int bossCoinsPerNumber = 6;

    float nextWaveTime;
    float nextBossTime;
    int bossCount;

    void Start()
    {
        nextWaveTime = Time.time + firstWaveDelay;
        nextBossTime = firstBossAt;
    }

    void Update()
    {
        Stage stage = Stage.Instance;
        PlayerController player = PlayerController.Instance;
        if (stage == null || player == null || player.IsDead) return;

        // No normal waves during a boss fight.
        if (Boss.Current != null)
        {
            nextWaveTime = Time.time + firstWaveDelay;   // short break after the boss
            return;
        }
        float t = stage.Elapsed;
        if (boss != null && t >= nextBossTime)
        {
            SpawnBoss(player);
            nextBossTime += bossEvery;
            return;
        }

        if (Time.time < nextWaveTime) return;
        SpawnWave(t, player);
        nextWaveTime = Time.time + Mathf.Max(minWaveInterval, waveInterval - t * intervalShrinkPerSecond);
    }

    void SpawnWave(float t, PlayerController player)
    {
        CityMap map = CityMap.Instance;
        if (map == null) return;

        int cap = Mathf.Min(maxAliveCap, maxAlive + Mathf.FloorToInt(t * extraAlivePerSecond));
        int count = Random.Range(minPerWave, maxPerWave + 1) + Mathf.FloorToInt(t / secondsPerExtraMonster);
        count = Mathf.Min(count, cap - Monster.Alive.Count);
        if (count <= 0) return;
        if (!map.TryFindSpawnPoint(player.CameraFocus, spawnMinDistance, spawnMaxDistance, out Vector3 center)) return;

        float redChance = Mathf.Min(redChanceMax, redChanceStart + t * redChancePerSecond);
        float turtleChance = t < turtleFromSeconds ? 0f
            : Mathf.Min(turtleChanceMax, (t - turtleFromSeconds) * turtleChancePerSecond + 0.05f);
        float zombieChance = t < zombieFromSeconds ? 0f
            : Mathf.Min(zombieChanceMax, zombieChanceStart + (t - zombieFromSeconds) * zombieChancePerSecond);

        for (int i = 0; i < count; i++)
        {
            GameObject prefab = Random.value < redChance ? redMonster : blueMonster;
            if (zombieMonster != null && Random.value < zombieChance) prefab = zombieMonster;
            if (turtleMonster != null && Random.value < turtleChance) prefab = turtleMonster;
            if (prefab == null) continue;
            Vector3 pos = i == 0 ? center : map.FreeSpotNear(center, groupRadius);
            Instantiate(prefab, pos, Quaternion.identity);
        }
    }

    void SpawnBoss(PlayerController player)
    {
        CityMap map = CityMap.Instance;
        Vector3 pos = player.CameraFocus + Vector3.forward * 22f;
        if (map != null) map.TryFindSpawnPoint(player.CameraFocus, 20f, 26f, out pos);
        pos.y = 0.5f;

        bossCount++;
        GameObject go = Instantiate(boss, pos, Quaternion.identity);

        // Set before the monster's Start() reads them.
        Monster m = go.GetComponent<Monster>();
        m.maxHp = bossBaseHp + bossHpPerNumber * (bossCount - 1);
        m.coinDrop = bossBaseCoins + bossCoinsPerNumber * (bossCount - 1);
        Boss b = go.GetComponent<Boss>();
        b.Number = bossCount;
        if (bossCount > 1) b.displayName += "  Lv " + bossCount;
        Debug.Log($"BOSS {bossCount} incoming! HP {m.maxHp}");
    }
}
