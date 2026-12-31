using UnityEngine;

/// <summary>Single configuration point for all Yandex ad placements.</summary>
[CreateAssetMenu(fileName = "YandexAdsConfig", menuName = "Winter Drift/Ads/Yandex Ads Config")]
public sealed class YandexAdsConfig : ScriptableObject
{
    private const string ResourceName = "YandexAdsConfig";
    private const string TestInterstitialId = "demo-interstitial-yandex";
    private const string TestRewardedId = "demo-rewarded-yandex";
    private const string ConsentKey = "WinterDrift.Ads.PersonalDataConsent";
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
    [Tooltip("URL of the Russian privacy policy shown by the consent form.")]
    [SerializeField] private string privacyPolicyUrl = "";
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
    public static bool AgeRestricted => Current != null && Current.ageRestricted;
    public static bool LocationTracking => Current != null && Current.locationTracking;
    public static string PrivacyPolicyUrl => Current == null ? string.Empty : Current.privacyPolicyUrl;
    public static bool HasStoredConsent => PlayerPrefs.HasKey(ConsentKey);
    public static bool StoredConsent => PlayerPrefs.GetInt(ConsentKey, 0) == 1;
    public static string InterstitialAdUnitId => Resolve(Current == null ? null : Current.interstitialAdUnitId, TestInterstitialId);
    public static string RewardedAdUnitId => Resolve(Current == null ? null : Current.rewardedAdUnitId, TestRewardedId);
    public static string BannerAdUnitId => Current == null ? string.Empty : Clean(Current.bannerAdUnitId);
    public static string AppOpenAdUnitId => Current == null ? string.Empty : Clean(Current.appOpenAdUnitId);
    public static bool HasInterstitialId => !string.IsNullOrEmpty(InterstitialAdUnitId);
    public static bool HasRewardedId => !string.IsNullOrEmpty(RewardedAdUnitId);

    /// <summary>Raised once the player answers the first-launch consent dialog.</summary>
    public static event System.Action ConsentResolved;

    public static void ApplySdkPrivacySettings()
    {
        YandexMobileAds.YandexAds.SetUserConsent(HasStoredConsent ? StoredConsent : false);
        YandexMobileAds.YandexAds.SetAgeRestricted(AgeRestricted);
        YandexMobileAds.YandexAds.SetLocationTracking(LocationTracking);
    }

    public static void SaveConsent(bool consent)
    {
        PlayerPrefs.SetInt(ConsentKey, consent ? 1 : 0);
        PlayerPrefs.Save();
        YandexMobileAds.YandexAds.SetUserConsent(consent);
        ConsentResolved?.Invoke();
    }

    private static string Resolve(string productionId, string testId) => UseTestAdUnits ? testId : Clean(productionId);
    private static string Clean(string value) => string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
}
