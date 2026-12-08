using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Start menu: hero select (< >) + NEW GAME / UNLOCK FULL GAME / SETTINGS / CREDITS.
// Each button opens its own panel; Esc or Back returns to the main buttons.
public class MainMenu : MonoBehaviour
{
    public string gameSceneName = "Game";

    [Header("Panels")]
    public GameObject mainPanel;
    public GameObject unlockPanel;
    public GameObject settingsPanel;
    public GameObject creditsPanel;

    [Header("Settings")]
    public Slider volumeSlider;
    public Toggle fullscreenToggle;

    [Header("Hero select")]
    public HeroRoster roster;
    public Transform showcaseRoot;          // turns slowly left and right
    public GameObject[] showcaseModels;     // same order as roster.heroes
    public Text heroNameText;
    public Text bestText;                   // "BEST  523 m" (from the Game Over screen)
    public float swayAngle = 15f;
    public float swaySpeed = 0.8f;
    public float startGameDelay = 1.5f;

    const string VolumeKey = "volume";
    const string FullscreenKey = "fullscreen";

    Quaternion baseRotation;
    bool starting;
    int selected;

    void Start()
    {
        float volume = PlayerPrefs.GetFloat(VolumeKey, 1f);
        bool fullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
        AudioListener.volume = volume;
        if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(volume);
        if (fullscreenToggle != null) fullscreenToggle.SetIsOnWithoutNotify(fullscreen);

        foreach (GameObject m in showcaseModels)
        {
            Animator a = m.GetComponentInChildren<Animator>();
            if (a != null) a.applyRootMotion = false;
        }

        if (bestText != null)
        {
            int best = PlayerPrefs.GetInt(GameOverScreen.BestTimeKey, 0);
            bestText.text = best > 0 ? "BEST   " + Stage.FormatTime(best) : "";
        }

        Time.timeScale = 1f;
        if (showcaseRoot != null) baseRotation = showcaseRoot.rotation;
        SelectHero(HeroRoster.SelectedIndex);
        ShowOnly(mainPanel); // no click sound on start
    }

    void Update()
    {
        if (showcaseRoot != null)
        {
            float angle = Mathf.Sin(Time.time * swaySpeed) * swayAngle;
            showcaseRoot.rotation = baseRotation * Quaternion.Euler(0, angle, 0);
        }

        if (GameInput.BackPressed && !mainPanel.activeSelf)   // Esc / B
            ShowMain();

        if (mainPanel.activeSelf && !starting)
        {
            if (GameInput.PrevHeroPressed) PreviousHero();     // ← / LB
            if (GameInput.NextHeroPressed) NextHero();         // → / RB
        }

        // Gamepad: keep a button selected in the open panel (D-pad + A).
        foreach (GameObject panel in new[] { mainPanel, unlockPanel, settingsPanel, creditsPanel })
            if (panel != null && panel.activeSelf) GameInput.KeepSelection(panel);
    }

    // ----- Hero select -----

    public void NextHero() { if (!starting) { Click(); SelectHero(selected + 1); } }
    public void PreviousHero() { if (!starting) { Click(); SelectHero(selected - 1); } }

    static void Click() { SoundFX.Play(SoundFX.Sound.Click, 0.02f); }

    void SelectHero(int index)
    {
        int count = showcaseModels.Length;
        if (count == 0) return;
        selected = ((index % count) + count) % count;
        HeroRoster.SelectedIndex = selected;

        for (int i = 0; i < count; i++)
            showcaseModels[i].SetActive(i == selected);

        HeroRoster.Hero hero = roster.heroes[selected];
        if (heroNameText != null) heroNameText.text = hero.displayName;
        PlayState(hero.idleState);
    }

    void PlayState(string state)
    {
        Animator animator = showcaseModels[selected].GetComponentInChildren<Animator>();
        if (animator != null && !string.IsNullOrEmpty(state))
            animator.CrossFadeInFixedTime(state, 0.15f);
    }

    // ----- Buttons -----

    public void NewGame()
    {
        if (starting) return;
        starting = true;
        Click();
        StartCoroutine(StartGameRoutine());
    }

    IEnumerator StartGameRoutine()
    {
        // The chosen hero cheers, then the game starts.
        PlayState(roster.heroes[selected].victoryState);
        MusicPlayer.FadeTo(0f);
        yield return new WaitForSeconds(startGameDelay);
        SceneManager.LoadScene(gameSceneName);
    }

    public void OpenUnlock() { Click(); ShowOnly(unlockPanel); }
    public void OpenSettings() { Click(); ShowOnly(settingsPanel); }
    public void OpenCredits() { Click(); ShowOnly(creditsPanel); }
    public void ShowMain() { Click(); ShowOnly(mainPanel); }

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
