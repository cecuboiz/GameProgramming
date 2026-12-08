using UnityEngine;

// The hero's guns: 3D model in the right hand, stance animations, and how it shoots.
// Index order matches the weapon cards in Upgrades (0 = starting pistol).
// Built by Tools > CoinDodge > Build Everything (Assets/Data/Weapons.asset).
[CreateAssetMenu(menuName = "CoinDodge/Weapon Roster")]
public class WeaponRoster : ScriptableObject
{
    [System.Serializable]
    public class Weapon
    {
        public string title = "PISTOL";
        public GameObject prefab;                       // model in the hero's hand
        public Vector3 gripPosition;
        public Quaternion gripRotation = Quaternion.identity;
        public RuntimeAnimatorController controller;    // pistol or rifle stance
        public string idleState, moveState, hitState, dieState;

        [Header("Shooting")]
        public float fireIntervalMultiplier = 1f;       // < 1 = faster
        public int bonusDamage = 0;
        public float sizeMultiplier = 1f;
        public float speedMultiplier = 1f;
        public int pellets = 1;                         // balls per shot
        public float pelletSpread = 0f;                 // degrees between pellets
        public float randomSpread = 0f;                 // degrees of random aim shake
    }

    public Weapon[] weapons;

    public Weapon Get(int index)
    {
        if (weapons == null || weapons.Length == 0) return null;
        return weapons[Mathf.Clamp(index, 0, weapons.Length - 1)];
    }
}
