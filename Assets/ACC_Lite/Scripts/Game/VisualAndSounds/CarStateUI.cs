using UnityEngine;
using TMPro;

/// <summary>Visual UI logic for speedometer, tachometer and current gear.</summary>
public class CarStateUI : MonoBehaviour
{
    [SerializeField] private int UpdateFrameCount = 3;
    [SerializeField] private TextMeshProUGUI SpeedText;
    [SerializeField] private TextMeshProUGUI CurrentGearText;
    [SerializeField] private TextMeshProUGUI ScoreText;
    [SerializeField] private GameObject RaceTimerRoot;
    [SerializeField] private TextMeshProUGUI RaceTimerText;
    [SerializeField] private Color RaceTimerNormalColor = new Color(0.95f, 0.985f, 1f, 1f);
    [SerializeField] private Color RaceTimerWarningColor = new Color(1f, 0.86f, 0.5f, 1f);
    [SerializeField] private Color RaceTimerCriticalColor = new Color(1f, 0.42f, 0.34f, 1f);
    [SerializeField, Min(1)] private int RaceTimerWarningSeconds = 10;
    [SerializeField, Min(1)] private int RaceTimerCriticalSeconds = 5;
    [SerializeField] private RectTransform TahometerArrow;
    [SerializeField] private float MinArrowAngle = 0;
    [SerializeField] private float MaxArrowAngle = -315f;

    private int currentFrame;
    private int shownTimerSeconds = -1;

    private void Update()
    {
        UpdateRaceTimer();

        CarController car = GameController.PlayerCar;
        if (car == null) return;

        if (currentFrame >= UpdateFrameCount)
        {
            if (SpeedText != null) SpeedText.text = car.SpeedInHour.ToString("000");
            if (CurrentGearText != null) CurrentGearText.text = car.CurrentGear.ToString();
            if (ScoreText != null) ScoreText.text = $"SCORE {DriftScoreManager.Score}  x{DriftScoreManager.GetMultiplier(car.DriftDuration)}";
            currentFrame = 0;
        }
        else currentFrame++;

        if (TahometerArrow != null)
        {
            float maxRpm = car.GetMaxRPM;
            float percent = maxRpm > 0f ? car.EngineRPM / maxRpm : 0f;
            float angle = (MaxArrowAngle - MinArrowAngle) * percent + MinArrowAngle;
            TahometerArrow.rotation = Quaternion.AngleAxis(angle, Vector3.forward);
        }
    }

    private void UpdateRaceTimer()
    {
        bool visible = GameController.RaceIsStarted && !GameController.RaceIsEnded;
        if (RaceTimerRoot != null && RaceTimerRoot.activeSelf != visible)
            RaceTimerRoot.SetActive(visible);

        if (!visible || RaceTimerText == null)
        {
            shownTimerSeconds = -1;
            return;
        }

        int totalSeconds = Mathf.Max(0, Mathf.CeilToInt(GameController.RaceTimeRemaining));
        if (totalSeconds == shownTimerSeconds) return;

        shownTimerSeconds = totalSeconds;
        RaceTimerText.text = $"{totalSeconds / 60}:{totalSeconds % 60:00}";
        RaceTimerText.color = totalSeconds <= RaceTimerCriticalSeconds ? RaceTimerCriticalColor
            : totalSeconds <= RaceTimerWarningSeconds ? RaceTimerWarningColor
            : RaceTimerNormalColor;
    }
}
