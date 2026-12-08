using System.Collections.Generic;
using UnityEngine;

public enum BallElement { Normal, Fire, Ice, Lightning, Poison }

// What each ball type does when it hits a monster. Ball types are unlocked
// with level-up cards; a higher card level makes the effect stronger.
public static class BallElements
{
    public static Color BallColor(BallElement element, Color normal)
    {
        switch (element)
        {
            case BallElement.Fire: return new Color(1f, 0.28f, 0.04f);
            case BallElement.Ice: return new Color(0.25f, 0.7f, 1f);
            case BallElement.Lightning: return new Color(0.7f, 0.4f, 1f);
            case BallElement.Poison: return new Color(0.35f, 1f, 0.12f);
            default: return normal;
        }
    }

    public static string Name(BallElement element)
    {
        switch (element)
        {
            case BallElement.Fire: return "FIRE";
            case BallElement.Ice: return "ICE";
            case BallElement.Lightning: return "LIGHTNING";
            case BallElement.Poison: return "POISON";
            default: return "NORMAL";
        }
    }

    public static Upgrades.Card CardFor(BallElement element)
    {
        switch (element)
        {
            case BallElement.Fire: return Upgrades.Card.FireBall;
            case BallElement.Ice: return Upgrades.Card.IceBall;
            case BallElement.Lightning: return Upgrades.Card.LightningBall;
            default: return Upgrades.Card.PoisonBall;
        }
    }

    public static bool IsBallCard(Upgrades.Card card)
    {
        return card == Upgrades.Card.FireBall || card == Upgrades.Card.IceBall
            || card == Upgrades.Card.LightningBall || card == Upgrades.Card.PoisonBall;
    }

    public static readonly Color PoisonTint = new Color(0.55f, 1f, 0.45f);
    public static readonly Color IceTint = new Color(0.5f, 0.8f, 1f);

    // Every ball type the hero owns (from the cards). Empty = only normal balls.
    public static List<BallElement> Owned()
    {
        var list = new List<BallElement>();
        if (Upgrades.Level(Upgrades.Card.FireBall) > 0) list.Add(BallElement.Fire);
        if (Upgrades.Level(Upgrades.Card.IceBall) > 0) list.Add(BallElement.Ice);
        if (Upgrades.Level(Upgrades.Card.LightningBall) > 0) list.Add(BallElement.Lightning);
        if (Upgrades.Level(Upgrades.Card.PoisonBall) > 0) list.Add(BallElement.Poison);
        return list;
    }

    public static void OnHit(BallElement element, Monster target, Vector3 contact)
    {
        switch (element)
        {
            case BallElement.Fire: Explode(target, contact, Upgrades.Level(Upgrades.Card.FireBall)); break;
            case BallElement.Ice: Freeze(target, contact, Upgrades.Level(Upgrades.Card.IceBall)); break;
            case BallElement.Lightning: Chain(target, Upgrades.Level(Upgrades.Card.LightningBall)); break;
            case BallElement.Poison: Poison(target, contact, Upgrades.Level(Upgrades.Card.PoisonBall)); break;
        }
    }

    // Fire: an explosion that also hurts every monster around the one that was hit.
    static void Explode(Monster target, Vector3 contact, int level)
    {
        float radius = 1.5f + 0.5f * (level - 1);
        Effects.Spawn(Effects.Instance != null ? Effects.Instance.fireBurst : null, contact);
        SoundFX.Play(SoundFX.Sound.Fire);
        Stage.Shake(0.08f);
        foreach (Monster m in MonstersAround(contact, radius))
            if (m != target)
                m.TakeHit(1, (m.transform.position - contact).normalized * 0.5f, new Color(1f, 0.55f, 0.2f), true);
    }

    // Ice: the monster walks slower for a while (and turns light blue).
    static void Freeze(Monster target, Vector3 contact, int level)
    {
        Effects.Spawn(Effects.Instance != null ? Effects.Instance.iceBurst : null, contact);
        SoundFX.Play(SoundFX.Sound.Ice);
        target.ApplySlow(0.5f - 0.1f * (level - 1), 2f + 0.5f * (level - 1));
    }

    // Lightning: jumps from the hit monster to the nearest others (1 more per level).
    static void Chain(Monster target, int level)
    {
        var done = new HashSet<Monster> { target };
        Vector3 from = target.transform.position + Vector3.up * 0.5f;
        bool zapped = false;
        for (int jump = 0; jump < level; jump++)
        {
            Monster next = null;
            float best = float.MaxValue;
            foreach (Monster m in MonstersAround(from, 5f))
            {
                if (done.Contains(m)) continue;
                float d = (m.transform.position - from).sqrMagnitude;
                if (d < best) { best = d; next = m; }
            }
            if (next == null) break;

            Vector3 to = next.transform.position + Vector3.up * 0.5f;
            Effects.Bolt(from, to);
            Effects.HitSpark(to);
            next.TakeHit(1, Vector3.zero, new Color(0.85f, 0.75f, 1f), true);
            done.Add(next);
            from = to;
            zapped = true;
        }
        if (zapped) SoundFX.Play(SoundFX.Sound.Zap);
    }

    // Poison: 1 damage every 0.8 s for a few ticks (more ticks per level).
    static void Poison(Monster target, Vector3 contact, int level)
    {
        Effects.Spawn(Effects.Instance != null ? Effects.Instance.poisonBurst : null, contact);
        SoundFX.Play(SoundFX.Sound.Poison);
        target.ApplyPoison(2 + level, 0.8f);
    }

    static List<Monster> MonstersAround(Vector3 center, float radius)
    {
        var list = new List<Monster>();
        foreach (Collider c in Physics.OverlapSphere(center, radius, ~0, QueryTriggerInteraction.Collide))
        {
            Monster m = c.GetComponent<Monster>();
            if (m != null && !m.IsDead && !list.Contains(m)) list.Add(m);
        }
        return list;
    }
}
