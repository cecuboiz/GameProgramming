using UnityEngine;

// A monster walking toward the player. Balls damage it; when its HP runs out
// it plays the die animation and drops coins.
public class Monster : MonoBehaviour
{
    public int maxHp = 1;
    public int coinDrop = 1;          // blue = 1 coin, red = 2 coins
    public float speed = 1.6f;        // meters per second
    public float homing = 0f;         // 0 = straight down the track, 1 = steers hard toward the player
    public GameObject coinPrefab;
    public GameObject deathEffect;    // particle burst in the monster's color
    public SoundFX.Sound deathSound = SoundFX.Sound.DeathBlue;
    public float despawnBehind = 12f; // removed once this far behind the view

    [Header("Boss options")]
    public float holdAhead = 0f;        // > 0: stop at this distance ahead of the view and only move sideways
    public float knockbackScale = 1f;   // 0 = balls can't push it
    public bool staggerOnHit = true;    // play the hit animation on every hit

    public bool IsDead { get; private set; }
    public int Hp { get { return hp; } }
    public bool Blocking { get; set; }  // turtle in its shell: direct ball hits do nothing
    int hp;
    CharacterModel look;

    // Ball type effects (#20)
    float slowFactor = 1f;
    float slowUntil;
    int poisonTicks;
    float poisonInterval;
    float nextPoisonTick;

    void Start()
    {
        hp = maxHp;
        look = GetComponent<CharacterModel>();
    }

    void Update()
    {
        if (IsDead) return;

        Vector3 dir = Vector3.back;
        PlayerController player = PlayerController.Instance;
        if (homing > 0 && player != null && !player.IsDead)
        {
            float dx = player.transform.position.x - transform.position.x;
            dir.x = Mathf.Clamp(dx, -1f, 1f) * homing;
        }
        bool slowed = Time.time < slowUntil;
        float currentSpeed = speed * (slowed ? slowFactor : 1f);
        Stage holdStage = Stage.Instance;
        float holdZ = holdStage != null ? holdStage.ScrollZ + holdAhead : 0f;
        if (holdAhead > 0f && holdStage != null && transform.position.z <= holdZ + 0.01f)
        {
            // At the hold line: slide sideways toward the player, walk back up if pushed past the line.
            dir.z = Mathf.Clamp(holdZ - transform.position.z, 0f, 1f);
            transform.position += dir * currentSpeed * Time.deltaTime;
        }
        else
        {
            transform.position += dir.normalized * currentSpeed * Time.deltaTime;
        }
        UpdatePoison();
        if (IsDead) return;   // the poison may have killed it

        if (look != null)
        {
            Color tint = Color.white;
            if (slowed) tint = BallElements.IceTint;
            if (poisonTicks > 0) tint = slowed ? Color.Lerp(tint, BallElements.PoisonTint, 0.5f) : BallElements.PoisonTint;
            look.SetTint(tint);
        }

        Stage stage = Stage.Instance;
        if (stage != null)
        {
            Vector3 p = transform.position;
            p.x = stage.ClampX(p.x, 0.5f);
            transform.position = p;
            if (p.z < stage.ScrollZ - despawnBehind) Destroy(gameObject);
        }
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
        push.y = 0;
        transform.position += push * knockbackScale;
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

    // Thrown back without damage (e.g. after it hit the hero).
    public void Push(Vector3 push)
    {
        if (IsDead) return;
        push.y = 0;
        transform.position += push;
    }

    void Die()
    {
        IsDead = true;
        GetComponent<Collider>().enabled = false;
        if (look != null) look.SetTint(Color.white);
        ScoreManager.AddKill();
        if (look != null) look.PlayDie();
        Effects.Spawn(deathEffect, transform.position + Vector3.up * 0.3f);
        SoundFX.Play(deathSound);
        DamageNumbers.Show(transform.position + Vector3.up * 1.8f, "+" + coinDrop, new Color(1f, 0.82f, 0.2f), 1.2f + 0.2f * coinDrop);
        Stage.Shake(0.1f + 0.08f * coinDrop);   // red (2 coins) shakes more than blue

        for (int i = 0; i < coinDrop; i++)
        {
            if (coinPrefab == null) break;
            Instantiate(coinPrefab, transform.position + Vector3.up * 0.3f, Quaternion.identity);
        }
        Destroy(gameObject, 1.2f);
    }
}
