using UnityEngine;

/// <summary>Single configuration point for all Yandex ad placements.</summary>
[CreateAssetMenu(fileName = "YandexAdsConfig", menuName = "Winter Drift/Ads/Yandex Ads Config")]
public sealed class YandexAdsConfig : ScriptableObject
{
    private const string ResourceName = "YandexAdsConfig";
    private const string TestInterstitialId = "demo-interstitial-yandex";
    private const string TestRewardedId = "demo-rewarded-yandex";
    private static YandexAdsConfig instance;

    [Header("Mode")]
    [Tooltip("OFF = production IDs below. ON = Yandex test ad units.")]
    [SerializeField] private bool useTestAdUnits = false;
    [Tooltip("Only affects Unity Editor. Does not change Android/iOS ad requests.")]
    [SerializeField] private bool simulateAdsInEditor = true;

    [Header("Production ad block IDs")]
    [SerializeField] private string interstitialAdUnitId = "";
    [SerializeField] private string rewardedAdUnitId = "";
    [SerializeField] private string bannerAdUnitId = "";
    [SerializeField] private string appOpenAdUnitId = "";

    [Header("Privacy")]
    [SerializeField] private bool userConsent = true;
    [SerializeField] private bool ageRestricted = false;
    [SerializeField] private bool locationTracking = false;

    public static YandexAdsConfig Current
    {
        get
        {
            if (instance == null) instance = Resources.Load<YandexAdsConfig>(ResourceName);
            return instance;
        }
    }

    public static bool UseTestAdUnits => Current != null && Current.useTestAdUnits;
    public static bool SimulateAdsInEditor => Current == null || Current.simulateAdsInEditor;
    public static bool UserConsent => Current == null || Current.userConsent;
    public static bool AgeRestricted => Current != null && Current.ageRestricted;
    public static bool LocationTracking => Current != null && Current.locationTracking;
    public static string InterstitialAdUnitId => Resolve(Current == null ? null : Current.interstitialAdUnitId, TestInterstitialId);
    public static string RewardedAdUnitId => Resolve(Current == null ? null : Current.rewardedAdUnitId, TestRewardedId);
    public static string BannerAdUnitId => Current == null ? string.Empty : Clean(Current.bannerAdUnitId);
    public static string AppOpenAdUnitId => Current == null ? string.Empty : Clean(Current.appOpenAdUnitId);
    public static bool HasInterstitialId => !string.IsNullOrEmpty(InterstitialAdUnitId);
    public static bool HasRewardedId => !string.IsNullOrEmpty(RewardedAdUnitId);

    public static void ApplySdkPrivacySettings()
    {
        YandexMobileAds.YandexAds.SetUserConsent(UserConsent);
        YandexMobileAds.YandexAds.SetAgeRestricted(AgeRestricted);
        YandexMobileAds.YandexAds.SetLocationTracking(LocationTracking);
    }

    private static string Resolve(string productionId, string testId) => UseTestAdUnits ? testId : Clean(productionId);
    private static string Clean(string value) => string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
}
