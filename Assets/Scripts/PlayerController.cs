using UnityEngine;
using UnityEngine.SceneManagement;

// Player hero: moves with WASD inside the scrolling view, collects coins,
// dies when a monster touches it.
public class PlayerController : MonoBehaviour
{
    public static PlayerController Instance { get; private set; }

    public HeroRoster roster;             // which hero model to use (chosen on the main menu)
    public float speed = 0.1f;            // distance per frame
    public float backLimit = -3f;         // how far behind / ahead of the scroll point we may go
    public float frontLimit = 8f;
    public float restartDelay = 2.5f;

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
        ScoreManager.StartRound(0);
        lastScrollZ = Stage.Instance != null ? Stage.Instance.ScrollZ : 0f;
    }

    void Update()
    {
        if (IsDead) return;

        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");
        bool moving = h != 0 || v != 0;

        bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        IsRunning = shift && moving && !exhausted && Stamina > 0;
        UpdateStamina();

        float currentSpeed = IsRunning ? speed * runMultiplier : speed;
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

        Monster monster = other.GetComponent<Monster>();
        if (monster != null && !monster.IsDead)
            Die();
    }

    void Die()
    {
        IsDead = true;
        Stage stage = Stage.Instance;
        int distance = stage != null ? Mathf.FloorToInt(stage.ScrollZ) : 0;
        Debug.Log($"Game Over  (coins {ScoreManager.Score}, distance {distance} m)");
        if (stage != null) stage.Scrolling = false;
        if (look != null) look.PlayDie();
        SoundFX.Play(SoundFX.Sound.PlayerDie, 0f);
        MusicPlayer.FadeTo(0.25f);
        Stage.Shake(0.75f);
        Invoke(nameof(Restart), restartDelay);
    }

    void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
