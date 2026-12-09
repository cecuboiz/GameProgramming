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
    public Text ballsText;                // which ball types we shoot, e.g. "BALLS: FIRE ICE"
    public CardIcons icons;               // pictures for the cards (#25)
    public Image[] ownedIcons;            // bottom left: gun + owned ball types

    [Header("Level-up panel")]
    public GameObject panel;
    public Button[] cardButtons;
    public Text[] cardTitles;
    public Text[] cardDescriptions;
    public Text[] cardLevels;
    public Image[] cardIcons;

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
        if (!choosing && pending > 0 && alive && !PauseMenu.IsPaused) Open();

        if (choosing)
        {
            int key = GameInput.CardPressed;           // 1 / 2 / 3 keys
            if (key >= 0) Choose(key);
            else GameInput.KeepSelection(panel);       // gamepad: D-pad + A on the cards
        }

        if (levelText != null) levelText.text = "LV " + Level;
        if (ballsText != null) ballsText.text = BallsLabel();
        UpdateOwnedIcons();
        if (xpFill != null)
        {
            float fill = Mathf.Clamp01((xp - levelStartXp) / (float)(nextLevelXp - levelStartXp));
            xpFill.anchorMax = new Vector2(fill, 1f);
        }
    }

    void Open()
    {
        // Pick up to 3 different cards that are not maxed yet.
        // Until the hero has a ball type, only ball type cards are offered.
        bool ballCardsOnly = BallElements.Owned().Count == 0;
        var pool = new System.Collections.Generic.List<Upgrades.Info>();
        foreach (Upgrades.Info info in Upgrades.All)
        {
            if (info.IsWeapon) continue;   // guns are found hidden in the city (#30)
            if (!Upgrades.IsMaxed(info) && (!ballCardsOnly || BallElements.IsBallCard(info.card))) pool.Add(info);
        }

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
            if (cardIcons != null && i < cardIcons.Length && cardIcons[i] != null)
            {
                Sprite sprite = icons != null ? icons.Get(info.card) : null;
                cardIcons[i].sprite = sprite;
                cardIcons[i].enabled = sprite != null;
            }
            cardLevels[i].text = info.IsWeapon ? "NEW WEAPON"
                               : level == 0 ? "NEW!" : "Lv " + level + "  →  " + (level + 1);
        }

        choosing = true;
        Time.timeScale = 0f;
        panel.SetActive(true);
        SoundFX.Play(SoundFX.Sound.LevelUp, 0f);
        GameInput.Rumble(0.15f, 0.35f, 0.15f);
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);   // gamepad starts on the first card
        Debug.Log("LEVEL UP! Level " + Level);
    }

    // Gun picture first, then one picture per owned ball type.
    void UpdateOwnedIcons()
    {
        if (ownedIcons == null || ownedIcons.Length == 0 || icons == null) return;
        var cards = new System.Collections.Generic.List<Upgrades.Card>();
        cards.Add(Upgrades.Card.WeaponPistol + Upgrades.WeaponIndex);
        foreach (BallElement e in BallElements.Owned()) cards.Add(BallElements.CardFor(e));

        for (int i = 0; i < ownedIcons.Length; i++)
        {
            Image slot = ownedIcons[i];
            if (slot == null) continue;
            Sprite sprite = i < cards.Count ? icons.Get(cards[i]) : null;
            if (slot.sprite != sprite) slot.sprite = sprite;
            slot.enabled = sprite != null;
        }
    }

    string BallsLabel()
    {
        var owned = BallElements.Owned();
        if (owned.Count == 0) owned.Add(BallElement.Normal);
        var sb = new System.Text.StringBuilder("BALLS: ");
        foreach (BallElement e in owned)
        {
            Color c = BallElements.BallColor(e, new Color(1f, 0.85f, 0.1f));
            sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(c)).Append('>').Append(BallElements.Name(e)).Append("</color>  ");
        }
        return sb.ToString();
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
