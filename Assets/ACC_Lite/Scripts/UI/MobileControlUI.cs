using UnityEngine;

/// <summary>On-screen mobile steering, throttle, reverse and handbrake.</summary>
public class MobileControlUI : MonoBehaviour
{
    [SerializeField] private CustomButton TurnLeftButton;
    [SerializeField] private CustomButton TurnRigthButton;
    [SerializeField] private CustomButton AccelerationButton;
    [SerializeField] private CustomButton DecelerationButton;
    [SerializeField] private CustomButton HandBrakeButton;

    private bool LeftPressed => TurnLeftButton != null && TurnLeftButton.ButtonIsPressed;
    private bool RightPressed => TurnRigthButton != null && TurnRigthButton.ButtonIsPressed;
    private bool AccelerationPressed => AccelerationButton != null && AccelerationButton.ButtonIsPressed;
    private bool DecelerationPressed => DecelerationButton != null && DecelerationButton.ButtonIsPressed;
    public bool HandBrakePressed => HandBrakeButton != null && HandBrakeButton.ButtonIsPressed;

    public float GetHorizontalAxis => (RightPressed ? 1f : 0f) - (LeftPressed ? 1f : 0f);
    public float GetVerticalAxis => (AccelerationPressed ? 1f : 0f) - (DecelerationPressed ? 1f : 0f);
}
