using UnityEngine;

// A coin dropped by a monster: pops up, then flies to the player like a magnet.
// The player picks it up on touch (PlayerController.OnTriggerEnter).
public class Coin : MonoBehaviour
{
    public int value = 1;
    public float spinSpeed = 360f;     // degrees per second
    public float popTime = 0.35f;
    public float magnetSpeed = 6f;
    public float magnetAcceleration = 25f;

    Vector3 popVelocity;
    float bornTime;
    float currentSpeed;

    void Start()
    {
        bornTime = Time.time;
        Vector2 side = Random.insideUnitCircle * 2f;
        popVelocity = new Vector3(side.x, 5f, side.y);
        currentSpeed = magnetSpeed;
    }

    void Update()
    {
        transform.Rotate(0, spinSpeed * Time.deltaTime, 0, Space.World);

        if (Time.time - bornTime < popTime)
        {
            // Small jump out of the monster.
            transform.position += popVelocity * Time.deltaTime;
            popVelocity += Vector3.down * 15f * Time.deltaTime;
            return;
        }

        PlayerController player = PlayerController.Instance;
        if (player == null || player.IsDead) return;

        currentSpeed += magnetAcceleration * Time.deltaTime;
        transform.position = Vector3.MoveTowards(transform.position, player.transform.position, currentSpeed * Time.deltaTime);
    }
}
