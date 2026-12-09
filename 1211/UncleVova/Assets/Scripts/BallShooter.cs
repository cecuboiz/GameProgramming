using UnityEngine;

// Shoots balls where the camera looks (the crosshair, Fix #29). Hold the left mouse button
// (or RT) to keep firing. A monster near the crosshair is aimed at and the balls curve to it (aim help).
// How it shoots depends on the gun in hand (WeaponRoster) and the level-up cards.
public class BallShooter : MonoBehaviour
{
    public static BallShooter Instance { get; private set; }

    public WeaponRoster weapons;    // the 4 guns (#24); empty = plain shooting
    public float ballSpeed = 18f;   // units per second (faster: easier to hit walking monsters)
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

    [Header("Aiming (Fix #29: at the crosshair in the screen center)")]
    public float aimRange = 30f;            // monsters further away are not helped to
    public float mouseAssist = 0.28f;       // a monster this close to the crosshair (part of the screen height) gets hit
    public float gamepadAssist = 0.4f;     // sticks are less exact: more help
    public float reticleDistance = 5f;      // no monster near the crosshair: ground marker this far ahead

    AimReticle reticle;

    // For the HUD crosshair: shown while on foot, in the color of the next ball.
    public bool AimVisible { get; private set; }
    public Color AimColor { get; private set; }
    public bool AimLocked { get; private set; }   // a monster is under the crosshair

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
        AimVisible = false;
        if (player != null && (player.IsDead || player.InCar))   // no shooting while driving (#29)
        {
            if (reticle != null) reticle.Hide();
            return;
        }
        if (Time.timeScale == 0f || LevelSystem.IsChoosing) return;   // paused / picking a card
        GameInput.HideCursorThisFrame();                             // the crosshair is the cursor now

        bool wantFire = GameInput.FireHeld;
        Monster target = MonsterNearCrosshair();
        AimLocked = target != null;
        Vector3 dir = Stage.Instance != null ? Stage.Instance.FlatForward : transform.forward;
        Vector3 aimPoint = transform.position + dir * reticleDistance;
        if (target != null)
        {
            Vector3 to = target.transform.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f) dir = to.normalized;
            aimPoint = target.transform.position;
        }

        AimVisible = true;
        AimColor = NextBallColor();
        if (reticle != null) reticle.Show(aimPoint, AimColor, wantFire || AimLocked);

        if (wantFire && Time.time >= nextFireTime)
        {
            CharacterModel look = GetComponent<CharacterModel>();
            if (look != null) look.FaceDirection(dir);
            FireVolley(dir, target);
            if (reticle != null) reticle.Kick();

            WeaponRoster.Weapon w = CurrentWeapon;
            float gunRate = w != null ? w.fireIntervalMultiplier : 1f;
            nextFireTime = Time.time + fireRate * gunRate * Upgrades.FireIntervalMultiplier;
            if (gunRate >= 2f) GameInput.Rumble(0.25f, 0.45f, 0.08f);   // heavy guns kick
        }
    }

    // The monster closest to the screen center (the crosshair), in front of the hero and in range.
    // Balls fly flat, so only left / right matters: the crosshair height is ignored a bit.
    Monster MonsterNearCrosshair()
    {
        if (cam == null) return null;
        float assist = GameInput.Current == GameInput.Device.Gamepad ? gamepadAssist : mouseAssist;
        float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
        Vector3 forward = Stage.Instance != null ? Stage.Instance.FlatForward : transform.forward;

        Monster best = null;
        float bestScore = assist;
        foreach (Monster m in Monster.Alive)
        {
            if (m.IsDead) continue;
            Vector3 to = m.transform.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > aimRange * aimRange || Vector3.Dot(to, forward) <= 0f) continue;
            Vector3 v = cam.WorldToViewportPoint(m.transform.position + Vector3.up * 0.4f);
            if (v.z <= 0f) continue;
            float dx = (v.x - 0.5f) * aspect;    // in screen heights, like dy
            float dy = (v.y - 0.5f) * 0.5f;
            float score = Mathf.Sqrt(dx * dx + dy * dy);
            if (score < bestScore) { bestScore = score; best = m; }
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
    void FireVolley(Vector3 dir, Monster target)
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
            Fire(Quaternion.Euler(0f, angle, 0f) * dir, element, w, target);
        }
        SoundFX.Play(SoundFX.Sound.Shoot);
    }

    void Fire(Vector3 dir, BallElement element, WeaponRoster.Weapon w, Monster target)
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
                                       damage + gunDamage + Upgrades.BonusDamage, maxBounces + Upgrades.BonusBounces, element, target);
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
