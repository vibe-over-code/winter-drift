using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Garage tuning panel: shows and sells the persistent per-car upgrades.</summary>
public sealed class CarTuningMenu : MonoBehaviour
{
    private const int StatCount = 3;
    private const float PanelWidth = 1240f;
    private const float PanelHeight = 840f;
    private const float RevealDuration = 0.22f;

    private static readonly CarTuningStat[] StatOrder =
    {
        CarTuningStat.Acceleration,
        CarTuningStat.TopSpeed,
        CarTuningStat.Handling
    };

    private static readonly string[] StatTitles =
    {
        "УСКОРЕНИЕ",
        "МАКСИМАЛЬНАЯ СКОРОСТЬ",
        "УПРАВЛЯЕМОСТЬ"
    };

    private static readonly string[] StatIconNames =
    {
        "icon_bolt",
        "icon_arrow_up",
        "icon_quality"
    };

    private static readonly Color IceWhite = new Color(0.95f, 0.985f, 1f, 1f);
    private static readonly Color IceCyan = new Color(0.68f, 0.93f, 1f, 1f);
    private static readonly Color IceMuted = new Color(0.62f, 0.82f, 0.95f, 1f);
    private static readonly Color Gold = new Color(1f, 0.86f, 0.5f, 1f);
    private static readonly Color GoldSoft = new Color(1f, 0.9f, 0.66f, 1f);
    private static readonly Color DarkText = new Color(0.03f, 0.09f, 0.15f, 1f);
    private static readonly Color GlassDark = new Color(0.06f, 0.15f, 0.28f, 0.92f);
    private static readonly Color CardFill = new Color(0.07f, 0.17f, 0.29f, 0.82f);
    private static readonly Color CardOutline = new Color(0.5f, 0.82f, 1f, 0.3f);
    private static readonly Color WarningText = new Color(1f, 0.72f, 0.55f, 1f);

    private GarageCarAndMapSelector selector;
    private GameObject root;
    private GameObject modal;
    private RectTransform panelRect;
    private CanvasGroup panelGroup;
    private GameObject mapWindow;

    private TMP_FontAsset bodyFont;
    private TMP_FontAsset titleFont;
    private TMP_FontAsset numberFont;

    private Sprite round8;
    private Sprite round16;
    private Sprite roundOutline16;
    private Sprite round24;
    private Sprite roundOutline24;
    private Sprite buttonCyan;
    private Sprite buttonGold;
    private Sprite iconStar;
    private Sprite iconClose;
    private Sprite[] statIcons;

    private TMP_Text carLabel;
    private TMP_Text pointsLabel;
    private TMP_Text footerMessage;
    private readonly TMP_Text[] levelLabels = new TMP_Text[StatCount];
    private readonly TMP_Text[] bonusLabels = new TMP_Text[StatCount];
    private readonly TMP_Text[] buttonLabels = new TMP_Text[StatCount];
    private readonly Image[] upgradeImages = new Image[StatCount];
    private readonly Image[][] pips = new Image[StatCount][];
    private readonly Button[] upgradeButtons = new Button[StatCount];

    private GameObject adOffer;
    private TMP_Text adOfferText;
    private TMP_Text adOfferConfirmLabel;
    private CarTuningStat pendingAdStat;

    private float nextRefresh;
    private float revealStart = -1f;
    private string statusMessage = string.Empty;
    private float statusMessageUntil;
    private Color statusMessageColor = IceCyan;

    public void Initialize(GarageCarAndMapSelector owner)
    {
        selector = owner;
        EnsureBuilt();
        RefreshUI();
    }

    private void Update()
    {
        if (selector == null) return;
        if (root == null && IsGarageScene()) EnsureBuilt();
        if (!IsGarageScene() || root == null) return;

        if (mapWindow == null && root.transform.parent != null)
        {
            Transform found = root.transform.parent.Find("mapselect_window");
            if (found != null) mapWindow = found.gameObject;
        }

        bool mapOpen = mapWindow != null && mapWindow.activeInHierarchy;
        if (root.activeSelf == mapOpen)
            root.SetActive(!mapOpen);
        if (mapOpen && modal != null && modal.activeSelf)
            ClosePanel();

        AnimateReveal();

        if (modal != null && modal.activeSelf && Time.unscaledTime >= nextRefresh)
        {
            nextRefresh = Time.unscaledTime + 0.25f;
            RefreshUI();
        }
    }

