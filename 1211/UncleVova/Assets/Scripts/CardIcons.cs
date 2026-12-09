using UnityEngine;

// One picture per level-up card (index = (int)Upgrades.Card).
// Built by Tools > CoinDodge > Build Everything (Assets/Data/CardIcons.asset).
[CreateAssetMenu(menuName = "CoinDodge/Card Icons")]
public class CardIcons : ScriptableObject
{
    public Sprite[] icons;

    public Sprite Get(Upgrades.Card card)
    {
        int i = (int)card;
        return icons != null && i < icons.Length ? icons[i] : null;
    }
}
