using System.Collections.Generic;
using UnityEngine;

// The city (#29): the camera, screen shake, the survival time, and the city edges.
// Camera (Fix #29): third person, behind the hero's back. Mouse (or right stick) turns it
// around the hero, W always walks away from the camera. In a car it swings back behind
// the car by itself. It moves in front of walls so they never block the view;
// anything still in the way only casts its shadow.
public class Stage : MonoBehaviour
{
    public static Stage Instance { get; private set; }

    [Header("City")]
    public float halfSize = 88f;          // playable square: -halfSize .. +halfSize on X and Z

    [Header("Camera (behind the hero)")]
    public Camera followCamera;
    // Higher and further back than a tight shooter camera: you see the streets around you
    // and the monsters coming (easier to play).
    public float distance = 8f;           // meters behind the hero
    public float driveDistance = 10.5f;     // further back in a car
    public float pivotHeight = 1.8f;      // the point the camera turns around (above the hero's feet)
    public float drivePivotHeight = 2.4f;
    public float startPitch = 27f;        // degrees looking down
    public float minPitch = -5f;
    public float maxPitch = 72f;          // mouse down: almost a view from above
    public float mouseSensitivity = 0.12f;   // degrees per mouse pixel
    public float stickSpeed = 160f;          // degrees per second at full right stick
    public float followSharpness = 14f;
    public float recenterDelay = 1f;      // in a car: after this long without looking around...
    public float recenterSharpness = 2.5f;   // ...the camera swings back behind the car
    public float collisionRadius = 0.25f;
    public float fieldOfView = 66f;

    [Header("Camera shake")]
    public float shakeMaxOffset = 0.45f;  // meters at full trauma
    public float shakeMaxAngle = 2.5f;    // degrees of roll at full trauma
    public float shakeFrequency = 22f;
    public float traumaDecay = 1.6f;      // per second

    [Header("See-through buildings")]
    public float seeThroughRadius = 1.3f;

    public float Elapsed { get; private set; }   // seconds survived this run

    // Where the camera looks, flat on the ground: W walks this way, shots fly this way.
    public float Yaw { get; private set; }
    public Vector3 FlatForward { get { return Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward; } }
    public Vector3 FlatRight { get { return Quaternion.Euler(0f, Yaw, 0f) * Vector3.right; } }

