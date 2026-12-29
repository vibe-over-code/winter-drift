using UnityEngine;

/// <summary>
/// Lightweight unscaled pop-in animation for a UI window.
/// Works every time the object is enabled (for example when a settings panel is reopened).
/// </summary>
[DisallowMultipleComponent]
public sealed class WinterPanelReveal : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform panel;
    [SerializeField, Min(0.05f)] private float fadeDuration = 0.24f;
    [SerializeField, Range(0.5f, 1f)] private float startScale = 0.93f;

    private bool animating;
    private float startTime;

    private void OnEnable()
    {
        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        startTime = Time.unscaledTime;
        animating = true;

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }

        if (panel != null)
            panel.localScale = new Vector3(startScale, startScale, 1f);
    }

    private void OnDisable()
    {
        animating = false;
    }

    private void Update()
    {
        if (!animating) return;

        float duration = Mathf.Max(0.05f, fadeDuration);
        float t = Mathf.Clamp01((Time.unscaledTime - startTime) / duration);

        if (canvasGroup != null)
            canvasGroup.alpha = Mathf.SmoothStep(0f, 1f, t);

        if (panel != null)
        {
            float scale = Mathf.LerpUnclamped(startScale, 1f, EaseOutBack(t));
            panel.localScale = new Vector3(scale, scale, 1f);
        }

        if (t >= 1f)
        {
            animating = false;
            if (canvasGroup != null) canvasGroup.alpha = 1f;
            if (panel != null) panel.localScale = Vector3.one;
        }
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }
}
