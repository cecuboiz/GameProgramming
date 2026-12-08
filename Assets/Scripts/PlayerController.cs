using UnityEngine;
using UnityEngine.SceneManagement;

// Player hero: moves with WASD inside the scrolling view, collects coins,
// loses a heart when a monster touches it, dies at 0 hearts.
public class PlayerController : MonoBehaviour
{
    public static PlayerController Instance { get; private set; }

    public HeroRoster roster;             // which hero model to use (chosen on the main menu)
    public float speed = 0.1f;            // distance per frame
    public float backLimit = -3f;         // how far behind / ahead of the scroll point we may go
    public float frontLimit = 8f;
    public float gameOverDelay = 1.6f;    // time for the die animation before the Game Over screen

    [Header("Hearts")]
    public int maxHearts = 3;
    public float invincibleTime = 1.5f;   // no damage right after being hit
    public float blinkInterval = 0.1f;
    public float monsterPushBack = 3f;    // the monster that hit us is thrown back this far

    public int Hearts { get; private set; }
    public bool IsInvincible { get { return Time.time < invincibleUntil; } }
    float invincibleUntil;

    [Header("Run (Shift)")]
    public float runMultiplier = 2f;      // run speed = speed * runMultiplier
    public float maxStamina = 3f;         // seconds of running
    public float staminaRegen = 1f;       // stamina per second while not running
    public float recoverThreshold = 0.3f; // after running out, need 30% to run again

    public float Stamina { get; private set; }
    public bool IsRunning { get; private set; }
    public bool IsDead { get; private set; }
    bool exhausted;
    float lastScrollZ;
    CharacterModel look;

    void Awake()
    {
        Instance = this;
        look = GetComponent<CharacterModel>();
        if (roster != null && look != null && roster.heroes.Length > 0)
            look.Configure(roster.Selected);
    }

    void Start()
    {
        Stamina = maxStamina;
        Hearts = maxHearts;
        ScoreManager.StartRound(0);
        lastScrollZ = Stage.Instance != null ? Stage.Instance.ScrollZ : 0f;
    }

    void Update()
    {
        if (IsDead || Time.timeScale == 0f) return;   // dead, or the game is paused

        // Blink while invincible.
        if (look != null)
            look.SetVisible(!IsInvincible || Mathf.FloorToInt(Time.time / blinkInterval) % 2 == 0);

        Vector2 input = GameInput.Move;          // WASD / arrows / left stick (#28)
        float h = input.x;
        float v = input.y;
        bool moving = input.sqrMagnitude > 0.01f;

        bool shift = GameInput.RunHeld;
        IsRunning = shift && moving && !exhausted && Stamina > 0;
        UpdateStamina();

        float currentSpeed = speed * Upgrades.MoveSpeedMultiplier;
        if (IsRunning) currentSpeed *= runMultiplier;
        transform.Translate(h * currentSpeed, 0, v * currentSpeed);

        // Ride along with the scrolling track and stay inside the view.
        Stage stage = Stage.Instance;
        if (stage != null)
        {
            Vector3 p = transform.position;
            p.z += stage.ScrollZ - lastScrollZ;
            lastScrollZ = stage.ScrollZ;
            p.x = stage.ClampX(p.x, 0.5f);
            p.z = Mathf.Clamp(p.z, stage.ScrollZ + backLimit, stage.ScrollZ + frontLimit);
            transform.position = p;
        }
    }

    void UpdateStamina()
    {
        if (IsRunning)
        {
            Stamina = Mathf.Max(0, Stamina - Time.deltaTime);
            if (Stamina == 0)
            {
                exhausted = true;
                Debug.Log("Out of stamina!");
            }
        }
        else
        {
            Stamina = Mathf.Min(maxStamina, Stamina + staminaRegen * Time.deltaTime);
            if (exhausted && Stamina >= maxStamina * recoverThreshold)
            {
                exhausted = false;
                Debug.Log("Stamina recovered, you can run again");
            }
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (IsDead) return;

        Coin coin = other.GetComponent<Coin>();
        if (coin != null)
        {
            ScoreManager.AddCoin(coin.value);
            Effects.CoinSparkle(other.transform.position);
            SoundFX.Play(SoundFX.Sound.Coin, 0.03f);
            Destroy(other.gameObject);
            return;
        }

        CheckMonster(other);
    }

    // Stay too: a monster still touching us when invincibility ends hits again.
    void OnTriggerStay(Collider other)
    {
        if (!IsDead) CheckMonster(other);
    }

    void CheckMonster(Collider other)
    {
        Monster monster = other.GetComponent<Monster>();
        if (monster == null || monster.IsDead || IsInvincible) return;

        Hearts--;
        monster.Push(Vector3.forward * monsterPushBack);
        if (Hearts <= 0)
        {
            Die();
            return;
        }

        // Hurt but alive: a short moment of invincibility.
        invincibleUntil = Time.time + invincibleTime;
        if (look != null) look.PlayHit();
        SoundFX.Play(SoundFX.Sound.Hurt, 0f);
        DamageNumbers.Show(transform.position + Vector3.up * 1.6f, "-1 ♥", new Color(1f, 0.3f, 0.3f), 1.3f);
        Stage.Shake(0.4f);
        GameInput.Rumble(0.5f, 0.85f, 0.25f);
        Debug.Log($"Ouch! Hearts left: {Hearts}");
    }

    // Extra Heart upgrade: one more heart slot, and heal one heart.
    public void AddHeart()
    {
        maxHearts++;
        Hearts = Mathf.Min(maxHearts, Hearts + 1);
        DamageNumbers.Show(transform.position + Vector3.up * 1.6f, "+1 ♥", new Color(1f, 0.45f, 0.55f), 1.3f);
    }

    void Die()
    {
        IsDead = true;
        Hearts = 0;
        if (look != null) look.SetVisible(true);
        Stage stage = Stage.Instance;
        int distance = stage != null ? Mathf.FloorToInt(stage.ScrollZ) : 0;
        Debug.Log($"Game Over  (coins {ScoreManager.Score}, distance {distance} m)");
        if (stage != null) stage.Scrolling = false;
        if (look != null) look.PlayDie();
        SoundFX.Play(SoundFX.Sound.PlayerDie, 0f);
        MusicPlayer.FadeTo(0.25f);
        Stage.Shake(0.75f);
        GameInput.Rumble(0.9f, 1f, 0.6f);
        Invoke(nameof(GameOver), gameOverDelay);
    }

    void GameOver()
    {
        if (GameOverScreen.Instance != null) GameOverScreen.Show();
        else SceneManager.LoadScene(SceneManager.GetActiveScene().name);   // no screen in this scene: just restart
    }
}