    float trauma;                          // 0..1, shake strength = trauma squared
    float pitch;
    Vector3 focus;
    float pivot;
    float currentDistance;
    float lastLookTime = -10f;
    bool snapped;
    readonly RaycastHit[] fadeHits = new RaycastHit[24];
    readonly RaycastHit[] wallHits = new RaycastHit[16];
    HashSet<Building> hidden = new HashSet<Building>();
    HashSet<Building> hiddenNow = new HashSet<Building>();

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (followCamera == null) followCamera = Camera.main;
        if (followCamera != null)
        {
            followCamera.fieldOfView = fieldOfView;
            followCamera.nearClipPlane = 0.1f;   // the camera can get close to walls
        }
        PlayerController player = PlayerController.Instance;
        Yaw = player != null ? player.transform.eulerAngles.y : 0f;
        pitch = startPitch;
        pivot = pivotHeight;
        currentDistance = distance;
        UpdateCamera();
    }

    // True while actually playing: not paused, not picking a card, not dead.
    public static bool Playing
    {
        get
        {
            PlayerController player = PlayerController.Instance;
            return player != null && !player.IsDead && Time.timeScale > 0f && !LevelSystem.IsChoosing;
        }
    }

    void Update()
    {
        PlayerController player = PlayerController.Instance;
        if (player != null && !player.IsDead) Elapsed += Time.deltaTime;
        if (Playing) GameInput.LockCursorThisFrame();   // the mouse turns the camera
    }

    void LateUpdate()
    {
        UpdateCamera();
        UpdateSeeThrough();
    }

    void UpdateCamera()
    {
        if (followCamera == null) return;
        PlayerController player = PlayerController.Instance;

        float dt = Time.unscaledDeltaTime;
        Car car = player != null ? player.CurrentCar : null;
        bool driving = car != null;

        // Look around: mouse (cursor locked while playing) or right stick.
        if (Playing)
        {
            Vector2 look = GameInput.AimStick * stickSpeed * dt;
            if (Cursor.lockState == CursorLockMode.Locked) look += GameInput.LookDelta * mouseSensitivity;
            if (look.sqrMagnitude > 0.0001f)
            {
                Yaw += look.x;
                pitch = Mathf.Clamp(pitch - look.y, minPitch, maxPitch);
                lastLookTime = Time.unscaledTime;
            }
            // Driving and not looking around: swing back behind the car.
            if (driving && Time.unscaledTime - lastLookTime > recenterDelay && Mathf.Abs(car.Speed) > 1f)
            {
                float k = 1f - Mathf.Exp(-recenterSharpness * dt);
                Yaw = Mathf.LerpAngle(Yaw, car.transform.eulerAngles.y, k);
                pitch = Mathf.Lerp(pitch, startPitch, k);
            }
        }
        Yaw = Mathf.Repeat(Yaw, 360f);

        pivot = Mathf.Lerp(pivot, driving ? drivePivotHeight : pivotHeight, 1f - Mathf.Exp(-3f * dt));
        Vector3 target = player != null ? player.CameraFocus : focus;
        target.y = pivot;
        if (!snapped)
        {
            focus = target;
            snapped = true;
        }
        focus = Vector3.Lerp(focus, target, 1f - Mathf.Exp(-followSharpness * dt));

        // Behind the hero, pulled in front of any wall in between.
        Quaternion rotation = Quaternion.Euler(pitch, Yaw, 0f);
        Vector3 back = rotation * Vector3.back;
        float wanted = driving ? driveDistance : distance;
        float free = FreeDistance(focus, back, wanted);
        currentDistance = free < currentDistance
            ? free                                                                   // a wall: jump in at once
            : Mathf.Lerp(currentDistance, free, 1f - Mathf.Exp(-4f * dt));         // open again: ease out

        // Smooth random shake (Perlin noise), strongest right after a big hit.
        trauma = Mathf.Max(0f, trauma - traumaDecay * dt);
        float shake = trauma * trauma;
        float t = Time.unscaledTime * shakeFrequency;
        Vector3 offset = new Vector3(
            (Mathf.PerlinNoise(t, 0.1f) * 2f - 1f),
            (Mathf.PerlinNoise(0.2f, t) * 2f - 1f),
            0f) * shakeMaxOffset * shake;
        float roll = (Mathf.PerlinNoise(t, t * 0.5f) * 2f - 1f) * shakeMaxAngle * shake;

        followCamera.transform.position = focus + back * currentDistance + rotation * offset;
        followCamera.transform.rotation = rotation * Quaternion.Euler(0f, 0f, roll);
    }

    // How far the camera can go back from the pivot before hitting a building, tree or the ground.
    // Cars, monsters, the hero and balls don't push the camera.
    float FreeDistance(Vector3 from, Vector3 dir, float wanted)
    {
        float free = wanted;
        int count = Physics.SphereCastNonAlloc(from, collisionRadius, dir, wallHits, wanted, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = wallHits[i];
            if (hit.distance <= 0f) continue;   // started inside it (e.g. the car we sit in)
            Collider c = hit.collider;
            if (c.GetComponentInParent<Car>() != null || c.GetComponentInParent<Monster>() != null
                || c.GetComponentInParent<PlayerController>() != null || c.GetComponent<Ball>() != null) continue;
            free = Mathf.Min(free, hit.distance - 0.05f);
        }
        return Mathf.Max(0.6f, free);
    }

    // Buildings between the camera and the hero only cast their shadow.
    void UpdateSeeThrough()
    {
        PlayerController player = PlayerController.Instance;
        if (followCamera == null || player == null) return;

        hiddenNow.Clear();
        Vector3 from = followCamera.transform.position;
        Vector3 to = player.CameraFocus + Vector3.up * 0.5f;
        Vector3 dir = to - from;
        float length = dir.magnitude;
        if (length > 0.01f)
        {
            int count = Physics.SphereCastNonAlloc(from, seeThroughRadius, dir / length, fadeHits, length,
                                                   ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Building b = fadeHits[i].collider.GetComponentInParent<Building>();
                if (b != null) hiddenNow.Add(b);
            }
        }

        foreach (Building b in hidden)
            if (b != null && !hiddenNow.Contains(b)) b.SetSeeThrough(false);
        foreach (Building b in hiddenNow)
            if (!hidden.Contains(b)) b.SetSeeThrough(true);

        var swap = hidden;
        hidden = hiddenNow;
        hiddenNow = swap;
    }

    // Adds shake: 0.1 = small bump, 0.3 = big hit, 0.7 = game over.
    public static void Shake(float amount)
    {
        if (Instance != null) Instance.trauma = Mathf.Min(1f, Instance.trauma + amount);
    }

    // Keeps something of the given radius inside the city.
    public Vector3 ClampToCity(Vector3 p, float radius)
    {
        float limit = halfSize - radius;
        p.x = Mathf.Clamp(p.x, -limit, limit);
        p.z = Mathf.Clamp(p.z, -limit, limit);
        return p;
    }

    // "2:05" from seconds.
    public static string FormatTime(float seconds)
    {
        int s = Mathf.FloorToInt(seconds);
        return (s / 60) + ":" + (s % 60).ToString("00");
    }
}
