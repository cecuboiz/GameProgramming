using UnityEngine;

// Enemy cube: always moves straight toward the player.
public class EnemyFollow : MonoBehaviour
{
    public Transform player;
    public float speed = 0.05f; // distance per frame

    void Update()
    {
        transform.position = Vector3.MoveTowards(transform.position, player.position, speed);
    }

    // Pushed back when hit by a ball.
    public void Knockback(Vector3 push)
    {
        push.y = 0;
        transform.position = Arena.Clamp(transform.position + push, 0.5f);

        CharacterModel look = GetComponent<CharacterModel>();
        if (look != null) look.PlayHit();
    }
}
