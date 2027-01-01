using UnityEngine;

public enum CarTuningStat
{
    Acceleration,
    TopSpeed,
    Steering,
    Grip,
    Stability
}

/// <summary>
/// Persistent per-car tuning. Every stat can be moved both ways from its stock
/// value; the further it is moved, the more expensive the next step is.
/// </summary>
public static class CarTuningManager
{
    public const int MaxLevel = 5;
    public const int BaseStepCost = 80;

    public const float AccelerationStep = 0.08f;
    public const float TopSpeedStep = 0.05f;
    public const float SteeringStep = 0.06f;
    public const float GripStep = 0.08f;
    public const float StabilityStep = 0.20f;

    private const string KeyPrefix = "WinterDrift.Tuning.";

    public static int GetLevel(int carIndex, CarTuningStat stat)
    {
        return Mathf.Clamp(PlayerPrefs.GetInt(GetKey(carIndex, stat), 0), -MaxLevel, MaxLevel);
    }

    public static float GetMultiplier(CarTuningStat stat, int level)
    {
        level = Mathf.Clamp(level, -MaxLevel, MaxLevel);
        switch (stat)
        {
            case CarTuningStat.Acceleration: return Mathf.Max(0.1f, 1f + level * AccelerationStep);
            case CarTuningStat.TopSpeed: return Mathf.Max(0.1f, 1f + level * TopSpeedStep);
            case CarTuningStat.Steering: return Mathf.Max(0.1f, 1f + level * SteeringStep);
            case CarTuningStat.Grip: return Mathf.Max(0.1f, 1f + level * GripStep);
            case CarTuningStat.Stability: return Mathf.Max(0f, 1f + level * StabilityStep);
            default: return 1f;
        }
    }

    public static float GetStepPercent(CarTuningStat stat)
    {
        switch (stat)
        {
            case CarTuningStat.Acceleration: return AccelerationStep * 100f;
            case CarTuningStat.TopSpeed: return TopSpeedStep * 100f;
            case CarTuningStat.Steering: return SteeringStep * 100f;
            case CarTuningStat.Grip: return GripStep * 100f;
            case CarTuningStat.Stability: return StabilityStep * 100f;
            default: return 0f;
        }
    }

    /// <summary>Total price for moving a stat to the given absolute offset.</summary>
    public static int GetCostForMagnitude(int magnitude)
    {
        magnitude = Mathf.Clamp(magnitude, 0, MaxLevel);
        if (magnitude == 0) return 0;
        return Mathf.RoundToInt(BaseStepCost * Mathf.Pow(magnitude, 1.5f));
    }

    /// <summary>Price of moving one step in the given direction from the current tune.</summary>
    public static int GetAdjustCost(int carIndex, CarTuningStat stat, int delta)
    {
        int current = GetLevel(carIndex, stat);
        int next = Mathf.Clamp(current + delta, -MaxLevel, MaxLevel);
        if (next == current) return 0;
        if (next == 0) return 0;

        int nextMagnitude = Mathf.Abs(next);
        if (current == 0 || Mathf.Sign(current) != Mathf.Sign(next))
            return GetCostForMagnitude(nextMagnitude);

        int currentMagnitude = Mathf.Abs(current);
        if (nextMagnitude > currentMagnitude)
            return GetCostForMagnitude(nextMagnitude) - GetCostForMagnitude(currentMagnitude);

        return 0;
    }

    public static bool CanAdjust(int carIndex, CarTuningStat stat, int delta)
    {
        int current = GetLevel(carIndex, stat);
        int next = Mathf.Clamp(current + delta, -MaxLevel, MaxLevel);
        return next != current;
    }

    public static bool TryAdjust(int carIndex, CarTuningStat stat, int delta)
    {
        if (carIndex < 0 || !CanAdjust(carIndex, stat, delta)) return false;

        int cost = GetAdjustCost(carIndex, stat, delta);
        if (cost > 0 && !DriftScoreManager.TrySpendPoints(cost)) return false;

        int next = Mathf.Clamp(GetLevel(carIndex, stat) + delta, -MaxLevel, MaxLevel);
        PlayerPrefs.SetInt(GetKey(carIndex, stat), next);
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
