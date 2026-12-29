using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.VFX;
using ShadowQuality = UnityEngine.ShadowQuality;

/// <summary>
/// Меню настроек: качество графики, масштаб рендера, громкость и переключатели эффектов.
/// Работает с GameController через GameControllerReflection и сохраняет значения в PlayerPrefs.
///
/// Поддерживаемые настройки:
/// - QualitySettings (Very Low / Medium / High / Ultra) — сегментные кнопки или TMP_Dropdown;
/// - GameController.UrpRenderScale — Slider;
/// - общая громкость (AudioListener.volume) — Slider;
/// - GameController.DisableAllDynamicShadows — Toggle;
/// - GameController.DisableAllVfxExceptSnowmen — Toggle;
/// - GameController.OptimizeAllParticleSystems — Toggle.
///
/// Скрипт выполняется раньше GameController (DefaultExecutionOrder(-1000)),
/// чтобы снимки исходного состояния света/VFX/частиц были сделаны до Apply* методов GameController,
/// а сохранённые в PlayerPrefs настройки применялись до его Start.
/// </summary>
[DefaultExecutionOrder(-1000)]
public sealed class GraphicsSettingsMenu : MonoBehaviour
{
    private const string FieldShadows = "DisableAllDynamicShadows";
    private const string FieldVfxOnlySnowmen = "DisableAllVfxExceptSnowmen";
    private const string FieldParticleOptimization = "OptimizeAllParticleSystems";
    private const string FieldRenderScale = "UrpRenderScale";

    private const string PrefKeyQuality = "WinterDrift.Graphics.Quality";
    private const string PrefKeyRenderScale = "WinterDrift.Graphics.RenderScale";
    private const string PrefKeyShadowsEnabled = "WinterDrift.Graphics.ShadowsEnabled";
    private const string PrefKeyVfxEnabled = "WinterDrift.Graphics.VfxEnabled";
    private const string PrefKeyParticlesFull = "WinterDrift.Graphics.ParticlesFull";
    private const string PrefKeyMasterVolume = "WinterDrift.Audio.MasterVolume";

    [Header("Панель меню")]
    [Tooltip("Объект-корень UI-панели. Должен быть отдельным объектом, а не объектом со скриптом, иначе после скрытия нельзя будет открыть по клавише.")]
    [SerializeField] private GameObject panelRoot;
    [Tooltip("Клавиша открытия/закрытия панели. None — управление только через кнопки/код.")]
    [SerializeField] private KeyCode toggleKey = KeyCode.Escape;
    [Tooltip("Кнопки закрытия панели (крестик, «Готово» и т.п.). Обработчики назначаются в Start.")]
    [SerializeField] private Button[] closeButtons;

    [Header("Качество (QualitySettings)")]
    [SerializeField] private TMP_Dropdown qualityDropdown;
    [Tooltip("Сегментные кнопки выбора качества в порядке уровней QualitySettings.")]
    [SerializeField] private Button[] qualityButtons;
    [Tooltip("Подсветка выбранной кнопки качества (тот же порядок).")]
    [SerializeField] private GameObject[] qualitySelectionHighlights;
    [Tooltip("Тексты кнопок качества (тот же порядок).")]
    [SerializeField] private TMP_Text[] qualityButtonLabels;
    [SerializeField] private Color qualitySelectedTextColor = new Color(0.03f, 0.09f, 0.15f, 1f);
    [SerializeField] private Color qualityNormalTextColor = new Color(0.85f, 0.94f, 0.99f, 1f);

    [Header("Масштаб рендера (UrpRenderScale)")]
    [SerializeField] private Slider renderScaleSlider;
    [SerializeField] private TMP_Text renderScaleValueText;
    [SerializeField, Range(0.5f, 1f)] private float minRenderScale = 0.5f;

    [Header("Громкость")]
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private TMP_Text masterVolumeValueText;

    [Header("Переключатели GameController")]
    [Tooltip("isOn = true — все динамические тени включены (DisableAllDynamicShadows = false).")]
    [SerializeField] private Toggle shadowsToggle;
    [Tooltip("isOn = true — все VFX включены (DisableAllVfxExceptSnowmen = false).")]
    [SerializeField] private Toggle vfxToggle;
    [Tooltip("isOn = true — полноценные частицы (OptimizeAllParticleSystems = false).")]
    [SerializeField] private Toggle particleToggle;

