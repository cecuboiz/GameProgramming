using System.Collections.Generic;
using UnityEngine;

// Sends rows of blue and red monsters from far ahead.
// The further you get, the faster the waves come, the bigger they are and the more reds appear.
public class MonsterSpawner : MonoBehaviour
{
    public GameObject blueMonster;
    public GameObject redMonster;

    [Header("Waves")]
    public float spawnAhead = 26f;        // meters in front of the view
    public float firstWaveDelay = 2f;
    public float waveInterval = 3.5f;
    public float minWaveInterval = 1.4f;
    public float intervalShrinkPerMeter = 0.01f;
    public int minPerWave = 2;
    public int maxPerWave = 3;
    public float metersPerExtraMonster = 60f;
    public float laneSpacing = 1.6f;

    [Header("Red monsters")]
    public float redChanceStart = 0.15f;
    public float redChanceMax = 0.5f;
    public float redChancePerMeter = 0.003f;

    [Header("Turtles (#26)")]
    public GameObject turtleMonster;
    public float turtleFromMeters = 60f;      // no turtles before this distance
    public float turtleChancePerMeter = 0.002f;
    public float turtleChanceMax = 0.25f;

    [Header("Boss (#23)")]
    public GameObject boss;
    public float bossEvery = 300f;        // meters between bosses
    public int bossBaseHp = 40;
    public int bossHpPerNumber = 30;      // each next boss is tougher
    public int bossBaseCoins = 12;
    public int bossCoinsPerNumber = 6;

    float nextWaveTime;
    float nextBossZ;
    int bossCount;

    void Start()
    {
        nextWaveTime = Time.time + firstWaveDelay;
        nextBossZ = bossEvery;
    }

    void Update()
    {
        Stage stage = Stage.Instance;
        if (stage == null) return;

        // No normal waves during a boss fight.
        if (Boss.Current != null)
        {
            nextWaveTime = Time.time + firstWaveDelay;   // short break after the boss
            return;
        }
        if (!stage.Scrolling) return;
        if (boss != null && stage.ScrollZ >= nextBossZ)
        {
            SpawnBoss(stage);
            nextBossZ += bossEvery;
            return;
        }

        if (Time.time < nextWaveTime) return;

        SpawnWave(stage);
        float interval = Mathf.Max(minWaveInterval, waveInterval - stage.ScrollZ * intervalShrinkPerMeter);
        nextWaveTime = Time.time + interval;
    }

    void SpawnWave(Stage stage)
    {
        float distance = stage.ScrollZ;

        // Lanes across the track, shuffled so monsters never overlap in one row.
        List<float> lanes = new List<float>();
        float limit = stage.halfWidth - 0.8f;
        for (float x = -limit; x <= limit + 0.01f; x += laneSpacing) lanes.Add(x);
        for (int i = 0; i < lanes.Count; i++)
        {
            int j = Random.Range(i, lanes.Count);
            float tmp = lanes[i]; lanes[i] = lanes[j]; lanes[j] = tmp;
        }

        int extra = Mathf.FloorToInt(distance / metersPerExtraMonster);
        int count = Mathf.Min(lanes.Count, Random.Range(minPerWave, maxPerWave + 1) + extra);
        float redChance = Mathf.Min(redChanceMax, redChanceStart + distance * redChancePerMeter);

        for (int i = 0; i < count; i++)
        {
            float turtleChance = distance < turtleFromMeters ? 0f
                : Mathf.Min(turtleChanceMax, (distance - turtleFromMeters) * turtleChancePerMeter + 0.05f);
            GameObject prefab = Random.value < redChance ? redMonster : blueMonster;
            if (turtleMonster != null && Random.value < turtleChance) prefab = turtleMonster;
            if (prefab == null) continue;
            Vector3 pos = new Vector3(lanes[i], 0.5f, stage.ScrollZ + spawnAhead + Random.Range(0f, 2f));
            Instantiate(prefab, pos, Quaternion.identity);
        }
    }

    void SpawnBoss(Stage stage)
    {
        bossCount++;
        Vector3 pos = new Vector3(0f, 0.5f, stage.ScrollZ + spawnAhead);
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
