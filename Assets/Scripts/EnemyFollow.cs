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
}
