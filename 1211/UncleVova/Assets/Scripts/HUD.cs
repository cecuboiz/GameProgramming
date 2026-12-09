using UnityEngine;
using UnityEngine.UI;

// On-screen info: coins + hearts (top left), survival time (top right),
// car health and "E = drive" hints (bottom, #29).
// The GAME OVER screen is its own script (GameOverScreen).
public class HUD : MonoBehaviour
{
    public Text coinsText;
    public Text heartsText;
    public Text timeText;
    public Text carText;      // health bar of the car you drive
    public Text promptText;   // "E  DRIVE" next to a car
    public Text gunsText;     // "GUNS  2/4" (#30)
    public Text crosshairText; // "+" in the screen center, next ball color (Fix #29)

    int shownGuns = -1;

    const string FullHeart = "<color=#FF4D4D>♥</color>";
    const string EmptyHeart = "<color=#3A3A44>♥</color>";

    int shownHearts = -1;

    void Update()
    {
        if (coinsText != null) coinsText.text = "COINS  " + ScoreManager.Score;

        Stage stage = Stage.Instance;
        if (timeText != null && stage != null)
            timeText.text = Stage.FormatTime(stage.Elapsed);

        PlayerController player = PlayerController.Instance;
        if (heartsText != null && player != null && player.Hearts != shownHearts)
        {
            shownHearts = player.Hearts;
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < player.maxHearts; i++)
                sb.Append(i < player.Hearts ? FullHeart : EmptyHeart).Append(' ');
            heartsText.text = sb.ToString();
        }

        if (gunsText != null && Upgrades.OwnedWeaponCount != shownGuns)
        {
            shownGuns = Upgrades.OwnedWeaponCount;
            gunsText.text = "GUNS  " + shownGuns + "/" + Upgrades.WeaponSlots +
                            (shownGuns > 1 ? GameInput.Prompt("   (Q switch)", "   (X switch)") : "");
        }

        UpdateCar(player);
        UpdateCrosshair();
    }

    void UpdateCrosshair()
    {
        if (crosshairText == null) return;
        BallShooter shooter = BallShooter.Instance;
        bool show = shooter != null && shooter.AimVisible;
        crosshairText.enabled = show;
        if (!show) return;
        crosshairText.color = shooter.AimColor;
        // A monster under the crosshair: it closes in like a target lock.
        crosshairText.text = shooter.AimLocked ? "[ + ]" : "+";
    }

    void UpdateCar(PlayerController player)
    {
        Car car = player != null && !player.IsDead ? player.CurrentCar : null;

        if (carText != null)
        {
            carText.gameObject.SetActive(car != null);
            if (car != null)
            {
                var sb = new System.Text.StringBuilder("CAR  ");
                float part = car.Hp / (float)Mathf.Max(1, car.maxHp);
                string color = part > 0.5f ? "#7CFF6B" : part > 0.25f ? "#FFD84D" : "#FF4D4D";
                int bars = 10;
                int full = Mathf.CeilToInt(part * bars);
                sb.Append("<color=").Append(color).Append('>').Append('■', full).Append("</color>");
                sb.Append("<color=#3A3A44>").Append('■', bars - full).Append("</color>");
                sb.Append("   ").Append(Mathf.RoundToInt(Mathf.Abs(car.Speed) * 3.6f)).Append(" km/h");
                carText.text = sb.ToString();
            }
        }

        if (promptText != null)
        {
            string prompt = "";
            if (car != null)
                prompt = GameInput.Prompt("E  GET OUT     SHIFT  TURBO", "Y  GET OUT     LB  TURBO");
            else if (player != null && player.NearestEnterableCar() != null)
                prompt = GameInput.Prompt("E  DRIVE", "Y  DRIVE");
            promptText.text = prompt;
        }
    }
}
