using UnityEngine;

// Shared visual effects for the game scene: hit sparks, coin sparkle, hit flash material.
// Death bursts are set per monster prefab (Monster.deathEffect).
public class Effects : MonoBehaviour
{
    public static Effects Instance { get; private set; }

    public GameObject hitSpark;       // where a ball hits a monster
    public GameObject coinSparkle;    // when the hero picks up a coin
    public Material flashMaterial;    // monsters flash white when hit
    public float flashDuration = 0.08f;

    [Header("Ball types (#20)")]
    public GameObject fireBurst;
    public GameObject iceBurst;
    public GameObject poisonBurst;
    public Color boltColor = new Color(2.2f, 1.8f, 3f);   // brighter than 1 = glows with bloom
    public float boltTime = 0.12f;

    Material boltMaterial;

    void Awake()
    {
        Instance = this;
        if (flashMaterial != null)
        {
            boltMaterial = new Material(flashMaterial);
            boltMaterial.SetColor("_BaseColor", boltColor);
        }
    }

    // A zig-zag lightning line between two points that disappears quickly.
    public static void Bolt(Vector3 from, Vector3 to)
    {
        if (Instance == null || Instance.boltMaterial == null) return;
        var line = new GameObject("Bolt").AddComponent<LineRenderer>();
        line.sharedMaterial = Instance.boltMaterial;
        line.widthMultiplier = 0.12f;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        const int points = 8;
        line.positionCount = points;
        Vector3 side = Vector3.Cross(to - from, Vector3.up).normalized;
        for (int i = 0; i < points; i++)
        {
            float t = i / (float)(points - 1);
            Vector3 p = Vector3.Lerp(from, to, t);
            if (i > 0 && i < points - 1)
                p += side * Random.Range(-0.35f, 0.35f) + Vector3.up * Random.Range(-0.2f, 0.2f);
            line.SetPosition(i, p);
        }
        Destroy(line.gameObject, Instance.boltTime);
    }

    // Particle prefabs destroy themselves when they finish (Stop Action = Destroy).
    public static void Spawn(GameObject prefab, Vector3 position)
    {
        if (prefab != null) Instantiate(prefab, position, Quaternion.identity);
    }

    public static void HitSpark(Vector3 position)
    {
        if (Instance != null) Spawn(Instance.hitSpark, position);
    }

    public static void CoinSparkle(Vector3 position)
    {
        if (Instance != null) Spawn(Instance.coinSparkle, position);
    }

    public static void Flash(CharacterModel look)
    {
        if (Instance != null && look != null) look.Flash(Instance.flashMaterial, Instance.flashDuration);
    }
}
