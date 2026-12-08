using UnityEngine;

// A shot ball: bounces off the arena walls and off enemies (knocking them back).
// It disappears after too many bounces or after its life time.
public class Ball : MonoBehaviour
{
    public float lifeTime = 5f;
    public int maxBounces = 5;
    public float knockback = 2f;

    Vector3 direction;
    float speed;
    float radius;
    int bounces;

    public void Init(Vector3 dir, float spd)
    {
        direction = dir;
        speed = spd;
        radius = transform.localScale.x / 2f;
        Destroy(gameObject, lifeTime);
    }

    void Update()
    {
        transform.position += direction * speed * Time.deltaTime;
        BounceOffWalls();
    }

    void BounceOffWalls()
    {
        Vector3 p = transform.position;
        float limit = Arena.HalfSize - radius;

        if (Mathf.Abs(p.x) > limit)
        {
            direction.x = -direction.x;
            p.x = Mathf.Sign(p.x) * limit;
            Bounced();
        }
        if (Mathf.Abs(p.z) > limit)
        {
            direction.z = -direction.z;
            p.z = Mathf.Sign(p.z) * limit;
            Bounced();
        }
        transform.position = p;
    }

    void OnTriggerEnter(Collider other)
    {
        EnemyFollow enemy = other.GetComponent<EnemyFollow>();
        if (enemy == null) return;

        enemy.Knockback(direction * knockback);

        // Bounce away from the side of the enemy that was hit.
        Vector3 normal = transform.position - other.ClosestPoint(transform.position);
        if (normal.sqrMagnitude < 0.0001f)
            normal = transform.position - other.transform.position;
        normal.y = 0;
        direction = Vector3.Reflect(direction, normal.normalized);
        direction.y = 0;
        direction.Normalize();
        Bounced();
    }

    void Bounced()
    {
        bounces++;
        if (bounces > maxBounces)
            Destroy(gameObject);
    }
}
