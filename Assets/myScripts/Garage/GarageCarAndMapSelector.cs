using System.Collections;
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
    [SerializeField] private int rewardedPoints = 1500;

    [Header("Shop UI - assign in Inspector")]
    [SerializeField] private TMP_Text pointsText;
    [SerializeField] private TMP_Text carPriceText;
    [SerializeField] private GameObject carPriceBackground;
    [SerializeField] private TMP_Text shopMessageText;
    [SerializeField] private Button buyCarButton;
    [SerializeField] private Button rewardedButton;
    [SerializeField] private Button resetPointsButton;

    private int carIndex;
    private GameObject preview;
    private static GarageCarAndMapSelector instance;
    private GameObject carToSpawn;
    private bool waitingForMap;
    private RewardedAdLoader rewardedAdLoader;
    private RewardedAd rewardedAd;
    private bool waitingForRewardedAd;
    private bool rewardGranted;
    private System.Action rewardedPointsCallback;
    private float previousListenerVolume = 1f;
    private CarTuningMenu comfortMenu;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            // Returning to the lobby loads a fresh selector whose Inspector references
            // point to the new scene UI. Replace the old persistent instance with the new
            // one so scene button callbacks and shop references stay valid.
            GarageCarAndMapSelector previous = instance;
            instance = this;
            carIndex = previous.carIndex;
            SceneManager.sceneLoaded -= previous.OnSceneLoaded;
            Destroy(previous.gameObject);
        }
        else
        {
            instance = this;
        }
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void Start()
    {
        YandexAdsConfig.ApplySdkPrivacySettings();
        if (buyCarButton != null) { buyCarButton.onClick.RemoveListener(BuySelectedCar); buyCarButton.onClick.AddListener(BuySelectedCar); }
        if (rewardedButton != null) { rewardedButton.onClick.RemoveListener(WatchRewardedAd); rewardedButton.onClick.AddListener(WatchRewardedAd); }
        if (resetPointsButton != null) { resetPointsButton.onClick.RemoveListener(ResetPointsForTests); resetPointsButton.onClick.AddListener(ResetPointsForTests); }
        ShowCar();
        if (YandexAdsConfig.HasStoredConsent) PrepareRewardedAd();
        else
        {
            YandexAdsConfig.ConsentResolved -= OnConsentResolved;
            YandexAdsConfig.ConsentResolved += OnConsentResolved;
        }
        RefreshShopUI();
        comfortMenu = gameObject.GetComponent<CarTuningMenu>();
        if (comfortMenu == null) comfortMenu = gameObject.AddComponent<CarTuningMenu>();
        comfortMenu.Initialize(this);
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
            SetShopMessage($"Машина закрыта. Купите её за {GetCarCost(carIndex)} очков.");
            RefreshShopUI();
            return;
        }

        mapSelectionPanel.Open(LoadSelectedMap);
    }

    private void LoadSelectedMap(MapDefinition map)
    {
        if (map == null) return;
        if (!DriftScoreManager.IsMapUnlocked(map))
        {
            Debug.Log($"Карта закрыта. Купите её за {map.unlockCost} очков.", this);
            return;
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
        StartCoroutine(LoadSceneAfterMusicFade(sceneName));
    }

    private IEnumerator LoadSceneAfterMusicFade(string sceneName)
    {
        if (MusicManager.Instance != null)
            yield return MusicManager.Instance.FadeOutForSceneTransition();

        SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
    }

    private void SelectCar(int direction)
    {
        if (carPrefabs == null || carPrefabs.Length == 0) return;
        carIndex = (carIndex + direction + carPrefabs.Length) % carPrefabs.Length;
        ShowCar();
        RefreshShopUI();
        if (comfortMenu != null) comfortMenu.RefreshUI();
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

    public void RequestRewardedPoints(System.Action onGranted)
    {
        rewardedPointsCallback = onGranted;
        WatchRewardedAd();
    }

    public void ResetPointsForTests()
    {
        DriftScoreManager.ResetPersistentPoints(1000);
        if (carPrefabs != null)
            for (int i = 0; i < carPrefabs.Length; i++)
            {
                DriftScoreManager.ResetCarUnlock(i);
                CarTuningManager.Reset(i);
            }
        if (mapSelectionPanel != null) mapSelectionPanel.ResetUnlocksForTests();
        ShowCar();
        SetShopMessage("Очки сброшены для теста.");
        RefreshShopUI();
        if (mapSelectionPanel != null) mapSelectionPanel.RefreshShopUI();
        if (comfortMenu != null) comfortMenu.RefreshUI();
    }

    public int SelectedCarIndex => carIndex;
    public int SelectedCarCost => GetCarCost(carIndex);
    public bool SelectedCarIsUnlocked => DriftScoreManager.IsCarUnlocked(carIndex);
    public int AvailableCarCount => carPrefabs == null ? 0 : carPrefabs.Length;
    public int TotalPoints => DriftScoreManager.TotalScore;
    public int RewardedPoints => rewardedPoints;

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
        if (carPriceText != null)
        {
            carPriceText.gameObject.SetActive(!unlocked);
            if (!unlocked) carPriceText.text = $"Цена: {SelectedCarCost}";
        }
        if (carPriceBackground != null)
            carPriceBackground.SetActive(!unlocked);
        if (shopMessageText != null && unlocked)
        {
            shopMessageText.text = string.Empty;
            shopMessageText.gameObject.SetActive(false);
        }
        else if (shopMessageText != null)
            shopMessageText.gameObject.SetActive(true);
        if (buyCarButton != null)
        {
            bool canBuy = !unlocked && DriftScoreManager.TotalScore >= SelectedCarCost;
            buyCarButton.gameObject.SetActive(canBuy);
            buyCarButton.interactable = canBuy;
        }
        if (rewardedButton != null)
            rewardedButton.gameObject.SetActive(!unlocked && DriftScoreManager.TotalScore < SelectedCarCost);
        if (comfortMenu != null) comfortMenu.RefreshUI();
    }

    private void SetShopMessage(string message)
    {
        if (shopMessageText != null) shopMessageText.text = message;
    }

    private void SetRewardedButtonVisible(bool visible)
    {
        if (rewardedButton == null) return;
        rewardedButton.gameObject.SetActive(visible);
    }

    private void ShowCar()
    {
        if (preview != null) Destroy(preview);
        if (previewPoint != null && carPrefabs != null && carPrefabs.Length > 0 && carPrefabs[carIndex] != null)
        {
            preview = Instantiate(carPrefabs[carIndex], previewPoint.position, previewPoint.rotation, transform);
            CarController previewCar = preview.GetComponentInChildren<CarController>();
            if (previewCar != null) previewCar.ApplyTuning(carIndex, carPrefabs.Length);
        }
    }

    public void RefreshSelectedCar()
    {
        ShowCar();
        RefreshShopUI();
        if (comfortMenu != null) comfortMenu.RefreshUI();
    }

    private void OnConsentResolved()
    {
        YandexAdsConfig.ConsentResolved -= OnConsentResolved;
        if (this == null) return;
        if (rewardedAdLoader == null) PrepareRewardedAd();
        else LoadRewardedAd();
    }

    private void PrepareRewardedAd()
    {
        rewardedAdLoader = new RewardedAdLoader();
        LoadRewardedAd();
    }

    private void LoadRewardedAd()
    {
        if (!YandexAdsConfig.HasStoredConsent) return;
        if (rewardedAdLoader == null || rewardedAd != null) return;
        string adUnitId = YandexAdsConfig.RewardedAdUnitId;
        if (string.IsNullOrEmpty(adUnitId))
        {
            Debug.LogWarning("[WinterDrift] Rewarded ad ID is empty. Fill Resources/YandexAdsConfig.asset.");
            waitingForRewardedAd = false;
            rewardedPointsCallback = null;
            return;
        }
        rewardedAdLoader.LoadAd(
            new AdRequest(adUnitId),
            ad =>
            {
                rewardedAd = ad;
                if (waitingForRewardedAd) ShowRewardedAd();
            },
            error =>
            {
                Debug.LogWarning($"[WinterDrift] Rewarded ad failed to load: {error.Message}");
                if (waitingForRewardedAd)
                {
                    waitingForRewardedAd = false;
                    rewardedPointsCallback = null;
                }
            });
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
        if (YandexAdsConfig.SimulateAdsInEditor)
        {
        GrantReward(rewardedPoints);
        CleanupRewardedAd(ad);
        }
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
        System.Action callback = rewardedPointsCallback;
        rewardedPointsCallback = null;
        if (callback != null) callback();
    }

    private void OnRewardedDismissed(object sender, System.EventArgs args)
    {
        if (!rewardGranted) rewardedPointsCallback = null;
        CleanupRewardedAd(sender as RewardedAd);
    }

    private void OnRewardedFailedToShow(object sender, AdFailureEventArgs args)
    {
        Debug.LogWarning($"[WinterDrift] Rewarded ad failed to show: {args.Message}");
        rewardedPointsCallback = null;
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
        if (carController != null)
            carController.ApplyTuning(carIndex, carPrefabs.Length);
        if (carController != null && GameController.Instance != null)
            GameController.Instance.SetPlayerCar(carController);
        waitingForMap = false;
        if (preview != null) Destroy(preview);
        preview = null;
    }

    private void OnDestroy()
    {
        YandexAdsConfig.ConsentResolved -= OnConsentResolved;
        if (rewardedAdLoader != null) rewardedAdLoader.CancelLoading();
        if (rewardedAd != null) rewardedAd.Destroy();
        if (instance == this) instance = null;
    }
}