    [Header("Текстовые индикаторы (TMP)")]
    [SerializeField] private TMP_Text qualityValueText;
    [SerializeField] private TMP_Text shadowsValueText;
    [SerializeField] private TMP_Text vfxValueText;
    [SerializeField] private TMP_Text particlesValueText;
    [Tooltip("Необязательный единый TMP-текст со всеми настройками сразу.")]
    [SerializeField] private TMP_Text summaryText;

    [Header("Сохранение")]
    [SerializeField] private bool saveToPlayerPrefs = true;

    private GameController controller;

    private UnityEngine.ShadowQuality originalQualityShadows = UnityEngine.ShadowQuality.All;
    private readonly Dictionary<Light, LightShadows> originalLightShadows = new Dictionary<Light, LightShadows>();

    private struct VfxSnapshot
    {
        public VisualEffect effect;
        public bool wasEnabled;
    }

    private struct ParticlePlayingSnapshot
    {
        public ParticleSystem system;
        public bool wasPlaying;
    }

    private struct ParticleOptimizationSnapshot
    {
        public ParticleSystem system;
        public int maxParticles;
        public float startSizeMultiplier;
        public float rateOverTime;
        public float rateOverDistance;
        public ParticleSystemRenderer renderer;
        public ShadowCastingMode shadowCastingMode;
        public bool receiveShadows;
        public ParticleSystemSortMode sortMode;
    }

