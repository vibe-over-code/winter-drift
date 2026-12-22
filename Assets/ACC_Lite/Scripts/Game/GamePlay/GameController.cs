using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.VFX;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Base class game controller.
/// </summary>
public class GameController :MonoBehaviour
{
	[SerializeField] KeyCode NextCarKey = KeyCode.N;
	[SerializeField] UnityEngine.UI.Button NextCarButton;
	[SerializeField] bool DisableAllVfxExceptSnowmen = false;
	[SerializeField] bool DisableAllDynamicShadows = false;
	[SerializeField] bool OptimizeAllParticleSystems = false;
	[SerializeField, Range(0.5f, 1f)] float UrpRenderScale = 0.7f;
	public static GameController Instance;
	public static bool ParticleOptimizationEnabled => Instance != null && Instance.OptimizeAllParticleSystems;
	public static CarController PlayerCar { get { return Instance != null ? Instance.m_PlayerCar : null; } }
	public static bool RaceIsStarted { get { return true; } }
	public static bool RaceIsEnded { get { return false; } }

	CarController m_PlayerCar;
	List<CarController> Cars = new List<CarController>();
	int CurrentCarIndex = 0;

	protected virtual IEnumerator Start ()
	{
        Application.targetFrameRate = 90;

        Instance = this;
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

		if (NextCarButton)
        {
			NextCarButton.onClick.AddListener (NextCar);
		}
		yield break;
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
		if (Input.GetKeyDown (NextCarKey))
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
}







