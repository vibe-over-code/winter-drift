using UnityEngine;

/// <summary>Tracks drift duration and awards a growing multiplier for snowmen hit.</summary>
public sealed class DriftScoreManager : MonoBehaviour
{
    public static int Score { get; private set; }
    public static int CurrentMultiplier { get; private set; } = 1;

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
}
