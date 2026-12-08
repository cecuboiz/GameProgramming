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

    void Awake()
    {
        Instance = this;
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
