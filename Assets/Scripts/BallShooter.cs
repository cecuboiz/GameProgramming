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
    }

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
        if (player != null && player.IsDead) return;
        if (Time.timeScale == 0f || LevelSystem.IsChoosing) return;   // paused / picking a card

        if (Input.GetMouseButton(0) && Time.time >= nextFireTime)
        {
            Vector3 dir;
            if (TryGetAimDirection(out dir))
            {
                CharacterModel look = GetComponent<CharacterModel>();
                if (look != null) look.FaceDirection(dir);
                FireVolley(dir);
                WeaponRoster.Weapon w = CurrentWeapon;
                float gunRate = w != null ? w.fireIntervalMultiplier : 1f;
                nextFireTime = Time.time + fireRate * gunRate * Upgrades.FireIntervalMultiplier;
            }
        }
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
    bool TryGetAimDirection(out Vector3 dir)
    {
        dir = Vector3.zero;
        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        Plane plane = new Plane(Vector3.up, transform.position);
        if (!plane.Raycast(ray, out float distance)) return false;

        Vector3 target = ray.GetPoint(distance);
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
        ball.transform.position = transform.position + dir * 0.8f;
        ball.transform.localScale = Vector3.one * ballSize * gunSize * Upgrades.BallSizeMultiplier;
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
