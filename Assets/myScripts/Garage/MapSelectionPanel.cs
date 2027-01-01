using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Simple map picker with Inspector references and public button methods.</summary>
public sealed class MapSelectionPanel : MonoBehaviour
{
    [Header("Maps")]
    [SerializeField] private MapDefinition[] maps;

    [Header("UI")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private Image previewImage;
    [SerializeField] private Image transitionImage;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;

    [Header("Shop UI - assign in Inspector")]
    [SerializeField] private TMP_Text pointsText;
    [SerializeField] private TMP_Text priceText;
    [SerializeField] private GameObject mapPriceBackground;
    [SerializeField] private TMP_Text shopMessageText;
    [SerializeField] private Button buyButton;
    [SerializeField] private Button rewardedButton;
    [SerializeField] private Button resetPointsButton;

    [Header("Hide while map picker is open")]
    [SerializeField] private GameObject[] objectsToHideWhileOpen;

    [Header("Animation")]
    [SerializeField, Min(0.05f)] private float transitionDuration = 0.28f;
    [SerializeField, Min(0f)] private float slideDistance = 160f;

    private int selectedIndex;
    private Coroutine transitionRoutine;
    private Action<MapDefinition> onConfirmed;
    private bool[] hiddenObjectsPreviousState;

    public MapDefinition SelectedMap => GetSelectedMap();

    public void BuySelectedMap()
    {
        bool purchased = DriftScoreManager.PurchaseMap(GetSelectedMap());
        if (!purchased)
        {
            if (shopMessageText != null) shopMessageText.text = "Не хватает очков. Посмотрите рекламу, чтобы получить очки.";
            if (rewardedButton != null)
            {
                rewardedButton.gameObject.SetActive(true);
            }
        }
        else if (shopMessageText != null) shopMessageText.text = string.Empty;
        ShowSelected();
        RefreshShopUI();
    }

    public void RefreshShopUI()
    {
        MapDefinition map = GetSelectedMap();
        if (map == null) return;
        bool unlocked = DriftScoreManager.IsMapUnlocked(map);
        if (pointsText != null) pointsText.text = DriftScoreManager.TotalScore.ToString();
        if (priceText != null)
        {
            priceText.gameObject.SetActive(!unlocked);
            if (!unlocked) priceText.text = $"Цена: {map.unlockCost}";
        }
        if (mapPriceBackground != null)
            mapPriceBackground.SetActive(!unlocked);
        if (shopMessageText != null && unlocked)
        {
            shopMessageText.text = string.Empty;
            shopMessageText.gameObject.SetActive(false);
        }
        else if (shopMessageText != null)
            shopMessageText.gameObject.SetActive(true);
        if (buyButton != null)
        {
            bool canBuy = !unlocked && DriftScoreManager.TotalScore >= map.unlockCost;
            buyButton.gameObject.SetActive(canBuy);
            buyButton.interactable = canBuy;
        }
        if (rewardedButton != null)
            rewardedButton.gameObject.SetActive(!unlocked && DriftScoreManager.TotalScore < map.unlockCost);
    }

    private void Awake()
    {
        // The first map in the Inspector list is always the starter map.
        if (maps != null && maps.Length > 0 && maps[0] != null)
        {
            maps[0].unlockedByDefault = true;
            maps[0].unlockCost = 0;
        }
        if (panelRoot != null) panelRoot.SetActive(false);
        if (buyButton != null) { buyButton.onClick.RemoveListener(BuySelectedMap); buyButton.onClick.AddListener(BuySelectedMap); }
        if (resetPointsButton != null) { resetPointsButton.onClick.RemoveListener(ResetPointsForTests); resetPointsButton.onClick.AddListener(ResetPointsForTests); }
        if (rewardedButton != null) { rewardedButton.onClick.RemoveListener(WatchRewardedAd); rewardedButton.onClick.AddListener(WatchRewardedAd); }
    }

    public void Open(Action<MapDefinition> confirmed)
    {
        onConfirmed = confirmed;
        if (maps == null || maps.Length == 0)
        {
            Debug.LogError("MapSelectionPanel: add MapDefinition assets to Maps in the Inspector.", this);
            return;
        }

        selectedIndex = Mathf.Clamp(selectedIndex, 0, maps.Length - 1);
        SetOldMenuObjectsVisible(false);
        if (panelRoot != null) panelRoot.SetActive(true);
        ShowSelected();
    }

    public void PreviousMap() => Select(-1);
    public void NextMap() => Select(1);

    public void ConfirmMap()
    {
        MapDefinition map = GetSelectedMap();
        if (map == null) return;
        if (!DriftScoreManager.IsMapUnlocked(map))
        {
            SetShopMessage($"Карта закрыта. Купите её за {map.unlockCost} очков.");
            SetRewardedButtonVisible(DriftScoreManager.TotalScore < map.unlockCost);
            return;
        }
        onConfirmed?.Invoke(map);
    }

    public void CloseMap()
    {
        if (panelRoot != null) panelRoot.SetActive(false);
        SetOldMenuObjectsVisible(true);
    }

    private void SetOldMenuObjectsVisible(bool visible)
    {
        if (objectsToHideWhileOpen == null) return;

        if (!visible)
        {
            hiddenObjectsPreviousState = new bool[objectsToHideWhileOpen.Length];
            for (int i = 0; i < objectsToHideWhileOpen.Length; i++)
            {
                GameObject target = objectsToHideWhileOpen[i];
                if (target == null) continue;
                hiddenObjectsPreviousState[i] = target.activeSelf;
                target.SetActive(false);
            }
            return;
        }

        if (hiddenObjectsPreviousState == null) return;
        for (int i = 0; i < objectsToHideWhileOpen.Length; i++)
        {
            GameObject target = objectsToHideWhileOpen[i];
            if (target != null && i < hiddenObjectsPreviousState.Length)
                target.SetActive(hiddenObjectsPreviousState[i]);
        }
        hiddenObjectsPreviousState = null;
    }

    private void Select(int direction)
    {
        if (maps == null || maps.Length == 0 || transitionRoutine != null) return;

        int oldIndex = selectedIndex;
        selectedIndex = (selectedIndex + direction + maps.Length) % maps.Length;
        if (maps[oldIndex] == null || maps[selectedIndex] == null)
        {
            ShowSelected();
            return;
        }

        transitionRoutine = StartCoroutine(AnimateChange(maps[selectedIndex], direction));
    }

    private IEnumerator AnimateChange(MapDefinition nextMap, int direction)
    {
        if (previewImage == null || transitionImage == null)
        {
            ShowSelected();
            transitionRoutine = null;
            yield break;
        }

        transitionImage.sprite = nextMap.preview;
        transitionImage.enabled = nextMap.preview != null;
        transitionImage.color = Color.white;
        transitionImage.rectTransform.anchoredPosition = new Vector2(direction * slideDistance, 0f);
        previewImage.rectTransform.anchoredPosition = Vector2.zero;

        float time = 0f;
        while (time < transitionDuration)
        {
            time += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / transitionDuration));
            previewImage.rectTransform.anchoredPosition = Vector2.Lerp(Vector2.zero, new Vector2(-direction * slideDistance, 0f), t);
            transitionImage.rectTransform.anchoredPosition = Vector2.Lerp(new Vector2(direction * slideDistance, 0f), Vector2.zero, t);
            float smear = Mathf.Sin(t * Mathf.PI) * 0.18f;
            transitionImage.color = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Lerp(0.2f, 1f, t) + smear));
            yield return null;
        }

        ShowSelected();
        transitionRoutine = null;
    }

    private void ShowSelected()
    {
        MapDefinition map = GetSelectedMap();
        if (map == null) return;

        if (previewImage != null)
        {
            previewImage.sprite = map.preview;
            previewImage.enabled = map.preview != null;
            previewImage.color = DriftScoreManager.IsMapUnlocked(map)
                ? Color.white
                : new Color(0.35f, 0.35f, 0.35f, 1f);
            previewImage.rectTransform.anchoredPosition = Vector2.zero;
        }
        if (transitionImage != null) transitionImage.enabled = false;
        if (titleText != null) titleText.text = map.displayName;
        if (descriptionText != null)
            descriptionText.text = DriftScoreManager.IsMapUnlocked(map)
                ? map.description
                : $"{map.description}\nОткрыть за {map.unlockCost} очков";
        RefreshShopUI();
    }

    private void SetShopMessage(string message)
    {
        if (shopMessageText != null)
        {
            shopMessageText.gameObject.SetActive(!string.IsNullOrEmpty(message));
            shopMessageText.text = message;
        }
    }

    private void SetRewardedButtonVisible(bool visible)
    {
        if (rewardedButton == null) return;
        rewardedButton.gameObject.SetActive(visible);
    }

    public void ResetPointsForTests()
    {
        GarageCarAndMapSelector selector = FindFirstObjectByType<GarageCarAndMapSelector>();
        if (selector != null) selector.ResetPointsForTests();
        else
        {
            DriftScoreManager.ResetPersistentPoints(1000);
            ResetUnlocksForTests();
            if (shopMessageText != null) shopMessageText.text = "Прогресс сброшен для теста.";
            RefreshShopUI();
        }
    }

    public void ResetUnlocksForTests()
    {
        if (maps == null) return;
        foreach (MapDefinition map in maps)
            DriftScoreManager.ResetMapUnlock(map);
        PlayerPrefs.Save();
    }

    public void WatchRewardedAd()
    {
        GarageCarAndMapSelector selector = FindFirstObjectByType<GarageCarAndMapSelector>();
        if (selector != null) selector.WatchRewardedAd();
    }

    public void ShowAdUnavailable(string message = "??????? ??????????. ?????????? ?????.")
    {
        SetShopMessage(message);
        SetRewardedButtonVisible(true);
    }

    private MapDefinition GetSelectedMap()
    {
        if (maps == null || maps.Length == 0) return null;
        for (int i = 0; i < maps.Length; i++)
        {
            int current = (selectedIndex + i) % maps.Length;
            if (maps[current] != null)
            {
                selectedIndex = current;
                return maps[current];
            }
        }
        return null;
    }
}
