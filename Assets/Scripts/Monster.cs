using System.Collections.Generic;
using UnityEngine;

// A monster hunting the hero through the city streets (#29: follows the CityMap flow field
// around buildings). Balls damage it; when its HP runs out it plays the die animation and drops coins.
public class Monster : MonoBehaviour
{
    public static readonly List<Monster> Alive = new List<Monster>();

    public int maxHp = 1;
    public int coinDrop = 1;          // blue = 1 coin, red = 2 coins
    public float speed = 3f;          // meters per second
    public GameObject coinPrefab;
    public GameObject deathEffect;    // particle burst in the monster's color
    public SoundFX.Sound deathSound = SoundFX.Sound.DeathBlue;
    public float despawnDistance = 55f;   // removed when the hero is this far away (new ones come)

    [Header("Boss options")]
    public float stopDistance = 0f;     // > 0: stays this far from the hero
    public float knockbackScale = 1f;   // 0 = balls can't push it
    public bool staggerOnHit = true;    // play the hit animation on every hit

    public bool IsDead { get; private set; }
    public int Hp { get { return hp; } }
    public bool Blocking { get; set; }  // turtle in its shell: direct ball hits do nothing
    public float Radius { get; private set; }
    int hp;
    CharacterModel look;
    Vector3 heading;
    bool isBoss;

    // Ball type effects (#20)
    float slowFactor = 1f;
    float slowUntil;
    int poisonTicks;
    float poisonInterval;
    float nextPoisonTick;

    void OnEnable() { if (!Alive.Contains(this)) Alive.Add(this); }
    void OnDisable() { Alive.Remove(this); }

    void Start()
    {
        hp = maxHp;
        look = GetComponent<CharacterModel>();
        isBoss = GetComponent<Boss>() != null;
        SphereCollider col = GetComponent<SphereCollider>();
        Radius = col != null ? col.radius * transform.lossyScale.x : 0.45f;
    }

    void Update()
    {
        if (IsDead) return;

        PlayerController player = PlayerController.Instance;
        Vector3 pos = transform.position;
        Vector3 target = player != null ? player.CameraFocus : pos;
        Vector3 toHero = target - pos;
        toHero.y = 0f;
        float distance = toHero.magnitude;

        // Close: straight at the hero. Further: the way through the streets.
        Vector3 dir;
        CityMap map = CityMap.Instance;
        if (distance < 2.5f || map == null || !map.TryGetDirection(pos, out dir))
            dir = distance > 0.01f ? toHero / distance : Vector3.zero;
        heading = Vector3.Lerp(heading, dir, 1f - Mathf.Exp(-10f * Time.deltaTime));

        bool slowed = Time.time < slowUntil;
        float currentSpeed = speed * (slowed ? slowFactor : 1f);
        if (stopDistance > 0f && distance < stopDistance) currentSpeed = 0f;
        if (player == null || player.IsDead) currentSpeed = 0f;

        Vector3 delta = heading * currentSpeed * Time.deltaTime + Separation() * Mathf.Min(1f, 8f * Time.deltaTime);
        pos = Mover.Slide(pos, delta, Radius * 0.8f, transform);
        if (Stage.Instance != null) pos = Stage.Instance.ClampToCity(pos, Radius);
        pos.y = 0.5f;
        transform.position = pos;

        UpdatePoison();
        if (IsDead) return;   // the poison may have killed it

        if (look != null)
        {
            Color tint = Color.white;
            if (slowed) tint = BallElements.IceTint;
            if (poisonTicks > 0) tint = slowed ? Color.Lerp(tint, BallElements.PoisonTint, 0.5f) : BallElements.PoisonTint;
            look.SetTint(tint);
        }

        if (!isBoss && distance > despawnDistance) Destroy(gameObject);
    }

    // Monsters don't stand inside each other.
    Vector3 Separation()
    {
        Vector3 push = Vector3.zero;
        Vector3 pos = transform.position;
        foreach (Monster other in Alive)
        {
            if (other == this || other.IsDead) continue;
            Vector3 d = pos - other.transform.position;
            d.y = 0f;
            float min = Radius + other.Radius;
            float sq = d.sqrMagnitude;
            if (sq >= min * min || sq < 0.0001f) continue;
            float dist = Mathf.Sqrt(sq);
            push += d / dist * (min - dist);
        }
        return push;
    }

    public void TakeHit(int damage, Vector3 push)
    {
        TakeHit(damage, push, Color.white, false);
    }

    // silent = no hit sound / hit animation (used by explosions, lightning, poison).
    public void TakeHit(int damage, Vector3 push, Color numberColor, bool silent)
    {
        if (IsDead) return;
        if (Blocking && !silent)   // only direct ball hits are blocked
        {
            DamageNumbers.Show(transform.position + Vector3.up * 1.2f, "BLOCK", new Color(0.7f, 0.85f, 1f), 0.9f);
            SoundFX.Play(SoundFX.Sound.Block);
            return;
        }
        hp -= damage;
        Effects.Flash(look);
        DamageNumbers.Show(transform.position + Vector3.up * 1.2f, "-" + damage, numberColor);
        if (hp <= 0)
        {
            Die();
            return;
        }

        if (!silent) SoundFX.Play(SoundFX.Sound.Hit);
        Push(push * knockbackScale);
        if (look != null && !silent && staggerOnHit) look.PlayHit();
    }

    // Ice: walk at factor x speed for a while (the stronger slow wins).
    public void ApplySlow(float factor, float duration)
    {
        if (IsDead) return;
        if (Time.time >= slowUntil || factor < slowFactor) slowFactor = factor;
        slowUntil = Mathf.Max(slowUntil, Time.time + duration);
    }

    // Poison: 1 damage every interval, ticks times. A new dose refreshes it.
    public void ApplyPoison(int ticks, float interval)
    {
        if (IsDead) return;
        if (poisonTicks == 0) nextPoisonTick = Time.time + interval;
        poisonTicks = Mathf.Max(poisonTicks, ticks);
        poisonInterval = interval;
    }

    void UpdatePoison()
    {
        if (poisonTicks <= 0 || Time.time < nextPoisonTick) return;
        poisonTicks--;
        nextPoisonTick += poisonInterval;
        TakeHit(1, Vector3.zero, BallElements.PoisonTint, true);
    }

    // Thrown back without damage (e.g. after it hit the hero). Walls stop it.
    public void Push(Vector3 push)
    {
        if (IsDead) return;
        push.y = 0;
        transform.position = Mover.Slide(transform.position, push, Mathf.Max(0.2f, Radius * 0.8f), transform);
    }

    void Die()
    {
        IsDead = true;
        Alive.Remove(this);
        GetComponent<Collider>().enabled = false;
        if (look != null) look.SetTint(Color.white);
        ScoreManager.AddKill();
        if (look != null) look.PlayDie();
        Effects.Spawn(deathEffect, transform.position + Vector3.up * 0.3f);
        SoundFX.Play(deathSound);
        DamageNumbers.Show(transform.position + Vector3.up * 1.8f, "+" + coinDrop, new Color(1f, 0.82f, 0.2f), 1.2f + 0.2f * coinDrop);
        Stage.Shake(0.1f + 0.08f * Mathf.Min(coinDrop, 4));   // bigger monsters shake more

        for (int i = 0; i < coinDrop; i++)
        {
            if (coinPrefab == null) break;
            Instantiate(coinPrefab, transform.position + Vector3.up * 0.3f, Quaternion.identity);
        }
        Destroy(gameObject, 1.2f);
    }
}
