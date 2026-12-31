using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.VFX;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TMPro;
using YandexMobileAds;
using YandexMobileAds.Base;

/// <summary>
/// Base class game controller.
/// </summary>
public class GameController :MonoBehaviour
{
	private const float RaceDurationSeconds = 45f;
	private const float RewardScoreMultiplier = 1.5f;

	[SerializeField] KeyCode NextCarKey = KeyCode.N;
	[SerializeField] UnityEngine.UI.Button NextCarButton;
	[SerializeField] bool DisableAllVfxExceptSnowmen = false;
	[SerializeField] bool DisableAllDynamicShadows = false;
	[SerializeField] bool OptimizeAllParticleSystems = false;
	[SerializeField, Range(0.5f, 1f)] float UrpRenderScale = 0.7f;

	[Header("Reward Offer UI Prefab")]
	[SerializeField] RewardOfferPopup RewardOfferPopupPrefab;
	[SerializeField, Min(1f)] float RewardOfferDurationSeconds = 5f;

	public static GameController Instance;
	public static bool ParticleOptimizationEnabled => Instance != null && Instance.OptimizeAllParticleSystems;
	public static CarController PlayerCar { get { return Instance != null ? Instance.m_PlayerCar : null; } }
	public static bool RaceIsStarted { get { return Instance != null && Instance.m_RaceStarted; } }
	public static bool RaceIsEnded { get { return Instance != null && Instance.m_RaceEnded; } }
	public static float RaceTimeRemaining { get { return Instance == null ? 0f : Mathf.Max(0f, RaceDurationSeconds - Instance.m_RaceElapsed); } }

	CarController m_PlayerCar;
	List<CarController> Cars = new List<CarController>();
	int CurrentCarIndex = 0;
	float m_RaceElapsed;
	bool m_RaceStarted;
	bool m_RaceEnded;
	bool m_RaceEnding;
	InterstitialAdLoader m_InterstitialLoader;
	Interstitial m_Interstitial;
	bool m_AdRequestedAtRaceEnd;
	RewardedAdLoader m_RewardedAdLoader;
	RewardedAd m_RewardedAd;
	bool m_RewardedAdLoading;
	bool m_RewardedAdRequested;
	bool m_RewardedAdRewardGranted;
	bool m_OfferActive;
	float m_OfferTimeRemaining;
	float m_PreviousListenerVolume = 1f;
	bool m_AudioMutedForAd;
	bool m_TimeScaleChanged;
	float m_PreviousTimeScale = 1f;
	RewardOfferPopup m_RewardOfferPopup;

	protected virtual IEnumerator Start ()
	{
        Application.targetFrameRate = 90;
		YandexAdsConfig.ApplySdkPrivacySettings();

        Instance = this;
		CreateRewardOfferPopup();
		DriftScoreManager.ResetScore();
		m_RaceElapsed = 0f;
		m_RaceStarted = false;
		m_RaceEnded = false;
		m_RaceEnding = false;
		if (YandexAdsConfig.HasStoredConsent)
		{
			PrepareDemoInterstitial();
			PrepareRewardedAd();
		}
		else
		{
			YandexAdsConfig.ConsentResolved -= OnConsentResolved;
			YandexAdsConfig.ConsentResolved += OnConsentResolved;
		}
		ApplyVfxMode();
		ApplyShadowMode();
		ApplyParticleOptimization();
		ApplyRenderScale();
		// Wait until the garage selector spawns the car after sceneLoaded.
		while (Cars.Count == 0)
		{
			Cars.AddRange (GameObject.FindObjectsOfType<CarController> ());
			if (Cars.Count == 0) yield return null;
		}
		Cars = Cars.OrderBy (c => c.name).ToList();

		foreach (var car in Cars)
		{
			var userControl = car.GetComponent<UserControl>();
			var audioListener = car.GetComponent<AudioListener>();

			if (userControl == null)
			{
				userControl = car.gameObject.AddComponent<UserControl> ();
			}

			if (audioListener == null)
			{
				audioListener = car.gameObject.AddComponent<AudioListener> ();
			}

			userControl.enabled = false;
			audioListener.enabled = false;
		}

		m_PlayerCar = Cars[0];
		m_PlayerCar.GetComponent<UserControl> ().enabled = true;
		m_PlayerCar.GetComponent<AudioListener> ().enabled = true;
		m_RaceStarted = true;

		if (NextCarButton)
        {
			NextCarButton.onClick.AddListener (NextCar);
		}
		yield break;
	}

