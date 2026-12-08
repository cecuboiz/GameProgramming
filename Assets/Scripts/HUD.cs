using UnityEngine;
using UnityEngine.UI;

// On-screen info: coins + hearts (top left), distance (top right).
// The GAME OVER screen is its own script (GameOverScreen).
public class HUD : MonoBehaviour
{
    public Text coinsText;
    public Text heartsText;
    public Text distanceText;

    const string FullHeart = "<color=#FF4D4D>♥</color>";
    const string EmptyHeart = "<color=#3A3A44>♥</color>";

    int shownHearts = -1;

    void Update()
    {
        if (coinsText != null) coinsText.text = "COINS  " + ScoreManager.Score;

        Stage stage = Stage.Instance;
        if (distanceText != null && stage != null)
            distanceText.text = Mathf.FloorToInt(stage.ScrollZ) + " m";

        PlayerController player = PlayerController.Instance;
        if (heartsText != null && player != null && player.Hearts != shownHearts)
        {
            shownHearts = player.Hearts;
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < player.maxHearts; i++)
                sb.Append(i < player.Hearts ? FullHeart : EmptyHeart).Append(' ');
            heartsText.text = sb.ToString();
        }
    }
}