    public void TogglePanel()
    {
        EnsureBuilt();
        if (modal == null) return;
        if (modal.activeSelf) ClosePanel();
        else OpenPanel();
    }

    public void OpenPanel()
    {
        EnsureBuilt();
        if (modal == null) return;
        statusMessage = string.Empty;
        CloseAdOffer();
        modal.SetActive(true);
        StartReveal();
        RefreshUI();
    }

    public void ClosePanel()
    {
        CloseAdOffer();
        if (modal != null) modal.SetActive(false);
        revealStart = -1f;
    }

    public void RefreshUI()
    {
        if (selector == null) return;

        int carIndex = selector.SelectedCarIndex;
        int points = selector.TotalPoints;
        bool unlocked = selector.SelectedCarIsUnlocked;

        if (carLabel != null)
        {
            string state = unlocked ? "ДОСТУПНА" : "ЗАКРЫТА";
            carLabel.text = $"МАШИНА {carIndex + 1}/{Mathf.Max(1, selector.AvailableCarCount)}  •  {state}";
            carLabel.color = unlocked ? IceMuted : GoldSoft;
        }
        if (pointsLabel != null) pointsLabel.text = points.ToString();

        for (int i = 0; i < StatCount; i++)
        {
            CarTuningStat stat = StatOrder[i];
            int level = CarTuningManager.GetLevel(carIndex, stat);
            bool maxed = level >= CarTuningManager.MaxLevel;
            int cost = CarTuningManager.GetUpgradeCost(carIndex, stat);
            bool canBuy = unlocked && !maxed && points >= cost;

            if (levelLabels[i] != null)
                levelLabels[i].text = $"УРОВЕНЬ {level} / {CarTuningManager.MaxLevel}";

            if (bonusLabels[i] != null)
            {
                float bonus = CarTuningManager.GetBonusForLevel(level);
                bonusLabels[i].text = $"БОНУС +{Mathf.RoundToInt(bonus * 100f)}%";
                bonusLabels[i].color = level > 0 ? GoldSoft : IceMuted;
            }

            if (pips[i] != null)
            {
                for (int p = 0; p < pips[i].Length; p++)
                {
                    if (pips[i][p] == null) continue;
                    pips[i][p].color = p < level
                        ? (maxed ? Gold : IceCyan)
                        : new Color(0.12f, 0.2f, 0.3f, 0.95f);
                }
            }

            if (upgradeButtons[i] != null)
                upgradeButtons[i].interactable = unlocked && !maxed;

            if (upgradeImages[i] != null)
                upgradeImages[i].color = (canBuy || maxed) ? Color.white : new Color(1f, 0.9f, 0.74f, 0.95f);

            if (buttonLabels[i] != null)
            {
                if (!unlocked) buttonLabels[i].text = "КУПИТЕ МАШИНУ";
                else if (maxed) buttonLabels[i].text = "МАКСИМУМ";
                else if (canBuy) buttonLabels[i].text = $"УЛУЧШИТЬ   {cost}";
                else buttonLabels[i].text = $"НЕ ХВАТАЕТ   {Mathf.Max(0, cost - points)}";
            }
        }

        if (footerMessage != null)
        {
            if (Time.unscaledTime < statusMessageUntil && !string.IsNullOrEmpty(statusMessage))
            {
                footerMessage.text = statusMessage;
                footerMessage.color = statusMessageColor;
            }
            else
            {
                footerMessage.text = string.Empty;
            }
        }
    }

