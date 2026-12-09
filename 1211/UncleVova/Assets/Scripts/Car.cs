using System.Collections.Generic;
using UnityEngine;

// A car in the city (#29). Three ways to be in it:
//   None    parked; the hero can get in (E / Y)
//   Player  the hero drives: W/S gas + brake, A/D steer, Shift turbo
//   Traffic drives around the road grid on its own, turns at crossings, stops for the hero
// Driving into monsters runs them over. Monsters that catch a slow car damage it;
// at 0 HP it explodes and the hero is thrown out.
public class Car : MonoBehaviour
{
    public enum Driver { None, Player, Traffic }
    public static readonly List<Car> All = new List<Car>();

    [Header("Driving")]
    public float acceleration = 13f;
    public float brakePower = 24f;
    public float maxSpeed = 17f;          // m/s
    public float turboSpeed = 24f;
    public float reverseSpeed = 6f;
    public float rolling = 4f;            // slowing down without gas
    public float turnRate = 140f;         // degrees per second at full grip
    public float wheelRadius = 0.27f;

    [Header("Health")]
    public int maxHp = 12;

    [Header("Monsters")]
    public float runOverSpeed = 4f;       // faster than this: monsters get run over
    public int runOverDamage = 3;
    public float monsterBiteInterval = 1f;

    [Header("Traffic")]
    public float trafficSpeed = 7f;

    [Header("Look")]
    public Material[] bodyColors;         // a random one for each car
    public float engineVolume = 0.25f;

    public Driver CurrentDriver { get; private set; }
    public float Speed { get; private set; }   // + forward, - reverse
    public int Hp { get; private set; }
    public bool Wrecked { get; private set; }

    BoxCollider box;
    readonly List<Transform> wheels = new List<Transform>();
    readonly List<Quaternion> wheelBase = new List<Quaternion>();
    readonly List<bool> wheelFront = new List<bool>();
    float wheelSpin;
    float steerAngle;
    readonly Dictionary<Monster, float> lastTouch = new Dictionary<Monster, float>();
    readonly Collider[] touching = new Collider[24];
    AudioSource engine;

    // Traffic route
    Vector3 travelDir;
    Vector3 nextCorner;

    void Awake()
    {
        All.Add(this);
        box = GetComponent<BoxCollider>();
        Hp = maxHp;

        foreach (Transform t in GetComponentsInChildren<Transform>())
        {
            bool front = t.name.Contains("Front");
            bool isWheel = t.name.StartsWith("Wheel") || t.name.StartsWith("Tire");   // "WheelMuscleFrontLeft", "TiresOrnateRearRight"
            if (!isWheel || (!front && !t.name.Contains("Rear"))) continue;
            wheels.Add(t);
            wheelBase.Add(t.localRotation);
            wheelFront.Add(front);
        }

        if (bodyColors != null && bodyColors.Length > 0)
        {
            Material color = bodyColors[Random.Range(0, bodyColors.Length)];
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
            {
                if (!r.name.Contains("Body")) continue;
                Material[] mats = r.sharedMaterials;
                if (mats.Length > 0 && color != null) mats[0] = color;
                r.sharedMaterials = mats;
            }
        }
    }

    void OnDestroy()
    {
        All.Remove(this);
    }

    public bool CanEnter { get { return !Wrecked && CurrentDriver != Driver.Player; } }

    public void SetDriver(Driver driver)
    {
        CurrentDriver = driver;
        if (driver == Driver.Player)
        {
            SoundFX.Play(SoundFX.Sound.CarDoor, 0.05f);
            if (engine == null)
            {
                engine = gameObject.AddComponent<AudioSource>();
                engine.clip = SoundFX.EngineLoop();
                engine.loop = true;
                engine.spatialBlend = 0f;
                engine.playOnAwake = false;
            }
            engine.volume = engineVolume;
            engine.Play();
        }
        else
        {
            if (engine != null) engine.Stop();
            if (driver == Driver.None) SoundFX.Play(SoundFX.Sound.CarDoor, 0.05f);
        }
    }

