using UnityEngine;

// A shot ball: flies straight, knocks the enemy back on hit, then disappears.
public class Ball : MonoBehaviour
{
    public float lifeTime = 3f;
    public float knockback = 2f;
    public float arenaHalfSize = 12f; // ground is 20x20, a bit of margin

    Vector3 direction;
    float speed;

    public void Init(Vector3 dir, float spd)
    {
        direction = dir;
        speed = spd;
        Destroy(gameObject, lifeTime);
    }

    void Update()
    {
        transform.position += direction * speed * Time.deltaTime;

        Vector3 p = transform.position;
        if (Mathf.Abs(p.x) > arenaHalfSize || Mathf.Abs(p.z) > arenaHalfSize)
            Destroy(gameObject);
    }

    void OnTriggerEnter(Collider other)
    {
        EnemyFollow enemy = other.GetComponent<EnemyFollow>();
        if (enemy != null)
        {
            enemy.Knockback(direction * knockback);
            Destroy(gameObject);
        }
    }
}
