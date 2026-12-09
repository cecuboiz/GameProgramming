using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Start menu: hero select + NEW GAME / UNLOCK FULL GAME / SETTINGS / CREDITS.
// Hero select (#30): both heroes stand on their own stage. Click one: it grows, cheers,
// its stage lights up and it is the hero for the game; the other one steps back (smaller, darker).
// Keyboard ← → and gamepad LB / RB work too.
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
    public GameObject[] showcaseModels;     // same order as roster.heroes, all visible
    public Renderer[] heroStages;           // the round stage under each hero
    public Text[] heroNameTexts;            // the name under each hero
    public Text bestText;                   // "BEST  3:25" (from the Game Over screen)
    public float selectedScale = 1.22f;     // x the hero's menu size
    public float otherScale = 0.85f;
    public float hoverBoost = 1.06f;        // mouse over the other hero
    public float swayAngle = 12f;
    public float swaySpeed = 0.8f;
    public float startGameDelay = 1.5f;
    public Color stageOn = new Color(1f, 0.72f, 0.2f);
    public Color stageOff = new Color(0.16f, 0.26f, 0.24f);
    public Color dimmed = new Color(0.5f, 0.5f, 0.55f);

    const string VolumeKey = "volume";
    const string FullscreenKey = "fullscreen";

    Camera cam;
    Quaternion[] baseRotations;
    Renderer[][] heroRenderers;
    MaterialPropertyBlock block;
    bool starting;
    int selected;
    int hover = -1;
    Coroutine cheer;

    void Start()
    {
        float volume = PlayerPrefs.GetFloat(VolumeKey, 1f);
        bool fullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
        AudioListener.volume = volume;
        if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(volume);
        if (fullscreenToggle != null) fullscreenToggle.SetIsOnWithoutNotify(fullscreen);

        cam = Camera.main;
        block = new MaterialPropertyBlock();
        int count = showcaseModels.Length;
        baseRotations = new Quaternion[count];
        heroRenderers = new Renderer[count][];
        for (int i = 0; i < count; i++)
        {
            GameObject m = showcaseModels[i];
            Animator a = m.GetComponentInChildren<Animator>();
            if (a != null) a.applyRootMotion = false;
            heroRenderers[i] = m.GetComponentsInChildren<Renderer>();
            baseRotations[i] = m.transform.rotation;
        }

        if (bestText != null)
        {
            int best = PlayerPrefs.GetInt(GameOverScreen.BestTimeKey, 0);
            bestText.text = best > 0 ? "BEST   " + Stage.FormatTime(best) : "";
        }

        Time.timeScale = 1f;
        SelectHero(HeroRoster.SelectedIndex, false);
        ShowOnly(mainPanel); // no click sound on start
    }

    void Update()
    {
        bool choosing = mainPanel.activeSelf && !starting;
        hover = choosing ? HeroUnderMouse() : -1;

        if (choosing)
        {
            if (hover >= 0 && GameInput.ClickPressed && !PointerOverUi())
            {
                Click();
                if (hover != selected) SelectHero(hover, true);
                else Cheer();
            }
            if (GameInput.PrevHeroPressed) PreviousHero();     // ← / LB
            if (GameInput.NextHeroPressed) NextHero();         // → / RB
        }

        AnimateHeroes();

        if (GameInput.BackPressed && !mainPanel.activeSelf)   // Esc / B
            ShowMain();

        // Gamepad: keep a button selected in the open panel (D-pad + A).
        foreach (GameObject panel in new[] { mainPanel, unlockPanel, settingsPanel, creditsPanel })
            if (panel != null && panel.activeSelf) GameInput.KeepSelection(panel);
    }

    // ----- Hero select -----

    public void NextHero() { if (!starting) { Click(); SelectHero(selected + 1, true); } }
    public void PreviousHero() { if (!starting) { Click(); SelectHero(selected - 1, true); } }

    static void Click() { SoundFX.Play(SoundFX.Sound.Click, 0.02f); }

    void SelectHero(int index, bool celebrate)
    {
        int count = showcaseModels.Length;
        if (count == 0) return;
        selected = ((index % count) + count) % count;
        HeroRoster.SelectedIndex = selected;

        for (int i = 0; i < count; i++)
        {
            bool on = i == selected;
            // The chosen hero in full color, the other one a bit darker.
            block.Clear();
            if (!on)
            {
                block.SetColor("_BaseColor", dimmed);
                block.SetColor("_Color", dimmed);
            }
            foreach (Renderer r in heroRenderers[i]) if (r != null) r.SetPropertyBlock(block);

            if (heroStages != null && i < heroStages.Length && heroStages[i] != null)
            {
                block.Clear();
                block.SetColor("_BaseColor", on ? stageOn : stageOff);
                heroStages[i].SetPropertyBlock(block);
            }
            if (heroNameTexts != null && i < heroNameTexts.Length && heroNameTexts[i] != null)
            {
                heroNameTexts[i].color = on ? new Color(1f, 0.85f, 0.2f) : new Color(0.65f, 0.67f, 0.72f);
                heroNameTexts[i].fontSize = on ? 64 : 44;
            }
            PlayState(i, roster.heroes[i].idleState);
        }

        if (celebrate)
        {
            SoundFX.Play(SoundFX.Sound.LevelUp, 0f);
            Cheer();
        }
    }

    // The chosen hero cheers, then goes back to standing.
    void Cheer()
    {
        if (cheer != null) StopCoroutine(cheer);
        cheer = StartCoroutine(CheerRoutine(selected));
    }

    IEnumerator CheerRoutine(int index)
    {
        PlayState(index, roster.heroes[index].victoryState);
        yield return new WaitForSeconds(1.8f);
        if (!starting && index == selected) PlayState(index, roster.heroes[index].idleState);
        cheer = null;
    }

    void AnimateHeroes()
    {
        float smooth = 1f - Mathf.Exp(-10f * Time.deltaTime);
        for (int i = 0; i < showcaseModels.Length; i++)
        {
            Transform t = showcaseModels[i].transform;
            bool on = i == selected;
            float size = roster.heroes[i].menuScale * (on ? selectedScale : otherScale) * (i == hover && !on ? hoverBoost : 1f);
            t.localScale = Vector3.Lerp(t.localScale, Vector3.one * size, smooth);

            float sway = Mathf.Sin(Time.time * swaySpeed + i * 1.7f) * swayAngle * (on ? 1f : 0.35f);
            t.rotation = baseRotations[i] * Quaternion.Euler(0f, sway, 0f);

            // The name stands under the hero's feet.
            if (heroNameTexts != null && i < heroNameTexts.Length && heroNameTexts[i] != null && cam != null)
                heroNameTexts[i].rectTransform.position = cam.WorldToScreenPoint(t.position + Vector3.down * 0.45f);
        }
    }

    // Which hero (or its stage) is under the mouse, -1 = none.
    int HeroUnderMouse()
    {
        if (cam == null || GameInput.Current != GameInput.Device.KeyboardMouse) return -1;
        Ray ray = cam.ScreenPointToRay(GameInput.MousePosition);
        if (!Physics.Raycast(ray, out RaycastHit hit, 100f)) return -1;
        for (int i = 0; i < showcaseModels.Length; i++)
        {
            if (hit.transform.IsChildOf(showcaseModels[i].transform)) return i;
            if (heroStages != null && i < heroStages.Length && heroStages[i] != null && hit.transform == heroStages[i].transform) return i;
        }
        return -1;
    }

    static bool PointerOverUi()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    void PlayState(int index, string state)
    {
        Animator animator = showcaseModels[index].GetComponentInChildren<Animator>();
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
        if (cheer != null) StopCoroutine(cheer);
        PlayState(selected, roster.heroes[selected].victoryState);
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