    public void StartTraffic(Vector3 direction, Vector3 firstCorner)
    {
        travelDir = direction;
        nextCorner = firstCorner;
        CurrentDriver = Driver.Traffic;
        Speed = trafficSpeed * 0.5f;
    }

    void Update()
    {
        if (Time.deltaTime <= 0f) return;   // paused

        float throttle = 0f, steer = 0f;
        bool turbo = false;
        if (!Wrecked)
        {
            switch (CurrentDriver)
            {
                case Driver.Player:
                    PlayerController player = PlayerController.Instance;
                    if (player != null && !player.IsDead)
                    {
                        throttle = GameInput.Throttle;
                        steer = GameInput.Move.x;
                        turbo = GameInput.RunHeld;
                    }
                    break;
                case Driver.Traffic:
                    TrafficInput(out throttle, out steer);
                    break;
            }
        }

        Drive(throttle, steer, turbo);
        if (!Wrecked) TouchMonsters();
        AnimateWheels(steer);

        if (engine != null && engine.isPlaying)
            engine.pitch = 0.7f + Mathf.Abs(Speed) / turboSpeed * 1.3f;
    }

    // ------------------------------------------------------------------ driving

    void Drive(float throttle, float steer, bool turbo)
    {
        float dt = Time.deltaTime;
        float top = turbo ? turboSpeed : maxSpeed;

        if (throttle > 0.05f)
            Speed += (Speed < 0f ? brakePower : acceleration * (turbo ? 1.4f : 1f)) * throttle * dt;
        else if (throttle < -0.05f)
            Speed += (Speed > 0f ? brakePower : acceleration * 0.6f) * throttle * dt;
        else
            Speed = Mathf.MoveTowards(Speed, 0f, rolling * dt);

        if (Speed > top) Speed = Mathf.MoveTowards(Speed, top, brakePower * 0.5f * dt);   // turbo ended
        Speed = Mathf.Max(Speed, -reverseSpeed);

        // Steering works only while rolling (and is reversed when backing up, like a real car).
        float grip = Mathf.Clamp01(Mathf.Abs(Speed) / 4f);
        float yaw = steer * turnRate * grip * Mathf.Sign(Speed) * dt;
        if (Mathf.Abs(yaw) > 0.0001f)
        {
            Quaternion turned = Quaternion.Euler(0f, yaw, 0f) * transform.rotation;
            if (!Overlaps(turned)) transform.rotation = turned;
        }

        float step = Speed * dt;
        if (Mathf.Abs(step) < 0.0001f) return;
        Vector3 dir = transform.forward * Mathf.Sign(step);
        float distance = Mathf.Abs(step);

        GetBox(transform.rotation, out Vector3 center, out Vector3 half);
        if (Mover.BoxCast(center, half, transform.rotation, dir, distance + 0.05f, transform, out RaycastHit hit))
        {
            transform.position += dir * Mathf.Max(0f, hit.distance - 0.05f);
            Crash(hit);
        }
        else
        {
            transform.position += dir * distance;
        }

        Stage stage = Stage.Instance;
        if (stage != null)
        {
            Vector3 clamped = stage.ClampToCity(transform.position, 1.6f);
            if (clamped != transform.position) Speed *= 0.5f;
            transform.position = clamped;
        }
    }

    void GetBox(Quaternion rotation, out Vector3 center, out Vector3 half)
    {
        center = transform.position + rotation * Vector3.Scale(box.center, transform.lossyScale);
        half = Vector3.Scale(box.size * 0.5f, transform.lossyScale);
        half.y *= 0.8f;                              // a bit off the ground
        center.y = Mathf.Max(center.y, half.y + 0.1f);
    }

