using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Start menu: NEW GAME / UNLOCK FULL GAME / SETTINGS / CREDITS.
// Each button opens its own panel; Esc or Back returns to the main buttons.
public class MainMenu : MonoBehaviour
{
    public string gameSceneName = "SampleScene";

    [Header("Panels")]
    public GameObject mainPanel;
    public GameObject unlockPanel;
    public GameObject settingsPanel;
    public GameObject creditsPanel;

    [Header("Settings")]
    public Slider volumeSlider;
    public Toggle fullscreenToggle;

    [Header("Showcase model (big turtle)")]
    public Transform showcaseModel;
    public float swayAngle = 15f;
    public float swaySpeed = 0.8f;
    public string startGameState = "Victory";
    public float startGameDelay = 1.2f;

    const string VolumeKey = "volume";
    const string FullscreenKey = "fullscreen";

    Quaternion baseRotation;
    bool starting;

    void Start()
    {
        float volume = PlayerPrefs.GetFloat(VolumeKey, 1f);
        bool fullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
        AudioListener.volume = volume;
        if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(volume);
        if (fullscreenToggle != null) fullscreenToggle.SetIsOnWithoutNotify(fullscreen);

        if (showcaseModel != null) baseRotation = showcaseModel.rotation;
        ShowMain();
    }

    void Update()
    {
        if (showcaseModel != null)
        {
            float angle = Mathf.Sin(Time.time * swaySpeed) * swayAngle;
            showcaseModel.rotation = baseRotation * Quaternion.Euler(0, angle, 0);
        }

        if (Input.GetKeyDown(KeyCode.Escape) && !mainPanel.activeSelf)
            ShowMain();
    }

    // ----- Buttons -----

    public void NewGame()
    {
        if (starting) return;
        starting = true;
        StartCoroutine(StartGameRoutine());
    }

    IEnumerator StartGameRoutine()
    {
        // The turtle cheers, then the game starts.
        Animator animator = showcaseModel != null ? showcaseModel.GetComponentInChildren<Animator>() : null;
        if (animator != null)
        {
            animator.CrossFadeInFixedTime(startGameState, 0.1f);
            yield return new WaitForSeconds(startGameDelay);
        }
        SceneManager.LoadScene(gameSceneName);
    }

    public void OpenUnlock() { ShowOnly(unlockPanel); }
    public void OpenSettings() { ShowOnly(settingsPanel); }
    public void OpenCredits() { ShowOnly(creditsPanel); }
    public void ShowMain() { ShowOnly(mainPanel); }

    void ShowOnly(GameObject panel)
    {
        mainPanel.SetActive(panel == mainPanel);
        unlockPanel.SetActive(panel == unlockPanel);
        settingsPanel.SetActive(panel == settingsPanel);
        creditsPanel.SetActive(panel == creditsPanel);
    }

    // ----- Settings -----

    public void SetVolume(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat(VolumeKey, value);
    }

    public void SetFullscreen(bool on)
    {
        Screen.fullScreen = on;
        PlayerPrefs.SetInt(FullscreenKey, on ? 1 : 0);
    }
}
