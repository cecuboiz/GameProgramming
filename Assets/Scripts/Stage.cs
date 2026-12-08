using System.Collections.Generic;
using UnityEngine;

// The city (#29): a free-roaming camera that follows the hero (or the car they drive),
// screen shake, the survival time, and the city edges. Buildings between the camera
// and the hero turn invisible (they still cast shadows) so the hero is never hidden.
public class Stage : MonoBehaviour
{
    public static Stage Instance { get; private set; }

    [Header("City")]
    public float halfSize = 88f;          // playable square: -halfSize .. +halfSize on X and Z

    [Header("Camera")]
    public Camera followCamera;
    public float cameraHeight = 13f;
    public float driveHeight = 19f;       // higher while driving: you see further ahead
    public float cameraPitch = 60f;
    public float followSharpness = 7f;
    public float driveLookAhead = 0.45f;  // seconds of car movement the camera looks ahead

    [Header("Camera shake")]
    public float shakeMaxOffset = 0.45f;  // meters at full trauma
    public float shakeMaxAngle = 2.5f;    // degrees of roll at full trauma
    public float shakeFrequency = 22f;
    public float traumaDecay = 1.6f;      // per second

    [Header("See-through buildings")]
    public float seeThroughRadius = 1.3f;

    public float Elapsed { get; private set; }   // seconds survived this run

    float trauma;                          // 0..1, shake strength = trauma squared
    Vector3 focus;
    float height;
    bool snapped;
    readonly RaycastHit[] fadeHits = new RaycastHit[24];
    HashSet<Building> hidden = new HashSet<Building>();
    HashSet<Building> hiddenNow = new HashSet<Building>();

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (followCamera == null) followCamera = Camera.main;
        height = cameraHeight;
        UpdateCamera();
    }

    void Update()
    {
        PlayerController player = PlayerController.Instance;
        if (player != null && !player.IsDead) Elapsed += Time.deltaTime;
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

        Vector3 target = focus;
        bool driving = false;
        if (player != null)
        {
            target = player.CameraFocus;
            Car car = player.CurrentCar;
            if (car != null)
            {
                driving = true;
                target += car.transform.forward * car.Speed * driveLookAhead;
            }
        }

        float dt = Time.unscaledDeltaTime;
        if (!snapped)
        {
            focus = target;
            snapped = true;
        }
        focus = Vector3.Lerp(focus, target, 1f - Mathf.Exp(-followSharpness * dt));
        height = Mathf.Lerp(height, driving ? driveHeight : cameraHeight, 1f - Mathf.Exp(-2.5f * dt));

        // Smooth random shake (Perlin noise), strongest right after a big hit.
        trauma = Mathf.Max(0f, trauma - traumaDecay * dt);
        float shake = trauma * trauma;
        float t = Time.unscaledTime * shakeFrequency;
        Vector3 offset = new Vector3(
            (Mathf.PerlinNoise(t, 0.1f) * 2f - 1f),
            (Mathf.PerlinNoise(0.2f, t) * 2f - 1f),
            0f) * shakeMaxOffset * shake;
        float roll = (Mathf.PerlinNoise(t, t * 0.5f) * 2f - 1f) * shakeMaxAngle * shake;

        // The camera looks down at the focus point from behind (south).
        float back = height / Mathf.Tan(cameraPitch * Mathf.Deg2Rad);
        followCamera.transform.position = new Vector3(focus.x, 0f, focus.z) + new Vector3(0f, height, -back) + offset;
        followCamera.transform.rotation = Quaternion.Euler(cameraPitch, 0f, roll);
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