    private void UpgradeStat(CarTuningStat stat)
    {
        if (selector == null) return;
        int carIndex = selector.SelectedCarIndex;
        if (!selector.SelectedCarIsUnlocked)
        {
            ShowStatus("Сначала купите этот автомобиль", WarningText);
            return;
        }
        if (CarTuningManager.IsMaxed(carIndex, stat)) return;

        int cost = CarTuningManager.GetUpgradeCost(carIndex, stat);
        if (selector.TotalPoints < cost)
        {
            ShowAdOffer(stat, cost);
            return;
        }

        int nextLevel = CarTuningManager.GetLevel(carIndex, stat) + 1;
        if (CarTuningManager.TryUpgrade(carIndex, stat))
        {
            ShowStatus($"Установлено: {GetStatTitle(stat)} — уровень {nextLevel}", Gold);
            selector.RefreshSelectedCar();
            RefreshUI();
        }
        else
        {
            ShowAdOffer(stat, cost);
        }
    }

    private void ShowAdOffer(CarTuningStat stat, int cost)
    {
        if (adOffer == null || selector == null) return;
        pendingAdStat = stat;
        int missing = Mathf.Max(0, cost - selector.TotalPoints);
        if (adOfferText != null)
        {
            adOfferText.text = $"Не хватает {missing} очков.\nПосмотреть рекламу и получить +{selector.RewardedPoints} очков?";
        }
        if (adOfferConfirmLabel != null)
            adOfferConfirmLabel.text = $"СМОТРЕТЬ  +{selector.RewardedPoints}";
        adOffer.SetActive(true);
    }

    private void CloseAdOffer()
    {
        if (adOffer != null) adOffer.SetActive(false);
    }

    private void ConfirmAdOffer()
    {
        if (selector == null) return;
        CloseAdOffer();
        selector.RequestRewardedPoints(() =>
        {
            if (this == null || selector == null) return;
            RefreshUI();
            ShowStatus($"Начислено +{selector.RewardedPoints} очков", Gold);
        });
    }

    private void ShowStatus(string message, Color color)
    {
        statusMessage = message;
        statusMessageColor = color;
        statusMessageUntil = Time.unscaledTime + 2.5f;
    }

    private static string GetStatTitle(CarTuningStat stat)
    {
        int index = System.Array.IndexOf(StatOrder, stat);
        return index >= 0 ? StatTitles[index] : stat.ToString();
    }

    private void EnsureBuilt()
    {
        if (root != null || !IsGarageScene()) return;
        Canvas canvas = null;
        GameObject canvasObject = GameObject.Find("Canvas");
        if (canvasObject != null) canvas = canvasObject.GetComponent<Canvas>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        CacheThemeAssets();
        Transform canvasTransform = canvas.transform;

        root = new GameObject("CarTuningUI", typeof(RectTransform));
        root.layer = 5;
        root.transform.SetParent(canvasTransform, false);
        Stretch(root.GetComponent<RectTransform>());
        root.transform.SetAsLastSibling();

        BuildOpenButton(root.transform);

        modal = new GameObject("TuningModal", typeof(RectTransform));
        modal.layer = 5;
        modal.transform.SetParent(root.transform, false);
        Stretch(modal.GetComponent<RectTransform>());
        BuildModal(modal.transform);
        modal.SetActive(false);

        if (mapWindow == null)
        {
            Transform found = canvasTransform.Find("mapselect_window");
            if (found != null) mapWindow = found.gameObject;
        }
    }

    private void CacheThemeAssets()
    {
        bodyFont = null;
        titleFont = null;
        numberFont = null;
        TMP_Text[] sceneTexts = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < sceneTexts.Length; i++)
        {
            TMP_Text text = sceneTexts[i];
            if (text == null || text.font == null) continue;
            string fontName = text.font.name.ToLowerInvariant();
            if (bodyFont == null && fontName.Contains("roboto")) bodyFont = text.font;
            if (titleFont == null && fontName.Contains("rubik")) titleFont = text.font;
            if (numberFont == null && fontName.Contains("snowburst")) numberFont = text.font;
        }
        if (bodyFont == null) bodyFont = TMP_Settings.defaultFontAsset;
        if (titleFont == null) titleFont = bodyFont;
        if (numberFont == null) numberFont = bodyFont;

