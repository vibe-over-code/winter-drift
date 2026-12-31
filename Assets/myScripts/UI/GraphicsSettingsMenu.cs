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
    private const string PrefKeyLegacySettingsCleared = "WinterDrift.Settings.LegacyCleared";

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
    private MobileControlsLayoutSettings controlsLayout;
    private bool localShadowsEnabled = true;
    private bool localVfxEnabled = true;
    private bool localParticlesFull = true;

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
    private static void ApplyUltraOnBoot()
    {
        ForceUltraQuality();
        AudioListener.volume = PlayerPrefs.GetFloat(PrefKeyMasterVolume, 1f);
        ApplyRenderScaleToPipeline(PlayerPrefs.GetFloat(PrefKeyRenderScale, 1f));

        // Quality is always Ultra; do not restore a saved quality preset.
        DeleteLegacyPref(PrefKeyQuality);

        // One-time reset of the three effect toggles saved by older builds, so an old
        // "off" state cannot survive the update. Later user choices are kept normally.
        if (PlayerPrefs.GetInt(PrefKeyLegacySettingsCleared, 0) == 0)
        {
            DeleteLegacyPref(PrefKeyShadowsEnabled);
            DeleteLegacyPref(PrefKeyVfxEnabled);
            DeleteLegacyPref(PrefKeyParticlesFull);
            PlayerPrefs.SetInt(PrefKeyLegacySettingsCleared, 1);
        }

        PlayerPrefs.Save();
    }

    private static void DeleteLegacyPref(string key)
    {
        if (PlayerPrefs.HasKey(key))
            PlayerPrefs.DeleteKey(key);
    }

    public static void ForceUltraQuality()
    {
        int ultraIndex = System.Array.IndexOf(QualitySettings.names, "Ultra");
        if (ultraIndex < 0)
            ultraIndex = QualitySettings.names.Length - 1;

        if (ultraIndex >= 0)
            QualitySettings.SetQualityLevel(ultraIndex, true);
    }

    private void Awake()
    {
        ForceUltraQuality();

        // Снимки делаем до Start GameController, чтобы было что восстанавливать при выключении оптимизаций.
        CaptureOriginalState();

        // Загруженные настройки применяем до Start GameController — он сам применит их у себя.
        LoadSavedSettingsBeforeGameController();
    }

    private void Start()
    {
        controller = GameControllerReflection.Find();
        if (controller == null)
            Debug.Log("[GraphicsSettingsMenu] GameController не найден — переключатели применяются напрямую к сцене.");

        WireCloseButtons();
        SetupRenderScaleSlider();
        SetupMasterVolumeSlider();
        SetupToggles();

        controlsLayout = GetComponent<MobileControlsLayoutSettings>();
        if (controlsLayout == null)
            controlsLayout = gameObject.AddComponent<MobileControlsLayoutSettings>();
        controlsLayout.Configure(panelRoot);

        RefreshUI();
    }

    private void Update()
    {
        if (toggleKey == KeyCode.None || panelRoot == null || !Input.GetKeyDown(toggleKey)) return;

        if (controlsLayout != null && controlsLayout.IsEditingLayout)
            controlsLayout.FinishLayoutMode();
        else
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
        if (controlsLayout != null && controlsLayout.IsEditingLayout)
            controlsLayout.FinishLayoutMode();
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
            shadowsToggle.interactable = true;
            shadowsToggle.SetIsOnWithoutNotify(IsShadowsEnabled());
        }

        if (vfxToggle != null)
        {
            vfxToggle.interactable = true;
            vfxToggle.SetIsOnWithoutNotify(IsVfxEnabled());
        }

        if (particleToggle != null)
        {
            particleToggle.interactable = true;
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

        return localShadowsEnabled;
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
        localShadowsEnabled = enabled;

        if (controller != null)
            GameControllerReflection.SetBool(controller, FieldShadows, !enabled);

        if (!enabled)
        {
            QualitySettings.shadows = ShadowQuality.Disable;

            foreach (Light lightSource in FindObjectsOfType<Light>(true))
            {
                if (lightSource == null) continue;

                // Snapshot lights spawned after Awake (e.g. car lights) so they can be restored too.
                if (!originalLightShadows.ContainsKey(lightSource))
                    originalLightShadows[lightSource] = lightSource.shadows;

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
        if (controller != null)
            return !GameControllerReflection.GetBool(controller, FieldVfxOnlySnowmen, false);

        return localVfxEnabled;
    }

    private void OnVfxToggleChanged(bool enabled)
    {
        localVfxEnabled = enabled;

        if (controller != null)
            GameControllerReflection.SetBool(controller, FieldVfxOnlySnowmen, !enabled);

        if (!enabled)
            DisableVfxExceptSnowmen();
        else
            RestoreVfxState();

        if (saveToPlayerPrefs)
            PlayerPrefs.SetInt(PrefKeyVfxEnabled, enabled ? 1 : 0);

        RefreshUI();
    }

    private void DisableVfxExceptSnowmen()
    {
        foreach (VisualEffect effect in FindObjectsOfType<VisualEffect>(true))
        {
            if (effect == null || IsSnowmanEffect(effect.transform)) continue;

            EnsureVfxSnapshot(effect);
            effect.enabled = false;
        }

        foreach (ParticleSystem particles in FindObjectsOfType<ParticleSystem>(true))
        {
            if (particles == null || IsSnowmanEffect(particles.transform)) continue;

            EnsureParticleSnapshots(particles);
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private static bool IsSnowmanEffect(Transform effectTransform)
    {
        for (Transform current = effectTransform; current != null; current = current.parent)
            if (current.name.IndexOf("Snowman", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                current.name.IndexOf("SnowFX", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return true;

        return false;
    }

    // ---------- Частицы ----------

    private bool IsParticlesFull()
    {
        if (controller != null)
            return !GameControllerReflection.GetBool(controller, FieldParticleOptimization, false);

        return localParticlesFull;
    }

    private void OnParticleToggleChanged(bool full)
    {
        localParticlesFull = full;

        if (controller != null)
            GameControllerReflection.SetBool(controller, FieldParticleOptimization, !full);

        if (!full)
            ApplyParticleOptimization();
        else
            RestoreParticleSettings();

        if (saveToPlayerPrefs)
            PlayerPrefs.SetInt(PrefKeyParticlesFull, full ? 1 : 0);

        RefreshUI();
    }

    private void ApplyParticleOptimization()
    {
        foreach (ParticleSystem particles in FindObjectsOfType<ParticleSystem>(true))
        {
            if (particles == null) continue;

            EnsureParticleSnapshots(particles);

            ParticleSystem.MainModule main = particles.main;
            main.maxParticles = Mathf.Max(1, Mathf.RoundToInt(main.maxParticles * 0.25f));
            main.startSizeMultiplier *= 0.65f;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTimeMultiplier *= 0.4f;
            emission.rateOverDistanceMultiplier *= 0.4f;

            ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
            if (renderer == null) continue;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortMode = ParticleSystemSortMode.None;
        }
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
            EnsureParticleSnapshots(system);
        }
    }

    private void EnsureVfxSnapshot(VisualEffect effect)
    {
        if (effect == null) return;

        for (int i = 0; i < vfxSnapshots.Count; i++)
            if (vfxSnapshots[i].effect == effect)
                return;

        vfxSnapshots.Add(new VfxSnapshot { effect = effect, wasEnabled = effect.enabled });
    }

    private void EnsureParticleSnapshots(ParticleSystem system)
    {
        if (system == null) return;

        bool hasPlayingSnapshot = false;
        for (int i = 0; i < particlePlayingSnapshots.Count; i++)
        {
            if (particlePlayingSnapshots[i].system == system)
            {
                hasPlayingSnapshot = true;
                break;
            }
        }

        if (!hasPlayingSnapshot)
        {
            particlePlayingSnapshots.Add(new ParticlePlayingSnapshot
            {
                system = system,
                wasPlaying = system.isPlaying
            });
        }

        for (int i = 0; i < particleOptimizationSnapshots.Count; i++)
            if (particleOptimizationSnapshots[i].system == system)
                return;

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
        if (!saveToPlayerPrefs)
        {
            localShadowsEnabled = true;
            localVfxEnabled = true;
            localParticlesFull = true;
            return;
        }

        localShadowsEnabled = !PlayerPrefs.HasKey(PrefKeyShadowsEnabled) || PlayerPrefs.GetInt(PrefKeyShadowsEnabled, 1) == 1;
        localVfxEnabled = !PlayerPrefs.HasKey(PrefKeyVfxEnabled) || PlayerPrefs.GetInt(PrefKeyVfxEnabled, 1) == 1;
        localParticlesFull = !PlayerPrefs.HasKey(PrefKeyParticlesFull) || PlayerPrefs.GetInt(PrefKeyParticlesFull, 1) == 1;

        float renderScale = Mathf.Clamp(PlayerPrefs.GetFloat(PrefKeyRenderScale, 1f), minRenderScale, 1f);
        AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefKeyMasterVolume, 1f));
        ApplyRenderScaleToPipeline(renderScale);

        GameController target = GameControllerReflection.Find();
        if (target != null)
        {
            GameControllerReflection.SetFloat(target, FieldRenderScale, renderScale);
            GameControllerReflection.SetBool(target, FieldShadows, !localShadowsEnabled);
            GameControllerReflection.SetBool(target, FieldVfxOnlySnowmen, !localVfxEnabled);
            GameControllerReflection.SetBool(target, FieldParticleOptimization, !localParticlesFull);
            return;
        }

        // No GameController in this scene (e.g. garage): apply the saved state directly.
        if (!localShadowsEnabled) ApplyShadowsEnabled(false);
        if (!localVfxEnabled) DisableVfxExceptSnowmen();
        if (!localParticlesFull) ApplyParticleOptimization();
    }
}
