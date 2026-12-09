using System;
using UnityEngine;

// Central score system: keeps score and coin count, and tells listeners
// (later: HUD, sound, high score) whenever the score changes.
public static class ScoreManager
{
    public static int Score { get; private set; }
    public static int CoinsCollected { get; private set; }
    public static int TotalCoins { get; private set; }
    public static int Kills { get; private set; }      // monsters defeated this round

    public static event Action<int> OnScoreChanged;
    public static event Action OnAllCoinsCollected;

    // Static values survive between Play sessions when domain reload is off,
    // so clear them every time Play starts.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Score = 0;
        CoinsCollected = 0;
        TotalCoins = 0;
        Kills = 0;
        OnScoreChanged = null;
        OnAllCoinsCollected = null;
    }

    public static void StartRound(int totalCoins)
    {
        Score = 0;
        CoinsCollected = 0;
        TotalCoins = totalCoins;
        Kills = 0;
        OnScoreChanged?.Invoke(Score);
    }

    public static void AddKill()
    {
        Kills++;
    }

    public static void AddCoin(int value)
    {
        Score += value;
        CoinsCollected++;
        Debug.Log(TotalCoins > 0
            ? $"+{value}  Score: {Score}  (Coins {CoinsCollected}/{TotalCoins})"
            : $"+{value}  Score: {Score}");
        OnScoreChanged?.Invoke(Score);

        // Only for stages with a fixed number of coins (0 = endless).
        if (TotalCoins > 0 && CoinsCollected >= TotalCoins)
        {
            Debug.Log($"All coins collected! Final score: {Score}");
            OnAllCoinsCollected?.Invoke();
        }
    }

    public static void ResetScore()
    {
        Debug.Log($"Score reset (was {Score})");
        Score = 0;
        OnScoreChanged?.Invoke(Score);
    }
}
