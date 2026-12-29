using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Garage panel for the automatic comfort progression.</summary>
public sealed class CarTuningMenu : MonoBehaviour
{
    private GarageCarAndMapSelector selector;
    private GameObject root;
    private GameObject panel;
    private TMP_Text carLabel;
    private TMP_Text comfortLabel;
    private readonly TMP_Text[] valueLabels = new TMP_Text[4];
    private readonly Image[] bars = new Image[4];
    private float nextRefresh;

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
        if (panel != null && panel.activeSelf && Time.unscaledTime >= nextRefresh)
        {
            nextRefresh = Time.unscaledTime + 0.25f;
            RefreshUI();
        }
    }

    public void TogglePanel() { EnsureBuilt(); if (panel != null) panel.SetActive(!panel.activeSelf); }
    public void OpenPanel() { EnsureBuilt(); if (panel != null) panel.SetActive(true); RefreshUI(); }
    public void ClosePanel() { if (panel != null) panel.SetActive(false); }

    public void RefreshUI()
    {
        if (selector == null) return;
        float comfort = selector.SelectedCarComfort01;
        if (carLabel != null) carLabel.text = $"МАШИНА {selector.SelectedCarIndex + 1}/{Mathf.Max(1, selector.AvailableCarCount)}";
        if (comfortLabel != null) comfortLabel.text = $"ОБЩИЙ КОМФОРТ  {Mathf.RoundToInt(comfort * 100f)}%";
        SetBar(0, comfort, "Плавность руля");
        SetBar(1, comfort, "Стабилизация заноса");
        SetBar(2, comfort, "Помощь на скорости");
        SetBar(3, comfort, "Контроль скольжения");
    }

    private void SetBar(int index, float value, string title)
    {
        if (valueLabels[index] != null) valueLabels[index].text = $"{title}   {Mathf.RoundToInt(value * 100f)}%";
        if (bars[index] != null) bars[index].rectTransform.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
    }

    private void EnsureBuilt()
    {
        if (root != null || !IsGarageScene()) return;
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        root = new GameObject("CarComfortTuningUI", typeof(RectTransform));
        root.transform.SetParent(canvas.transform, false);
        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;
        Button openButton = CreateButton(root.transform, "ТЮНИНГ", new Vector2(150f, 78f), new Vector2(230f, 58f));
        RectTransform openRect = openButton.GetComponent<RectTransform>();
        openRect.anchorMin = Vector2.zero;
        openRect.anchorMax = Vector2.zero;
        openButton.onClick.AddListener(OpenPanel);

        panel = new GameObject("ComfortPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(root.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(560f, 610f);
        panel.GetComponent<Image>().color = new Color(0.025f, 0.045f, 0.075f, 0.97f);

        CreateText(panel.transform, "НАСТРОЙКА МАШИНЫ", 28, new Vector2(0f, 252f), new Vector2(500f, 48f));
        carLabel = CreateText(panel.transform, "МАШИНА", 20, new Vector2(0f, 205f), new Vector2(500f, 34f));
        comfortLabel = CreateText(panel.transform, "ОБЩИЙ КОМФОРТ", 22, new Vector2(0f, 160f), new Vector2(500f, 38f));
        for (int i = 0; i < 4; i++)
        {
            float y = 85f - i * 78f;
            valueLabels[i] = CreateText(panel.transform, string.Empty, 18, new Vector2(0f, y + 22f), new Vector2(470f, 30f));
            bars[i] = CreateBar(panel.transform, new Vector2(0f, y - 10f));
        }
        TMP_Text note = CreateText(panel.transform, "Растёт удобство управления, а не мощность машины", 14, new Vector2(0f, -218f), new Vector2(500f, 28f));
        note.color = new Color(0.65f, 0.75f, 0.85f, 1f);
        Button close = CreateButton(panel.transform, "ЗАКРЫТЬ", new Vector2(0f, -264f), new Vector2(220f, 52f));
        close.onClick.AddListener(ClosePanel);
        panel.SetActive(false);
    }

    private static bool IsGarageScene()
    {
        return UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "SampleScene";
    }

    private static TMP_Text CreateText(Transform parent, string text, float size, Vector2 position, Vector2 dimensions)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = dimensions;
        rect.anchoredPosition = position;
        TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        return label;
    }

    private static Button CreateButton(Transform parent, string text, Vector2 position, Vector2 dimensions)
    {
        GameObject go = new GameObject(text + "Button", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = dimensions;
        rect.anchoredPosition = position;
        go.GetComponent<Image>().color = new Color(0.08f, 0.32f, 0.55f, 0.96f);
        CreateText(go.transform, text, 17, Vector2.zero, dimensions);
        return go.GetComponent<Button>();
    }

    private static Image CreateBar(Transform parent, Vector2 position)
    {
        GameObject back = new GameObject("Bar", typeof(RectTransform), typeof(Image));
        back.transform.SetParent(parent, false);
        RectTransform backRect = back.GetComponent<RectTransform>();
        backRect.sizeDelta = new Vector2(450f, 12f);
        backRect.anchoredPosition = position;
        back.GetComponent<Image>().color = new Color(0.12f, 0.16f, 0.21f, 1f);
        GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(back.transform, false);
        RectTransform fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = new Vector2(0f, 0f);
        fillRect.anchorMax = new Vector2(0f, 1f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        fill.GetComponent<Image>().color = new Color(0.2f, 0.75f, 1f, 1f);
        return fill.GetComponent<Image>();
    }
}
