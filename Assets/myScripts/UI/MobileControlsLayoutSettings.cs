using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Full-screen editor for the position and common size of mobile controls.</summary>
public sealed class MobileControlsLayoutSettings : MonoBehaviour
{
    private const string Prefix = "WinterDrift.MobileControls.";
    private const string ScaleKey = Prefix + "Scale";
    private static readonly string[] ButtonNames = { "Acceleration", "Deceleration", "TurnLeft", "TurnRight" };

    private RectTransform settingsRoot;
    private RectTransform mobileRoot;
    private RectTransform[] buttons;
    private GameObject layoutUi;
    private Slider scaleSlider;
    private Button openButton;
    private float commonScale = 1f;
    private bool mobileRootWasActive;
    private bool[] buttonInteractableStates;

    public bool IsEditingLayout => layoutUi != null;

    public void Configure(GameObject root)
    {
        if (root == null || settingsRoot != null) return;
        settingsRoot = root.GetComponent<RectTransform>();
        if (settingsRoot == null) return;

        FindMobileButtons();
        if (!HasMobileControls()) return;
        BuildOpenButton();
    }

    private void FindMobileButtons()
    {
        MobileControlUI control = FindFirstObjectByType<MobileControlUI>(FindObjectsInactive.Include);
        if (control == null)
        {
            mobileRoot = null;
            buttons = null;
            return;
        }
        mobileRoot = control.transform as RectTransform;
        if (mobileRoot == null)
        {
            buttons = null;
            return;
        }

        buttons = new RectTransform[ButtonNames.Length];
        for (int i = 0; i < ButtonNames.Length; i++)
        {
            Transform child = mobileRoot.Find(ButtonNames[i]);
            if (child != null) buttons[i] = child as RectTransform;
        }

        commonScale = Mathf.Clamp(PlayerPrefs.GetFloat(ScaleKey, 1f), 0.6f, 1.5f);
        for (int i = 0; i < buttons.Length; i++)
            if (buttons[i] != null) LoadPosition(i);
        ApplyCommonScale();
    }

    private bool HasMobileControls()
    {
        if (buttons == null || mobileRoot == null) return false;
        for (int i = 0; i < buttons.Length; i++)
            if (buttons[i] != null) return true;
        return false;
    }

    private void BuildOpenButton()
    {
        if (openButton != null)
        {
            openButton.gameObject.SetActive(true);
            return;
        }

        GameObject buttonObject = CreateUiObject("MobileControlsButton", settingsRoot);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(-190f, 42f);
        rect.sizeDelta = new Vector2(300f, 58f);
        Image image = buttonObject.AddComponent<Image>();
        image.color = new Color(0.08f, 0.28f, 0.48f, 0.96f);
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(OpenLayoutMode);
        openButton = button;
        AddText(buttonObject.transform, "УПРАВЛЕНИЕ", 22f, Color.white, Vector2.zero, rect.sizeDelta);
    }

