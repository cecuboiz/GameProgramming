using UnityEngine;

// Player cube: moves with WASD, picks up coins, gets hit by the enemy.
public class PlayerController : MonoBehaviour
{
    public float speed = 0.1f; // distance per frame

    void Start()
    {
        ScoreManager.StartRound(FindObjectsByType<Coin>().Length);
    }

    void Update()
    {
        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");
        transform.Translate(h * speed, 0, v * speed);
    }

    void OnTriggerEnter(Collider other)
    {
        Coin coin = other.GetComponent<Coin>();
        if (coin != null)
        {
            ScoreManager.AddCoin(coin.value);
            Destroy(other.gameObject);
        }

        if (other.GetComponent<EnemyFollow>() != null)
        {
            Debug.Log("Game Over");
            ScoreManager.ResetScore();
            transform.position = new Vector3(0, 0.5f, 0);
        }
    }
}
