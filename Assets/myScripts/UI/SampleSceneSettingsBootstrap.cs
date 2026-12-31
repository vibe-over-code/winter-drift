using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Creates the settings menu used by second/Demo for SampleScene.</summary>
public sealed class SampleSceneSettingsBootstrap : MonoBehaviour
{
    [SerializeField] private GameObject settingsPrefab;
    [SerializeField] private Sprite settingsIcon;
    [SerializeField] private Sprite settingsButtonBackground;

    private void Start()
    {
        // Панель уже лежит внутри SettingsStandalone, поэтому в билде ссылка на prefab
        // может быть не нужна (и может оказаться null после сборки).
        Transform existingPanel = transform.Find("SettingsPanel");
        if (existingPanel == null && settingsPrefab == null)
        {
            Debug.LogError("[SampleSceneSettingsBootstrap] Settings prefab is not assigned.");
            return;
        }

        GameObject panel = existingPanel != null ? existingPanel.gameObject : Instantiate(settingsPrefab, transform);
        panel.name = "SettingsPanel";
        panel.SetActive(false);

        GameObject controllerObject = new GameObject("SettingsMenuController");
        controllerObject.transform.SetParent(transform, false);
        GraphicsSettingsMenu menu = controllerObject.AddComponent<GraphicsSettingsMenu>();
        Set(menu, "panelRoot", panel);
        Set(menu, "closeButtons", FindButtons(panel.transform, "CloseButton", "DoneButton"));
        Set(menu, "qualityButtons", Enumerable.Range(0, 4).Select(i => FindButton(panel.transform, $"Quality_{i}")).ToArray());
        Set(menu, "qualitySelectionHighlights", Enumerable.Range(0, 4).Select(i => FindByName(panel.transform, $"Quality_{i}")?.Find("Selected")?.gameObject).ToArray());
        Set(menu, "qualityButtonLabels", Enumerable.Range(0, 4).Select(i => FindByName(panel.transform, $"Quality_{i}")?.Find("Label")?.GetComponent<TMP_Text>()).ToArray());
        Set(menu, "renderScaleSlider", FindSlider(panel.transform, "RenderSlider"));
        Set(menu, "renderScaleValueText", FindText(panel.transform, "RenderValue"));
        Set(menu, "masterVolumeSlider", FindSlider(panel.transform, "VolumeSlider"));
        Set(menu, "masterVolumeValueText", FindText(panel.transform, "VolumeValue"));
        Set(menu, "shadowsToggle", FindToggle(panel.transform, "ShadowsToggle"));
        Set(menu, "vfxToggle", FindToggle(panel.transform, "VfxToggle"));
        Set(menu, "particleToggle", FindToggle(panel.transform, "ParticlesToggle"));
        Set(menu, "qualityValueText", FindText(panel.transform, "QualityValue"));
        Set(menu, "shadowsValueText", FindText(panel.transform, "ShadowsValue"));
        Set(menu, "vfxValueText", FindText(panel.transform, "VfxValue"));
        Set(menu, "particlesValueText", FindText(panel.transform, "ParticlesValue"));
        AddInfoLinks(panel);

        Button openButton = transform.Find("SettingsButton")?.GetComponent<Button>();
        if (openButton == null)
            openButton = CreateOpenButton();
        openButton.gameObject.SetActive(true);
        openButton.interactable = true;
        openButton.onClick.RemoveListener(menu.OpenPanel);
        openButton.onClick.AddListener(menu.OpenPanel);
    }

    private Button CreateOpenButton()
    {
        GameObject buttonObject = new GameObject("SettingsButton", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(transform, false);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-36f, -34f);
        rect.sizeDelta = new Vector2(92f, 92f);

        Image background = buttonObject.GetComponent<Image>();
        background.sprite = settingsButtonBackground;
        background.color = Color.white;
        background.preserveAspect = true;
        background.raycastTarget = true;

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = background;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.96f, 0.99f, 1f, 1f);
        colors.pressedColor = new Color(0.68f, 0.88f, 1f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.55f, 0.55f, 0.6f, 0.5f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        GameObject iconObject = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        iconObject.transform.SetParent(buttonObject.transform, false);
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = Vector2.zero;
        iconRect.sizeDelta = new Vector2(44f, 44f);
        Image icon = iconObject.GetComponent<Image>();
        icon.sprite = settingsIcon;
        icon.color = new Color(0.86f, 0.97f, 1f, 1f);
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        return button;
    }

