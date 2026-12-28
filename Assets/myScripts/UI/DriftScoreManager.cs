using UnityEngine;

/// <summary>Tracks drift duration and awards a growing multiplier for snowmen hit.</summary>
public sealed class DriftScoreManager : MonoBehaviour
{
    private const string TotalScoreKey = "WinterDrift.TotalScore";
    private const string CarUnlockedPrefix = "WinterDrift.CarUnlocked.";
    private const string MapUnlockedPrefix = "WinterDrift.MapUnlocked.";

    public static int Score { get; private set; }
    public static int CurrentMultiplier { get; private set; } = 1;
    public static int TotalScore => PlayerPrefs.GetInt(TotalScoreKey, 0);

    /// <summary>Test-only reset for the persistent points balance.</summary>
    public static void ResetPersistentPoints(int defaultPoints = 1000)
    {
        PlayerPrefs.SetInt(TotalScoreKey, Mathf.Max(0, defaultPoints));
        PlayerPrefs.SetInt("WinterDrift.LastRaceScore", 0);
        PlayerPrefs.Save();
        Score = 0;
        CurrentMultiplier = 1;
    }

    public static void ResetCarUnlock(int index)
    {
        if (index > 0) PlayerPrefs.DeleteKey(CarUnlockedPrefix + index);
    }

    public static void ResetMapUnlock(MapDefinition map)
    {
        if (map == null || map.unlockedByDefault) return;
        PlayerPrefs.DeleteKey(MapUnlockedPrefix + GetMapKey(map));
    }

    public static bool IsCarUnlocked(int index) => index <= 0 || PlayerPrefs.GetInt(CarUnlockedPrefix + index, 0) == 1;

    public static bool PurchaseCar(int index, int cost)
    {
        if (IsCarUnlocked(index)) return true;
        if (!TrySpendPoints(cost)) return false;
        PlayerPrefs.SetInt(CarUnlockedPrefix + index, 1);
        PlayerPrefs.Save();
        return true;
    }

    public static bool IsMapUnlocked(MapDefinition map)
    {
        if (map == null || map.unlockedByDefault) return true;
        return PlayerPrefs.GetInt(MapUnlockedPrefix + GetMapKey(map), 0) == 1;
    }

    public static bool PurchaseMap(MapDefinition map)
    {
        if (map == null || IsMapUnlocked(map)) return true;
        if (!TrySpendPoints(map.unlockCost)) return false;
        PlayerPrefs.SetInt(MapUnlockedPrefix + GetMapKey(map), 1);
        PlayerPrefs.Save();
        return true;
    }

    public static int AddPoints(int amount)
    {
        int total = Mathf.Max(0, TotalScore + Mathf.Max(0, amount));
        PlayerPrefs.SetInt(TotalScoreKey, total);
        PlayerPrefs.Save();
        return total;
    }

    public static bool TrySpendPoints(int amount)
    {
        amount = Mathf.Max(0, amount);
        if (TotalScore < amount) return false;
        PlayerPrefs.SetInt(TotalScoreKey, TotalScore - amount);
        PlayerPrefs.Save();
        return true;
    }

    private static string GetMapKey(MapDefinition map) =>
        string.IsNullOrWhiteSpace(map.sceneName) ? map.name : map.sceneName;

    public static int GetMultiplier(float driftDuration) => Mathf.Min(3, 1 + Mathf.FloorToInt(driftDuration));

    public static void EndDrift() => CurrentMultiplier = 1;

    public static void RegisterSnowmanHit(CarController car)
    {
        if (car == null) return;
        int multiplier = GetMultiplier(car.DriftDuration);
        Score += 100 * multiplier;
        CurrentMultiplier = multiplier;
    }

    public static void ResetScore()
    {
        Score = 0;
        CurrentMultiplier = 1;
    }

    /// <summary>Добавляет очки завершённого заезда к общему результату и сохраняет их.</summary>
    public static int SaveCompletedRace()
    {
        int total = TotalScore + Mathf.Max(0, Score);
        PlayerPrefs.SetInt(TotalScoreKey, total);
        PlayerPrefs.SetInt("WinterDrift.LastRaceScore", Mathf.Max(0, Score));
        PlayerPrefs.Save();
        return total;
    }
}