    bool Overlaps(Quaternion rotation)
    {
        GetBox(rotation, out Vector3 center, out Vector3 half);
        int count = Physics.OverlapBoxNonAlloc(center, half * 0.97f, touching, rotation, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
            if (!touching[i].transform.IsChildOf(transform)) return true;
        return false;
    }

    void Crash(RaycastHit hit)
    {
        float impact = Mathf.Abs(Speed);
        Speed = -Speed * 0.3f;

        // Hit another car: give it a push.
        Car other = hit.collider.GetComponentInParent<Car>();
        if (other != null && !other.Wrecked && other.CurrentDriver != Driver.Player)
            other.Speed = Mathf.Clamp(Vector3.Dot(transform.forward, other.transform.forward) * impact * 0.5f, -6f, 6f);

        if (CurrentDriver != Driver.Player || impact < 4f) return;
        Stage.Shake(Mathf.Min(0.6f, 0.08f + impact * 0.02f));
        GameInput.Rumble(0.6f, 0.4f, 0.2f);
        SoundFX.Play(SoundFX.Sound.Crash);
        if (impact > 10f) TakeDamage(1 + Mathf.FloorToInt((impact - 10f) / 6f));
    }

    // ------------------------------------------------------------------ monsters

    // Fast: run them over. Slow (only the hero's car): they bite the car.
    void TouchMonsters()
    {
        if (CurrentDriver == Driver.None && Mathf.Abs(Speed) < 0.5f) return;   // a parked car

        GetBox(transform.rotation, out Vector3 center, out Vector3 half);
        half += new Vector3(0.25f, 0.3f, 0.25f);
        int count = Physics.OverlapBoxNonAlloc(center, half, touching, transform.rotation, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            Monster m = touching[i].GetComponent<Monster>();
            if (m == null || m.IsDead) continue;
            lastTouch.TryGetValue(m, out float last);

            if (Mathf.Abs(Speed) >= runOverSpeed)
            {
                if (Time.time - last < 0.4f) continue;
                lastTouch[m] = Time.time;
                int damage = runOverDamage + Mathf.FloorToInt(Mathf.Abs(Speed) / 6f);
                Vector3 side = m.transform.position - transform.position;
                side.y = 0f;
                Vector3 push = (transform.forward * Mathf.Sign(Speed) * 1.5f + side.normalized) * 1.2f;
                Effects.HitSpark(m.transform.position + Vector3.up * 0.5f);
                m.TakeHit(damage, push, new Color(1f, 0.6f, 0.2f), false);
                if (CurrentDriver == Driver.Player)
                {
                    Stage.Shake(0.12f);
                    GameInput.Rumble(0.5f, 0.3f, 0.12f);
                }
                Speed *= m.knockbackScale < 0.2f ? -0.4f : 0.88f;   // the boss is like a wall
            }
            else if (CurrentDriver == Driver.Player)
            {
                if (Time.time - last < monsterBiteInterval) continue;
                lastTouch[m] = Time.time;
                TakeDamage(1);
            }
        }
    }

    public void TakeDamage(int amount)
    {
        if (Wrecked) return;
        Hp = Mathf.Max(0, Hp - amount);
        DamageNumbers.Show(transform.position + Vector3.up * 2f, "-" + amount, new Color(0.8f, 0.8f, 0.85f), 1f);
        if (Hp <= 0) Explode();
    }

    void Explode()
    {
        Wrecked = true;
        Speed = 0f;
        Vector3 center = transform.position + Vector3.up * 0.8f;
        if (Effects.Instance != null)
            for (int i = 0; i < 3; i++)
                Effects.Spawn(Effects.Instance.fireBurst, center + Random.insideUnitSphere * 0.8f);
        SoundFX.Play(SoundFX.Sound.Explosion, 0f);
        Stage.Shake(0.6f);
        GameInput.Rumble(0.9f, 0.9f, 0.5f);

        // The blast hurts monsters around it.
        foreach (Monster m in Monster.Alive.ToArray())
        {
            Vector3 d = m.transform.position - transform.position;
            if (d.sqrMagnitude < 16f) m.TakeHit(3, d.normalized * 1.5f, new Color(1f, 0.5f, 0.2f), true);
        }

        // Burnt black wreck.
        var block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor", new Color(0.12f, 0.1f, 0.1f));
        foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(block);

        if (CurrentDriver == Driver.Player && PlayerController.Instance != null)
            PlayerController.Instance.EjectFromCar();
        SetDriver(Driver.None);
        Destroy(gameObject, 25f);
    }

    // ------------------------------------------------------------------ traffic

    void TrafficInput(out float throttle, out float steer)
    {
        CityMap map = CityMap.Instance;
        throttle = 0f;
        steer = 0f;
        if (map == null) return;

        // Reached the crossing: pick the next road.
        Vector3 right = Vector3.Cross(Vector3.up, travelDir);
        Vector3 waypoint = nextCorner + right * map.laneOffset;
        Vector3 to = waypoint - transform.position;
        to.y = 0f;
        if (Vector3.Dot(to, travelDir) < 1.5f)
        {
            Vector3 newDir = map.RandomRoadDirection(nextCorner, travelDir);
            travelDir = newDir;
            nextCorner += newDir * map.roadPitch;
            right = Vector3.Cross(Vector3.up, travelDir);
            waypoint = nextCorner + right * map.laneOffset;
            to = waypoint - transform.position;
            to.y = 0f;
        }

        float angle = Vector3.SignedAngle(transform.forward, to, Vector3.up);
        steer = Mathf.Clamp(angle / 25f, -1f, 1f);
        float wanted = Mathf.Abs(angle) > 20f ? trafficSpeed * 0.55f : trafficSpeed;

        // Stop for the hero and for other cars ahead (monsters get run over).
        // Two cars waiting for each other at a crossing: after 3 s they just go.
        int ahead = SomethingAhead();
        if (ahead == 0) blockedSince = -1f;
        else
        {
            if (blockedSince < 0f) blockedSince = Time.time;
            if (ahead == 1 || Time.time - blockedSince < 3f) wanted = 0f;
        }
        throttle = Speed < wanted - 0.3f ? 1f : (Speed > wanted + 0.5f ? -1f : 0f);
    }

    float blockedSince = -1f;

    // 0 = road is clear, 1 = the hero is in the way, 2 = another car.
    int SomethingAhead()
    {
        GetBox(transform.rotation, out Vector3 center, out Vector3 half);
        Vector3 probe = center + transform.forward * (half.z + 3f);
        int count = Physics.OverlapBoxNonAlloc(probe, new Vector3(half.x, half.y, 2.5f), touching, transform.rotation,
                                               ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            Collider c = touching[i];
            if (c.transform.IsChildOf(transform)) continue;
            PlayerController hero = c.GetComponent<PlayerController>();
            if (hero != null && !hero.InCar) return 1;
            Car car = c.GetComponentInParent<Car>();
            if (car != null && car != this) return 2;
        }
        return 0;
    }

    // ------------------------------------------------------------------ look

    void AnimateWheels(float steer)
    {
        wheelSpin = Mathf.Repeat(wheelSpin + Speed / wheelRadius * Mathf.Rad2Deg * Time.deltaTime, 360f);
        steerAngle = Mathf.Lerp(steerAngle, steer * 28f, 1f - Mathf.Exp(-10f * Time.deltaTime));
        for (int i = 0; i < wheels.Count; i++)
        {
            if (wheels[i] == null) continue;
            Quaternion turn = wheelFront[i] ? Quaternion.Euler(0f, steerAngle, 0f) : Quaternion.identity;
            wheels[i].localRotation = turn * Quaternion.Euler(wheelSpin, 0f, 0f) * wheelBase[i];
        }
    }
}
