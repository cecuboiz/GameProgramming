using UnityEngine;
using UnityEngine.UI;

// On-screen info: coins (top left), distance (top right), GAME OVER (center).
public class HUD : MonoBehaviour
{
    public Text coinsText;
    public Text distanceText;
    public Text gameOverText;

    void Update()
    {
        if (coinsText != null) coinsText.text = "COINS  " + ScoreManager.Score;

        Stage stage = Stage.Instance;
        if (distanceText != null && stage != null)
            distanceText.text = Mathf.FloorToInt(stage.ScrollZ) + " m";

        PlayerController player = PlayerController.Instance;
        if (gameOverText != null)
            gameOverText.gameObject.SetActive(player != null && player.IsDead);
    }
}
