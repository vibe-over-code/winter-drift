using UnityEngine;

/// <summary>Links in the SampleScene settings menu: privacy policy and credits.</summary>
public sealed class SampleSceneSettingsLinks : MonoBehaviour
{
    [SerializeField] private GameObject creditsOverlay;

    public void SetCreditsOverlay(GameObject overlay)
    {
        creditsOverlay = overlay;
    }

    public void OpenPrivacyPolicy()
    {
        string url = YandexAdsConfig.PrivacyPolicyUrl;
        if (!string.IsNullOrWhiteSpace(url))
        {
            Application.OpenURL(url);
            return;
        }
        Debug.LogWarning("[WinterDrift] Privacy policy URL is empty. Fill it in Resources/YandexAdsConfig.asset.");
    }

    public void OpenCredits()
    {
        if (creditsOverlay != null) creditsOverlay.SetActive(true);
    }

    public void CloseCredits()
    {
        if (creditsOverlay != null) creditsOverlay.SetActive(false);
    }

    private void OnDisable()
    {
        if (creditsOverlay != null) creditsOverlay.SetActive(false);
    }
}
