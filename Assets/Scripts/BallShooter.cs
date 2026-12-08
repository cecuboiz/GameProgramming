using UnityEngine;

// Shoots balls toward the mouse cursor. Hold the left mouse button to keep firing.
// How it shoots depends on the gun in hand (WeaponRoster) and the level-up cards.
public class BallShooter : MonoBehaviour
{
    public static BallShooter Instance { get; private set; }

    public WeaponRoster weapons;    // the 4 guns (#24); empty = plain shooting
    public float ballSpeed = 15f;   // units per second
    public float fireRate = 0.25f;  // seconds between shots
    public float ballSize = 0.4f;
    public Color ballColor = new Color(1f, 0.85f, 0.1f); // yellow, so it stands out on the floor
    public float ballGlow = 1.6f;                         // emission strength (bloom makes it shine)
    public float elementGlow = 1.15f;                     // lower, so fire / ice keep their color under bloom
    public float trailTime = 0.22f;
    public int damage = 1;
    public int maxBounces = 5;
    public float multiShotSpread = 10f;                   // degrees between balls of one Multi Shot

    float nextFireTime;
    int nextElement;   // owned ball types take turns
    Camera cam;
    readonly Material[] trailMaterials = new Material[5];   // one per BallElement

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        cam = Camera.main;
        EquipCurrentWeapon();
        reticle = AimReticle.Create(Effects.Instance != null ? Effects.Instance.flashMaterial : null);
        reticle.Hide();
    }

    [Header("Aiming (#28)")]
    public float stickAimDistance = 4.5f;   // where the reticle sits when aiming with a stick
    public float autoAimRange = 14f;        // gamepad RT without the right stick: aim at the nearest monster

    AimReticle reticle;
    Vector3 lastAim = Vector3.forward;

    WeaponRoster.Weapon CurrentWeapon
    {
        get { return weapons != null ? weapons.Get(Upgrades.WeaponIndex) : null; }
    }

    // Shows the current gun in the hero's hand (called again by the weapon cards).
    public void EquipCurrentWeapon()
    {
        WeaponRoster.Weapon w = CurrentWeapon;
        CharacterModel look = GetComponent<CharacterModel>();
        if (w != null && look != null) look.SetWeapon(w);
    }

    void Update()
    {
        PlayerController player = PlayerController.Instance;
        if (player != null && (player.IsDead || player.InCar))   // no shooting while driving (#29)
        {
            if (reticle != null) reticle.Hide();
            return;
        }
        if (Time.timeScale == 0f || LevelSystem.IsChoosing) return;   // paused / picking a card
        GameInput.HideCursorThisFrame();                             // the reticle is the cursor now

        bool wantFire;
        Vector3 dir;
        Vector3 aimPoint;
        bool hasAim = GameInput.Current == GameInput.Device.Gamepad
            ? GamepadAim(out dir, out aimPoint, out wantFire)
            : MouseAim(out dir, out aimPoint, out wantFire);

        if (reticle != null)
        {
            if (hasAim || GameInput.Current == GameInput.Device.Gamepad) reticle.Show(aimPoint, NextBallColor(), wantFire);
            else reticle.Hide();
        }

        if (hasAim && wantFire && Time.time >= nextFireTime)
        {
            lastAim = dir;
            CharacterModel look = GetComponent<CharacterModel>();
            if (look != null) look.FaceDirection(dir);
            FireVolley(dir);
            if (reticle != null) reticle.Kick();

            WeaponRoster.Weapon w = CurrentWeapon;
            float gunRate = w != null ? w.fireIntervalMultiplier : 1f;
            nextFireTime = Time.time + fireRate * gunRate * Upgrades.FireIntervalMultiplier;
            if (gunRate >= 2f) GameInput.Rumble(0.25f, 0.45f, 0.08f);   // heavy guns kick
        }
    }

    bool MouseAim(out Vector3 dir, out Vector3 aimPoint, out bool wantFire)
    {
        wantFire = GameInput.FireHeld;
        return TryGetAimDirection(out dir, out aimPoint);
    }

    // Twin-stick: the right stick aims AND shoots. RT alone shoots at the nearest monster.
    bool GamepadAim(out Vector3 dir, out Vector3 aimPoint, out bool wantFire)
    {
        Vector2 stick = GameInput.AimStick;
        dir = lastAim;
        wantFire = false;

        if (stick.sqrMagnitude > 0.2f)
        {
            dir = new Vector3(stick.x, 0f, stick.y).normalized;
            wantFire = true;
            aimPoint = transform.position + dir * stickAimDistance;
            return true;
        }

        if (GameInput.FireHeld)
        {
            wantFire = true;
            Monster target = NearestMonster();
            if (target != null)
            {
                aimPoint = target.transform.position;
                Vector3 to = aimPoint - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f) dir = to.normalized;
                return true;
            }
        }
        aimPoint = transform.position + dir * stickAimDistance;
        return wantFire;
    }

    Monster NearestMonster()
    {
        Monster best = null;
        float bestDistance = autoAimRange * autoAimRange;
        foreach (Monster m in Monster.Alive)
        {
            if (m.IsDead) continue;
            Vector3 v = cam.WorldToViewportPoint(m.transform.position);   // only monsters on screen
            if (v.z <= 0f || v.x < 0f || v.x > 1f || v.y < 0f || v.y > 1f) continue;
            float d = (m.transform.position - transform.position).sqrMagnitude;
            if (d < bestDistance) { bestDistance = d; best = m; }
        }
        return best;
    }

    // Color of the ball that will be fired next (the reticle shows it).
    Color NextBallColor()
    {
        var owned = BallElements.Owned();
        BallElement next = owned.Count > 0 ? owned[nextElement % owned.Count] : BallElement.Normal;
        return BallElements.BallColor(next, ballColor);
    }

    // One ball, or a fan of balls (scatter gun pellets + Multi Shot upgrade).
    void FireVolley(Vector3 dir)
    {
        WeaponRoster.Weapon w = CurrentWeapon;
        int pellets = w != null ? Mathf.Max(1, w.pellets) : 1;
        float spread = w != null && w.pellets > 1 ? w.pelletSpread : multiShotSpread;
        float shake = w != null ? w.randomSpread : 0f;

        var owned = BallElements.Owned();
        int count = pellets + Upgrades.ExtraBalls;
        float start = -spread * (count - 1) / 2f;
        for (int i = 0; i < count; i++)
        {
            BallElement element = BallElement.Normal;
            if (owned.Count > 0) element = owned[nextElement++ % owned.Count];
            float angle = start + spread * i + Random.Range(-shake, shake);
            Fire(Quaternion.Euler(0f, angle, 0f) * dir, element, w);
        }
        SoundFX.Play(SoundFX.Sound.Shoot);
    }

    // Ray from the camera through the mouse, hitting the flat plane at the player's height.
    bool TryGetAimDirection(out Vector3 dir, out Vector3 target)
    {
        dir = Vector3.zero;
        target = transform.position;
        Ray ray = cam.ScreenPointToRay(GameInput.MousePosition);
        Plane plane = new Plane(Vector3.up, transform.position);
        if (!plane.Raycast(ray, out float distance)) return false;

        target = ray.GetPoint(distance);
        dir = target - transform.position;
        dir.y = 0;
        if (dir.sqrMagnitude < 0.01f) return false;
        dir.Normalize();
        return true;
    }

    void Fire(Vector3 dir, BallElement element, WeaponRoster.Weapon w)
    {
        float gunSize = w != null ? w.sizeMultiplier : 1f;
        float gunSpeed = w != null ? w.speedMultiplier : 1f;
        int gunDamage = w != null ? w.bonusDamage : 0;

        GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.name = element == BallElement.Normal ? "Ball" : element + " Ball";
        float size = ballSize * gunSize * Upgrades.BallSizeMultiplier;
        // Start in front of the hero, but not inside a wall the hero is standing at (#29).
        float ahead = 0.8f;
        if (Mover.SphereCast(transform.position, size / 2f, dir, ahead, transform, out RaycastHit wall))
            ahead = Mathf.Max(0f, wall.distance - 0.05f);
        ball.transform.position = transform.position + dir * ahead;
        ball.transform.localScale = Vector3.one * size;
        ball.GetComponent<Collider>().isTrigger = true;
        Color color = BallElements.BallColor(element, ballColor);
        Material mat = ball.GetComponent<Renderer>().material;
        mat.color = color;
        mat.EnableKeyword("_EMISSION");                    // glows with bloom
        mat.SetColor("_EmissionColor", color * (element == BallElement.Normal ? ballGlow : elementGlow));
        AddTrail(ball, element, color);

        Rigidbody rb = ball.AddComponent<Rigidbody>();
        rb.isKinematic = true;

        ball.AddComponent<Ball>().Init(dir, ballSpeed * gunSpeed * Upgrades.BallSpeedMultiplier,
                                       damage + gunDamage + Upgrades.BonusDamage, maxBounces + Upgrades.BonusBounces, element);
    }

    // A colored tail behind the ball, so each ball type is easy to tell apart.
    void AddTrail(GameObject ball, BallElement element, Color color)
    {
        if (Effects.Instance == null || Effects.Instance.flashMaterial == null) return;
        int i = (int)element;
        if (trailMaterials[i] == null)
        {
            trailMaterials[i] = new Material(Effects.Instance.flashMaterial);
            trailMaterials[i].SetColor("_BaseColor", color * 1.4f);
        }

        TrailRenderer trail = ball.AddComponent<TrailRenderer>();
        trail.sharedMaterial = trailMaterials[i];
        trail.time = element == BallElement.Normal ? trailTime * 0.5f : trailTime;
        trail.widthMultiplier = ball.transform.localScale.x * (element == BallElement.Normal ? 0.5f : 0.9f);
        trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.minVertexDistance = 0.1f;
    }
}
