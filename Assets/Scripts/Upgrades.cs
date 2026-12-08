using UnityEngine;

// Level-up cards and their current levels for this run.
// Gameplay scripts read the derived values (fire rate, damage, ...) from here.
public static class Upgrades
{
    public enum Card { RapidFire, MultiShot, HeavyBall, BigBall, Bouncy, SwiftFeet, FastBall, ExtraHeart,
                       FireBall, IceBall, LightningBall, PoisonBall,
                       WeaponPistol, WeaponRifle, WeaponCannon, WeaponScatter }

    public class Info
    {
        public Card card;
        public string title;
        public string description;
        public int maxLevel;
        public int weapon = -1;   // >= 0: a weapon card (switches to WeaponRoster.weapons[weapon])
        public bool IsWeapon { get { return weapon >= 0; } }
    }

    public static readonly Info[] All =
    {
        new Info { card = Card.RapidFire,  title = "RAPID FIRE",  description = "Shoot 25% faster",                     maxLevel = 5 },
        new Info { card = Card.MultiShot,  title = "MULTI SHOT",  description = "+1 ball every shot",                   maxLevel = 4 },
        new Info { card = Card.HeavyBall,  title = "HEAVY BALL",  description = "Balls deal +1 damage",                 maxLevel = 4 },
        new Info { card = Card.BigBall,    title = "BIG BALL",    description = "Balls are 30% bigger",                 maxLevel = 3 },
        new Info { card = Card.Bouncy,     title = "BOUNCY",      description = "Balls bounce 2 more times",            maxLevel = 3 },
        new Info { card = Card.SwiftFeet,  title = "SWIFT FEET",  description = "Move 15% faster",                      maxLevel = 3 },
        new Info { card = Card.FastBall,   title = "FAST BALL",   description = "Balls fly 20% faster",                 maxLevel = 3 },
        new Info { card = Card.ExtraHeart, title = "EXTRA HEART", description = "+1 max heart\nand heal 1 heart",       maxLevel = 3 },

        // Ball types (#20): owned types take turns, shot by shot.
        new Info { card = Card.FireBall,      title = "FIRE BALL",      description = "Explodes on hit and\nburns monsters nearby", maxLevel = 3 },
        new Info { card = Card.IceBall,       title = "ICE BALL",       description = "Freezes monsters:\nthey walk slower",        maxLevel = 3 },
        new Info { card = Card.LightningBall, title = "LIGHTNING BALL", description = "Lightning jumps to\n+1 more monster",         maxLevel = 3 },
        new Info { card = Card.PoisonBall,    title = "POISON BALL",    description = "Poison deals damage\nover time",            maxLevel = 3 },

        // Weapons (#24): one gun at a time. Since #30 they are hidden in the city instead of
        // being level-up cards; the entries stay for their names and pictures.
        new Info { card = Card.WeaponPistol,  title = "PISTOL",      description = "Balanced gun\n(the starting weapon)", maxLevel = 1, weapon = 0 },
        new Info { card = Card.WeaponRifle,   title = "RIFLE",       description = "Shoots 2x faster,\nsmaller balls",     maxLevel = 1, weapon = 1 },
        new Info { card = Card.WeaponCannon,  title = "HAND CANNON", description = "Slow, huge balls\n+2 damage",          maxLevel = 1, weapon = 2 },
        new Info { card = Card.WeaponScatter, title = "SCATTER GUN", description = "5 balls at once\nin a wide fan",       maxLevel = 1, weapon = 3 },
    };

    static int[] levels = new int[All.Length];

    // The gun in the hero's hand (index into WeaponRoster.weapons).
    public static int WeaponIndex { get; private set; }

    // Guns are found hidden in the city (#30), not picked from cards. The pistol you have from the start.
    public const int WeaponSlots = 4;
    static bool[] ownedWeapons = { true, false, false, false };

    public static void Reset()
    {
        levels = new int[All.Length];
        WeaponIndex = 0;
        ownedWeapons = new[] { true, false, false, false };
    }

    public static bool OwnsWeapon(int index) { return index >= 0 && index < WeaponSlots && ownedWeapons[index]; }

    public static int OwnedWeaponCount
    {
        get { int n = 0; foreach (bool owned in ownedWeapons) if (owned) n++; return n; }
    }

    public static string WeaponTitle(int index)
    {
        foreach (Info info in All) if (info.weapon == index) return info.title;
        return "GUN";
    }

    // Picked up a hidden gun: it's yours and goes straight into your hand.
    public static void FindWeapon(int index)
    {
        if (index < 0 || index >= WeaponSlots) return;
        ownedWeapons[index] = true;
        Equip(index);
    }

    // Q / gamepad X: the next gun you own.
    public static bool CycleWeapon()
    {
        for (int step = 1; step < WeaponSlots; step++)
        {
            int next = (WeaponIndex + step) % WeaponSlots;
            if (!ownedWeapons[next]) continue;
            Equip(next);
            return true;
        }
        return false;
    }

    static void Equip(int index)
    {
        WeaponIndex = index;
        if (BallShooter.Instance != null) BallShooter.Instance.EquipCurrentWeapon();
    }

    public static int Level(Card card) { return levels[(int)card]; }

    // Weapon cards are "maxed" while you hold that gun (so it isn't offered).
    public static bool IsMaxed(Info info)
    {
        if (info.IsWeapon) return WeaponIndex == info.weapon;
        return Level(info.card) >= info.maxLevel;
    }

    public static Info InfoFor(Card card)
    {
        foreach (Info info in All) if (info.card == card) return info;
        return null;
    }

    public static void Apply(Info info)
    {
        levels[(int)info.card]++;
        if (info.card == Card.ExtraHeart && PlayerController.Instance != null)
            PlayerController.Instance.AddHeart();
        if (info.IsWeapon) FindWeapon(info.weapon);
        Debug.Log($"Upgrade: {info.title} -> Lv {Level(info.card)}");
    }

    // ----- Values used by the gameplay scripts -----

    public static float FireIntervalMultiplier { get { return Mathf.Pow(0.8f, Level(Card.RapidFire)); } }
    public static int ExtraBalls { get { return Level(Card.MultiShot); } }
    public static int BonusDamage { get { return Level(Card.HeavyBall); } }
    public static float BallSizeMultiplier { get { return 1f + 0.3f * Level(Card.BigBall); } }
    public static int BonusBounces { get { return 2 * Level(Card.Bouncy); } }
    public static float MoveSpeedMultiplier { get { return 1f + 0.15f * Level(Card.SwiftFeet); } }
    public static float BallSpeedMultiplier { get { return 1f + 0.2f * Level(Card.FastBall); } }
}
