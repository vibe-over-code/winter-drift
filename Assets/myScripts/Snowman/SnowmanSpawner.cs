using UnityEngine;

/// <summary>Spawns snowmen at configured scene points.</summary>
public sealed class SnowmanSpawner : MonoBehaviour
{
    [SerializeField] private SnowmanBreakable snowmanPrefab;
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private float spawnYOffset = 0f;
    [SerializeField, Min(0.01f)] private float minSpawnScale = 0.8f;
    [SerializeField, Min(0.01f)] private float maxSpawnScale = 1.2f;
    [SerializeField, Range(0f, 180f)] private float randomYaw = 180f;
    [SerializeField] private bool spawnOnStart = true;
    [SerializeField, Min(0f)] private float respawnDelay = 0f;

    private SnowmanBreakable[] spawned;
    private float[] respawnAt;

    private void Awake()
    {
        spawned = new SnowmanBreakable[spawnPoints.Length];
        respawnAt = new float[spawnPoints.Length];
    }

    private void Start()
    {
        if (spawnOnStart)
            for (int i = 0; i < spawnPoints.Length; i++) SpawnAt(i);
    }

    private void Update()
    {
        if (respawnDelay <= 0f) return;
        for (int i = 0; i < spawnPoints.Length; i++)
        {
            if (spawned[i] != null) continue;
            if (respawnAt[i] <= 0f)
                respawnAt[i] = Time.time + respawnDelay;
            else if (Time.time >= respawnAt[i])
                SpawnAt(i);
        }
    }

    public SnowmanBreakable SpawnAt(int index)
    {
        if (snowmanPrefab == null || index < 0 || index >= spawnPoints.Length || spawnPoints[index] == null)
            return null;

        if (spawned[index] != null)
            Destroy(spawned[index].gameObject);

        Transform point = spawnPoints[index];
        float sizeMultiplier = Random.Range(minSpawnScale, maxSpawnScale);
        Vector3 spawnPosition = point.position + Vector3.up * (spawnYOffset * sizeMultiplier);
        Quaternion spawnRotation = point.rotation * Quaternion.Euler(0f, Random.Range(-randomYaw, randomYaw), 0f);
        SnowmanBreakable instance = Instantiate(snowmanPrefab, spawnPosition, spawnRotation);
        instance.SetSpawnScale(sizeMultiplier);
        spawned[index] = instance;
        respawnAt[index] = 0f;
        return instance;
    }

    public SnowmanBreakable SpawnAt(Transform point)
    {
        if (snowmanPrefab == null || point == null) return null;
        float sizeMultiplier = Random.Range(minSpawnScale, maxSpawnScale);
        Vector3 spawnPosition = point.position + Vector3.up * (spawnYOffset * sizeMultiplier);
        Quaternion spawnRotation = point.rotation * Quaternion.Euler(0f, Random.Range(-randomYaw, randomYaw), 0f);
        SnowmanBreakable instance = Instantiate(snowmanPrefab, spawnPosition, spawnRotation);
        instance.SetSpawnScale(sizeMultiplier);
        return instance;
    }
}




