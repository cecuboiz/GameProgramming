using UnityEngine;

// Coin: just spins in place.
public class Coin : MonoBehaviour
{
    void Update()
    {
        transform.Rotate(0, 2, 0, Space.World);
    }
}
