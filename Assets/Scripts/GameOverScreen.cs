using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Shown after the hero dies: this run's stats, the best distance ever,
// "NEW BEST!" when it was beaten, and RETRY / MAIN MENU buttons.
public class GameOverScreen : MonoBehaviour
{
    public const string BestDistanceKey = "bestDistance";
    public const string BestCoinsKey = "bestCoins";

    public static GameOverScreen Instance { get; private set; }
    public static bool IsShown { get { return Instance != null && Instance.shown; } }

    public GameObject panel;
    public Text statsText;
    public Text bestText;
    public Text newBestText;
    public string menuSceneName = "MainMenu";
    public float fadeTime = 0.35f;

    bool shown;
    bool leaving;
    float shownAt;
    CanvasGroup group;

    void Awake()
    {
        Instance = this;
        if (panel != null)
        {
            group = panel.GetComponent<CanvasGroup>();
            panel.SetActive(false);
        }
    }

    public static void Show()
    {
        if (Instance != null) Instance.ShowInternal();
    }

    void ShowInternal()
    {
        if (shown || panel == null) return;
        shown = true;
        shownAt = Time.unscaledTime;

        Stage stage = Stage.Instance;
        int distance = stage != null ? Mathf.FloorToInt(stage.ScrollZ) : 0;
        int coins = ScoreManager.Score;
        int kills = ScoreManager.Kills;
        int level = LevelSystem.Instance != null ? LevelSystem.Instance.Level : 1;

        int bestDistance = PlayerPrefs.GetInt(BestDistanceKey, 0);
        bool newBest = distance > bestDistance;
        if (newBest)
        {
            bestDistance = distance;
            PlayerPrefs.SetInt(BestDistanceKey, distance);
        }
        if (coins > PlayerPrefs.GetInt(BestCoinsKey, 0)) PlayerPrefs.SetInt(BestCoinsKey, coins);
        PlayerPrefs.Save();

        statsText.text =
            Line("DISTANCE", distance + " m") + "\n" +
            Line("COINS", coins.ToString()) + "\n" +
            Line("MONSTERS", kills.ToString()) + "\n" +
            Line("LEVEL", level.ToString());
        bestText.text = "BEST   " + bestDistance + " m";
        newBestText.gameObject.SetActive(newBest);

        panel.SetActive(true);
        if (group != null) group.alpha = 0f;
        if (newBest) SoundFX.Play(SoundFX.Sound.LevelUp, 0f);
        Debug.Log($"Game Over screen: {distance} m, {coins} coins, {kills} monsters, level {level}" + (newBest ? "  NEW BEST!" : ""));
    }

    static string Line(string label, string value)
    {
        return label + "   <color=#FFD84D>" + value + "</color>";
    }

    void Update()
    {
        if (!shown) return;
        float age = Time.unscaledTime - shownAt;
        if (group != null) group.alpha = Mathf.Clamp01(age / fadeTime);

        // "NEW BEST!" pulses.
        if (newBestText != null && newBestText.gameObject.activeSelf)
            newBestText.transform.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(Time.unscaledTime * 7f));

        if (age < 0.5f) return;   // don't skip the screen by accident
        GameInput.KeepSelection(panel);           // gamepad: A on RETRY / MAIN MENU
        if (GameInput.RetryPressed) Retry();      // R / Enter / Space
        if (GameInput.BackPressed) MainMenu();    // Esc / B
    }

    public void Retry()
    {
        Leave(SceneManager.GetActiveScene().name);
    }

    public void MainMenu()
    {
        Leave(menuSceneName);
    }

    void Leave(string scene)
    {
        if (leaving) return;
        leaving = true;
        SoundFX.Play(SoundFX.Sound.Click, 0f);
        Time.timeScale = 1f;
        SceneManager.LoadScene(scene);
    }
}
