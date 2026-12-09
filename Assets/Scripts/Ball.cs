using UnityEngine;

// A shot ball: bounces off buildings, cars and trees (#29) and off monsters (damaging them).
// It disappears after too many bounces, after its life time, or far away from the hero.
public class Ball : MonoBehaviour
{
    public float lifeTime = 5f;
    public int maxBounces = 5;
    public int damage = 1;
    public float knockback = 0.6f;
    public float maxDistance = 32f;   // from the hero: no hitting monsters far off screen

    public BallElement element;

    public float homingTurn = 200f;   // degrees per second toward the aimed monster (easier hits)

    Vector3 direction;
    float speed;
    float radius;
    int bounces;
    Monster target;

    public void Init(Vector3 dir, float spd, int dmg, int bounceLimit, BallElement type, Monster homingTarget = null)
    {
        target = homingTarget;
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
        float step = speed * Time.deltaTime;
        Vector3 pos = transform.position;

        // Curves a little toward the monster under the crosshair, until the first bounce.
        if (target != null && bounces == 0 && !target.IsDead)
        {
            Vector3 to = target.transform.position - pos;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f)
                direction = Vector3.RotateTowards(direction, to.normalized, homingTurn * Mathf.Deg2Rad * Time.deltaTime, 0f);
        }

        // Bounce off solid things in the way.
        if (Mover.SphereCast(pos, radius, direction, step, null, out RaycastHit hit))
        {
            pos += direction * hit.distance;
            Vector3 normal = hit.normal;
            normal.y = 0f;
            if (normal.sqrMagnitude < 0.0001f) normal = -direction;
            normal.Normalize();
            direction = Vector3.Reflect(direction, normal);
            direction.y = 0f;
            direction.Normalize();
            pos += normal * 0.02f;
            transform.position = pos;
            Bounced();
            return;
        }
        transform.position = pos + direction * step;

        PlayerController player = PlayerController.Instance;
        if (player != null)
        {
            Vector3 d = transform.position - player.transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > maxDistance * maxDistance) Destroy(gameObject);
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
