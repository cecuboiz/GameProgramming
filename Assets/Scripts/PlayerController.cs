using UnityEngine;

// Player cube: moves with WASD, picks up coins, gets hit by the enemy.
public class PlayerController : MonoBehaviour
{
    public float speed = 0.1f; // distance per frame

    [Header("Run (Shift)")]
    public float runMultiplier = 2f;      // run speed = speed * runMultiplier
    public float maxStamina = 3f;         // seconds of running
    public float staminaRegen = 1f;       // stamina per second while not running
    public float recoverThreshold = 0.3f; // after running out, need 30% to run again

    public float Stamina { get; private set; }
    public bool IsRunning { get; private set; }
    bool exhausted;

    void Start()
    {
        Stamina = maxStamina;
        ScoreManager.StartRound(FindObjectsByType<Coin>().Length);
    }

    void Update()
    {
        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");
        bool moving = h != 0 || v != 0;

        bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        IsRunning = shift && moving && !exhausted && Stamina > 0;
        UpdateStamina();

        float currentSpeed = IsRunning ? speed * runMultiplier : speed;
        transform.Translate(h * currentSpeed, 0, v * currentSpeed);
        transform.position = Arena.Clamp(transform.position, 0.5f); // stay inside the walls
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
        Coin coin = other.GetComponent<Coin>();
        if (coin != null)
        {
            ScoreManager.AddCoin(coin.value);
            Destroy(other.gameObject);
        }

        if (other.GetComponent<EnemyFollow>() != null)
        {
            Debug.Log("Game Over");
            ScoreManager.ResetScore();
            CharacterModel look = GetComponent<CharacterModel>();
            if (look != null) look.PlayHit();
            transform.position = new Vector3(0, 0.5f, 0);
        }
    }
}