    private const string CreditsText =
        "<b>Winter Drift</b>\n" +
        "Разработчик: Alt+f4 games\n\n" +
        "<b>3D-модели (Sketchfab)</b>\n" +
        "prephonat — sketchfab.com/prephonat\n" +
        "terllok — sketchfab.com/terllok\n\n" +
        "https://kwork.ru/user/_strxxt_drxftxr_\n\n" +
        "<b>Музыка</b>\n" +
        "Alexander Nakarada (CreatorChords), creatorchords.com\n" +
        "• We Wish You A Merry Christmas\n" +
        "• Carol Of The Bells (Metal Version)\n" +
        "Royalty Free Music — free-stock-music.com\n" +
        "Лицензия CC BY 4.0 — creativecommons.org/licenses/by/4.0/\n\n" +
        "<b>Технологии</b>\n" +
        "Unity • TextMesh Pro • Yandex Mobile Ads • AppMetrica";

    private void AddInfoLinks(GameObject panel)
    {
        Transform doneTransform = FindByName(panel.transform, "DoneButton");
        if (doneTransform == null) return;
        Button doneTemplate = doneTransform.GetComponent<Button>();
        TMP_Text templateLabel = doneTransform.GetComponentInChildren<TMP_Text>(true);
        if (doneTemplate == null || templateLabel == null) return;

        SampleSceneSettingsLinks links = panel.AddComponent<SampleSceneSettingsLinks>();

        Button privacyButton = CreateButtonClone(doneTemplate, doneTransform.parent, "PrivacyPolicyButton", "Политика конфиденциальности", templateLabel);
        SetTopLeftRect(privacyButton.GetComponent<RectTransform>(), new Vector2(60f, -792f), new Vector2(420f, 80f));
        privacyButton.onClick.AddListener(links.OpenPrivacyPolicy);

        Button creditsButton = CreateButtonClone(doneTemplate, doneTransform.parent, "CreditsButton", "Кредиты", templateLabel);
        SetTopLeftRect(creditsButton.GetComponent<RectTransform>(), new Vector2(500f, -792f), new Vector2(220f, 80f));
        creditsButton.onClick.AddListener(links.OpenCredits);

        TMP_Text panelTitle = FindByName(panel.transform, "Title")?.GetComponent<TMP_Text>();
        Color titleColor = panelTitle != null ? panelTitle.color : new Color(0.9f, 0.97f, 1f, 1f);
        Image panelImage = FindByName(panel.transform, "Panel")?.GetComponent<Image>();

        GameObject overlay = new GameObject("CreditsOverlay", typeof(RectTransform), typeof(Image));
        overlay.transform.SetParent(panel.transform, false);
        RectTransform overlayRect = overlay.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;
        overlayRect.SetAsLastSibling();
        Image dim = overlay.GetComponent<Image>();
        dim.color = new Color(0f, 0.02f, 0.06f, 0.78f);
        dim.raycastTarget = true;

        GameObject window = new GameObject("CreditsWindow", typeof(RectTransform), typeof(Image));
        window.transform.SetParent(overlay.transform, false);
        RectTransform windowRect = window.GetComponent<RectTransform>();
        windowRect.anchorMin = windowRect.anchorMax = new Vector2(0.5f, 0.5f);
        windowRect.pivot = new Vector2(0.5f, 0.5f);
        windowRect.anchoredPosition = Vector2.zero;
        windowRect.sizeDelta = new Vector2(1040f, 740f);
        Image windowImage = window.GetComponent<Image>();
        if (panelImage != null)
        {
            windowImage.sprite = panelImage.sprite;
            windowImage.type = panelImage.type;
            windowImage.color = panelImage.color;
            windowImage.material = panelImage.material;
            windowImage.pixelsPerUnitMultiplier = panelImage.pixelsPerUnitMultiplier;
        }
        else
        {
            windowImage.color = new Color(0.035f, 0.11f, 0.21f, 0.98f);
        }

        TMP_Text title = CreateText(window.transform, "CreditsTitle", "КРЕДИТЫ", templateLabel.font, titleColor, 40f, TextAlignmentOptions.Center);
        RectTransform titleRect = title.rectTransform;
        titleRect.anchorMin = titleRect.anchorMax = new Vector2(0.5f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -40f);
        titleRect.sizeDelta = new Vector2(900f, 56f);

        TMP_Text body = CreateText(window.transform, "CreditsBody", CreditsText, templateLabel.font, new Color(0.86f, 0.94f, 0.99f, 1f), 21f, TextAlignmentOptions.TopLeft);
        RectTransform bodyRect = body.rectTransform;
        bodyRect.anchorMin = Vector2.zero;
        bodyRect.anchorMax = Vector2.one;
        bodyRect.offsetMin = new Vector2(70f, 120f);
        bodyRect.offsetMax = new Vector2(-330f, -135f);
        body.enableWordWrapping = true;
        body.richText = true;
        body.lineSpacing = 2f;

        Sprite logoSprite = Resources.Load<Sprite>("dev_studio");
        if (logoSprite != null)
        {
            GameObject logoObject = new GameObject("CreditsLogo", typeof(RectTransform), typeof(Image));
            logoObject.transform.SetParent(window.transform, false);
            RectTransform logoRect = logoObject.GetComponent<RectTransform>();
            logoRect.anchorMin = logoRect.anchorMax = new Vector2(1f, 1f);
            logoRect.pivot = new Vector2(1f, 1f);
            logoRect.anchoredPosition = new Vector2(-70f, -140f);
            logoRect.sizeDelta = new Vector2(220f, 220f);
            Image logoImage = logoObject.GetComponent<Image>();
            logoImage.sprite = logoSprite;
            logoImage.preserveAspect = true;
            logoImage.raycastTarget = false;
        }

        Button closeButton = CreateButtonClone(doneTemplate, window.transform, "CreditsCloseButton", "Закрыть", templateLabel);
        RectTransform closeRect = closeButton.GetComponent<RectTransform>();
        closeRect.anchorMin = closeRect.anchorMax = new Vector2(0.5f, 0f);
        closeRect.pivot = new Vector2(0.5f, 0f);
        closeRect.anchoredPosition = new Vector2(0f, 32f);
        closeRect.sizeDelta = new Vector2(260f, 72f);
        closeButton.onClick.AddListener(links.CloseCredits);

        overlay.SetActive(false);
        links.SetCreditsOverlay(overlay);
    }

