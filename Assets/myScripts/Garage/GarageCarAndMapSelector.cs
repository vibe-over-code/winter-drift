using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using YandexMobileAds;
using YandexMobileAds.Base;

/// <summary>Car selector and entry point for the map selection panel.</summary>
public sealed class GarageCarAndMapSelector : MonoBehaviour
{
    [Header("Cars")]
    [SerializeField] private GameObject[] carPrefabs;
    [SerializeField] private Transform previewPoint;

    [Header("Map Selection")]
    [SerializeField] private MapSelectionPanel mapSelectionPanel;

    [SerializeField] private string spawnObjectName = "spawncar";
    [SerializeField] private int[] carCosts = { 0, 1000 };
    [SerializeField] private int rewardedPoints = 500;

    [Header("Shop UI - assign in Inspector")]
    [SerializeField] private TMP_Text pointsText;
    [SerializeField] private TMP_Text carPriceText;
    [SerializeField] private TMP_Text shopMessageText;
    [SerializeField] private Button buyCarButton;
    [SerializeField] private Button rewardedButton;
    [SerializeField] private Button resetPointsButton;

    private int carIndex;
    private GameObject preview;
    private static GarageCarAndMapSelector instance;
    private GameObject carToSpawn;
    private bool waitingForMap;
    private bool hasEnteredRace;
    private RewardedAdLoader rewardedAdLoader;
    private RewardedAd rewardedAd;
    private bool waitingForRewardedAd;
    private bool rewardGranted;
    private float previousListenerVolume = 1f;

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

    private void Start()
    {
        if (buyCarButton != null) { buyCarButton.onClick.RemoveListener(BuySelectedCar); buyCarButton.onClick.AddListener(BuySelectedCar); }
        if (rewardedButton != null) { rewardedButton.onClick.RemoveListener(WatchRewardedAd); rewardedButton.onClick.AddListener(WatchRewardedAd); }
        if (resetPointsButton != null) { resetPointsButton.onClick.RemoveListener(ResetPointsForTests); resetPointsButton.onClick.AddListener(ResetPointsForTests); }
        ShowCar();
        PrepareRewardedAd();
        RefreshShopUI();
    }

    public void PreviousCar() => SelectCar(-1);
    public void NextCar() => SelectCar(1);

    public void Play()
    {
        if (carPrefabs == null || carPrefabs.Length == 0 || carPrefabs[carIndex] == null)
        {
            Debug.LogError("Garage selector: назначь префабы машин в Inspector.", this);
            return;
        }
        if (mapSelectionPanel == null)
        {
            Debug.LogError("Garage selector: MapSelectionPanel is not present in the scene.", this);
            return;
        }

        if (!DriftScoreManager.IsCarUnlocked(carIndex))
        {
            BuySelectedCar();
            if (!DriftScoreManager.IsCarUnlocked(carIndex))
            {
                Debug.Log($"Машина закрыта. Цена: {GetCarCost(carIndex)} очков.", this);
                return;
            }
        }

        mapSelectionPanel.Open(LoadSelectedMap);
    }

