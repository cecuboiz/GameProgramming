using UnityEngine;

// Zombies groan now and then when they are near the hero (horror night).
// One groan at a time for the whole city, so a crowd never turns into noise.
[RequireComponent(typeof(Monster))]
public class ZombieGroan : MonoBehaviour
{
    public float hearDistance = 20f;
    public float minWait = 4f;
    public float maxWait = 10f;
    public float groanGap = 1.6f;     // seconds between any two groans in the city

    static float lastGroan = -10f;

    Monster monster;
    float nextGroan;

    void Start()
    {
        monster = GetComponent<Monster>();
        nextGroan = Time.time + Random.Range(0.5f, maxWait);
    }

    void Update()
    {
        if (Time.time < nextGroan || monster.IsDead) return;
        nextGroan = Time.time + Random.Range(minWait, maxWait);

        PlayerController player = PlayerController.Instance;
        if (player == null || player.IsDead) return;
        if ((player.CameraFocus - transform.position).sqrMagnitude > hearDistance * hearDistance) return;
        if (Time.time - lastGroan < groanGap) return;

        lastGroan = Time.time;
        SoundFX.Play(SoundFX.Sound.ZombieGroan, 0.15f);
    }
}
