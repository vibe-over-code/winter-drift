using UnityEngine;

/// <summary>Reads mobile UI controls and forwards them to the car.</summary>
[RequireComponent(typeof(CarController))]
public class UserControl : MonoBehaviour
{
    private CarController controlledCar;
    private MobileControlUI mobileControls;

    public float Horizontal { get; private set; }
    public float Vertical { get; private set; }
    public bool Brake { get; private set; }

    private void Awake()
    {
        controlledCar = GetComponent<CarController>();
        mobileControls = FindObjectOfType<MobileControlUI>();
    }

    private void Update()
    {
        if (mobileControls == null)
        {
            Horizontal = 0f;
            Vertical = 0f;
            Brake = false;
        }
        else
        {
            Horizontal = mobileControls.GetHorizontalAxis;
            Vertical = mobileControls.GetVerticalAxis;
            Brake = mobileControls.HandBrakePressed;
        }

        controlledCar.UpdateControls(Horizontal, Vertical, Brake);
    }
}
