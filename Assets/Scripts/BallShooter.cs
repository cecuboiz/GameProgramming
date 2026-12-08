using UnityEngine;

// Shoots balls toward the mouse cursor. Hold the left mouse button to keep firing.
public class BallShooter : MonoBehaviour
{
    public float ballSpeed = 15f;   // units per second
    public float fireRate = 0.25f;  // seconds between shots
    public float ballSize = 0.4f;
    public Color ballColor = new Color(1f, 0.85f, 0.1f); // yellow, so it stands out on the floor
    public float ballGlow = 1.6f;                         // emission strength (bloom makes it shine)
    public int damage = 1;
    public int maxBounces = 5;
    public float multiShotSpread = 10f;                   // degrees between balls of one Multi Shot

    float nextFireTime;
    Camera cam;

    void Start()
    {
        cam = Camera.main;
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
                nextFireTime = Time.time + fireRate * Upgrades.FireIntervalMultiplier;
            }
        }
    }

    // One ball, or a fan of balls with the Multi Shot upgrade.
    void FireVolley(Vector3 dir)
    {
        int count = 1 + Upgrades.ExtraBalls;
        float start = -multiShotSpread * (count - 1) / 2f;
        for (int i = 0; i < count; i++)
            Fire(Quaternion.Euler(0f, start + multiShotSpread * i, 0f) * dir);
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

    void Fire(Vector3 dir)
    {
        GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.name = "Ball";
        ball.transform.position = transform.position + dir * 0.8f;
        ball.transform.localScale = Vector3.one * ballSize * Upgrades.BallSizeMultiplier;
        ball.GetComponent<Collider>().isTrigger = true;
        Material mat = ball.GetComponent<Renderer>().material;
        mat.color = ballColor;
        mat.EnableKeyword("_EMISSION");                    // glows with bloom
        mat.SetColor("_EmissionColor", ballColor * ballGlow);

        Rigidbody rb = ball.AddComponent<Rigidbody>();
        rb.isKinematic = true;

        ball.AddComponent<Ball>().Init(dir, ballSpeed * Upgrades.BallSpeedMultiplier,
                                       damage + Upgrades.BonusDamage, maxBounces + Upgrades.BonusBounces);
    }
}