        round8 = LoadSprite("UI_Round8");
        round16 = LoadSprite("UI_Round16");
        roundOutline16 = LoadSprite("UI_RoundOutline16");
        round24 = LoadSprite("UI_Round24");
        roundOutline24 = LoadSprite("UI_RoundOutline24");
        buttonCyan = LoadSprite("UI_ButtonCyan");
        buttonGold = LoadSprite("UI_ButtonGold");
        iconStar = LoadSprite("icon_star");
        iconClose = LoadSprite("icon_close");
        statIcons = new Sprite[StatIconNames.Length];
        for (int i = 0; i < StatIconNames.Length; i++)
            statIcons[i] = LoadSprite(StatIconNames[i]);
    }

    private static Sprite LoadSprite(string name)
    {
        return Resources.Load<Sprite>("TuningUI/" + name);
    }

    private void BuildOpenButton(Transform parent)
    {
        Image background = CreateImage(parent, "TuningOpenButton", round16, GlassDark, true, true);
        RectTransform rect = background.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-36f, 276f);
        rect.sizeDelta = new Vector2(230f, 64f);

        Image outline = CreateImage(background.transform, "Outline", roundOutline16, new Color(0.56f, 0.86f, 1f, 0.36f), true, false);
        Stretch(outline.rectTransform);

        Image icon = CreateImage(background.transform, "Icon", LoadSprite("icon_bolt"), Gold, false, false);
        icon.preserveAspect = true;
        rect = icon.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(34f, 0f);
        rect.sizeDelta = new Vector2(28f, 28f);

        TMP_Text label = CreateText(background.transform, "Label", "ТЮНИНГ", bodyFont, 24f, IceWhite, TextAlignmentOptions.Center, 1f);
        Stretch(label.rectTransform);
        label.rectTransform.offsetMin = new Vector2(54f, 0f);
        label.rectTransform.offsetMax = new Vector2(-12f, 0f);

        Button button = background.gameObject.AddComponent<Button>();
        ApplyButtonColors(button, background, Color.white, new Color(0.95f, 0.99f, 1f, 1f), new Color(0.72f, 0.9f, 1f, 1f));
        button.onClick.AddListener(TogglePanel);
    }

    private void BuildModal(Transform parent)
    {
        Image backdrop = CreateImage(parent, "Backdrop", null, new Color(0.01f, 0.035f, 0.075f, 0.78f), false, true);
        Stretch(backdrop.rectTransform);
        Button backdropButton = backdrop.gameObject.AddComponent<Button>();
        backdropButton.transition = Selectable.Transition.None;
        backdropButton.navigation = new Navigation { mode = Navigation.Mode.None };
        backdropButton.onClick.AddListener(ClosePanel);

        Image panelImage = CreateImage(parent, "Panel", null, Color.white, false, true);
        panelRect = panelImage.rectTransform;
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(PanelWidth, PanelHeight);
        panelGroup = panelImage.gameObject.AddComponent<CanvasGroup>();

        Material frostMaterial = TryCreateFrostMaterial();
        if (frostMaterial != null)
        {
            panelImage.sprite = null;
            panelImage.color = Color.white;
            panelImage.material = frostMaterial;
            panelImage.gameObject.AddComponent<WinterPanelSurface>();
        }
        else
        {
            panelImage.sprite = round24;
            panelImage.color = new Color(0.045f, 0.11f, 0.2f, 0.98f);
            if (round24 != null && round24.border.sqrMagnitude > 0f)
            {
                panelImage.type = Image.Type.Sliced;
                panelImage.pixelsPerUnitMultiplier = 1f;
            }
            Image outline = CreateImage(panelImage.transform, "Outline", roundOutline24, CardOutline, true, false);
            Stretch(outline.rectTransform);
        }

        Transform panel = panelImage.transform;

        TMP_Text title = CreateText(panel, "Title", "ТЮНИНГ", titleFont, 56f, IceWhite, TextAlignmentOptions.Center, 2f);
        PlaceTopCenter(title.rectTransform, 0f, 18f, 620f, 70f);

        carLabel = CreateText(panel, "CarLabel", "МАШИНА", bodyFont, 24f, IceMuted, TextAlignmentOptions.Center, 1f);
        PlaceTopCenter(carLabel.rectTransform, 0f, 90f, 760f, 34f);

        BuildPointsPill(panel);
        BuildCloseX(panel);

        for (int i = 0; i < StatCount; i++)
            BuildStatCard(panel, i, 142f + i * (164f + 16f));

        footerMessage = CreateText(panel, "FooterMessage", string.Empty, bodyFont, 24f, Gold, TextAlignmentOptions.Center, 0.5f);
        PlaceTopCenter(footerMessage.rectTransform, 0f, 686f, 1100f, 36f);

        Button closeButton = CreateTextButton(panel, "CloseButton", "ЗАКРЫТЬ", buttonCyan, 28f, DarkText, 300f, 68f);
        RectTransform closeRect = closeButton.GetComponent<RectTransform>();
        closeRect.anchorMin = closeRect.anchorMax = new Vector2(0.5f, 1f);
        closeRect.pivot = new Vector2(0.5f, 1f);
        closeRect.anchoredPosition = new Vector2(0f, -734f);
        closeRect.sizeDelta = new Vector2(300f, 68f);
        closeButton.onClick.AddListener(ClosePanel);

        BuildAdOffer(parent);
    }

    private void BuildAdOffer(Transform parent)
    {
        adOffer = new GameObject("AdOffer", typeof(RectTransform));
        adOffer.layer = 5;
        adOffer.transform.SetParent(parent, false);
        Stretch(adOffer.GetComponent<RectTransform>());
        adOffer.transform.SetAsLastSibling();

        Image dim = CreateImage(adOffer.transform, "Backdrop", null, new Color(0.005f, 0.02f, 0.05f, 0.82f), false, true);
        Stretch(dim.rectTransform);
        Button dimButton = dim.gameObject.AddComponent<Button>();
        dimButton.transition = Selectable.Transition.None;
        dimButton.navigation = new Navigation { mode = Navigation.Mode.None };
        dimButton.onClick.AddListener(CloseAdOffer);

        Image card = CreateImage(adOffer.transform, "Card", round24, new Color(0.045f, 0.11f, 0.21f, 0.98f), true, true);
        RectTransform cardRect = card.rectTransform;
        cardRect.anchorMin = cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = Vector2.zero;
        cardRect.sizeDelta = new Vector2(820f, 420f);
        Image cardOutline = CreateImage(card.transform, "Outline", roundOutline24, new Color(1f, 0.84f, 0.5f, 0.45f), true, false);
        Stretch(cardOutline.rectTransform);

        TMP_Text title = CreateText(card.transform, "Title", "НЕ ХВАТАЕТ ОЧКОВ", titleFont, 36f, IceWhite, TextAlignmentOptions.Center, 1f);
        PlaceTopCenter(title.rectTransform, 0f, 30f, 720f, 52f);

        adOfferText = CreateText(card.transform, "Body", string.Empty, bodyFont, 26f, IceMuted, TextAlignmentOptions.Center);
        PlaceTopCenter(adOfferText.rectTransform, 0f, 98f, 680f, 110f);
        adOfferText.textWrappingMode = TextWrappingModes.Normal;
        adOfferText.overflowMode = TextOverflowModes.Overflow;

        Button cancelButton = CreateTextButton(card.transform, "CancelButton", "ОТМЕНА", buttonCyan, 24f, DarkText, 210f, 68f);
        RectTransform cancelRect = cancelButton.GetComponent<RectTransform>();
        cancelRect.anchorMin = cancelRect.anchorMax = new Vector2(0.5f, 1f);
        cancelRect.pivot = new Vector2(0.5f, 1f);
        cancelRect.anchoredPosition = new Vector2(-195f, -300f);
        cancelRect.sizeDelta = new Vector2(210f, 68f);
        cancelButton.onClick.AddListener(CloseAdOffer);

        Button watchButton = CreateTextButton(card.transform, "WatchButton", "СМОТРЕТЬ  +1500", buttonGold, 24f, new Color(0.07f, 0.09f, 0.16f, 1f), 360f, 68f);
        RectTransform watchRect = watchButton.GetComponent<RectTransform>();
        watchRect.anchorMin = watchRect.anchorMax = new Vector2(0.5f, 1f);
        watchRect.pivot = new Vector2(0.5f, 1f);
        watchRect.anchoredPosition = new Vector2(95f, -300f);
        watchRect.sizeDelta = new Vector2(360f, 68f);
        watchButton.onClick.AddListener(ConfirmAdOffer);
        adOfferConfirmLabel = watchButton.GetComponentInChildren<TMP_Text>();

        adOffer.SetActive(false);
    }

    private Material TryCreateFrostMaterial()
    {
        Shader shader = Shader.Find("WinterDrift/UI/FrostedGlassPanel");
        if (shader == null) return null;
        Material material = new Material(shader);
        material.name = "M_FrostedPanel_Tuning_Runtime";
        material.SetVector("_RectSize", new Vector4(PanelWidth, PanelHeight, 0f, 0f));
        material.SetFloat("_CornerRadius", 52f);
        return material;
    }

    private void BuildPointsPill(Transform parent)
    {
        Image background = CreateImage(parent, "PointsPill", round16, GlassDark, true, false);
        RectTransform rect = background.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-108f, -30f);
        rect.sizeDelta = new Vector2(210f, 60f);

        Image outline = CreateImage(background.transform, "Outline", roundOutline16, new Color(1f, 0.84f, 0.5f, 0.45f), true, false);
        Stretch(outline.rectTransform);

        Image star = CreateImage(background.transform, "Star", iconStar, Gold, false, false);
        star.preserveAspect = true;
        rect = star.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(34f, 0f);
        rect.sizeDelta = new Vector2(30f, 30f);

        pointsLabel = CreateText(background.transform, "Points", "0", numberFont, 36f, GoldSoft, TextAlignmentOptions.MidlineLeft);
        Stretch(pointsLabel.rectTransform);
        pointsLabel.rectTransform.offsetMin = new Vector2(62f, 0f);
        pointsLabel.rectTransform.offsetMax = new Vector2(-14f, 0f);
    }

    private void BuildCloseX(Transform parent)
    {
        Image background = CreateImage(parent, "CloseX", round16, GlassDark, true, true);
        RectTransform rect = background.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-28f, -28f);
        rect.sizeDelta = new Vector2(64f, 64f);

        Image outline = CreateImage(background.transform, "Outline", roundOutline16, new Color(0.56f, 0.86f, 1f, 0.4f), true, false);
        Stretch(outline.rectTransform);

        Image icon = CreateImage(background.transform, "Icon", iconClose, IceWhite, false, false);
        icon.preserveAspect = true;
        rect = icon.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(26f, 26f);

        Button button = background.gameObject.AddComponent<Button>();
        ApplyButtonColors(button, background, Color.white, new Color(0.95f, 0.99f, 1f, 1f), new Color(0.72f, 0.9f, 1f, 1f));
        button.onClick.AddListener(ClosePanel);
    }

    private void BuildStatCard(Transform parent, int index, float top)
    {
        Image card = CreateImage(parent, "StatCard" + index, round16, CardFill, true, false);
        RectTransform cardRect = card.rectTransform;
        cardRect.anchorMin = cardRect.anchorMax = new Vector2(0f, 1f);
        cardRect.pivot = new Vector2(0f, 1f);
        cardRect.anchoredPosition = new Vector2(40f, -top);
        cardRect.sizeDelta = new Vector2(1160f, 164f);

        Image cardOutline = CreateImage(card.transform, "Outline", roundOutline16, CardOutline, true, false);
        Stretch(cardOutline.rectTransform);

        Image iconPlate = CreateImage(card.transform, "IconPlate", round16, new Color(0.1f, 0.26f, 0.42f, 0.78f), true, false);
        RectTransform iconRect = iconPlate.rectTransform;
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, 1f);
        iconRect.pivot = new Vector2(0f, 1f);
        iconRect.anchoredPosition = new Vector2(26f, -42f);
        iconRect.sizeDelta = new Vector2(80f, 80f);

        Image iconOutline = CreateImage(iconPlate.transform, "Outline", roundOutline16, new Color(0.56f, 0.86f, 1f, 0.35f), true, false);
        Stretch(iconOutline.rectTransform);

        Sprite iconSprite = statIcons != null && index < statIcons.Length ? statIcons[index] : null;
        Image icon = CreateImage(iconPlate.transform, "Icon", iconSprite, index == 2 ? IceCyan : Gold, false, false);
        icon.preserveAspect = true;
        RectTransform iconInnerRect = icon.rectTransform;
        iconInnerRect.anchorMin = iconInnerRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconInnerRect.pivot = new Vector2(0.5f, 0.5f);
        iconInnerRect.anchoredPosition = Vector2.zero;
        iconInnerRect.sizeDelta = new Vector2(42f, 42f);

        TMP_Text title = CreateText(card.transform, "Title", StatTitles[index], bodyFont, 32f, IceWhite, TextAlignmentOptions.MidlineLeft, 0.5f);
        PlaceTopLeft(title.rectTransform, 132f, 22f, 640f, 48f);

        levelLabels[index] = CreateText(card.transform, "Level", "УРОВЕНЬ 0 / 4", bodyFont, 22f, IceCyan, TextAlignmentOptions.MidlineLeft, 0.5f);
        PlaceTopLeft(levelLabels[index].rectTransform, 132f, 82f, 280f, 32f);

        bonusLabels[index] = CreateText(card.transform, "Bonus", "БОНУС +0%", bodyFont, 22f, IceMuted, TextAlignmentOptions.MidlineLeft, 0.5f);
        PlaceTopLeft(bonusLabels[index].rectTransform, 420f, 82f, 300f, 32f);

        pips[index] = new Image[CarTuningManager.MaxLevel];
        for (int p = 0; p < CarTuningManager.MaxLevel; p++)
        {
            Image pip = CreateImage(card.transform, "Pip" + p, round8, new Color(0.12f, 0.2f, 0.3f, 0.95f), true, false);
            PlaceTopLeft(pip.rectTransform, 132f + p * 72f, 124f, 64f, 14f);
            pips[index][p] = pip;
        }

        Button upgrade = CreateImageButton(card.transform, "UpgradeButton", buttonGold, index);
        RectTransform upgradeRect = upgrade.GetComponent<RectTransform>();
        upgradeRect.anchorMin = upgradeRect.anchorMax = new Vector2(1f, 1f);
        upgradeRect.pivot = new Vector2(1f, 1f);
        upgradeRect.anchoredPosition = new Vector2(-28f, -46f);
        upgradeRect.sizeDelta = new Vector2(340f, 72f);
        upgradeButtons[index] = upgrade;

        Image buttonStar = CreateImage(upgrade.transform, "Star", iconStar, new Color(0.09f, 0.08f, 0.16f, 1f), false, false);
        buttonStar.preserveAspect = true;
        RectTransform starRect = buttonStar.rectTransform;
        starRect.anchorMin = starRect.anchorMax = new Vector2(0f, 0.5f);
        starRect.pivot = new Vector2(0.5f, 0.5f);
        starRect.anchoredPosition = new Vector2(32f, 0f);
        starRect.sizeDelta = new Vector2(28f, 28f);

        buttonLabels[index] = CreateText(upgrade.transform, "Label", "УЛУЧШИТЬ", bodyFont, 24f, new Color(0.07f, 0.09f, 0.16f, 1f), TextAlignmentOptions.Center, 0.5f);
        Stretch(buttonLabels[index].rectTransform);
        buttonLabels[index].rectTransform.offsetMin = new Vector2(56f, 0f);
        buttonLabels[index].rectTransform.offsetMax = new Vector2(-10f, 0f);
    }

    private Button CreateImageButton(Transform parent, string name, Sprite sprite, int statIndex)
    {
        Image image = CreateImage(parent, name, sprite, Color.white, true, true);
        upgradeImages[statIndex] = image;
        Button button = image.gameObject.AddComponent<Button>();
        ApplyButtonColors(button, image, Color.white, new Color(1f, 0.99f, 0.94f, 1f), new Color(1f, 0.9f, 0.72f, 1f));
        CarTuningStat stat = StatOrder[statIndex];
        button.onClick.AddListener(() => UpgradeStat(stat));
        return button;
    }

    private Button CreateTextButton(Transform parent, string name, string text, Sprite sprite, float fontSize, Color textColor, float width, float height)
    {
        Image image = CreateImage(parent, name, sprite, Color.white, true, true);
        image.rectTransform.sizeDelta = new Vector2(width, height);
        Button button = image.gameObject.AddComponent<Button>();
        ApplyButtonColors(button, image, Color.white, new Color(0.95f, 1f, 1f, 1f), new Color(0.76f, 0.92f, 1f, 1f));
        TMP_Text label = CreateText(image.transform, "Label", text, bodyFont, fontSize, textColor, TextAlignmentOptions.Center, 1f);
        Stretch(label.rectTransform);
        return button;
    }

    private static void ApplyButtonColors(Button button, Graphic target, Color normal, Color highlighted, Color pressed)
    {
        button.targetGraphic = target;
        button.transition = Selectable.Transition.ColorTint;
        button.spriteState = default(SpriteState);
        ColorBlock colors = ColorBlock.defaultColorBlock;
        colors.normalColor = normal;
        colors.highlightedColor = highlighted;
        colors.pressedColor = pressed;
        colors.selectedColor = normal;
        colors.disabledColor = new Color(0.48f, 0.52f, 0.58f, 0.55f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
    }

    private void StartReveal()
    {
        revealStart = Time.unscaledTime;
        if (panelGroup != null)
        {
            panelGroup.alpha = 0f;
            panelGroup.interactable = true;
            panelGroup.blocksRaycasts = true;
        }
        if (panelRect != null)
            panelRect.localScale = new Vector3(0.93f, 0.93f, 1f);
    }

    private void AnimateReveal()
    {
        if (revealStart < 0f || panelGroup == null || panelRect == null) return;
        float t = Mathf.Clamp01((Time.unscaledTime - revealStart) / RevealDuration);
        panelGroup.alpha = Mathf.SmoothStep(0f, 1f, t);
        float scale = Mathf.LerpUnclamped(0.93f, 1f, EaseOutBack(t));
        panelRect.localScale = new Vector3(scale, scale, 1f);
        if (t >= 1f)
        {
            revealStart = -1f;
            panelGroup.alpha = 1f;
            panelRect.localScale = Vector3.one;
        }
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }

    private static bool IsGarageScene()
    {
        return UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "SampleScene";
    }

    private static Image CreateImage(Transform parent, string name, Sprite sprite, Color color, bool sliced, bool raycast)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.layer = 5;
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = raycast;
        image.preserveAspect = false;
        if (sliced && sprite != null && sprite.border.sqrMagnitude > 0f)
        {
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1f;
        }
        return image;
    }

    private static TMP_Text CreateText(Transform parent, string name, string text, TMP_FontAsset font, float size, Color color, TextAlignmentOptions alignment, float spacing = 0f)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.layer = 5;
        go.transform.SetParent(parent, false);
        TextMeshProUGUI label = go.GetComponent<TextMeshProUGUI>();
        if (font != null)
        {
            label.font = font;
            if (font.material != null) label.fontSharedMaterial = font.material;
        }
        label.text = text;
        label.fontSize = size;
        label.alignment = alignment;
        label.color = color;
        label.characterSpacing = spacing;
        label.enableAutoSizing = false;
        label.raycastTarget = false;
        label.richText = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Overflow;
        label.margin = Vector4.zero;
        return label;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void PlaceTopLeft(RectTransform rect, float left, float top, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(left, -top);
        rect.sizeDelta = new Vector2(width, height);
        rect.localScale = Vector3.one;
    }

    private static void PlaceTopCenter(RectTransform rect, float x, float top, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(x, -top);
        rect.sizeDelta = new Vector2(width, height);
        rect.localScale = Vector3.one;
    }
}
