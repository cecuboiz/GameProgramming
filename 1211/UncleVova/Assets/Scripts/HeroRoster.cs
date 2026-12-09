using UnityEngine;

// List of playable heroes + which one the player picked (saved in PlayerPrefs).
// Used by the main menu (character select) and by the game (player model).
[CreateAssetMenu(fileName = "HeroRoster", menuName = "CoinDodge/Hero Roster")]
public class HeroRoster : ScriptableObject
{
    [System.Serializable]
    public class Hero
    {
        public string displayName = "Hero";
        public GameObject prefab;
        public float gameScale = 1f;      // size in the game
        public float menuScale = 2.4f;    // size on the main menu
        [Header("Animator state names")]
        public string idleState;
        public string moveState;
        public string hitState;
        public string dieState;
        public string victoryState;
    }

    public Hero[] heroes;

    const string SelectedKey = "selectedHero";

    public static int SelectedIndex
    {
        get { return PlayerPrefs.GetInt(SelectedKey, 0); }
        set { PlayerPrefs.SetInt(SelectedKey, value); PlayerPrefs.Save(); }
    }

    public Hero Selected
    {
        get { return heroes[Mathf.Clamp(SelectedIndex, 0, heroes.Length - 1)]; }
    }
}