    private static Button CreateButtonClone(Button template, Transform parent, string name, string text, TMP_Text templateLabel)
    {
        GameObject clone = Instantiate(template.gameObject, parent, false);
        clone.name = name;
        clone.SetActive(true);

        Transform checkIcon = clone.transform.Find("CheckIcon");
        if (checkIcon != null) checkIcon.gameObject.SetActive(false);

        Button button = clone.GetComponent<Button>();
        button.onClick.RemoveAllListeners();

        TMP_Text label = clone.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            if (label.font == null && templateLabel != null) label.font = templateLabel.font;
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.offsetMin = new Vector2(12f, 0f);
            labelRect.offsetMax = new Vector2(-12f, 0f);
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 13f;
            label.fontSizeMax = 26f;
            label.enableWordWrapping = false;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            label.text = text;
        }
        return button;
    }

    private static void SetTopLeftRect(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static TMP_Text CreateText(Transform parent, string name, string value, TMPro.TMP_FontAsset font, Color color, float fontSize, TextAlignmentOptions alignment)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        TextMeshProUGUI text = obj.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.text = value;
        text.color = color;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.raycastTarget = false;
        return text;
    }

    private static void Set(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        if (field != null && value != null) field.SetValue(target, value);
    }

    private static Transform FindByName(Transform root, string name)
    {
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindByName(root.GetChild(i), name);
            if (found != null) return found;
        }
        return null;
    }

    private static Button FindButton(Transform root, string name) => FindByName(root, name)?.GetComponent<Button>();
    private static Slider FindSlider(Transform root, string name) => FindByName(root, name)?.GetComponent<Slider>();
    private static Toggle FindToggle(Transform root, string name) => FindByName(root, name)?.GetComponent<Toggle>();
    private static TMP_Text FindText(Transform root, string name) => FindByName(root, name)?.GetComponent<TMP_Text>();
    private static Button[] FindButtons(Transform root, params string[] names) => names.Select(name => FindButton(root, name)).Where(button => button != null).ToArray();
}