    private void LoadSelectedMap(MapDefinition map)
    {
        if (map == null) return;
        if (!DriftScoreManager.IsMapUnlocked(map))
        {
            DriftScoreManager.PurchaseMap(map);
            if (!DriftScoreManager.IsMapUnlocked(map))
            {
                Debug.Log($"Карта закрыта. Цена: {map.unlockCost} очков.", this);
                return;
            }
        }
        string sceneName = map.sceneName;
        if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"Garage selector: сцена '{sceneName}' недоступна. Добавь её в Build Settings / Build Profiles.", this);
            return;
        }

        carToSpawn = carPrefabs[carIndex];
        if (preview != null) Destroy(preview);
        preview = null;
        waitingForMap = true;
        hasEnteredRace = true;
        SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
    }

    private void SelectCar(int direction)
    {
        if (carPrefabs == null || carPrefabs.Length == 0) return;
        carIndex = (carIndex + direction + carPrefabs.Length) % carPrefabs.Length;
        ShowCar();
        RefreshShopUI();
    }

    public void BuySelectedCar()
    {
        bool purchased = DriftScoreManager.PurchaseCar(carIndex, GetCarCost(carIndex));
        if (!purchased)
        {
            SetShopMessage($"Не хватает очков. Посмотрите рекламу и получите +{rewardedPoints} очков.");
            SetRewardedButtonVisible(true);
        }
        else SetShopMessage(string.Empty);
        ShowCar();
        RefreshShopUI();
    }

    public void BuySelectedMap()
    {
        if (mapSelectionPanel != null) mapSelectionPanel.BuySelectedMap();
    }

    public void WatchRewardedAd()
    {
        if (rewardedAd == null)
        {
            waitingForRewardedAd = true;
            LoadRewardedAd();
            return;
        }
        ShowRewardedAd();
    }

    public void ResetPointsForTests()
    {
        DriftScoreManager.ResetPersistentPoints();
        SetShopMessage("Очки сброшены для теста.");
        RefreshShopUI();
        if (mapSelectionPanel != null) mapSelectionPanel.RefreshShopUI();
    }

    public int SelectedCarIndex => carIndex;
    public int SelectedCarCost => GetCarCost(carIndex);
    public bool SelectedCarIsUnlocked => DriftScoreManager.IsCarUnlocked(carIndex);

    private int GetCarCost(int index)
    {
        if (carCosts != null && index >= 0 && index < carCosts.Length)
            return Mathf.Max(0, carCosts[index]);
        return index == 0 ? 0 : 1000;
    }

    private void RefreshShopUI()
    {
        bool unlocked = SelectedCarIsUnlocked;
        if (pointsText != null) pointsText.text = DriftScoreManager.TotalScore.ToString();
        if (carPriceText != null) carPriceText.text = unlocked ? "Открыта" : $"Цена: {SelectedCarCost}";
        if (buyCarButton != null)
        {
            buyCarButton.gameObject.SetActive(!unlocked);
            buyCarButton.interactable = !unlocked;
            SetButtonText(buyCarButton, $"Купить за {SelectedCarCost}");
        }
        if (rewardedButton != null)
            rewardedButton.gameObject.SetActive(!unlocked && DriftScoreManager.TotalScore < SelectedCarCost);
    }

    private void SetShopMessage(string message)
    {
        if (shopMessageText != null) shopMessageText.text = message;
    }

    private void SetRewardedButtonVisible(bool visible)
    {
        if (rewardedButton == null) return;
        rewardedButton.gameObject.SetActive(visible);
        SetButtonText(rewardedButton, $"Смотреть рекламу (+{rewardedPoints})");
    }

    private static void SetButtonText(Button button, string value)
    {
        TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
        if (text != null) text.text = value;
    }

    private void ShowCar()
    {
        if (preview != null) Destroy(preview);
        if (previewPoint != null && carPrefabs != null && carPrefabs.Length > 0 && carPrefabs[carIndex] != null)
            preview = Instantiate(carPrefabs[carIndex], previewPoint.position, previewPoint.rotation, transform);
    }

    private void PrepareRewardedAd()
    {
        rewardedAdLoader = new RewardedAdLoader();
        LoadRewardedAd();
    }

    private void LoadRewardedAd()
    {
        if (rewardedAdLoader == null || rewardedAd != null) return;
        rewardedAdLoader.LoadAd(
            new AdRequest("demo-rewarded-yandex"),
            ad =>
            {
                rewardedAd = ad;
                if (waitingForRewardedAd) ShowRewardedAd();
            },
            error => Debug.LogWarning($"[WinterDrift] Rewarded ad failed to load: {error.Message}"));
    }

    private void ShowRewardedAd()
    {
        if (rewardedAd == null) return;

        RewardedAd ad = rewardedAd;
        rewardedAd = null;
        waitingForRewardedAd = false;
        rewardGranted = false;
        previousListenerVolume = AudioListener.volume;
        AudioListener.volume = 0f;
        ad.OnRewarded += OnRewarded;
        ad.OnAdDismissed += OnRewardedDismissed;
        ad.OnAdFailedToShow += OnRewardedFailedToShow;
        ad.Show();
#if UNITY_EDITOR
        GrantReward(rewardedPoints);
        CleanupRewardedAd(ad);
#endif
    }

    private void OnRewarded(object sender, Reward reward) => GrantReward(rewardedPoints);

    private void GrantReward(int amount)
    {
        if (rewardGranted) return;
        rewardGranted = true;
        DriftScoreManager.AddPoints(amount);
        Debug.Log($"[WinterDrift] Rewarded ad reward: +{amount} points. Total: {DriftScoreManager.TotalScore}");
        RefreshShopUI();
        if (mapSelectionPanel != null) mapSelectionPanel.RefreshShopUI();
    }

    private void OnRewardedDismissed(object sender, System.EventArgs args)
    {
        CleanupRewardedAd(sender as RewardedAd);
    }

    private void OnRewardedFailedToShow(object sender, AdFailureEventArgs args)
    {
        Debug.LogWarning($"[WinterDrift] Rewarded ad failed to show: {args.Message}");
        CleanupRewardedAd(sender as RewardedAd);
    }

    private void CleanupRewardedAd(RewardedAd ad)
    {
        if (ad != null)
        {
            ad.OnRewarded -= OnRewarded;
            ad.OnAdDismissed -= OnRewardedDismissed;
            ad.OnAdFailedToShow -= OnRewardedFailedToShow;
            ad.Destroy();
        }
        AudioListener.volume = previousListenerVolume;
        LoadRewardedAd();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!waitingForMap && hasEnteredRace)
        {
            // This selector survives the race scene. Rebind references to the
            // freshly loaded lobby objects so the next run can start normally.
            StartCoroutine(RebindLobbyAfterSceneLoaded());
            return;
        }
        StartCoroutine(SpawnAfterSceneAwake());
    }

    private IEnumerator RebindLobbyAfterSceneLoaded()
    {
        // Wait until all lobby UI objects have finished Awake/OnEnable.
        yield return null;
        RebindLobbyReferences();
        BindLobbyButtons();
        ShowCar();
    }

    private void RebindLobbyReferences()
    {
        if (mapSelectionPanel == null)
            mapSelectionPanel = FindFirstObjectByType<MapSelectionPanel>(FindObjectsInactive.Include);

        if (previewPoint == null)
        {
            GameObject previewObject = GameObject.Find("spawn");
            if (previewObject != null) previewPoint = previewObject.transform;
        }
    }

    private void BindLobbyButtons()
    {
        Button[] buttons = FindObjectsOfType<Button>(true);
        foreach (Button button in buttons)
        {
            if (button == null) continue;

            switch (button.gameObject.name)
            {
                case "play":
                    button.onClick.AddListener(Play);
                    break;
                case "next":
                    button.onClick.AddListener(NextCar);
                    break;
                case "prew":
                    button.onClick.AddListener(PreviousCar);
                    break;
                case "buycar":
                    button.onClick.AddListener(BuySelectedCar);
                    break;
                case "buymap":
                    button.onClick.AddListener(BuySelectedMap);
                    break;
                case "rewarded":
                case "reward":
                case "watchad":
                    button.onClick.AddListener(WatchRewardedAd);
                    break;
            }
        }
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

    private void OnDestroy()
    {
        if (rewardedAdLoader != null) rewardedAdLoader.CancelLoading();
        if (rewardedAd != null) rewardedAd.Destroy();
        if (instance == this) instance = null;
    }
}



