using UnityEngine;

/// <summary>Keeps the snow volume above the active camera while preserving its height.</summary>
public sealed class SnowfallCameraFollow : MonoBehaviour
{
    [SerializeField] private Camera targetCamera;
    private ParticleSystem[] snowSystems;

    private void Awake()
    {
        snowSystems = GetComponentsInChildren<ParticleSystem>(true);
        foreach (ParticleSystem system in snowSystems)
        {
            // Seed settings can only change while the particle system is stopped.
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            system.useAutoRandomSeed = true;
            var main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            // Give each flake its own gentle drift instead of one shared wind direction.
            if (system.gameObject.name.Contains("Snow_Main") ||
                system.gameObject.name.Contains("Snow_Foreground") ||
                system.gameObject.name.Contains("Snow_Distant"))
            {
                var noise = system.noise;
                noise.enabled = true;
                noise.separateAxes = false;
                noise.strength = Random.Range(0.25f, 0.75f);
                noise.frequency = Random.Range(0.12f, 0.28f);
                noise.octaveCount = 2;
                noise.damping = true;
            }

            system.Clear(true);
            system.Play(true);
        }
    }

    private void LateUpdate()
    {
        // The game can switch between cameras at runtime; follow the active one.
        Camera activeCamera = Camera.main;
        if (activeCamera != null)
            targetCamera = activeCamera;
        else if (targetCamera == null || !targetCamera.isActiveAndEnabled)
            targetCamera = FindObjectOfType<Camera>();

        if (targetCamera == null || !targetCamera.isActiveAndEnabled) return;

        Vector3 position = transform.position;
        position.x = targetCamera.transform.position.x;
        position.z = targetCamera.transform.position.z;
        transform.position = position;
    }
}

