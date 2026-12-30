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

    private void Start()
    {
        if (settingsPrefab == null)
        {
            Debug.LogError("[SampleSceneSettingsBootstrap] Settings prefab is not assigned.");
            return;
        }

        Transform existingPanel = transform.Find("SettingsPanel");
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

        Button openButton = transform.Find("SettingsButton")?.GetComponent<Button>();
        if (openButton == null)
            openButton = CreateOpenButton();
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
        background.color = new Color(0.04f, 0.12f, 0.23f, 0.9f);
        GameObject iconObject = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        iconObject.transform.SetParent(buttonObject.transform, false);
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(44f, 44f);
        Image icon = iconObject.GetComponent<Image>();
        icon.sprite = settingsIcon;
        icon.preserveAspect = true;
        return buttonObject.GetComponent<Button>();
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
