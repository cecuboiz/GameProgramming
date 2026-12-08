using UnityEngine;

// A shot ball: bounces off the side walls and off monsters (damaging them).
// It disappears after too many bounces, after its life time, or far outside the view.
public class Ball : MonoBehaviour
{
    public float lifeTime = 5f;
    public int maxBounces = 5;
    public int damage = 1;
    public float knockback = 0.6f;
    public float maxAhead = 17f;   // just past the top of the screen: no hitting monsters we can't see yet

    public BallElement element;

    Vector3 direction;
    float speed;
    float radius;
    int bounces;

    public void Init(Vector3 dir, float spd, int dmg, int bounceLimit, BallElement type)
    {
        direction = dir;
        speed = spd;
        damage = dmg;
        maxBounces = bounceLimit;
        element = type;
        radius = transform.localScale.x / 2f;
        Destroy(gameObject, lifeTime);
    }

    void Update()
    {
        transform.position += direction * speed * Time.deltaTime;
        BounceOffWalls();

        Stage stage = Stage.Instance;
        if (stage != null)
        {
            float z = transform.position.z;
            if (z > stage.ScrollZ + maxAhead || z < stage.ScrollZ - 12f)
                Destroy(gameObject);
        }
    }

    void BounceOffWalls()
    {
        Stage stage = Stage.Instance;
        if (stage == null) return;

        Vector3 p = transform.position;
        float limit = stage.halfWidth - radius;
        if (Mathf.Abs(p.x) > limit)
        {
            direction.x = -direction.x;
            p.x = Mathf.Sign(p.x) * limit;
            transform.position = p;
            Bounced();
        }
    }

    void OnTriggerEnter(Collider other)
    {
        Monster monster = other.GetComponent<Monster>();
        if (monster == null || monster.IsDead) return;

        Vector3 contact = other.ClosestPoint(transform.position);
        Effects.HitSpark(contact);
        monster.TakeHit(damage, direction * knockback);
        BallElements.OnHit(element, monster, contact);

        // Bounce away from the side of the monster that was hit.
        Vector3 normal = transform.position - contact;
        if (normal.sqrMagnitude < 0.0001f)
            normal = transform.position - other.transform.position;
        normal.y = 0;
        if (normal.sqrMagnitude < 0.0001f) normal = -direction;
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
