using UnityEngine;

// A boss fight: the boss walks in, the track stops scrolling, and it takes turns
// summoning minions and charging at the hero. Beating it starts the track again.
// Works together with Monster (HP, damage, death, coins).
[RequireComponent(typeof(Monster))]
public class Boss : MonoBehaviour
{
    public static Boss Current { get; private set; }

    public string displayName = "GIANT TURTLE";
    public GameObject minionPrefab;
    public int minionsPerSummon = 2;
    public float actionInterval = 3.5f;     // seconds between summon / charge
    public float chargeAhead = 2f;          // how close to the hero's side of the view it charges
    public float chargeSpeedMultiplier = 3f;
    public float chargeTime = 2.2f;

    [Header("Animator states")]
    public string arriveState = "Taunt";
    public string summonState = "Attack01";
    public string chargeMoveState = "RunFWD";

    public Monster Monster { get; private set; }
    public int Number { get; set; } = 1;    // 1st, 2nd, ... boss of this run

    CharacterModel look;
    bool arrived;
    bool finished;
    bool charging;
    bool nextIsCharge;
    float nextAction;
    float chargeEnd;
    float normalHold;
    float normalSpeed;
    string normalMoveState;

    void Awake()
    {
        Current = this;
        Monster = GetComponent<Monster>();
        look = GetComponent<CharacterModel>();
    }

    void Start()
    {
        normalHold = Monster.holdAhead;
        normalSpeed = Monster.speed;
        if (look != null) normalMoveState = look.moveState;
        SoundFX.Play(SoundFX.Sound.BossRoar, 0f);
        Stage.Shake(0.45f);
    }

    void Update()
    {
        if (finished) return;
        if (Monster.IsDead)
        {
            Defeated();
            return;
        }

        Stage stage = Stage.Instance;
        PlayerController player = PlayerController.Instance;
        bool playerAlive = player != null && !player.IsDead;
        if (stage == null || !playerAlive) return;

        // Arrived at its spot: the track stops, the fight begins.
        if (!arrived && transform.position.z <= stage.ScrollZ + normalHold + 0.05f)
        {
            arrived = true;
            stage.Scrolling = false;
            if (look != null) look.PlayAction(arriveState, 1.2f);
            SoundFX.Play(SoundFX.Sound.BossRoar, 0f);
            Stage.Shake(0.35f);
            GameInput.Rumble(0.6f, 0.3f, 0.6f);
            nextAction = Time.time + 2f;
        }
        if (!arrived) return;

        if (charging && Time.time >= chargeEnd) EndCharge();
        if (!charging && Time.time >= nextAction)
        {
            if (nextIsCharge) StartCharge(); else Summon();
            nextIsCharge = !nextIsCharge;
            nextAction = Time.time + actionInterval;
        }
    }

    void Summon()
    {
        if (minionPrefab == null) return;
        if (look != null) look.PlayAction(summonState, 0.8f);
        SoundFX.Play(SoundFX.Sound.BossRoar, 0.15f);

        Stage stage = Stage.Instance;
        for (int i = 0; i < minionsPerSummon; i++)
        {
            float side = (i % 2 == 0 ? -1f : 1f) * (1.8f + 1.2f * (i / 2));
            Vector3 pos = transform.position + new Vector3(side, 0f, -1.2f);
            if (stage != null) pos.x = stage.ClampX(pos.x, 0.5f);
            Instantiate(minionPrefab, pos, Quaternion.identity);
            Effects.HitSpark(pos);
        }
    }

    // Runs toward the hero's end of the view, then walks back to its spot.
    void StartCharge()
    {
        charging = true;
        chargeEnd = Time.time + chargeTime;
        Monster.holdAhead = chargeAhead;
        Monster.speed = normalSpeed * chargeSpeedMultiplier;
        if (look != null) look.moveState = chargeMoveState;
        SoundFX.Play(SoundFX.Sound.BossRoar, 0.1f);
        Stage.Shake(0.25f);
        GameInput.Rumble(0.4f, 0.2f, 0.35f);
    }

    void EndCharge()
    {
        charging = false;
        Monster.holdAhead = normalHold;
        Monster.speed = normalSpeed;
        if (look != null) look.moveState = normalMoveState;
    }

    void Defeated()
    {
        finished = true;
        if (Current == this) Current = null;
        PlayerController player = PlayerController.Instance;
        Stage stage = Stage.Instance;
        if (stage != null && player != null && !player.IsDead) stage.Scrolling = true;
        Stage.Shake(0.9f);
        GameInput.Rumble(0.8f, 0.8f, 0.5f);
        DamageNumbers.Show(transform.position + Vector3.up * 3f, "BOSS DEFEATED!", new Color(1f, 0.85f, 0.2f), 1.8f);
        Debug.Log($"Boss {Number} defeated!");
    }

    void OnDestroy()
    {
        if (Current == this) Current = null;
    }
}
