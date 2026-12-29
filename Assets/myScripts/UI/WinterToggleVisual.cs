using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Animates a custom switch (sliding knob, tinted track/fill/border) to reflect a Unity Toggle.
/// </summary>
[DisallowMultipleComponent]
public sealed class WinterToggleVisual : MonoBehaviour
{
    [SerializeField] private Toggle toggle;
    [SerializeField] private RectTransform knob;
    [SerializeField] private Image track;
    [SerializeField] private Image fill;
    [SerializeField] private Image border;

    [SerializeField] private Color trackOnColor = new Color(0.1f, 0.27f, 0.43f, 0.95f);
    [SerializeField] private Color trackOffColor = new Color(0.06f, 0.14f, 0.24f, 0.92f);
    [SerializeField] private Color fillOnColor = new Color(0.33f, 0.84f, 1f, 0.95f);
    [SerializeField] private Color fillOffColor = new Color(0.33f, 0.84f, 1f, 0f);
    [SerializeField] private Color borderOnColor = new Color(0.62f, 0.94f, 1f, 0.85f);
    [SerializeField] private Color borderOffColor = new Color(0.45f, 0.7f, 0.9f, 0.3f);

    [SerializeField] private float knobOnX = 18f;
    [SerializeField] private float knobOffX = -18f;
    [SerializeField] private float animationSpeed = 16f;

    private float value;
    private float target;
    private bool subscribed;

    private void OnEnable()
    {
        Subscribe();
        target = toggle != null && toggle.isOn ? 1f : 0f;
        value = target;
        ApplyVisual();
    }

    private void Start()
    {
        Subscribe();
        target = toggle != null && toggle.isOn ? 1f : 0f;
        value = target;
        ApplyVisual();
    }

    private void OnDisable()
    {
        if (toggle != null && subscribed)
        {
            toggle.onValueChanged.RemoveListener(OnToggleChanged);
            subscribed = false;
        }
    }

    private void Subscribe()
    {
        if (toggle == null || subscribed) return;
        toggle.onValueChanged.AddListener(OnToggleChanged);
        subscribed = true;
    }

    private void OnToggleChanged(bool isOn)
    {
        target = isOn ? 1f : 0f;
    }

    private void Update()
    {
        if (Mathf.Approximately(value, target)) return;

        value = Mathf.MoveTowards(value, target, Time.unscaledDeltaTime * animationSpeed);
        ApplyVisual();
    }

    private void ApplyVisual()
    {
        float eased = Mathf.SmoothStep(0f, 1f, value);

        if (knob != null)
        {
            Vector2 position = knob.anchoredPosition;
            position.x = Mathf.Lerp(knobOffX, knobOnX, eased);
            knob.anchoredPosition = position;

            float bump = 1f + 0.1f * Mathf.Sin(Mathf.Clamp01(value) * Mathf.PI);
            knob.localScale = new Vector3(bump, bump, 1f);
        }

        if (track != null) track.color = Color.Lerp(trackOffColor, trackOnColor, eased);
        if (fill != null) fill.color = Color.Lerp(fillOffColor, fillOnColor, eased);
        if (border != null) border.color = Color.Lerp(borderOffColor, borderOnColor, eased);
    }
}
