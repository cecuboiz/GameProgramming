using UnityEngine;
using UnityEngine.SceneManagement;

// Player hero: runs freely around the city (#29), slides along walls, gets in and out
// of cars (E / Y), collects coins, loses a heart when a monster touches it, dies at 0 hearts.
public class PlayerController : MonoBehaviour
{
    public static PlayerController Instance { get; private set; }

    public HeroRoster roster;             // which hero model to use (chosen on the main menu)
    public float moveSpeed = 6f;          // meters per second (#29: was 0.1 per frame, faster on fast PCs)
    public float radius = 0.4f;           // for bumping into walls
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

    [Header("Cars (#29)")]
    public float enterCarDistance = 3.2f;

    public float Stamina { get; private set; }
    public bool IsRunning { get; private set; }
    public bool IsDead { get; private set; }
    public Car CurrentCar { get; private set; }
    public bool InCar { get { return CurrentCar != null; } }

    // What the camera and the monsters follow: the hero, or the car the hero drives.
    public Vector3 CameraFocus
    {
        get { return CurrentCar != null ? CurrentCar.transform.position : transform.position; }
    }

    bool exhausted;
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
    }

    void Update()
    {
        if (IsDead || Time.timeScale == 0f) return;   // dead, or the game is paused

        if (GameInput.InteractPressed)
        {
            if (InCar) ExitCar();
            else
            {
                Car car = NearestEnterableCar();
                if (car != null) EnterCar(car);
            }
        }

        // Q / X: next gun found so far (#30).
        if (GameInput.SwitchGunPressed && !InCar && Upgrades.CycleWeapon())
        {
            SoundFX.Play(SoundFX.Sound.CarDoor, 0.2f);   // a short "clack"
            DamageNumbers.Show(transform.position + Vector3.up * 2f, Upgrades.WeaponTitle(Upgrades.WeaponIndex),
                               WeaponPickup.ColorFor(Upgrades.WeaponIndex), 1f);
        }

        if (InCar)
        {
            // Ride along (hidden). Coins still fly to us, monsters can't touch us.
            transform.position = CurrentCar.transform.position + Vector3.up * 0.5f;
            if (look != null) look.SetVisible(false);
            IsRunning = false;
            UpdateStamina();
            return;
        }

        // Blink while invincible.
        if (look != null)
            look.SetVisible(!IsInvincible || Mathf.FloorToInt(Time.time / blinkInterval) % 2 == 0);

        Vector2 input = GameInput.Move;          // WASD / arrows / left stick (#28)
        if (input.sqrMagnitude > 1f) input.Normalize();
        bool moving = input.sqrMagnitude > 0.01f;

        bool shift = GameInput.RunHeld;
        IsRunning = shift && moving && !exhausted && Stamina > 0;
        UpdateStamina();

        float currentSpeed = moveSpeed * Upgrades.MoveSpeedMultiplier;
        if (IsRunning) currentSpeed *= runMultiplier;
        // W walks away from the camera, A / D to its sides (Fix #29: camera behind the hero).
        Vector3 forward = Stage.Instance != null ? Stage.Instance.FlatForward : Vector3.forward;
        Vector3 right = Stage.Instance != null ? Stage.Instance.FlatRight : Vector3.right;
        Vector3 delta = (right * input.x + forward * input.y) * currentSpeed * Time.deltaTime;

        // Walls and cars stop us (we slide along them), the city edge too.
        Vector3 p = Mover.Slide(transform.position, delta, radius, transform);
        if (Stage.Instance != null) p = Stage.Instance.ClampToCity(p, radius);
        p.y = 0.5f;
        transform.position = p;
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

    // ----- Cars (#29) -----

    public Car NearestEnterableCar()
    {
        if (InCar || IsDead) return null;
        Car best = null;
        float bestDistance = enterCarDistance * enterCarDistance;
        foreach (Car car in Car.All)
        {
            if (car == null || !car.CanEnter) continue;
            Vector3 d = car.transform.position - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude < bestDistance) { bestDistance = d.sqrMagnitude; best = car; }
        }
        return best;
    }

    void EnterCar(Car car)
    {
        CurrentCar = car;
        car.SetDriver(Car.Driver.Player);
        if (look != null) look.SetVisible(false);
        DamageNumbers.Show(car.transform.position + Vector3.up * 2.2f, "DRIVE!", new Color(0.5f, 0.9f, 1f), 1.1f);
        Debug.Log("Got in the car: " + car.name);
    }

    void ExitCar()
    {
        Car car = CurrentCar;
        if (car == null) return;

        // Step out on the left side, else the right, behind, in front; else stay in.
        Vector3 c = car.transform.position;
        Vector3[] spots = { -car.transform.right * 1.6f, car.transform.right * 1.6f,
                            -car.transform.forward * 2.8f, car.transform.forward * 2.8f };
        foreach (Vector3 offset in spots)
        {
            Vector3 p = new Vector3(c.x + offset.x, 0.5f, c.z + offset.z);
            if (!Mover.IsFree(p, radius, transform)) continue;
            LeaveCar(p);
            return;
        }
        if (car.Wrecked) LeaveCar(Mover.PushOut(new Vector3(c.x, 0.5f, c.z), radius, transform));
    }

    void LeaveCar(Vector3 position)
    {
        Car car = CurrentCar;
        CurrentCar = null;
        if (!car.Wrecked) car.SetDriver(Car.Driver.None);
        if (Stage.Instance != null) position = Stage.Instance.ClampToCity(position, radius);
        transform.position = position;
        if (look != null) look.SetVisible(true);
        invincibleUntil = Mathf.Max(invincibleUntil, Time.time + 0.5f);
    }

    // The car blew up: thrown out, a moment of safety.
    public void EjectFromCar()
    {
        if (!InCar) return;
        Car car = CurrentCar;
        ExitCar();
        if (CurrentCar == car)   // no free spot found: out anyway
            LeaveCar(new Vector3(car.transform.position.x, 0.5f, car.transform.position.z));
        invincibleUntil = Time.time + invincibleTime;
        DamageNumbers.Show(transform.position + Vector3.up * 1.6f, "CAR DESTROYED!", new Color(1f, 0.5f, 0.2f), 1.3f);
    }

    // ----- Coins and monsters -----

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
        if (InCar) return;   // safe inside (the monsters bite the car instead)
        Monster monster = other.GetComponent<Monster>();
        if (monster == null || monster.IsDead || IsInvincible) return;

        Hearts--;
        Vector3 away = monster.transform.position - transform.position;
        away.y = 0f;
        monster.Push((away.sqrMagnitude > 0.001f ? away.normalized : Vector3.forward) * monsterPushBack);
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
        float time = Stage.Instance != null ? Stage.Instance.Elapsed : 0f;
        Debug.Log($"Game Over  (coins {ScoreManager.Score}, survived {Stage.FormatTime(time)})");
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
