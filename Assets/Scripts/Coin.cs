using UnityEngine;

// Coin: spins in place and is worth some points.
public class Coin : MonoBehaviour
{
    public int value = 10;

    void Update()
    {
        transform.Rotate(0, 2, 0, Space.World);
    }
}
