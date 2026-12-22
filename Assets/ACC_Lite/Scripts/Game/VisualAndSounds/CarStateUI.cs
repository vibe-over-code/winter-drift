using UnityEngine;
using TMPro;

/// <summary>Visual UI logic for speedometer, tachometer and current gear.</summary>
public class CarStateUI : MonoBehaviour
{
    [SerializeField] private int UpdateFrameCount = 3;
    [SerializeField] private TextMeshProUGUI SpeedText;
    [SerializeField] private TextMeshProUGUI CurrentGearText;
    [SerializeField] private TextMeshProUGUI ScoreText;
    [SerializeField] private RectTransform TahometerArrow;
    [SerializeField] private float MinArrowAngle = 0;
    [SerializeField] private float MaxArrowAngle = -315f;

    private int currentFrame;

    private void Update()
    {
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
}
