using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Esc (or P) pauses the game: RESUME / RESTART / MAIN MENU and a volume slider.
// Not available while choosing a level-up card or after the hero died.
public class PauseMenu : MonoBehaviour
{
    public static PauseMenu Instance { get; private set; }
    public static bool IsPaused { get { return Instance != null && Instance.paused; } }

    public GameObject panel;
    public Slider volumeSlider;
    public string menuSceneName = "MainMenu";
    public float musicWhilePaused = 0.35f;   // music gets quieter while paused

    bool paused;
    bool leaving;

    void Awake()
    {
        Instance = this;
        if (panel != null) panel.SetActive(false);
    }

    void Start()
    {
        if (volumeSlider != null)
        {
            volumeSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat("volume", 1f));
            volumeSlider.onValueChanged.AddListener(SetVolume);
        }
    }

    void Update()
    {
        if (paused) GameInput.KeepSelection(panel);   // gamepad: D-pad + A on the buttons

        bool toggle = GameInput.PausePressed || (paused && GameInput.BackPressed);   // Esc / P / Start, B closes
        if (!toggle) return;
        if (paused) Resume();
        else if (CanPause()) Pause();
    }

    static bool CanPause()
    {
        PlayerController player = PlayerController.Instance;
        if (player == null || player.IsDead) return false;
        return !LevelSystem.IsChoosing && !GameOverScreen.IsShown;
    }

    public void Pause()
    {
        if (paused) return;
        paused = true;
        Time.timeScale = 0f;
        panel.SetActive(true);
        GameInput.StopRumble();
        MusicPlayer.FadeTo(musicWhilePaused);
        SoundFX.Play(SoundFX.Sound.Click, 0f);
    }

    public void Resume()
    {
        if (!paused) return;
        paused = false;
        Time.timeScale = 1f;
        panel.SetActive(false);
        MusicPlayer.FadeTo(1f);
        SoundFX.Play(SoundFX.Sound.Click, 0f);
    }

    public void Restart() { Leave(SceneManager.GetActiveScene().name); }
    public void MainMenu() { Leave(menuSceneName); }

    void Leave(string scene)
    {
        if (leaving) return;
        leaving = true;
        SoundFX.Play(SoundFX.Sound.Click, 0f);
        Time.timeScale = 1f;
        SceneManager.LoadScene(scene);
    }

    void SetVolume(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat("volume", value);
    }
}
