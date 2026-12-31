using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>First-launch consent form for Yandex Ads data processing.</summary>
public sealed class YandexAdsConsentDialog : MonoBehaviour
{
    private static bool created;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateOnFirstLaunch()
    {
        if (created || YandexAdsConfig.HasStoredConsent) return;
        created = true;
        GameObject root = new GameObject("YandexAdsConsentDialog");
        DontDestroyOnLoad(root);
        root.AddComponent<YandexAdsConsentDialog>();
    }

    private void Start() { BuildUi(); }

    private void BuildUi()
    {
        GameObject canvasObject = new GameObject("ConsentCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject backdrop = CreateObject("Backdrop", canvasObject.transform);
        Stretch(backdrop.GetComponent<RectTransform>());
        backdrop.AddComponent<Image>().color = new Color(0.01f, 0.03f, 0.07f, 0.82f);

        GameObject panel = CreateObject("ConsentPanel", canvasObject.transform);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(1050f, 610f);
        panel.AddComponent<Image>().color = new Color(0.035f, 0.11f, 0.21f, 0.98f);

        AddText(panel.transform, "\u0421\u043e\u0433\u043b\u0430\u0441\u0438\u0435 \u043d\u0430 \u043e\u0431\u0440\u0430\u0431\u043e\u0442\u043a\u0443 \u0434\u0430\u043d\u043d\u044b\u0445", new Vector2(0f, 190f), new Vector2(900f, 70f), 34f, TextAlignmentOptions.Center);
        AddText(panel.transform,
            "\u0414\u043b\u044f \u043f\u043e\u043a\u0430\u0437\u0430 \u0440\u0435\u043a\u043b\u0430\u043c\u044b \u043f\u0440\u0438\u043b\u043e\u0436\u0435\u043d\u0438\u0435 \u043e\u0431\u0440\u0430\u0431\u0430\u0442\u044b\u0432\u0430\u0435\u0442 \u0442\u0435\u0445\u043d\u0438\u0447\u0435\u0441\u043a\u0438\u0435 \u0441\u0432\u0435\u0434\u0435\u043d\u0438\u044f \u043e\u0431 \u0443\u0441\u0442\u0440\u043e\u0439\u0441\u0442\u0432\u0435 \u0438 \u0440\u0435\u043a\u043b\u0430\u043c\u043d\u044b\u0439 \u0438\u0434\u0435\u043d\u0442\u0438\u0444\u0438\u043a\u0430\u0442\u043e\u0440.\\n\\n" +
            "\u041f\u043e\u0434\u0440\u043e\u0431\u043d\u043e\u0441\u0442\u0438 \u2014 \u0432 \u041f\u043e\u043b\u0438\u0442\u0438\u043a\u0435 \u043a\u043e\u043d\u0444\u0438\u0434\u0435\u043d\u0446\u0438\u0430\u043b\u044c\u043d\u043e\u0441\u0442\u0438. \u0412\u044b \u043c\u043e\u0436\u0435\u0442\u0435 \u043e\u0442\u043a\u0430\u0437\u0430\u0442\u044c\u0441\u044f; \u0432 \u044d\u0442\u043e\u043c \u0441\u043b\u0443\u0447\u0430\u0435 \u043f\u0435\u0440\u0441\u043e\u043d\u0430\u043b\u0438\u0437\u0438\u0440\u043e\u0432\u0430\u043d\u043d\u0430\u044f \u0440\u0435\u043a\u043b\u0430\u043c\u0430 \u043e\u0442\u043a\u043b\u044e\u0447\u0430\u0435\u0442\u0441\u044f.",
            new Vector2(0f, 20f), new Vector2(900f, 250f), 25f, TextAlignmentOptions.Center);

        Button policyButton = CreateButton(panel.transform, "\u041f\u043e\u043b\u0438\u0442\u0438\u043a\u0430 \u043a\u043e\u043d\u0444\u0438\u0434\u0435\u043d\u0446\u0438\u0430\u043b\u044c\u043d\u043e\u0441\u0442\u0438", new Vector2(-280f, -210f), new Vector2(360f, 70f));
        policyButton.onClick.AddListener(OpenPolicy);
        Button declineButton = CreateButton(panel.transform, "\u041d\u0435 \u0441\u043e\u0433\u043b\u0430\u0441\u0435\u043d", new Vector2(40f, -210f), new Vector2(230f, 70f));
        declineButton.onClick.AddListener(() => Finish(false));
        Button acceptButton = CreateButton(panel.transform, "\u0421\u043e\u0433\u043b\u0430\u0441\u0435\u043d", new Vector2(295f, -210f), new Vector2(230f, 70f));
        acceptButton.onClick.AddListener(() => Finish(true));
    }

    private void OpenPolicy()
    {
        string url = YandexAdsConfig.PrivacyPolicyUrl;
        if (!string.IsNullOrWhiteSpace(url)) Application.OpenURL(url);
        else Debug.LogWarning("[WinterDrift] Privacy policy URL is empty. Fill it in Resources/YandexAdsConfig.asset.");
    }

    private void Finish(bool consent)
    {
        YandexAdsConfig.SaveConsent(consent);
        Destroy(gameObject);
    }

    private static GameObject CreateObject(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }

    private static TMP_Text AddText(Transform parent, string value, Vector2 position, Vector2 size, float fontSize, TextAlignmentOptions alignment)
    {
        GameObject obj = CreateObject("Text", parent);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        TextMeshProUGUI text = obj.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = alignment;
        text.enableWordWrapping = true;
        return text;
    }

    private static Button CreateButton(Transform parent, string label, Vector2 position, Vector2 size)
    {
        GameObject obj = CreateObject(label, parent);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = obj.AddComponent<Image>();
        image.color = new Color(0.08f, 0.36f, 0.58f, 1f);
        Button button = obj.AddComponent<Button>();
        button.targetGraphic = image;
        AddText(obj.transform, label, Vector2.zero, size, 22f, TextAlignmentOptions.Center);
        return button;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
