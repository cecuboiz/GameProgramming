using UnityEngine;

// A boss fight: the boss comes for the hero through the city (#29), then takes turns
// summoning minions (keeping its distance) and charging straight at the hero.
// Works together with Monster (HP, damage, death, coins).
[RequireComponent(typeof(Monster))]
public class Boss : MonoBehaviour
{
    public static Boss Current { get; private set; }

    public string displayName = "GIANT TURTLE";
    public GameObject minionPrefab;
    public int minionsPerSummon = 2;
    public float actionInterval = 3.5f;     // seconds between summon / charge
    public float fightDistance = 13f;       // the fight starts this close to the hero
    public float keepDistance = 6f;         // between charges it stays this far away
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

        PlayerController player = PlayerController.Instance;
        if (player == null || player.IsDead) return;
        Vector3 d = player.CameraFocus - transform.position;
        d.y = 0f;

        // Close enough: the fight begins.
        if (!arrived && d.magnitude <= fightDistance)
        {
            arrived = true;
            Monster.stopDistance = keepDistance;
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

        CityMap map = CityMap.Instance;
        for (int i = 0; i < minionsPerSummon; i++)
        {
            Vector3 pos = transform.position + Quaternion.Euler(0f, i * 360f / minionsPerSummon, 0f) * Vector3.forward * 1.8f;
            pos.y = 0.5f;
            if (map != null && !map.IsFree(pos)) pos = map.FreeSpotNear(transform.position, 2f);
            Instantiate(minionPrefab, pos, Quaternion.identity);
            Effects.HitSpark(pos);
        }
    }

    // Runs at the hero, then goes back to keeping its distance.
    void StartCharge()
    {
        charging = true;
        chargeEnd = Time.time + chargeTime;
        Monster.stopDistance = 0f;
        Monster.speed = normalSpeed * chargeSpeedMultiplier;
        if (look != null) look.moveState = chargeMoveState;
        SoundFX.Play(SoundFX.Sound.BossRoar, 0.1f);
        Stage.Shake(0.25f);
        GameInput.Rumble(0.4f, 0.2f, 0.35f);
    }

    void EndCharge()
    {
        charging = false;
        Monster.stopDistance = keepDistance;
        Monster.speed = normalSpeed;
        if (look != null) look.moveState = normalMoveState;
    }

    void Defeated()
    {
        finished = true;
        if (Current == this) Current = null;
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
