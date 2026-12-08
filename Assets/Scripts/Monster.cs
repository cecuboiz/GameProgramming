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

    public bool IsDead { get; private set; }
    int hp;
    CharacterModel look;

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
        transform.position += dir.normalized * speed * Time.deltaTime;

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
        if (IsDead) return;
        hp -= damage;
        Effects.Flash(look);
        DamageNumbers.Show(transform.position + Vector3.up * 1.2f, "-" + damage, Color.white);
        if (hp <= 0)
        {
            Die();
            return;
        }

        SoundFX.Play(SoundFX.Sound.Hit);
        push.y = 0;
        transform.position += push;
        if (look != null) look.PlayHit();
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