	private void CreateRewardOfferPopup()
	{
		if (RewardOfferPopupPrefab == null)
		{
			Debug.LogWarning("GameController: RewardOfferPopupPrefab is not assigned.", this);
			return;
		}

		m_RewardOfferPopup = Instantiate(RewardOfferPopupPrefab);
		m_RewardOfferPopup.name = RewardOfferPopupPrefab.name;
		m_RewardOfferPopup.Initialize(OnRewardOfferClicked);
	}

	private void OnConsentResolved()
	{
		YandexAdsConfig.ConsentResolved -= OnConsentResolved;
		if (this == null) return;
		if (m_InterstitialLoader == null) PrepareDemoInterstitial();
		else LoadDemoInterstitial();
		if (m_RewardedAdLoader == null) PrepareRewardedAd();
		else LoadRewardedAd();
	}

	private void PrepareDemoInterstitial()
	{
		m_InterstitialLoader = new InterstitialAdLoader();
		LoadDemoInterstitial();
	}

	private void LoadDemoInterstitial()
	{
		if (!YandexAdsConfig.HasStoredConsent) return;
		if (m_InterstitialLoader == null || m_Interstitial != null) return;
		string adUnitId = YandexAdsConfig.InterstitialAdUnitId;
		if (string.IsNullOrEmpty(adUnitId))
		{
			Debug.LogWarning("[WinterDrift] Interstitial ad ID is empty. Fill Resources/YandexAdsConfig.asset.");
			if (m_AdRequestedAtRaceEnd) ReturnToFirstScene();
			return;
		}

		m_InterstitialLoader.LoadAd(
			new AdRequest(adUnitId),
			onLoaded: ad =>
			{
				m_Interstitial = ad;
				if (m_AdRequestedAtRaceEnd) ShowDemoInterstitial();
			},
			onFailed: error =>
			{
				Debug.LogWarning($"[WinterDrift] Yandex interstitial failed to load: {error.Message}");
				if (m_AdRequestedAtRaceEnd) ReturnToFirstScene();
			});
	}
	public void SetPlayerCar(CarController car)
	{
		if (car == null) return;
		Cars.Clear();
		Cars.Add(car);
		CurrentCarIndex = 0;
		m_PlayerCar = car;
		var userControl = car.GetComponent<UserControl>();
		if (userControl == null) userControl = car.gameObject.AddComponent<UserControl>();
		var audioListener = car.GetComponent<AudioListener>();
		if (audioListener == null) audioListener = car.gameObject.AddComponent<AudioListener>();
		userControl.enabled = true;
		audioListener.enabled = true;
	}

	private void ApplyVfxMode()
	{
		if (!DisableAllVfxExceptSnowmen) return;

		foreach (VisualEffect effect in FindObjectsOfType<VisualEffect>(true))
			if (!IsSnowmanEffect(effect.transform))
				effect.enabled = false;

		foreach (ParticleSystem particles in FindObjectsOfType<ParticleSystem>(true))
			if (!IsSnowmanEffect(particles.transform))
				particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
	}

	private static bool IsSnowmanEffect(Transform effectTransform)
	{
		for (Transform current = effectTransform; current != null; current = current.parent)
			if (current.name.IndexOf("Snowman", StringComparison.OrdinalIgnoreCase) >= 0 ||
				current.name.IndexOf("SnowFX", StringComparison.OrdinalIgnoreCase) >= 0)
				return true;

		return false;
	}

	private void ApplyShadowMode()
	{
		if (!DisableAllDynamicShadows) return;

		QualitySettings.shadows = UnityEngine.ShadowQuality.Disable;
		foreach (Light lightSource in FindObjectsOfType<Light>(true))
			lightSource.shadows = LightShadows.None;
	}

