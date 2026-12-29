using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Prefab UI shown at the end of a race when the player can multiply the reward.
/// Shows the earned points, the bonus and the multiplied total, with a countdown and pop-in animation.
/// </summary>
public sealed class RewardOfferPopup : MonoBehaviour
{
    [Header("Text values")]
    [SerializeField] private TMP_Text earnedText;
    [SerializeField] private TMP_Text bonusText;
    [SerializeField] private TMP_Text totalText;
    [SerializeField] private TMP_Text multiplierText;
    [SerializeField] private TMP_Text bonusBadgeText;

    [Header("Timer")]
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private Image timerFill;
    [SerializeField] private Color timerNormalColor = new Color(1f, 0.82f, 0.42f, 1f);
    [SerializeField] private Color timerHurryColor = new Color(1f, 0.42f, 0.34f, 1f);

    [Header("Reward button")]
    [SerializeField] private Button rewardButton;
    [SerializeField] private TMP_Text rewardButtonText;
    [SerializeField] private Image buttonGlow;

    [Header("Animation")]
    [SerializeField] private RectTransform panel;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField, Min(0.05f)] private float popInDuration = 0.3f;
    [SerializeField, Range(0.5f, 0.99f)] private float startScale = 0.86f;
    [SerializeField] private float buttonPulseSpeed = 3.2f;
    [SerializeField] private float buttonPulseAmplitude = 0.016f;

    private float duration = 5f;
    private float showTime;
    private bool visible;
    private int lastShownSecond = -1;
    private Vector3 buttonBaseScale = Vector3.one;

    private void Awake()
    {
        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();
        if (rewardButton != null)
            buttonBaseScale = rewardButton.transform.localScale;

        gameObject.SetActive(false);
    }

    public void Initialize(UnityAction onRewardClicked)
    {
        if (rewardButton == null) return;

        rewardButton.onClick.RemoveAllListeners();
        if (onRewardClicked != null)
            rewardButton.onClick.AddListener(onRewardClicked);
    }

    public void Show(int earned, float multiplier, float durationSeconds)
    {
        duration = Mathf.Max(0.01f, durationSeconds);

        int boosted = Mathf.RoundToInt(earned * multiplier);
        int bonus = boosted - earned;

        if (earnedText != null)
            earnedText.text = FormatPoints(earned);

        if (bonusText != null)
            bonusText.text = "+" + FormatPoints(bonus);

        if (totalText != null)
            totalText.text = FormatPoints(boosted);

        if (multiplierText != null)
            multiplierText.text = $"x{multiplier:0.0}";

        if (bonusBadgeText != null)
            bonusBadgeText.text = $"БОНУС +{Mathf.RoundToInt((multiplier - 1f) * 100f)}%";

        if (rewardButtonText != null)
            rewardButtonText.text = $"СМОТРЕТЬ РЕКЛАМУ  x{multiplier:0.0}";

        lastShownSecond = -1;
        SetRemainingTime(durationSeconds);

        showTime = Time.unscaledTime;
        visible = true;

        if (panel != null)
            panel.localScale = new Vector3(startScale, startScale, 1f);

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }

        if (buttonGlow != null)
            buttonGlow.color = new Color(1f, 0.78f, 0.36f, 0f);

        if (rewardButton != null)
            rewardButton.transform.localScale = buttonBaseScale;

        gameObject.SetActive(true);
    }

    public void SetRemainingTime(float seconds)
    {
        seconds = Mathf.Max(0f, seconds);

        int secondsLeft = Mathf.CeilToInt(seconds);
        if (secondsLeft != lastShownSecond)
        {
            lastShownSecond = secondsLeft;
            if (timerText != null)
                timerText.text = $"Успейте забрать бонус: {secondsLeft} сек.";
        }

        if (timerFill != null)
        {
            timerFill.fillAmount = Mathf.Clamp01(seconds / duration);
            timerFill.color = Color.Lerp(timerHurryColor, timerNormalColor, Mathf.Clamp01(seconds / 2f));
        }
    }

    public void Hide()
    {
        visible = false;
        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        visible = false;
    }

    private void Update()
    {
        if (!visible) return;

        float elapsed = Time.unscaledTime - showTime;
        float t = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, popInDuration));
        float eased = 1f - Mathf.Pow(1f - t, 3f);

        if (canvasGroup != null)
            canvasGroup.alpha = Mathf.SmoothStep(0f, 1f, t);

        if (panel != null)
        {
            float scale = Mathf.LerpUnclamped(startScale, 1f, EaseOutBack(t));
            panel.localScale = new Vector3(scale, scale, 1f);
        }

        if (rewardButton != null)
        {
            float pulse = Mathf.Sin(elapsed * buttonPulseSpeed) * 0.5f + 0.5f;

            if (buttonGlow != null)
                buttonGlow.color = new Color(1f, 0.78f, 0.36f, Mathf.Lerp(0.12f, 0.42f, pulse) * eased);

            if (t >= 1f)
            {
                float buttonScale = 1f + Mathf.Sin(elapsed * buttonPulseSpeed) * buttonPulseAmplitude;
                rewardButton.transform.localScale = buttonBaseScale * buttonScale;
            }
        }
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }

    private static string FormatPoints(int value)
    {
        return value.ToString("N0", CultureInfo.InvariantCulture).Replace(',', ' ');
    }
}
