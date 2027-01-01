using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Garage tuning panel: shows and sells the persistent per-car upgrades.</summary>
public sealed class CarTuningMenu : MonoBehaviour
{
    private const int StatCount = 5;
    private const float PanelWidth = 1240f;
    private const float PanelHeight = 900f;
    private const float CardHeight = 116f;
    private const float CardGap = 10f;
    private const float CardsTop = 136f;
    private const float RevealDuration = 0.22f;

    private static readonly CarTuningStat[] StatOrder =
    {
        CarTuningStat.Acceleration,
        CarTuningStat.TopSpeed,
        CarTuningStat.Steering,
        CarTuningStat.Grip,
        CarTuningStat.Stability
    };

    private static readonly string[] StatTitles =
    {
        "МОЩНОСТЬ",
        "МАКСИМАЛЬНАЯ СКОРОСТЬ",
        "УГОЛ ПОВОРОТА",
        "СЦЕПЛЕНИЕ",
        "СТАБИЛИЗАЦИЯ"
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
    private Sprite iconClose;

    private TMP_Text carLabel;
    private TMP_Text pointsLabel;
    private TMP_Text footerMessage;
    private readonly TMP_Text[] levelLabels = new TMP_Text[StatCount];
    private readonly TMP_Text[] minusLabels = new TMP_Text[StatCount];
    private readonly TMP_Text[] plusLabels = new TMP_Text[StatCount];
    private readonly Image[] minusImages = new Image[StatCount];
    private readonly Image[] plusImages = new Image[StatCount];
    private readonly Image[][] pips = new Image[StatCount][];
    private readonly Button[] minusButtons = new Button[StatCount];
    private readonly Button[] plusButtons = new Button[StatCount];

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

        int center = CarTuningManager.MaxLevel;
        for (int i = 0; i < StatCount; i++)
        {
            CarTuningStat stat = StatOrder[i];
            int level = CarTuningManager.GetLevel(carIndex, stat);
            int minusCost = CarTuningManager.GetAdjustCost(carIndex, stat, -1);
            int plusCost = CarTuningManager.GetAdjustCost(carIndex, stat, 1);
            bool canMinus = CarTuningManager.CanAdjust(carIndex, stat, -1);
            bool canPlus = CarTuningManager.CanAdjust(carIndex, stat, 1);

            if (levelLabels[i] != null)
            {
                float percent = level * CarTuningManager.GetStepPercent(stat);
                levelLabels[i].text = level == 0
                    ? "0"
                    : $"{FormatSigned(level)}  ({FormatPercent(percent)})";
                levelLabels[i].color = level > 0 ? GoldSoft : level < 0 ? IceCyan : IceMuted;
            }

            if (pips[i] != null)
            {
                for (int p = 0; p < pips[i].Length; p++)
                {
                    if (pips[i][p] == null) continue;
                    bool lit = p == center
                        || (level > 0 && p > center && p <= center + level)
                        || (level < 0 && p < center && p >= center + level);
                    pips[i][p].color = !lit
                        ? new Color(0.12f, 0.2f, 0.3f, 0.95f)
                        : p == center ? IceWhite : level > 0 ? Gold : IceCyan;
                }
            }

            if (minusButtons[i] != null) minusButtons[i].interactable = unlocked && canMinus;
            if (plusButtons[i] != null) plusButtons[i].interactable = unlocked && canPlus;

            if (minusImages[i] != null)
                minusImages[i].color = (!canMinus || minusCost == 0 || points >= minusCost) ? Color.white : new Color(1f, 0.9f, 0.74f, 0.95f);
            if (plusImages[i] != null)
                plusImages[i].color = (!canPlus || plusCost == 0 || points >= plusCost) ? Color.white : new Color(1f, 0.9f, 0.74f, 0.95f);

            if (minusLabels[i] != null)
                minusLabels[i].text = !unlocked || !canMinus ? "−" : minusCost > 0 ? $"− {minusCost}" : "− 0";
            if (plusLabels[i] != null)
                plusLabels[i].text = !unlocked || !canPlus ? "+" : plusCost > 0 ? $"+ {plusCost}" : "+ 0";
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

    private static string FormatSigned(int value)
    {
        return value > 0 ? "+" + value : value.ToString();
    }

    private static string FormatPercent(float value)
    {
        int rounded = Mathf.RoundToInt(value);
        return rounded > 0 ? "+" + rounded + "%" : rounded + "%";
    }

    private void AdjustStat(CarTuningStat stat, int delta)
    {
        if (selector == null) return;
        int carIndex = selector.SelectedCarIndex;
        if (!selector.SelectedCarIsUnlocked)
        {
            ShowStatus("Сначала купите этот автомобиль", WarningText);
            return;
        }
        if (!CarTuningManager.CanAdjust(carIndex, stat, delta)) return;

        int cost = CarTuningManager.GetAdjustCost(carIndex, stat, delta);
        if (cost > 0 && selector.TotalPoints < cost)
        {
            ShowAdOffer(stat, cost);
            return;
        }

        if (CarTuningManager.TryAdjust(carIndex, stat, delta))
        {
            int level = CarTuningManager.GetLevel(carIndex, stat);
            ShowStatus($"{GetStatTitle(stat)}: {FormatSigned(level)}", Gold);
            selector.RefreshSelectedCar();
            RefreshUI();
        }
        else if (cost > 0)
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

    public void NotifyAdUnavailable()
    {
        ShowStatus("??????? ??????????. ?????????? ?????.", WarningText);
        RefreshUI();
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
        iconClose = LoadSprite("icon_close");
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

        TMP_Text label = CreateText(background.transform, "Label", "ТЮНИНГ", bodyFont, 24f, IceWhite, TextAlignmentOptions.Center, 1f);
        Stretch(label.rectTransform);
        label.rectTransform.offsetMin = new Vector2(12f, 0f);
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
            BuildStatCard(panel, i, CardsTop + i * (CardHeight + CardGap));

        footerMessage = CreateText(panel, "FooterMessage", string.Empty, bodyFont, 22f, Gold, TextAlignmentOptions.Center, 0.5f);
        PlaceTopCenter(footerMessage.rectTransform, 0f, 766f, 1100f, 32f);

        Button closeButton = CreateTextButton(panel, "CloseButton", "ЗАКРЫТЬ", buttonCyan, 28f, DarkText, 300f, 64f);
        RectTransform closeRect = closeButton.GetComponent<RectTransform>();
        closeRect.anchorMin = closeRect.anchorMax = new Vector2(0.5f, 1f);
        closeRect.pivot = new Vector2(0.5f, 1f);
        closeRect.anchoredPosition = new Vector2(0f, -800f);
        closeRect.sizeDelta = new Vector2(300f, 64f);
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

        pointsLabel = CreateText(background.transform, "Points", "0", numberFont, 36f, GoldSoft, TextAlignmentOptions.Center);
        Stretch(pointsLabel.rectTransform);
        pointsLabel.rectTransform.offsetMin = new Vector2(12f, 0f);
        pointsLabel.rectTransform.offsetMax = new Vector2(-12f, 0f);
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
        cardRect.sizeDelta = new Vector2(1160f, CardHeight);

        Image cardOutline = CreateImage(card.transform, "Outline", roundOutline16, CardOutline, true, false);
        Stretch(cardOutline.rectTransform);

        TMP_Text title = CreateText(card.transform, "Title", StatTitles[index], bodyFont, 28f, IceWhite, TextAlignmentOptions.MidlineLeft, 0.5f);
        PlaceTopLeft(title.rectTransform, 24f, 16f, 740f, 38f);

        levelLabels[index] = CreateText(card.transform, "Value", "0", bodyFont, 23f, IceMuted, TextAlignmentOptions.MidlineLeft, 0.3f);
        PlaceTopLeft(levelLabels[index].rectTransform, 24f, 60f, 165f, 32f);

        pips[index] = new Image[CarTuningManager.MaxLevel * 2 + 1];
        for (int p = 0; p < pips[index].Length; p++)
        {
            Image pip = CreateImage(card.transform, "Pip" + p, round8, new Color(0.12f, 0.2f, 0.3f, 0.95f), true, false);
            PlaceTopLeft(pip.rectTransform, 194f + p * 20f, 72f, 17f, 10f);
            pips[index][p] = pip;
        }

        Button minus = CreateAdjustButton(card.transform, "MinusButton", buttonCyan, index, -1);
        RectTransform minusRect = minus.GetComponent<RectTransform>();
        minusRect.anchorMin = minusRect.anchorMax = new Vector2(1f, 1f);
        minusRect.pivot = new Vector2(1f, 1f);
        minusRect.anchoredPosition = new Vector2(-194f, -24f);
        minusRect.sizeDelta = new Vector2(160f, 68f);

        Button plus = CreateAdjustButton(card.transform, "PlusButton", buttonGold, index, 1);
        RectTransform plusRect = plus.GetComponent<RectTransform>();
        plusRect.anchorMin = plusRect.anchorMax = new Vector2(1f, 1f);
        plusRect.pivot = new Vector2(1f, 1f);
        plusRect.anchoredPosition = new Vector2(-22f, -24f);
        plusRect.sizeDelta = new Vector2(160f, 68f);
    }

    private Button CreateAdjustButton(Transform parent, string name, Sprite sprite, int statIndex, int delta)
    {
        Image image = CreateImage(parent, name, sprite, Color.white, true, true);
        Button button = image.gameObject.AddComponent<Button>();
        ApplyButtonColors(button, image, Color.white, new Color(1f, 0.99f, 0.94f, 1f), new Color(1f, 0.9f, 0.72f, 1f));
        CarTuningStat stat = StatOrder[statIndex];
        button.onClick.AddListener(() => AdjustStat(stat, delta));
        if (delta < 0)
        {
            minusImages[statIndex] = image;
            minusButtons[statIndex] = button;
        }
        else
        {
            plusImages[statIndex] = image;
            plusButtons[statIndex] = button;
        }

        TMP_Text label = CreateText(image.transform, "Label", delta > 0 ? "+" : "−", bodyFont, 21f, new Color(0.07f, 0.09f, 0.16f, 1f), TextAlignmentOptions.Center, 0.3f);
        Stretch(label.rectTransform);
        label.rectTransform.offsetMin = new Vector2(8f, 0f);
        label.rectTransform.offsetMax = new Vector2(-8f, 0f);
        if (delta < 0) minusLabels[statIndex] = label;
        else plusLabels[statIndex] = label;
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
