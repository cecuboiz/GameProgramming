using UnityEngine;

// Level-up cards and their current levels for this run.
// Gameplay scripts read the derived values (fire rate, damage, ...) from here.
public static class Upgrades
{
    public enum Card { RapidFire, MultiShot, HeavyBall, BigBall, Bouncy, SwiftFeet, FastBall, ExtraHeart,
                       FireBall, IceBall, LightningBall, PoisonBall }

    public class Info
    {
        public Card card;
        public string title;
        public string description;
        public int maxLevel;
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
    };

    static int[] levels = new int[All.Length];

    public static void Reset()
    {
        levels = new int[All.Length];
    }

    public static int Level(Card card) { return levels[(int)card]; }
    public static bool IsMaxed(Info info) { return Level(info.card) >= info.maxLevel; }

    public static void Apply(Info info)
    {
        levels[(int)info.card]++;
        if (info.card == Card.ExtraHeart && PlayerController.Instance != null)
            PlayerController.Instance.AddHeart();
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
