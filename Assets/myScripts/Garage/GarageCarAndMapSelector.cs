using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Wire the three UI buttons to PreviousCar, NextCar and Play.</summary>
public sealed class GarageCarAndMapSelector : MonoBehaviour
{
    [Header("Cars")]
    [SerializeField] private GameObject[] carPrefabs;
    [SerializeField] private Transform previewPoint;

    [Header("Maps")]
    [SerializeField] private string[] mapSceneNames;
    [SerializeField] private bool randomMap;
    [SerializeField] private string spawnObjectName = "spawncar";

    private int carIndex;
    private GameObject preview;
    private static GarageCarAndMapSelector instance;
    private GameObject carToSpawn;
    private bool waitingForMap;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void Start() => ShowCar();

    public void PreviousCar() => SelectCar(-1);
    public void NextCar() => SelectCar(1);

    public void Play()
    {
        if (carPrefabs == null || carPrefabs.Length == 0 || carPrefabs[carIndex] == null)
        {
            Debug.LogError("Garage selector: назначь префабы машин в Inspector.", this);
            return;
        }
        if (mapSceneNames == null || mapSceneNames.Length == 0)
        {
            Debug.LogError("Garage selector: добавь имя сцены карты в Inspector.", this);
            return;
        }

        int index = randomMap ? Random.Range(0, mapSceneNames.Length) : 0;
        string sceneName = mapSceneNames[index];
        if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"Garage selector: сцена '{sceneName}' недоступна. Добавь её в Build Settings / Build Profiles.", this);
            return;
        }

        carToSpawn = carPrefabs[carIndex];
        if (preview != null) Destroy(preview);
        preview = null;
        waitingForMap = true;
        SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
    }

    private void SelectCar(int direction)
    {
        if (carPrefabs == null || carPrefabs.Length == 0) return;
        carIndex = (carIndex + direction + carPrefabs.Length) % carPrefabs.Length;
        ShowCar();
    }

    private void ShowCar()
    {
        if (preview != null) Destroy(preview);
        if (previewPoint != null && carPrefabs != null && carPrefabs.Length > 0 && carPrefabs[carIndex] != null)
            preview = Instantiate(carPrefabs[carIndex], previewPoint.position, previewPoint.rotation, transform);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!waitingForMap) return;
        StartCoroutine(SpawnAfterSceneAwake());
    }

    private IEnumerator SpawnAfterSceneAwake()
    {
        // Let the new scene finish activating its objects before looking for the marker.
        yield return null;
        GameObject spawn = GameObject.Find(spawnObjectName);
        if (spawn == null)
        {
            Debug.LogError($"Garage selector: в сцене '{SceneManager.GetActiveScene().name}' не найден активный объект '{spawnObjectName}'.");
            waitingForMap = false;
            yield break;
        }
        if (carToSpawn == null)
        {
            Debug.LogError("Garage selector: prefab выбранной машины не назначен.");
            waitingForMap = false;
            yield break;
        }

        GameObject spawned = Instantiate(carToSpawn, spawn.transform.position, spawn.transform.rotation);
        CarController carController = spawned.GetComponentInChildren<CarController>();
        if (carController != null && GameController.Instance != null)
            GameController.Instance.SetPlayerCar(carController);
        waitingForMap = false;
        if (preview != null) Destroy(preview);
        preview = null;
    }
}



