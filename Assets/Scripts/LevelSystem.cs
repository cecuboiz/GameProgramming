using UnityEngine;
using UnityEngine.UI;

// XP and level ups. Every collected coin is 1 XP. On a level up the game pauses
// and shows 3 random upgrade cards; click one (or press 1 / 2 / 3) to continue.
public class LevelSystem : MonoBehaviour
{
    public static LevelSystem Instance { get; private set; }
    public static bool IsChoosing { get { return Instance != null && Instance.choosing; } }

    [Header("XP curve")]
    public int firstLevelCoins = 5;       // coins needed for level 2
    public int extraCoinsPerLevel = 3;    // each next level needs this many more

    [Header("HUD")]
    public Text levelText;
    public RectTransform xpFill;          // its anchorMax.x is the bar fill (0..1)

    [Header("Level-up panel")]
    public GameObject panel;
    public Button[] cardButtons;
    public Text[] cardTitles;
    public Text[] cardDescriptions;
    public Text[] cardLevels;

    public int Level { get; private set; } = 1;

    int levelStartXp;
    int nextLevelXp;
    int pending;                          // level ups waiting to be shown
    bool choosing;
    readonly Upgrades.Info[] offered = new Upgrades.Info[3];

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        Upgrades.Reset();
        nextLevelXp = firstLevelCoins;
        if (panel != null) panel.SetActive(false);
    }

    void Update()
    {
        int xp = ScoreManager.Score;
        while (xp >= nextLevelXp)
        {
            Level++;
            pending++;
            levelStartXp = nextLevelXp;
            nextLevelXp += firstLevelCoins + extraCoinsPerLevel * (Level - 1);
        }

        PlayerController player = PlayerController.Instance;
        bool alive = player != null && !player.IsDead;
        if (!choosing && pending > 0 && alive) Open();

        if (choosing)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) Choose(0);
            if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) Choose(1);
            if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) Choose(2);
        }

        if (levelText != null) levelText.text = "LV " + Level;
        if (xpFill != null)
        {
            float fill = Mathf.Clamp01((xp - levelStartXp) / (float)(nextLevelXp - levelStartXp));
            xpFill.anchorMax = new Vector2(fill, 1f);
        }
    }

    void Open()
    {
        // Pick up to 3 different cards that are not maxed yet.
        var pool = new System.Collections.Generic.List<Upgrades.Info>();
        foreach (Upgrades.Info info in Upgrades.All)
            if (!Upgrades.IsMaxed(info)) pool.Add(info);

        pending--;
        if (pool.Count == 0) return;   // everything maxed: nothing to choose

        for (int i = 0; i < offered.Length; i++)
        {
            if (pool.Count == 0) { offered[i] = null; continue; }
            int pick = Random.Range(0, pool.Count);
            offered[i] = pool[pick];
            pool.RemoveAt(pick);
        }

        for (int i = 0; i < cardButtons.Length; i++)
        {
            Upgrades.Info info = offered[i];
            cardButtons[i].gameObject.SetActive(info != null);
            if (info == null) continue;
            int level = Upgrades.Level(info.card);
            cardTitles[i].text = info.title;
            cardDescriptions[i].text = info.description;
            cardLevels[i].text = level == 0 ? "NEW!" : "Lv " + level + "  →  " + (level + 1);
        }

        choosing = true;
        Time.timeScale = 0f;
        panel.SetActive(true);
        SoundFX.Play(SoundFX.Sound.LevelUp, 0f);
        Debug.Log("LEVEL UP! Level " + Level);
    }

    public void Choose(int index)
    {
        if (!choosing || index < 0 || index >= offered.Length || offered[index] == null) return;

        Upgrades.Apply(offered[index]);
        SoundFX.Play(SoundFX.Sound.Click, 0f);
        PlayerController player = PlayerController.Instance;
        if (player != null)
            DamageNumbers.Show(player.transform.position + Vector3.up * 2f, offered[index].title, new Color(0.5f, 1f, 0.6f), 1.1f);

        choosing = false;
        panel.SetActive(false);
        Time.timeScale = 1f;
    }
}
