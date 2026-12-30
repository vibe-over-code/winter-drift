using UnityEngine;

public enum CarTuningStat
{
    Acceleration,
    TopSpeed,
    Handling
}

/// <summary>Persistent tuning levels purchased with the same points as cars and maps.</summary>
public static class CarTuningManager
{
    // Four meaningful upgrade steps. The increments grow with the player's
    // experience: the first upgrade makes the car forgiving, later upgrades
    // provide stronger control without making the starter car overpowered.
    public const int MaxLevel = 4;
    public const float MaxBonus = 0.24f;

    private const string KeyPrefix = "WinterDrift.Tuning.";

    public static int GetLevel(int carIndex, CarTuningStat stat)
    {
        return Mathf.Clamp(PlayerPrefs.GetInt(GetKey(carIndex, stat), 0), 0, MaxLevel);
    }

    public static float GetBonus(int carIndex, CarTuningStat stat)
    {
        return GetBonusForLevel(GetLevel(carIndex, stat));
    }

    public static float GetBonusForLevel(int level)
    {
        switch (Mathf.Clamp(level, 0, MaxLevel))
        {
            case 1: return 0.05f;
            case 2: return 0.10f;
            case 3: return 0.16f;
            case 4: return MaxBonus;
            default: return 0f;
        }
    }

    public static int GetUpgradeCost(int carIndex, CarTuningStat stat)
    {
        int level = GetLevel(carIndex, stat);
        switch (level)
        {
            case 0: return 100;
            case 1: return 175;
            case 2: return 275;
            case 3: return 400;
            default: return 0;
        }
    }

    public static bool IsMaxed(int carIndex, CarTuningStat stat)
    {
        return GetLevel(carIndex, stat) >= MaxLevel;
    }

    public static bool TryUpgrade(int carIndex, CarTuningStat stat)
    {
        if (carIndex < 0 || IsMaxed(carIndex, stat)) return false;

        int cost = GetUpgradeCost(carIndex, stat);
        if (!DriftScoreManager.TrySpendPoints(cost)) return false;

        PlayerPrefs.SetInt(GetKey(carIndex, stat), GetLevel(carIndex, stat) + 1);
        PlayerPrefs.Save();
        return true;
    }

    public static void Reset(int carIndex)
    {
        foreach (CarTuningStat stat in System.Enum.GetValues(typeof(CarTuningStat)))
            PlayerPrefs.DeleteKey(GetKey(carIndex, stat));

        PlayerPrefs.Save();
    }

    private static string GetKey(int carIndex, CarTuningStat stat)
    {
        return $"{KeyPrefix}{carIndex}.{stat}";
    }
}