	private void ApplyParticleOptimization()
	{
		if (!OptimizeAllParticleSystems) return;

		foreach (ParticleSystem particles in FindObjectsOfType<ParticleSystem>(true))
		{
			var main = particles.main;
			main.maxParticles = Mathf.Max(1, Mathf.RoundToInt(main.maxParticles * 0.25f));
			main.startSizeMultiplier *= 0.65f;

			var emission = particles.emission;
			emission.rateOverTimeMultiplier *= 0.4f;
			emission.rateOverDistanceMultiplier *= 0.4f;

			var renderer = particles.GetComponent<ParticleSystemRenderer>();
			if (renderer == null) continue;
			renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			renderer.receiveShadows = false;
			renderer.sortMode = ParticleSystemSortMode.None;
		}
	}

	private void ApplyRenderScale()
	{
		if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urpAsset)
			urpAsset.renderScale = UrpRenderScale;
	}

	void Update () 
	{ 
		if (m_RaceStarted && !m_RaceEnded)
		{
			m_RaceElapsed += Time.deltaTime;
			if (m_RaceElapsed >= RaceDurationSeconds) EndRace();
		}

		if (m_OfferActive)
		{
			m_OfferTimeRemaining -= Time.unscaledDeltaTime;
			UpdateOfferTimerText();
			if (m_OfferTimeRemaining <= 0f)
			{
				m_OfferTimeRemaining = 0f;
				UpdateOfferTimerText();
				OnRewardOfferTimedOut();
			}
		}

		if (!m_RaceEnded && Input.GetKeyDown (NextCarKey))
		{
			NextCar ();
		}

	}

	private void NextCar ()
	{
		m_PlayerCar.GetComponent<UserControl> ().enabled = false;
		m_PlayerCar.GetComponent<AudioListener> ().enabled = false;

		CurrentCarIndex = MathExtentions.LoopClamp (CurrentCarIndex + 1, 0, Cars.Count);

		m_PlayerCar = Cars[CurrentCarIndex];
		m_PlayerCar.GetComponent<UserControl> ().enabled = true;
		m_PlayerCar.GetComponent<AudioListener> ().enabled = true;
	}

	private void EndRace()
	{
		if (m_RaceEnded || m_RaceEnding) return;

		m_RaceEnding = true;
		m_RaceEnded = true;
		m_RaceStarted = false;
		// Base race score is saved immediately; the rewarded offer can only add a bonus.
		DriftScoreManager.SaveCompletedRace();

		if (m_PlayerCar != null)
		{
			UserControl userControl = m_PlayerCar.GetComponent<UserControl>();
			if (userControl != null) userControl.enabled = false;
		}

		Debug.Log($"[WinterDrift] Race ended after {RaceDurationSeconds:0} seconds. Score saved: {DriftScoreManager.Score}. Total: {DriftScoreManager.TotalScore}.");
		PauseTimeForOffer();
		ShowRewardOffer();
		StartCoroutine(FadeAudioForRaceEnd());
	}

	private void PauseTimeForOffer()
	{
		if (m_TimeScaleChanged) return;
		m_PreviousTimeScale = Time.timeScale;
		Time.timeScale = 0f;
		m_TimeScaleChanged = true;
	}

	private void RestoreTimeScale()
	{
		if (!m_TimeScaleChanged) return;
		Time.timeScale = m_PreviousTimeScale;
		m_TimeScaleChanged = false;
	}

	private void ShowRewardOffer()
	{
		m_OfferActive = true;
		m_OfferTimeRemaining = RewardOfferDurationSeconds;

		int earned = Mathf.Max(0, DriftScoreManager.Score);
		if (m_RewardOfferPopup != null)
			m_RewardOfferPopup.Show(earned, RewardScoreMultiplier, RewardOfferDurationSeconds);
	}

	private void UpdateOfferTimerText()
	{
		if (m_RewardOfferPopup != null)
			m_RewardOfferPopup.SetRemainingTime(m_OfferTimeRemaining);
	}

	private void HideRewardOffer()
	{
		m_OfferActive = false;
		if (m_RewardOfferPopup != null) m_RewardOfferPopup.Hide();
	}

	private void OnRewardOfferClicked()
	{
		if (!m_OfferActive) return;
		HideRewardOffer();
		// The player chose rewarded: never show an interstitial in this flow.
		m_AdRequestedAtRaceEnd = false;
		m_RewardedAdRequested = true;
		if (m_RewardedAd != null) ShowRewardedAd();
		else LoadRewardedAd();
	}

	private void OnRewardOfferTimedOut()
	{
		if (!m_OfferActive) return;
		HideRewardOffer();
		m_RewardedAdRequested = false;
		m_AdRequestedAtRaceEnd = true;
		if (m_Interstitial != null) ShowDemoInterstitial();
		else LoadDemoInterstitial();
	}

	private void PrepareRewardedAd()
	{
		m_RewardedAdLoader = new RewardedAdLoader();
		LoadRewardedAd();
	}

	private void LoadRewardedAd()
	{
		if (!YandexAdsConfig.HasStoredConsent) return;
		if (m_RewardedAdLoader == null || m_RewardedAd != null || m_RewardedAdLoading) return;
		string adUnitId = YandexAdsConfig.RewardedAdUnitId;
		if (string.IsNullOrEmpty(adUnitId))
		{
			Debug.LogWarning("[WinterDrift] Rewarded ad ID is empty. Fill Resources/YandexAdsConfig.asset.");
			if (m_RewardedAdRequested)
			{
				m_RewardedAdRequested = false;
				ReturnToFirstScene();
			}
			return;
		}
		m_RewardedAdLoading = true;
		m_RewardedAdLoader.LoadAd(
			new AdRequest(adUnitId),
			onLoaded: ad =>
			{
				m_RewardedAdLoading = false;
				m_RewardedAd = ad;
				if (m_RewardedAdRequested) ShowRewardedAd();
			},
			onFailed: error =>
			{
				m_RewardedAdLoading = false;
				Debug.LogWarning($"[WinterDrift] Yandex rewarded ad failed to load: {error.Message}");
				if (m_RewardedAdRequested)
				{
					m_RewardedAdRequested = false;
					ReturnToFirstScene();
				}
			});
	}

	private void ShowRewardedAd()
	{
		if (m_RewardedAd == null) return;

		RewardedAd ad = m_RewardedAd;
		m_RewardedAd = null;
		m_RewardedAdRequested = false;
		m_RewardedAdRewardGranted = false;
		MuteAudioForAd();
		ad.OnRewarded += OnRewardedAdReward;
		ad.OnAdDismissed += OnRewardedAdDismissed;
		ad.OnAdFailedToShow += OnRewardedAdFailedToShow;
		ad.Show();
		#if UNITY_EDITOR
		// The Yandex SDK dummy client does not emit ad callbacks in the Editor.
		if (YandexAdsConfig.SimulateAdsInEditor)
		{
			OnRewardedAdReward(ad, null);
			CleanupRewardedAd(ad);
			ReturnToFirstScene();
		}
#endif
	}

	private void OnRewardedAdReward(object sender, Reward reward)
	{
		if (m_RewardedAdRewardGranted) return;
		m_RewardedAdRewardGranted = true;

		int earned = Mathf.Max(0, DriftScoreManager.Score);
		int boosted = Mathf.RoundToInt(earned * RewardScoreMultiplier);
		int bonus = Mathf.Max(0, boosted - earned);
		if (bonus > 0)
		{
			DriftScoreManager.AddPoints(bonus);
		}
		Debug.Log($"[WinterDrift] Rewarded x{RewardScoreMultiplier:0.0} bonus: +{bonus} points. Total: {DriftScoreManager.TotalScore}.");
	}

	private void OnRewardedAdDismissed(object sender, System.EventArgs args)
	{
		CleanupRewardedAd(sender as RewardedAd);
		ReturnToFirstScene();
	}

	private void OnRewardedAdFailedToShow(object sender, AdFailureEventArgs args)
	{
		Debug.LogWarning($"[WinterDrift] Yandex demo rewarded ad failed to show: {args.Message}");
		CleanupRewardedAd(sender as RewardedAd);
		ReturnToFirstScene();
	}

	private void CleanupRewardedAd(RewardedAd ad)
	{
		if (ad != null)
		{
			ad.OnRewarded -= OnRewardedAdReward;
			ad.OnAdDismissed -= OnRewardedAdDismissed;
			ad.OnAdFailedToShow -= OnRewardedAdFailedToShow;
			ad.Destroy();
		}
		m_RewardedAdRequested = false;
	}

	private IEnumerator FadeAudioForRaceEnd()
	{
		if (MusicManager.Instance != null)
		{
			yield return MusicManager.Instance.FadeOutForSceneTransition();
			yield break;
		}

		AudioSource[] audioSources = FindObjectsOfType<AudioSource>(true);
		float[] startVolumes = new float[audioSources.Length];
		for (int i = 0; i < audioSources.Length; i++)
			startVolumes[i] = audioSources[i] != null ? audioSources[i].volume : 0f;

		const float fadeDuration = 1.5f;
		float elapsed = 0f;
		while (elapsed < fadeDuration)
		{
			elapsed += Time.unscaledDeltaTime;
			float fade = 1f - Mathf.Clamp01(elapsed / fadeDuration);
			for (int i = 0; i < audioSources.Length; i++)
				if (audioSources[i] != null) audioSources[i].volume = startVolumes[i] * fade;
			yield return null;
		}

		for (int i = 0; i < audioSources.Length; i++)
			if (audioSources[i] != null) audioSources[i].volume = 0f;
	}

	private void MuteAudioForAd()
	{
		if (m_AudioMutedForAd) return;
		m_PreviousListenerVolume = AudioListener.volume;
		AudioListener.volume = 0f;
		m_AudioMutedForAd = true;
	}

	private void ShowDemoInterstitial()
	{
		if (m_Interstitial == null) return;

		Interstitial ad = m_Interstitial;
		m_Interstitial = null;
		m_AdRequestedAtRaceEnd = false;
		MuteAudioForAd();
		ad.OnAdDismissed += OnDemoInterstitialDismissed;
		ad.OnAdFailedToShow += OnDemoInterstitialFailedToShow;
		ad.Show();
		#if UNITY_EDITOR
		// The Yandex SDK does not display ads in the Unity Editor and the dummy client
		// does not emit a dismiss callback, so keep the editor flow testable.
		if (YandexAdsConfig.SimulateAdsInEditor)
			ReturnToFirstScene();
#endif
	}

	private void OnDemoInterstitialDismissed(object sender, System.EventArgs args)
	{
		if (sender is Interstitial ad)
		{
			ad.OnAdDismissed -= OnDemoInterstitialDismissed;
			ad.OnAdFailedToShow -= OnDemoInterstitialFailedToShow;
			ad.Destroy();
		}
		ReturnToFirstScene();
	}

	private void OnDemoInterstitialFailedToShow(object sender, AdFailureEventArgs args)
	{
		Debug.LogWarning($"[WinterDrift] Yandex demo interstitial failed to show: {args.Message}");
		if (sender is Interstitial ad)
		{
			ad.OnAdDismissed -= OnDemoInterstitialDismissed;
			ad.OnAdFailedToShow -= OnDemoInterstitialFailedToShow;
			ad.Destroy();
		}
		ReturnToFirstScene();
	}

	private void ReturnToFirstScene()
	{
		if (!m_RaceEnding) return;
		if (m_AudioMutedForAd)
		{
			AudioListener.volume = m_PreviousListenerVolume;
			m_AudioMutedForAd = false;
		}
		RestoreTimeScale();
		m_OfferActive = false;
		m_RaceEnding = false;
		SceneManager.LoadScene(0);
	}

	private void OnDestroy()
	{
		YandexAdsConfig.ConsentResolved -= OnConsentResolved;
		RestoreTimeScale();
		if (m_AudioMutedForAd)
		{
			AudioListener.volume = m_PreviousListenerVolume;
			m_AudioMutedForAd = false;
		}
		if (m_RewardedAdLoader != null) m_RewardedAdLoader.CancelLoading();
		if (m_RewardedAd != null) m_RewardedAd.Destroy();
		if (m_InterstitialLoader != null) m_InterstitialLoader.CancelLoading();
		if (m_Interstitial != null) m_Interstitial.Destroy();
		if (Instance == this) Instance = null;
	}
}