    private void OpenLayoutMode()
    {
        if (!HasMobileControls()) FindMobileButtons();
        if (!HasMobileControls() || layoutUi != null) return;

        mobileRootWasActive = mobileRoot.gameObject.activeSelf;
        settingsRoot.gameObject.SetActive(false);
        mobileRoot.gameObject.SetActive(true);

        BuildLayoutUi();
        mobileRoot.SetAsLastSibling();

        buttonInteractableStates = new bool[buttons.Length];
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null) continue;
            Button controlButton = buttons[i].GetComponent<Button>();
            if (controlButton != null)
            {
                buttonInteractableStates[i] = controlButton.interactable;
                controlButton.interactable = false;
            }
            MobileControlDragHandle drag = buttons[i].GetComponent<MobileControlDragHandle>();
            if (drag == null) drag = buttons[i].gameObject.AddComponent<MobileControlDragHandle>();
            drag.Configure(mobileRoot, buttons[i], i, this);
            drag.enabled = true;
        }
    }

    private void BuildLayoutUi()
    {
        Transform parent = mobileRoot.parent != null ? mobileRoot.parent : settingsRoot.parent;
        layoutUi = CreateUiObject("MobileControlsLayoutOverlay", parent);
        RectTransform root = layoutUi.GetComponent<RectTransform>();
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;
        Image blocker = layoutUi.AddComponent<Image>();
        blocker.color = new Color(0.02f, 0.06f, 0.12f, 0.55f);
        blocker.raycastTarget = true;

        AddText(layoutUi.transform, "ПЕРЕТАЩИТЕ КНОПКИ В НУЖНЫЕ МЕСТА", 26f,
            new Color(0.82f, 0.95f, 1f), new Vector2(0f, -55f), new Vector2(900f, 54f));
        AddText(layoutUi.transform, "Общий размер", 20f, Color.white,
            new Vector2(-250f, 55f), new Vector2(220f, 40f));

        GameObject sliderObject = CreateUiObject("CommonScaleSlider", layoutUi.transform);
        RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
        sliderRect.anchorMin = new Vector2(0.5f, 0.5f);
        sliderRect.anchorMax = new Vector2(0.5f, 0.5f);
        sliderRect.sizeDelta = new Vector2(420f, 30f);
        sliderRect.anchoredPosition = new Vector2(40f, 55f);
        Image sliderBackground = sliderObject.AddComponent<Image>();
        sliderBackground.color = new Color(0.1f, 0.22f, 0.34f, 0.95f);
        scaleSlider = sliderObject.AddComponent<Slider>();
        scaleSlider.targetGraphic = sliderBackground;
        scaleSlider.minValue = 0.6f;
        scaleSlider.maxValue = 1.5f;
        scaleSlider.SetValueWithoutNotify(commonScale);
        scaleSlider.onValueChanged.AddListener(OnScaleChanged);

        GameObject fill = CreateUiObject("Fill", sliderObject.transform);
        RectTransform fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        fill.AddComponent<Image>().color = new Color(0.25f, 0.75f, 1f, 1f);
        scaleSlider.fillRect = fillRect;

        GameObject handle = CreateUiObject("Handle", sliderObject.transform);
        RectTransform handleRect = handle.GetComponent<RectTransform>();
        handleRect.sizeDelta = new Vector2(30f, 44f);
        handle.AddComponent<Image>().color = Color.white;
        scaleSlider.handleRect = handleRect;

        Button finish = CreateButton(layoutUi.transform, "ЗАКОНЧИТЬ", new Vector2(0f, 145f), new Vector2(260f, 58f));
        finish.onClick.AddListener(FinishLayoutMode);
    }

    private void OnScaleChanged(float value)
    {
        commonScale = Mathf.Clamp(value, 0.6f, 1.5f);
        ApplyCommonScale();
        PlayerPrefs.SetFloat(ScaleKey, commonScale);
        PlayerPrefs.Save();
    }

    private void ApplyCommonScale()
    {
        if (buttons == null) return;
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null) continue;
            float baseSize = i < 2 ? 180f : 210f;
            buttons[i].sizeDelta = new Vector2(baseSize * commonScale, baseSize * commonScale);
        }
    }

    public void OnButtonDragged(int index, Vector2 position)
    {
        if (buttons == null || index < 0 || index >= buttons.Length || buttons[index] == null) return;
        buttons[index].anchoredPosition = position;
        SavePosition(index, buttons[index]);
    }

    public void FinishLayoutMode()
    {
        if (layoutUi == null) return;
        if (buttons != null)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null) continue;
                if (buttonInteractableStates != null && i < buttonInteractableStates.Length)
                {
                    Button controlButton = buttons[i].GetComponent<Button>();
                    if (controlButton != null) controlButton.interactable = buttonInteractableStates[i];
                }
                MobileControlDragHandle drag = buttons[i].GetComponent<MobileControlDragHandle>();
                if (drag != null) drag.enabled = false;
            }
        }
        buttonInteractableStates = null;
        if (layoutUi != null) Destroy(layoutUi);
        layoutUi = null;
        if (settingsRoot != null) settingsRoot.gameObject.SetActive(true);
        if (mobileRoot != null) mobileRoot.gameObject.SetActive(mobileRootWasActive);
    }

    private void LoadPosition(int index)
    {
        RectTransform rect = buttons[index];
        string key = Prefix + ButtonNames[index];
        if (PlayerPrefs.HasKey(key + ".X"))
            rect.anchoredPosition = new Vector2(PlayerPrefs.GetFloat(key + ".X"), PlayerPrefs.GetFloat(key + ".Y"));
    }

    private static void SavePosition(int index, RectTransform rect)
    {
        string key = Prefix + ButtonNames[index];
        PlayerPrefs.SetFloat(key + ".X", rect.anchoredPosition.x);
        PlayerPrefs.SetFloat(key + ".Y", rect.anchoredPosition.y);
        PlayerPrefs.Save();
    }

    private static GameObject CreateUiObject(string name, Transform parent)
    {
        GameObject result = new GameObject(name, typeof(RectTransform));
        result.transform.SetParent(parent, false);
        return result;
    }

    private static TMP_Text AddText(Transform parent, string value, float size, Color color, Vector2 position, Vector2 dimensions)
    {
        GameObject obj = CreateUiObject("Text", parent);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = dimensions;
        rect.anchoredPosition = position;
        TMP_Text text = obj.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    private static Button CreateButton(Transform parent, string label, Vector2 position, Vector2 size)
    {
        GameObject obj = CreateUiObject(label + "Button", parent);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        Image image = obj.AddComponent<Image>();
        image.color = new Color(0.08f, 0.28f, 0.48f, 1f);
        Button button = obj.AddComponent<Button>();
        button.targetGraphic = image;
        AddText(obj.transform, label, 20f, Color.white, Vector2.zero, size);
        return button;
    }
}