    private readonly List<VfxSnapshot> vfxSnapshots = new List<VfxSnapshot>();
    private readonly List<ParticlePlayingSnapshot> particlePlayingSnapshots = new List<ParticlePlayingSnapshot>();
    private readonly List<ParticleOptimizationSnapshot> particleOptimizationSnapshots = new List<ParticleOptimizationSnapshot>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplySavedMasterVolumeOnBoot()
    {
        if (PlayerPrefs.HasKey(PrefKeyMasterVolume))
            AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefKeyMasterVolume, 1f));
    }

    private void Awake()
    {
        // Снимки делаем до Start GameController, чтобы было что восстанавливать при выключении оптимизаций.
        CaptureOriginalState();

        // Загруженные настройки применяем до Start GameController — он сам применит их у себя.
        LoadSavedSettingsBeforeGameController();
    }

    private void Start()
    {
        controller = GameControllerReflection.Find();
        if (controller == null)
            Debug.LogWarning("[GraphicsSettingsMenu] GameController не найден в сцене. Переключатели теней/VFX/частиц будут недоступны.");

        WireCloseButtons();
        SetupQualityControls();
        SetupRenderScaleSlider();
        SetupMasterVolumeSlider();
        SetupToggles();

        MobileControlsLayoutSettings controlsLayout = GetComponent<MobileControlsLayoutSettings>();
        if (controlsLayout == null)
            controlsLayout = gameObject.AddComponent<MobileControlsLayoutSettings>();
        controlsLayout.Configure(panelRoot);

        RefreshUI();
    }

    private void Update()
    {
        if (toggleKey != KeyCode.None && panelRoot != null && Input.GetKeyDown(toggleKey))
            TogglePanel();
    }

    private void OnApplicationQuit()
    {
        if (saveToPlayerPrefs)
            PlayerPrefs.Save();
    }

    /// <summary>Показать/скрыть панель меню.</summary>
    public void TogglePanel()
    {
        if (panelRoot == null) return;

        if (panelRoot.activeSelf) ClosePanel();
        else OpenPanel();
    }

    public void OpenPanel()
    {
        if (panelRoot == null) return;

        panelRoot.SetActive(true);
        panelRoot.transform.SetAsLastSibling();
        RefreshUI();
    }

    public void ClosePanel()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    /// <summary>Принудительно обновить тексты и контролы по текущему состоянию.</summary>
    public void RefreshUI()
    {
        if (controller == null)
            controller = GameControllerReflection.Find();

        RefreshControlStates();
        RefreshTexts();
    }

    private void WireCloseButtons()
    {
        if (closeButtons == null) return;

        foreach (Button button in closeButtons)
        {
            if (button == null) continue;
            button.onClick.RemoveListener(ClosePanel);
            button.onClick.AddListener(ClosePanel);
        }
    }

    // ---------- Настройка контролов ----------

    private void SetupQualityControls()
    {
        if (qualityDropdown != null)
        {
            qualityDropdown.ClearOptions();
            qualityDropdown.AddOptions(new List<string>(QualitySettings.names));
            qualityDropdown.SetValueWithoutNotify(QualitySettings.GetQualityLevel());
            qualityDropdown.onValueChanged.AddListener(OnQualityChanged);
        }

        if (qualityButtons != null)
        {
            for (int i = 0; i < qualityButtons.Length; i++)
            {
                Button button = qualityButtons[i];
                if (button == null) continue;

                int index = i;
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => OnQualityChanged(index));
            }
        }
    }

    private void SetupRenderScaleSlider()
    {
        if (renderScaleSlider == null) return;

        renderScaleSlider.minValue = minRenderScale;
        renderScaleSlider.maxValue = 1f;
        renderScaleSlider.wholeNumbers = false;
        renderScaleSlider.SetValueWithoutNotify(GetCurrentRenderScale());
        renderScaleSlider.onValueChanged.AddListener(OnRenderScaleChanged);
    }

    private void SetupMasterVolumeSlider()
    {
        if (masterVolumeSlider == null) return;

        masterVolumeSlider.minValue = 0f;
        masterVolumeSlider.maxValue = 1f;
        masterVolumeSlider.wholeNumbers = false;
        masterVolumeSlider.SetValueWithoutNotify(GetCurrentMasterVolume());
        masterVolumeSlider.onValueChanged.AddListener(OnMasterVolumeChanged);
    }

    private void SetupToggles()
    {
        if (shadowsToggle != null)
        {
            shadowsToggle.SetIsOnWithoutNotify(IsShadowsEnabled());
            shadowsToggle.onValueChanged.AddListener(OnShadowsToggleChanged);
        }

        if (vfxToggle != null)
        {
            vfxToggle.SetIsOnWithoutNotify(IsVfxEnabled());
            vfxToggle.onValueChanged.AddListener(OnVfxToggleChanged);
        }

        if (particleToggle != null)
        {
            particleToggle.SetIsOnWithoutNotify(IsParticlesFull());
            particleToggle.onValueChanged.AddListener(OnParticleToggleChanged);
        }
    }

    private void RefreshControlStates()
    {
        if (qualityDropdown != null)
            qualityDropdown.SetValueWithoutNotify(QualitySettings.GetQualityLevel());

        if (renderScaleSlider != null)
            renderScaleSlider.SetValueWithoutNotify(GetCurrentRenderScale());

        if (masterVolumeSlider != null)
            masterVolumeSlider.SetValueWithoutNotify(GetCurrentMasterVolume());

        if (shadowsToggle != null)
        {
            shadowsToggle.interactable = controller != null;
            shadowsToggle.SetIsOnWithoutNotify(IsShadowsEnabled());
        }

        if (vfxToggle != null)
        {
            vfxToggle.interactable = controller != null;
            vfxToggle.SetIsOnWithoutNotify(IsVfxEnabled());
        }

        if (particleToggle != null)
        {
            particleToggle.interactable = controller != null;
            particleToggle.SetIsOnWithoutNotify(IsParticlesFull());
        }

        RefreshQualityVisuals(QualitySettings.GetQualityLevel());
    }

    private void RefreshQualityVisuals(int selectedIndex)
    {
        if (qualityButtons != null)
        {
            for (int i = 0; i < qualityButtons.Length; i++)
            {
                Button button = qualityButtons[i];
                if (button == null) continue;

                bool available = i < QualitySettings.names.Length;
                if (button.gameObject.activeSelf != available)
                    button.gameObject.SetActive(available);

                bool selected = available && i == selectedIndex;

                if (qualitySelectionHighlights != null && i < qualitySelectionHighlights.Length)
                {
                    GameObject highlight = qualitySelectionHighlights[i];
                    if (highlight != null && highlight.activeSelf != selected)
                        highlight.SetActive(selected);
                }

                if (qualityButtonLabels != null && i < qualityButtonLabels.Length)
                {
                    TMP_Text label = qualityButtonLabels[i];
                    if (label != null)
                        label.color = selected ? qualitySelectedTextColor : qualityNormalTextColor;
                }
            }
        }
    }

    private void RefreshTexts()
    {
        int qualityIndex = QualitySettings.GetQualityLevel();
        string qualityName = GetLocalizedQualityName(qualityIndex);

        int renderScalePercent = Mathf.RoundToInt(GetCurrentRenderScale() * 100f);
        int masterVolumePercent = Mathf.RoundToInt(GetCurrentMasterVolume() * 100f);
        bool shadowsEnabled = IsShadowsEnabled();
        bool vfxEnabled = IsVfxEnabled();
        bool particlesFull = IsParticlesFull();

        if (qualityValueText != null)
            qualityValueText.text = qualityName;

        if (renderScaleValueText != null)
            renderScaleValueText.text = $"{renderScalePercent}%";

        if (masterVolumeValueText != null)
            masterVolumeValueText.text = $"{masterVolumePercent}%";

        if (shadowsValueText != null)
            shadowsValueText.text = shadowsEnabled ? "Включены" : "Выключены";

        if (vfxValueText != null)
            vfxValueText.text = vfxEnabled ? "Все эффекты" : "Отключены";

        if (particlesValueText != null)
            particlesValueText.text = particlesFull ? "Полные" : "Оптимизированы";

        if (summaryText != null)
        {
            summaryText.text =
                $"Качество: {qualityName}\n" +
                $"Масштаб рендера: {renderScalePercent}%\n" +
                $"Громкость: {masterVolumePercent}%\n" +
                $"Динамические тени: {(shadowsEnabled ? "Вкл" : "Выкл")}\n" +
                $"VFX: {(vfxEnabled ? "Все эффекты" : "Отключены")}\n" +
                $"Частицы: {(particlesFull ? "Полные" : "Оптимизированы")}";
        }
    }

    private static string GetLocalizedQualityName(int index)
    {
        string[] names = QualitySettings.names;
        if (index < 0 || index >= names.Length)
            return "Неизвестно";

        string raw = names[index];
        switch (raw)
        {
            case "Very Low": return "Низкое";
            case "Medium": return "Среднее";
            case "High": return "Высокое";
            case "Ultra": return "Ультра";
            default: return raw;
        }
    }

    // ---------- Качество ----------

    private void OnQualityChanged(int index)
    {
        index = Mathf.Clamp(index, 0, Mathf.Max(0, QualitySettings.names.Length - 1));
        QualitySettings.SetQualityLevel(index, true);

        // Новый Quality Level может подменить URP Asset — накатываем на него выбранный масштаб рендера.
        ApplyRenderScaleToPipeline(GetCurrentRenderScale());

        // Quality Level меняет QualitySettings.shadows — приводим тени к состоянию переключателя.
        ApplyShadowsEnabled(shadowsToggle != null ? shadowsToggle.isOn : IsShadowsEnabled());

        if (saveToPlayerPrefs)
            PlayerPrefs.SetInt(PrefKeyQuality, index);

        RefreshUI();
    }

    // ---------- Масштаб рендера ----------

    private void OnRenderScaleChanged(float value)
    {
        value = Mathf.Clamp(value, minRenderScale, 1f);

        if (controller != null)
            GameControllerReflection.SetFloat(controller, FieldRenderScale, value);

        ApplyRenderScaleToPipeline(value);

        if (saveToPlayerPrefs)
            PlayerPrefs.SetFloat(PrefKeyRenderScale, value);

        RefreshUI();
    }

    private float GetCurrentRenderScale()
    {
        if (controller != null)
            return Mathf.Clamp(GameControllerReflection.GetFloat(controller, FieldRenderScale, 1f), minRenderScale, 1f);

        if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urpAsset)
            return Mathf.Clamp(urpAsset.renderScale, minRenderScale, 1f);

        return 1f;
    }

    private static void ApplyRenderScaleToPipeline(float value)
    {
        if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urpAsset)
            urpAsset.renderScale = Mathf.Clamp(value, 0.1f, 1f);
    }

    // ---------- Громкость ----------

    private void OnMasterVolumeChanged(float value)
    {
        value = Mathf.Clamp01(value);
        AudioListener.volume = value;

        if (saveToPlayerPrefs)
            PlayerPrefs.SetFloat(PrefKeyMasterVolume, value);

        RefreshTexts();
    }

    private static float GetCurrentMasterVolume()
    {
        return Mathf.Clamp01(AudioListener.volume);
    }

    // ---------- Тени ----------

    private bool IsShadowsEnabled()
    {
        if (controller != null)
            return !GameControllerReflection.GetBool(controller, FieldShadows, false);

        return QualitySettings.shadows != ShadowQuality.Disable;
    }

    private void OnShadowsToggleChanged(bool enabled)
    {
        ApplyShadowsEnabled(enabled);

        if (saveToPlayerPrefs)
            PlayerPrefs.SetInt(PrefKeyShadowsEnabled, enabled ? 1 : 0);

        RefreshUI();
    }

    private void ApplyShadowsEnabled(bool enabled)
    {
        if (controller != null)
            GameControllerReflection.SetBool(controller, FieldShadows, !enabled);

        if (!enabled)
        {
            QualitySettings.shadows = ShadowQuality.Disable;

            foreach (Light lightSource in FindObjectsOfType<Light>(true))
            {
                if (lightSource != null)
                    lightSource.shadows = LightShadows.None;
            }
        }
        else
        {
            QualitySettings.shadows = originalQualityShadows != ShadowQuality.Disable
                ? originalQualityShadows
                : ShadowQuality.All;

            foreach (KeyValuePair<Light, LightShadows> pair in originalLightShadows)
            {
                if (pair.Key != null)
                    pair.Key.shadows = pair.Value;
            }
        }
    }

    // ---------- VFX ----------

    private bool IsVfxEnabled()
    {
        return controller == null || !GameControllerReflection.GetBool(controller, FieldVfxOnlySnowmen, false);
    }

    private void OnVfxToggleChanged(bool enabled)
    {
        if (controller == null)
        {
            RefreshUI();
            return;
        }

        GameControllerReflection.SetBool(controller, FieldVfxOnlySnowmen, !enabled);

        if (!enabled)
        {
            // GameController сам выключит все VFX/частицы, кроме снеговиков.
            GameControllerReflection.Invoke(controller, "ApplyVfxMode");
        }
        else
        {
            // Возвращаем состояние VFX/частиц, снятое при старте сцены.
            RestoreVfxState();
        }

        if (saveToPlayerPrefs)
            PlayerPrefs.SetInt(PrefKeyVfxEnabled, enabled ? 1 : 0);

        RefreshUI();
    }

    // ---------- Частицы ----------

    private bool IsParticlesFull()
    {
        return controller == null || !GameControllerReflection.GetBool(controller, FieldParticleOptimization, false);
    }

    private void OnParticleToggleChanged(bool full)
    {
        if (controller == null)
        {
            RefreshUI();
            return;
        }

        GameControllerReflection.SetBool(controller, FieldParticleOptimization, !full);

        if (!full)
        {
            GameControllerReflection.Invoke(controller, "ApplyParticleOptimization");
        }
        else
        {
            RestoreParticleSettings();
        }

        if (saveToPlayerPrefs)
            PlayerPrefs.SetInt(PrefKeyParticlesFull, full ? 1 : 0);

        RefreshUI();
    }

    // ---------- Снимки и восстановление ----------

    private void CaptureOriginalState()
    {
        originalQualityShadows = QualitySettings.shadows;

        originalLightShadows.Clear();
        foreach (Light lightSource in FindObjectsOfType<Light>(true))
        {
            if (lightSource != null)
                originalLightShadows[lightSource] = lightSource.shadows;
        }

        vfxSnapshots.Clear();
        foreach (VisualEffect effect in FindObjectsOfType<VisualEffect>(true))
        {
            if (effect != null)
                vfxSnapshots.Add(new VfxSnapshot { effect = effect, wasEnabled = effect.enabled });
        }

        particlePlayingSnapshots.Clear();
        particleOptimizationSnapshots.Clear();

        foreach (ParticleSystem system in FindObjectsOfType<ParticleSystem>(true))
        {
            if (system == null) continue;

            particlePlayingSnapshots.Add(new ParticlePlayingSnapshot
            {
                system = system,
                wasPlaying = system.isPlaying
            });

            ParticleSystem.MainModule main = system.main;
            ParticleSystem.EmissionModule emission = system.emission;
            ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();

            ParticleOptimizationSnapshot snapshot = new ParticleOptimizationSnapshot
            {
                system = system,
                maxParticles = main.maxParticles,
                startSizeMultiplier = main.startSizeMultiplier,
                rateOverTime = emission.rateOverTimeMultiplier,
                rateOverDistance = emission.rateOverDistanceMultiplier,
                renderer = renderer
            };

            if (renderer != null)
            {
                snapshot.shadowCastingMode = renderer.shadowCastingMode;
                snapshot.receiveShadows = renderer.receiveShadows;
                snapshot.sortMode = renderer.sortMode;
            }

            particleOptimizationSnapshots.Add(snapshot);
        }
    }

    private void RestoreVfxState()
    {
        foreach (VfxSnapshot snapshot in vfxSnapshots)
        {
            if (snapshot.effect != null)
                snapshot.effect.enabled = snapshot.wasEnabled;
        }

        foreach (ParticlePlayingSnapshot snapshot in particlePlayingSnapshots)
        {
            if (snapshot.system != null && snapshot.wasPlaying && !snapshot.system.isPlaying)
                snapshot.system.Play();
        }
    }

    private void RestoreParticleSettings()
    {
        foreach (ParticleOptimizationSnapshot snapshot in particleOptimizationSnapshots)
        {
            if (snapshot.system == null) continue;

            ParticleSystem.MainModule main = snapshot.system.main;
            main.maxParticles = snapshot.maxParticles;
            main.startSizeMultiplier = snapshot.startSizeMultiplier;

            ParticleSystem.EmissionModule emission = snapshot.system.emission;
            emission.rateOverTimeMultiplier = snapshot.rateOverTime;
            emission.rateOverDistanceMultiplier = snapshot.rateOverDistance;

            if (snapshot.renderer != null)
            {
                snapshot.renderer.shadowCastingMode = snapshot.shadowCastingMode;
                snapshot.renderer.receiveShadows = snapshot.receiveShadows;
                snapshot.renderer.sortMode = snapshot.sortMode;
            }
        }
    }

    // ---------- PlayerPrefs ----------

    private void LoadSavedSettingsBeforeGameController()
    {
        if (!saveToPlayerPrefs) return;

        if (PlayerPrefs.HasKey(PrefKeyQuality))
        {
            int savedQuality = Mathf.Clamp(PlayerPrefs.GetInt(PrefKeyQuality), 0, Mathf.Max(0, QualitySettings.names.Length - 1));
            QualitySettings.SetQualityLevel(savedQuality, true);
        }

        if (PlayerPrefs.HasKey(PrefKeyMasterVolume))
            AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefKeyMasterVolume, 1f));

        GameController target = GameControllerReflection.Find();
        if (target == null) return;

        if (PlayerPrefs.HasKey(PrefKeyRenderScale))
        {
            float scale = Mathf.Clamp(PlayerPrefs.GetFloat(PrefKeyRenderScale, 1f), minRenderScale, 1f);
            GameControllerReflection.SetFloat(target, FieldRenderScale, scale);
        }

        if (PlayerPrefs.HasKey(PrefKeyShadowsEnabled))
        {
            bool shadowsEnabled = PlayerPrefs.GetInt(PrefKeyShadowsEnabled, 0) == 1;
            GameControllerReflection.SetBool(target, FieldShadows, !shadowsEnabled);
        }

        if (PlayerPrefs.HasKey(PrefKeyVfxEnabled))
        {
            bool vfxEnabled = PlayerPrefs.GetInt(PrefKeyVfxEnabled, 0) == 1;
            GameControllerReflection.SetBool(target, FieldVfxOnlySnowmen, !vfxEnabled);
        }

        if (PlayerPrefs.HasKey(PrefKeyParticlesFull))
        {
            bool particlesFull = PlayerPrefs.GetInt(PrefKeyParticlesFull, 0) == 1;
            GameControllerReflection.SetBool(target, FieldParticleOptimization, !particlesFull);
        }
    }
}
