using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

public static class WinterUIBuilder
{
    private const string ThemeDir = "Assets/UI/WinterTheme";
    private const string SpritesDir = ThemeDir + "/Sprites";
    private const string MaterialsDir = ThemeDir + "/Materials";
    private const string FontsDir = ThemeDir + "/Fonts";
    private const string ShaderPath = ThemeDir + "/Shaders/WinterFrostedPanel.shader";
    private const string RobotoFontPath = FontsDir + "/Roboto-Bold SDF.asset";
    private const string SettingsPrefabPath = "Assets/myprefs/Settings.prefab";
    private const string RewardPrefabPath = "Assets/myprefs/ad.prefab";
    private const string GameControllerPrefabPath = "Assets/myprefs/GameController.prefab";

    private const string RubikFontPath = "Assets/fonts/russian/RubikDoodleShadow-Regular SDF.asset";
    private const string SnowburstFontPath = "Assets/fonts/Snowburst_One/SnowburstOne-Regular SDF.asset";
    private const string RobotoSourceTtf = "Assets/TextMesh Pro/Examples & Extras/Fonts/Roboto-Bold.ttf";

    private static readonly Color SelectedQualityText = new Color(0.03f, 0.09f, 0.15f, 1f);
    private static readonly Color NormalQualityText = new Color(0.85f, 0.94f, 0.99f, 1f);

    public static void BuildAll()
    {
        var log = new StringBuilder();
        try
        {
            EnsureFolders();
            ImportSprites(log);
            var bodyFont = EnsureRobotoFont(log);
            var rubricFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RubikFontPath);
            var numberFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(SnowburstFontPath);
            if (rubricFont == null) throw new Exception("Missing font: " + RubikFontPath);
            if (numberFont == null) throw new Exception("Missing font: " + SnowburstFontPath);

            CreateMaterials(log);

            var matPanel = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/M_FrostedPanel_Settings.mat");
            var matGold = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/M_FrostedPanel_Reward.mat");
            var matShadow = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/M_FrostedPanel_Shadow.mat");
            var matShadowGold = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/M_FrostedPanel_ShadowGold.mat");
            var matDim = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/M_FrostOverlay_Backdrop.mat");

            BuildSettingsPrefab(rubricFont, bodyFont, numberFont, matPanel, matShadow, matDim);
            log.AppendLine("Built " + SettingsPrefabPath);
            BuildRewardPrefab(rubricFont, bodyFont, numberFont, matGold, matShadowGold, matDim);
            log.AppendLine("Built " + RewardPrefabPath);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var settingsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SettingsPrefabPath);
            var rewardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RewardPrefabPath);
            var popup = rewardPrefab.GetComponent<RewardOfferPopup>();
            if (settingsPrefab == null || popup == null) throw new Exception("Built prefabs could not be loaded");

            UpdateGameControllerPrefab(popup, log);
            PatchScene("Assets/ACC_Lite/Scenes/Demo.unity", settingsPrefab, popup, log);
            PatchScene("Assets/Scenes/second.unity", settingsPrefab, popup, log);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            log.AppendLine("BUILD_OK");
        }
        catch (Exception e)
        {
            log.AppendLine("BUILD_FAILED: " + e);
            File.WriteAllText("E:/proj/unityp/wd_work/build_out.txt", log.ToString(), Encoding.UTF8);
            Debug.LogError(e);
            throw;
        }
        File.WriteAllText("E:/proj/unityp/wd_work/build_out.txt", log.ToString(), Encoding.UTF8);
    }

    // ---------------------------------------------------------------------
    // Folders, sprites, font, materials
    // ---------------------------------------------------------------------

    private static void EnsureFolders()
    {
        EnsureFolder("Assets/UI");
        EnsureFolder("Assets/UI/WinterTheme");
        EnsureFolder(ThemeDir + "/Sprites");
        EnsureFolder(ThemeDir + "/Shaders");
        EnsureFolder(MaterialsDir);
        EnsureFolder(FontsDir);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        string leaf = Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }

    private static void ImportSprites(StringBuilder log)
    {
        var borderByFile = new Dictionary<string, float>
        {
            { "UI_Round8.png", 16f },
            { "UI_RoundOutline8.png", 16f },
            { "UI_Round16.png", 24f },
            { "UI_RoundOutline16.png", 24f },
            { "UI_Round24.png", 32f },
            { "UI_RoundOutline24.png", 32f },
            { "UI_ButtonCyan.png", 32f },
            { "UI_ButtonGold.png", 32f },
            { "UI_ButtonDanger.png", 32f },
        };

        foreach (string file in Directory.GetFiles(SpritesDir, "*.png"))
        {
            string path = file.Replace('\\', '/');
            string name = Path.GetFileName(path);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                importer = AssetImporter.GetAtPath(path) as TextureImporter;
            }
            if (importer == null) throw new Exception("No TextureImporter for " + path);

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.spriteBorder = borderByFile.TryGetValue(name, out float border) ? new Vector4(border, border, border, border) : Vector4.zero;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 512;
            importer.sRGBTexture = true;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spriteMode = (int)SpriteImportMode.Single;
            importer.SetTextureSettings(settings);

            importer.SaveAndReimport();
        }
        log.AppendLine("Imported sprites");
    }

    private static TMP_FontAsset EnsureRobotoFont(StringBuilder log)
    {
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RobotoFontPath);
        if (existing != null) return existing;

        var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(RobotoSourceTtf);
        if (sourceFont == null) throw new Exception("Missing Roboto source font: " + RobotoSourceTtf);

        var fontAsset = TMP_FontAsset.CreateFontAsset(sourceFont, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        if (fontAsset == null) throw new Exception("TMP_FontAsset.CreateFontAsset returned null");

        fontAsset.name = "Roboto-Bold SDF";

        var chars = new StringBuilder();
        for (char c = ' '; c <= '~'; c++) chars.Append(c);
        for (char c = '\u0400'; c <= '\u045F'; c++) chars.Append(c);
        chars.Append("№«»—–…•×");
        fontAsset.TryAddCharacters(chars.ToString(), out string _);

        AssetDatabase.CreateAsset(fontAsset, RobotoFontPath);
        foreach (var atlas in fontAsset.atlasTextures)
        {
            if (atlas == null) continue;
            atlas.name = "Roboto-Bold SDF Atlas";
            AssetDatabase.AddObjectToAsset(atlas, fontAsset);
        }
        if (fontAsset.material != null)
        {
            fontAsset.material.name = "Roboto-Bold SDF Material";
            if (!AssetDatabase.Contains(fontAsset.material))
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
        }
        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();
        log.AppendLine("Created Roboto TMP font asset");
        return fontAsset;
    }

    private static Material EnsureMaterial(string name, Shader shader, Action<Material> init)
    {
        string path = MaterialsDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            mat.name = name;
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = shader;
        init(mat);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void CreateMaterials(StringBuilder log)
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        if (shader == null)
        {
            AssetDatabase.ImportAsset(ShaderPath, ImportAssetOptions.ForceUpdate);
            shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        }
        if (shader == null) throw new Exception("Missing shader at " + ShaderPath + " (compile error?)");

        EnsureMaterial("M_FrostedPanel_Settings", shader, m =>
        {
            m.SetColor("_Color", new Color(0.055f, 0.13f, 0.235f, 0.95f));
            m.SetColor("_Color2", new Color(0.018f, 0.055f, 0.13f, 0.97f));
            m.SetColor("_Accent", new Color(0.52f, 0.90f, 1.0f, 1f));
            m.SetColor("_Accent2", new Color(0.32f, 0.60f, 1.0f, 1f));
            m.SetFloat("_CornerRadius", 48f);
            m.SetVector("_RectSize", new Vector4(1160f, 780f, 0f, 0f));
            m.SetFloat("_BorderWidth", 2.6f);
            m.SetFloat("_BorderSoftness", 1.2f);
            m.SetFloat("_BorderGlow", 1.15f);
            m.SetFloat("_FrostAmount", 0.58f);
            m.SetFloat("_FrostScale", 4.6f);
            m.SetFloat("_FrostSpeed", 0.06f);
            m.SetFloat("_SnowAmount", 0.50f);
            m.SetFloat("_SnowScale", 13f);
            m.SetFloat("_SnowSpeed", 0.16f);
            m.SetFloat("_Shimmer", 0.30f);
            m.SetFloat("_ShimmerSpeed", 0.14f);
            m.SetFloat("_InnerGlow", 0.52f);
            m.SetFloat("_Vignette", 0.42f);
            m.SetFloat("_Grain", 0.024f);
            m.SetFloat("_AnimTime", 0f);
        });

        EnsureMaterial("M_FrostedPanel_Reward", shader, m =>
        {
            m.SetColor("_Color", new Color(0.15f, 0.10f, 0.25f, 0.97f));
            m.SetColor("_Color2", new Color(0.035f, 0.03f, 0.10f, 0.98f));
            m.SetColor("_Accent", new Color(1.0f, 0.84f, 0.46f, 1f));
            m.SetColor("_Accent2", new Color(1.0f, 0.48f, 0.28f, 1f));
            m.SetFloat("_CornerRadius", 52f);
            m.SetVector("_RectSize", new Vector4(1000f, 720f, 0f, 0f));
            m.SetFloat("_BorderWidth", 3.0f);
            m.SetFloat("_BorderSoftness", 1.2f);
            m.SetFloat("_BorderGlow", 1.5f);
            m.SetFloat("_FrostAmount", 0.42f);
            m.SetFloat("_FrostScale", 4.2f);
            m.SetFloat("_FrostSpeed", 0.07f);
            m.SetFloat("_SnowAmount", 0.62f);
            m.SetFloat("_SnowScale", 14f);
            m.SetFloat("_SnowSpeed", 0.20f);
            m.SetFloat("_Shimmer", 0.44f);
            m.SetFloat("_ShimmerSpeed", 0.17f);
            m.SetFloat("_InnerGlow", 0.62f);
            m.SetFloat("_Vignette", 0.44f);
            m.SetFloat("_Grain", 0.024f);
            m.SetFloat("_AnimTime", 0f);
        });

        EnsureMaterial("M_FrostedPanel_Shadow", shader, m =>
        {
            m.SetColor("_Color", new Color(0.0f, 0.01f, 0.03f, 0.60f));
            m.SetColor("_Color2", new Color(0.0f, 0.005f, 0.02f, 0.34f));
            m.SetColor("_Accent", new Color(0.20f, 0.35f, 0.55f, 1f));
            m.SetColor("_Accent2", new Color(0.10f, 0.20f, 0.40f, 1f));
            m.SetFloat("_CornerRadius", 54f);
            m.SetVector("_RectSize", new Vector4(1184f, 804f, 0f, 0f));
            m.SetFloat("_BorderWidth", 0f);
            m.SetFloat("_BorderSoftness", 1f);
            m.SetFloat("_BorderGlow", 0f);
            m.SetFloat("_FrostAmount", 0f);
            m.SetFloat("_FrostScale", 4f);
            m.SetFloat("_FrostSpeed", 0f);
            m.SetFloat("_SnowAmount", 0f);
            m.SetFloat("_SnowScale", 10f);
            m.SetFloat("_SnowSpeed", 0f);
            m.SetFloat("_Shimmer", 0f);
            m.SetFloat("_ShimmerSpeed", 0f);
            m.SetFloat("_InnerGlow", 0f);
            m.SetFloat("_Vignette", 0.65f);
            m.SetFloat("_Grain", 0f);
            m.SetFloat("_AnimTime", 0f);
        });

        EnsureMaterial("M_FrostedPanel_ShadowGold", shader, m =>
        {
            m.SetColor("_Color", new Color(0.02f, 0.005f, 0.03f, 0.62f));
            m.SetColor("_Color2", new Color(0.01f, 0.0f, 0.02f, 0.36f));
            m.SetColor("_Accent", new Color(1f, 0.62f, 0.30f, 1f));
            m.SetColor("_Accent2", new Color(0.8f, 0.32f, 0.22f, 1f));
            m.SetFloat("_CornerRadius", 58f);
            m.SetVector("_RectSize", new Vector4(1026f, 746f, 0f, 0f));
            m.SetFloat("_BorderWidth", 0f);
            m.SetFloat("_BorderSoftness", 1f);
            m.SetFloat("_BorderGlow", 0f);
            m.SetFloat("_FrostAmount", 0.12f);
            m.SetFloat("_FrostScale", 4f);
            m.SetFloat("_FrostSpeed", 0.03f);
            m.SetFloat("_SnowAmount", 0.16f);
            m.SetFloat("_SnowScale", 12f);
            m.SetFloat("_SnowSpeed", 0.08f);
            m.SetFloat("_Shimmer", 0f);
            m.SetFloat("_ShimmerSpeed", 0f);
            m.SetFloat("_InnerGlow", 0f);
            m.SetFloat("_Vignette", 0.7f);
            m.SetFloat("_Grain", 0f);
            m.SetFloat("_AnimTime", 0f);
        });

        EnsureMaterial("M_FrostOverlay_Backdrop", shader, m =>
        {
            m.SetColor("_Color", new Color(0.015f, 0.038f, 0.08f, 0.78f));
            m.SetColor("_Color2", new Color(0.03f, 0.07f, 0.14f, 0.74f));
            m.SetColor("_Accent", new Color(0.36f, 0.68f, 0.96f, 1f));
            m.SetColor("_Accent2", new Color(0.20f, 0.36f, 0.72f, 1f));
            m.SetFloat("_CornerRadius", 0f);
            m.SetVector("_RectSize", new Vector4(1920f, 1080f, 0f, 0f));
            m.SetFloat("_BorderWidth", 0f);
            m.SetFloat("_BorderSoftness", 1f);
            m.SetFloat("_BorderGlow", 0f);
            m.SetFloat("_FrostAmount", 0.35f);
            m.SetFloat("_FrostScale", 3.2f);
            m.SetFloat("_FrostSpeed", 0.035f);
            m.SetFloat("_SnowAmount", 0.28f);
            m.SetFloat("_SnowScale", 10f);
            m.SetFloat("_SnowSpeed", 0.10f);
            m.SetFloat("_Shimmer", 0.05f);
            m.SetFloat("_ShimmerSpeed", 0.05f);
            m.SetFloat("_InnerGlow", 0.14f);
            m.SetFloat("_Vignette", 0.86f);
            m.SetFloat("_Grain", 0.015f);
            m.SetFloat("_AnimTime", 0f);
        });
        log.AppendLine("Created materials");
    }

    // ---------------------------------------------------------------------
    // Shared UI helpers
    // ---------------------------------------------------------------------

    private static Sprite Sp(string file)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesDir + "/" + file);
        if (sprite == null) throw new Exception("Missing sprite: " + file);
        return sprite;
    }

    private static void SetTL(RectTransform rt, float x, float top, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -top);
        rt.sizeDelta = new Vector2(w, h);
    }

    private static void SetTR(RectTransform rt, float right, float top, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-right, -top);
        rt.sizeDelta = new Vector2(w, h);
    }

    private static void SetCenter(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
    }

    private static RectTransform MakeRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static RectTransform Place(Transform parent, string name, float x, float top, float w, float h)
    {
        var rt = MakeRect(name, parent);
        SetTL(rt, x, top, w, h);
        return rt;
    }

    private static RectTransform PlaceTR(Transform parent, string name, float right, float top, float w, float h)
    {
        var rt = MakeRect(name, parent);
        SetTR(rt, right, top, w, h);
        return rt;
    }

    private static RectTransform PlaceCenter(Transform parent, string name, float x, float y, float w, float h)
    {
        var rt = MakeRect(name, parent);
        SetCenter(rt, x, y, w, h);
        return rt;
    }

    private static RectTransform Stretch(Transform parent, string name, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
    {
        var rt = MakeRect(name, parent);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
        return rt;
    }

    private static Image AddImage(RectTransform rt, Sprite sprite, Color color, bool sliced, bool raycast, Material material = null)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = raycast;
        if (material != null) img.material = material;
        img.type = (sliced && sprite != null && sprite.border.sqrMagnitude > 0f) ? Image.Type.Sliced : Image.Type.Simple;
        if (img.type == Image.Type.Sliced) img.pixelsPerUnitMultiplier = 1f;
        return img;
    }

    private static TextMeshProUGUI AddText(Transform parent, string name, float x, float top, float w, float h, string text, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align, float spacing = 0f)
    {
        var rt = Place(parent, name, x, top, w, h);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.characterSpacing = spacing;
        t.text = text;
        t.raycastTarget = false;
        t.richText = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        return t;
    }

    private static Button AddButton(RectTransform rt, Graphic target)
    {
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = target;
        button.transition = Selectable.Transition.ColorTint;
        var colors = ColorBlock.defaultColorBlock;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.95f, 0.98f, 1f, 1f);
        colors.pressedColor = new Color(0.78f, 0.9f, 1f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        return button;
    }

    private static Slider CreateSlider(Transform parent, string name, float x, float top, float width, float trackHeight, float knobSize, float min, float max, float initial)
    {
        var root = Place(parent, name, x, top, width, 40f);

        var catcher = AddImage(root, Sp("UI_Round8.png"), new Color(0f, 0f, 0f, 0.001f), true, true);
        var slider = root.gameObject.AddComponent<Slider>();
        slider.transition = Selectable.Transition.None;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };

        var trackRt = MakeRect("Track", root);
        trackRt.anchorMin = new Vector2(0f, 0.5f);
        trackRt.anchorMax = new Vector2(1f, 0.5f);
        trackRt.pivot = new Vector2(0.5f, 0.5f);
        trackRt.anchoredPosition = Vector2.zero;
        trackRt.sizeDelta = new Vector2(0f, trackHeight);
        AddImage(trackRt, Sp("UI_Round8.png"), new Color(0.025f, 0.07f, 0.14f, 0.92f), true, false);

        var outlineRt = MakeRect("TrackOutline", trackRt);
        outlineRt.anchorMin = Vector2.zero;
        outlineRt.anchorMax = Vector2.one;
        outlineRt.offsetMin = Vector2.zero;
        outlineRt.offsetMax = Vector2.zero;
        AddImage(outlineRt, Sp("UI_RoundOutline8.png"), new Color(0.5f, 0.78f, 1f, 0.20f), true, false);

        var fillArea = MakeRect("Fill Area", root);
        fillArea.anchorMin = new Vector2(0f, 0.5f);
        fillArea.anchorMax = new Vector2(1f, 0.5f);
        fillArea.pivot = new Vector2(0.5f, 0.5f);
        fillArea.anchoredPosition = Vector2.zero;
        fillArea.sizeDelta = new Vector2(0f, trackHeight);

        var fillRt = MakeRect("Fill", fillArea);
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;
        var fill = AddImage(fillRt, Sp("UI_Round8.png"), new Color(0.33f, 0.84f, 1f, 0.96f), true, false);

        var handleArea = MakeRect("Handle Slide Area", root);
        handleArea.anchorMin = Vector2.zero;
        handleArea.anchorMax = Vector2.one;
        handleArea.pivot = new Vector2(0.5f, 0.5f);
        handleArea.offsetMin = new Vector2(knobSize * 0.5f, 0f);
        handleArea.offsetMax = new Vector2(-knobSize * 0.5f, 0f);

        var handleRt = MakeRect("Handle", handleArea);
        handleRt.anchorMin = new Vector2(0f, 0f);
        handleRt.anchorMax = new Vector2(0f, 1f);
        handleRt.pivot = new Vector2(0.5f, 0.5f);
        handleRt.sizeDelta = new Vector2(knobSize, 0f);
        handleRt.anchoredPosition = Vector2.zero;

        var glowRt = PlaceCenter(handleRt, "Glow", 0f, 0f, knobSize * 2.1f, knobSize * 2.1f);
        AddImage(glowRt, Sp("UI_Glow.png"), new Color(0.45f, 0.86f, 1f, 0.42f), false, false);

        var knobRt = PlaceCenter(handleRt, "Knob", 0f, 0f, knobSize, knobSize);
        AddImage(knobRt, Sp("UI_Circle.png"), new Color(0.93f, 0.98f, 1f, 1f), false, false);

        slider.fillRect = fillRt;
        slider.handleRect = handleRt;
        slider.targetGraphic = catcher;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = min;
        slider.maxValue = max;
        slider.wholeNumbers = false;
        slider.SetValueWithoutNotify(initial);
        slider.value = initial;
        return slider;
    }

    private static Toggle CreateToggleCard(Transform parent, string name, float x, float top, float w, float h, Sprite icon, string title, string description, string valueName, string initialValue, TMP_FontAsset bodyFont, out TMP_Text valueText, out Button closeButton)
    {
        closeButton = null;
        var card = Place(parent, name, x, top, w, h);
        var bg = AddImage(card, Sp("UI_Round24.png"), new Color(0.07f, 0.17f, 0.29f, 0.60f), true, true);

        var outline = Stretch(card, "Outline");
        AddImage(outline, Sp("UI_RoundOutline24.png"), new Color(0.48f, 0.78f, 0.98f, 0.22f), true, false);

        var tile = Place(card, "IconTile", 20f, 22f, 56f, 56f);
        AddImage(tile, Sp("UI_Round16.png"), new Color(0.38f, 0.75f, 1f, 0.16f), true, false);
        var iconRt = PlaceCenter(tile, "Icon", 0f, 0f, 30f, 30f);
        AddImage(iconRt, icon, new Color(0.72f, 0.95f, 1f, 1f), false, false);

        AddText(card, "Title", 90f, 22f, 140f, 26f, title, bodyFont, 19f, new Color(0.93f, 0.97f, 1f, 1f), TextAlignmentOptions.MidlineLeft, 4f);
        valueText = AddText(card, valueName, 90f, 50f, 140f, 24f, initialValue, bodyFont, 17f, new Color(0.64f, 0.92f, 1f, 1f), TextAlignmentOptions.MidlineLeft, 0f);
        AddText(card, "Description", 20f, 102f, w - 40f, 26f, description, bodyFont, 15f, new Color(0.55f, 0.75f, 0.91f, 1f), TextAlignmentOptions.MidlineLeft, 0f);

        var toggle = card.gameObject.AddComponent<Toggle>();
        toggle.targetGraphic = bg;
        toggle.graphic = null;
        toggle.transition = Selectable.Transition.None;
        toggle.toggleTransition = Toggle.ToggleTransition.None;
        toggle.isOn = true;
        toggle.navigation = new Navigation { mode = Navigation.Mode.None };

        var switchRt = Place(card, "Switch", w - 20f - 74f, 26f, 74f, 40f);
        var trackRt = Stretch(switchRt, "Track");
        var track = AddImage(trackRt, Sp("UI_Round16.png"), new Color(0.1f, 0.27f, 0.43f, 0.95f), true, false);

        var fillRt = Stretch(switchRt, "Fill");
        var fill = AddImage(fillRt, Sp("UI_Round16.png"), new Color(0.33f, 0.84f, 1f, 0.95f), true, false);

        var borderRt = Stretch(switchRt, "Border");
        var border = AddImage(borderRt, Sp("UI_RoundOutline16.png"), new Color(0.62f, 0.94f, 1f, 0.85f), true, false);

        var knob = PlaceCenter(switchRt, "Knob", 18f, 0f, 30f, 30f);
        AddImage(knob, Sp("UI_Circle.png"), new Color(0.95f, 0.99f, 1f, 1f), false, false);

        var visual = card.gameObject.AddComponent<WinterToggleVisual>();
        var vso = new SerializedObject(visual);
        SetObj(vso, "toggle", toggle);
        SetObj(vso, "knob", knob);
        SetObj(vso, "track", track);
        SetObj(vso, "fill", fill);
        SetObj(vso, "border", border);
        vso.ApplyModifiedPropertiesWithoutUndo();

        return toggle;
    }

    // ---------------------------------------------------------------------
    // Settings prefab
    // ---------------------------------------------------------------------

    private static void BuildSettingsPrefab(TMP_FontAsset rubricFont, TMP_FontAsset bodyFont, TMP_FontAsset numberFont, Material matPanel, Material matShadow, Material matDim)
    {
        var root = MakeRect("Settings", null);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;
        root.pivot = new Vector2(0.5f, 0.5f);

        var group = root.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 1f;
        group.interactable = true;
        group.blocksRaycasts = true;

        var dim = Stretch(root, "Backdrop");
        AddImage(dim, null, Color.white, false, true, matDim).gameObject.AddComponent<WinterPanelSurface>();

        var shadow = PlaceCenter(root, "PanelShadow", 0f, -18f, 1184f, 804f);
        AddImage(shadow, null, Color.white, false, false, matShadow);
        var shadowSurface = shadow.gameObject.AddComponent<WinterPanelSurface>();
        SetSurfaceFallback(shadowSurface, 1184f, 804f);

        var panel = PlaceCenter(root, "Panel", 0f, 0f, 1160f, 780f);
        AddImage(panel, null, Color.white, false, true, matPanel);
        var panelSurface = panel.gameObject.AddComponent<WinterPanelSurface>();
        SetSurfaceFallback(panelSurface, 1160f, 780f);

        // Header
        var iconTile = Place(panel, "HeaderIconTile", 56f, 38f, 72f, 72f);
        AddImage(iconTile, Sp("UI_Round16.png"), new Color(0.42f, 0.82f, 1f, 0.16f), true, false);
        var iconOutline = Stretch(iconTile, "Outline");
        AddImage(iconOutline, Sp("UI_RoundOutline16.png"), new Color(0.55f, 0.9f, 1f, 0.45f), true, false);
        var iconRt = PlaceCenter(iconTile, "Icon", 0f, 0f, 42f, 42f);
        AddImage(iconRt, Sp("icon_settings.png"), new Color(0.74f, 0.96f, 1f, 1f), false, false);

        AddText(panel, "Title", 148f, 32f, 700f, 58f, "НАСТРОЙКИ", rubricFont, 50f, new Color(0.97f, 0.99f, 1f, 1f), TextAlignmentOptions.MidlineLeft, 2f);
        AddText(panel, "Subtitle", 150f, 88f, 500f, 26f, "ГРАФИКА И ЗВУК", bodyFont, 18f, new Color(0.62f, 0.84f, 0.96f, 1f), TextAlignmentOptions.MidlineLeft, 10f);

        var closeRt = Place(panel, "CloseButton", 1040f, 36f, 64f, 64f);
        var closeBg = AddImage(closeRt, Sp("UI_Round16.png"), new Color(0.36f, 0.58f, 0.80f, 0.22f), true, true);
        var closeOutline = Stretch(closeRt, "Outline");
        AddImage(closeOutline, Sp("UI_RoundOutline16.png"), new Color(0.56f, 0.86f, 1f, 0.36f), true, false);
        var closeIcon = PlaceCenter(closeRt, "Icon", 0f, 0f, 26f, 26f);
        AddImage(closeIcon, Sp("icon_close.png"), new Color(0.88f, 0.96f, 1f, 1f), false, false);
        AddButton(closeRt, closeBg);

        var divider = Place(panel, "Divider", 56f, 130f, 1048f, 2f);
        AddImage(divider, Sp("UI_Round8.png"), new Color(0.55f, 0.85f, 1f, 0.20f), true, false);

        // Quality section
        AddText(panel, "QualityLabel", 56f, 152f, 560f, 28f, "КАЧЕСТВО ГРАФИКИ", bodyFont, 19f, new Color(0.65f, 0.86f, 0.98f, 1f), TextAlignmentOptions.MidlineLeft, 7f);
        var qualityValue = AddText(panel, "QualityValue", 800f, 150f, 304f, 32f, "Высокое", bodyFont, 24f, new Color(0.72f, 0.95f, 1f, 1f), TextAlignmentOptions.MidlineRight, 2f);

        var qualityGroup = Place(panel, "QualityGroup", 56f, 190f, 1048f, 76f);
        AddImage(qualityGroup, Sp("UI_Round24.png"), new Color(0.03f, 0.08f, 0.15f, 0.58f), true, true);
        var qGroupOutline = Stretch(qualityGroup, "Outline");
        AddImage(qGroupOutline, Sp("UI_RoundOutline24.png"), new Color(0.48f, 0.75f, 0.95f, 0.20f), true, false);

        string[] qualityNames = { "Низкое", "Среднее", "Высокое", "Ультра" };
        for (int i = 0; i < 4; i++)
        {
            var qRt = Place(qualityGroup, "Quality_" + i, 8f + i * 260f, 8f, 252f, 60f);
            var qBg = AddImage(qRt, Sp("UI_Round16.png"), new Color(0.55f, 0.78f, 0.96f, 0.045f), true, true);
            var qOut = Stretch(qRt, "Outline");
            AddImage(qOut, Sp("UI_RoundOutline16.png"), new Color(0.55f, 0.8f, 1f, 0.10f), true, false);
            AddButton(qRt, qBg);

            var selected = Stretch(qRt, "Selected");
            AddImage(selected, Sp("UI_ButtonCyan.png"), Color.white, true, false);
            selected.gameObject.SetActive(i == 2);

            AddText(qRt, "Label", 0f, 0f, 252f, 60f, qualityNames[i], bodyFont, 24f, i == 2 ? SelectedQualityText : NormalQualityText, TextAlignmentOptions.Center, 2f);
        }

        // Sliders
        var renderCard = BuildSliderCard(panel, "RenderCard", 56f, 284f, 516f, 150f, "icon_render.png", "МАСШТАБ РЕНДЕРА", "Чёткость и производительность", "RenderSlider", "RenderValue", numberFont, bodyFont, 0.5f, 1f, 0.7f, out Slider renderSlider, out TMP_Text renderValue);
        var volumeCard = BuildSliderCard(panel, "VolumeCard", 588f, 284f, 516f, 150f, "icon_volume.png", "ГРОМКОСТЬ", "Общий уровень звука", "VolumeSlider", "VolumeValue", numberFont, bodyFont, 0f, 1f, 1f, out Slider volumeSlider, out TMP_Text volumeValue);

        // Toggles
        AddText(panel, "EffectsLabel", 56f, 456f, 400f, 28f, "ЭФФЕКТЫ", bodyFont, 19f, new Color(0.65f, 0.86f, 0.98f, 1f), TextAlignmentOptions.MidlineLeft, 7f);
        AddText(panel, "EffectsHint", 600f, 456f, 504f, 28f, "Нажмите на карточку, чтобы переключить", bodyFont, 15f, new Color(0.55f, 0.75f, 0.9f, 1f), TextAlignmentOptions.MidlineRight, 0f);

        Toggle shadowsToggle = CreateToggleCard(panel, "ShadowsToggle", 56f, 496f, 336f, 146f, Sp("icon_shadows.png"), "ТЕНИ", "Динамические тени от источников света", "ShadowsValue", "Включены", bodyFont, out TMP_Text shadowsValue, out _);
        Toggle vfxToggle = CreateToggleCard(panel, "VfxToggle", 412f, 496f, 336f, 146f, Sp("icon_vfx.png"), "ЭФФЕКТЫ", "VFX, искры, дым и снежные эффекты", "VfxValue", "Все эффекты", bodyFont, out TMP_Text vfxValue, out _);
        Toggle particlesToggle = CreateToggleCard(panel, "ParticlesToggle", 768f, 496f, 336f, 146f, Sp("icon_particles.png"), "ЧАСТИЦЫ", "Плотность и размер систем частиц", "ParticlesValue", "Полные", bodyFont, out TMP_Text particlesValue, out _);

        // Footer
        var infoIcon = Place(panel, "InfoIcon", 56f, 700f, 22f, 22f);
        AddImage(infoIcon, Sp("icon_info.png"), new Color(0.62f, 0.84f, 0.97f, 0.9f), false, false);
        AddText(panel, "FooterInfo", 88f, 694f, 620f, 34f, "Настройки сохраняются автоматически", bodyFont, 16f, new Color(0.57f, 0.77f, 0.92f, 1f), TextAlignmentOptions.MidlineLeft, 0f);

        var doneRt = Place(panel, "DoneButton", 864f, 678f, 240f, 64f);
        var doneBg = AddImage(doneRt, Sp("UI_ButtonCyan.png"), Color.white, true, true);
        AddButton(doneRt, doneBg);
        var doneCheck = Place(doneRt, "CheckIcon", 38f, 20f, 24f, 24f);
        AddImage(doneCheck, Sp("icon_check.png"), new Color(0.03f, 0.12f, 0.19f, 1f), false, false);
        AddText(doneRt, "Label", 44f, 0f, 196f, 64f, "ГОТОВО", bodyFont, 24f, new Color(0.03f, 0.09f, 0.15f, 1f), TextAlignmentOptions.Center, 4f);

        // Reveal animation
        var reveal = root.gameObject.AddComponent<WinterPanelReveal>();
        var rso = new SerializedObject(reveal);
        SetObj(rso, "canvasGroup", group);
        SetObj(rso, "panel", panel);
        rso.FindProperty("fadeDuration").floatValue = 0.24f;
        rso.FindProperty("startScale").floatValue = 0.93f;
        rso.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(root.gameObject, SettingsPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
    }

    private static RectTransform BuildSliderCard(Transform parent, string name, float x, float top, float w, float h, string iconFile, string title, string hint, string sliderName, string valueName, TMP_FontAsset numberFont, TMP_FontAsset bodyFont, float min, float max, float initial, out Slider slider, out TMP_Text valueText)
    {
        var card = Place(parent, name, x, top, w, h);
        AddImage(card, Sp("UI_Round24.png"), new Color(0.07f, 0.17f, 0.29f, 0.60f), true, false);
        var outline = Stretch(card, "Outline");
        AddImage(outline, Sp("UI_RoundOutline24.png"), new Color(0.48f, 0.78f, 0.98f, 0.22f), true, false);

        var tile = Place(card, "IconTile", 22f, 22f, 52f, 52f);
        AddImage(tile, Sp("UI_Round16.png"), new Color(0.38f, 0.75f, 1f, 0.16f), true, false);
        var iconRt = PlaceCenter(tile, "Icon", 0f, 0f, 28f, 28f);
        AddImage(iconRt, Sp(iconFile), new Color(0.72f, 0.95f, 1f, 1f), false, false);

        AddText(card, "Title", 90f, 20f, w - 240f, 26f, title, bodyFont, 18f, new Color(0.93f, 0.97f, 1f, 1f), TextAlignmentOptions.MidlineLeft, 4f);
        AddText(card, "Hint", 90f, 46f, w - 200f, 22f, hint, bodyFont, 15f, new Color(0.57f, 0.78f, 0.93f, 1f), TextAlignmentOptions.MidlineLeft, 0f);

        valueText = AddText(card, valueName, w - 22f - 116f, 16f, 116f, 38f, Mathf.RoundToInt(initial * 100f) + "%", numberFont, 34f, new Color(0.72f, 0.95f, 1f, 1f), TextAlignmentOptions.MidlineRight, 0f);

        slider = CreateSlider(card, sliderName, 22f, 96f, w - 44f, 14f, 32f, min, max, initial);
        return card;
    }

    // ---------------------------------------------------------------------
    // Reward popup prefab
    // ---------------------------------------------------------------------

    private static void BuildRewardPrefab(TMP_FontAsset titleFont, TMP_FontAsset bodyFont, TMP_FontAsset numberFont, Material matPanel, Material matShadow, Material matDim)
    {
        var rootGo = new GameObject("ad", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        rootGo.layer = 5;
        var root = (RectTransform)rootGo.transform;
        var canvas = rootGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = rootGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        scaler.referencePixelsPerUnit = 100f;

        var cg = rootGo.AddComponent<CanvasGroup>();
        cg.alpha = 1f;
        cg.interactable = true;
        cg.blocksRaycasts = true;

        var dim = Stretch(root, "Backdrop");
        AddImage(dim, null, Color.white, false, true, matDim).gameObject.AddComponent<WinterPanelSurface>();

        var shadow = PlaceCenter(root, "PanelShadow", 0f, -16f, 1026f, 746f);
        AddImage(shadow, null, Color.white, false, false, matShadow);
        var shadowSurface = shadow.gameObject.AddComponent<WinterPanelSurface>();
        SetSurfaceFallback(shadowSurface, 1026f, 746f);

        var panel = PlaceCenter(root, "Panel", 0f, 0f, 1000f, 720f);
        AddImage(panel, null, Color.white, false, true, matPanel);
        var panelSurface = panel.gameObject.AddComponent<WinterPanelSurface>();
        SetSurfaceFallback(panelSurface, 1000f, 720f);

        // Top badge
        var badge = Place(panel, "TopBadge", 350f, 32f, 300f, 38f);
        AddImage(badge, Sp("UI_Round16.png"), new Color(1f, 0.8f, 0.42f, 0.14f), true, false);
        var badgeOutline = Stretch(badge, "Outline");
        AddImage(badgeOutline, Sp("UI_RoundOutline16.png"), new Color(1f, 0.83f, 0.46f, 0.5f), true, false);
        var badgeStar = Place(badge, "Star", 22f, 9f, 20f, 20f);
        AddImage(badgeStar, Sp("icon_star.png"), new Color(1f, 0.86f, 0.52f, 1f), false, false);
        AddText(badge, "Label", 48f, 0f, 236f, 38f, "НАГРАДА ЗА ЗАЕЗД", bodyFont, 16f, new Color(1f, 0.87f, 0.56f, 1f), TextAlignmentOptions.MidlineLeft, 6f);

        AddText(panel, "Title", 60f, 80f, 880f, 60f, "УВЕЛИЧЬ НАГРАДУ", titleFont, 46f, new Color(0.97f, 0.98f, 1f, 1f), TextAlignmentOptions.Center, 4f);
        AddText(panel, "Subtitle", 80f, 144f, 840f, 26f, "Короткая реклама умножит ваши очки в 1.5 раза", bodyFont, 20f, new Color(0.74f, 0.83f, 0.96f, 1f), TextAlignmentOptions.Center, 0f);

        var heroGlow = Place(panel, "HeroGlow", 250f, 152f, 500f, 276f);
        AddImage(heroGlow, Sp("UI_Glow.png"), new Color(1f, 0.66f, 0.28f, 0.32f), false, false);

        var multiplier = AddText(panel, "Multiplier", 200f, 166f, 600f, 176f, "x1.5", numberFont, 152f, new Color(1f, 0.86f, 0.48f, 1f), TextAlignmentOptions.Center, 0f);

        var bonusBadge = Place(panel, "BonusBadge", 390f, 326f, 220f, 42f);
        AddImage(bonusBadge, Sp("UI_Round16.png"), new Color(0.09f, 0.07f, 0.17f, 0.84f), true, false);
        var bonusOutline = Stretch(bonusBadge, "Outline");
        AddImage(bonusOutline, Sp("UI_RoundOutline16.png"), new Color(1f, 0.82f, 0.45f, 0.65f), true, false);
        var bonusBadgeText = AddText(bonusBadge, "Label", 0f, 0f, 220f, 42f, "БОНУС +50%", bodyFont, 20f, new Color(1f, 0.86f, 0.5f, 1f), TextAlignmentOptions.Center, 4f);

        // Breakdown
        var breakdown = Place(panel, "Breakdown", 60f, 386f, 880f, 122f);
        AddImage(breakdown, Sp("UI_Round24.png"), new Color(0.035f, 0.045f, 0.12f, 0.64f), true, false);
        var bOutline = Stretch(breakdown, "Outline");
        AddImage(bOutline, Sp("UI_RoundOutline24.png"), new Color(1f, 0.82f, 0.45f, 0.28f), true, false);

        string[] colLabels = { "ЗАРАБОТАНО", "БОНУС x1.5", "С БОНУСОМ" };
        Color[] labelColors =
        {
            new Color(0.64f, 0.75f, 0.92f, 1f),
            new Color(1f, 0.82f, 0.48f, 1f),
            new Color(1f, 0.88f, 0.6f, 1f)
        };
        float colW = 880f / 3f;
        for (int i = 0; i < 3; i++)
        {
            float cx = colW * 0.5f + i * colW;
            AddText(breakdown, "ColLabel_" + i, cx - 140f, 14f, 280f, 24f, colLabels[i], bodyFont, 16f, labelColors[i], TextAlignmentOptions.Center, 5f);
        }
        for (int i = 1; i < 3; i++)
        {
            var sep = Place(breakdown, "Separator_" + i, colW * i - 1f, 20f, 2f, 82f);
            AddImage(sep, Sp("UI_Round8.png"), new Color(1f, 0.82f, 0.5f, 0.18f), true, false);
        }

        var earnedText = AddText(breakdown, "EarnedValue", colW * 0.5f - 140f, 38f, 280f, 68f, "1 240", numberFont, 50f, new Color(0.95f, 0.97f, 1f, 1f), TextAlignmentOptions.Center, 0f);
        var bonusText = AddText(breakdown, "BonusValue", colW * 1.5f - 140f, 38f, 280f, 68f, "+620", numberFont, 50f, new Color(1f, 0.82f, 0.46f, 1f), TextAlignmentOptions.Center, 0f);
        var totalText = AddText(breakdown, "TotalValue", colW * 2.5f - 140f, 38f, 280f, 68f, "1 860", numberFont, 52f, new Color(1f, 0.91f, 0.64f, 1f), TextAlignmentOptions.Center, 0f);

        // Button
        var buttonGlowRt = Place(panel, "ButtonGlow", 160f, 494f, 680f, 160f);
        var buttonGlow = AddImage(buttonGlowRt, Sp("UI_Glow.png"), new Color(1f, 0.78f, 0.36f, 0f), false, false);

        var buttonRt = Place(panel, "RewardButton", 120f, 528f, 760f, 90f);
        var buttonBg = AddImage(buttonRt, Sp("UI_ButtonGold.png"), Color.white, true, true);
        var rewardButton = AddButton(buttonRt, buttonBg);
        var playIcon = Place(buttonRt, "PlayIcon", 54f, 29f, 32f, 32f);
        AddImage(playIcon, Sp("icon_play.png"), new Color(0.07f, 0.09f, 0.16f, 1f), false, false);
        var rewardButtonText = AddText(buttonRt, "Label", 0f, 0f, 760f, 90f, "СМОТРЕТЬ РЕКЛАМУ  x1.5", bodyFont, 27f, new Color(0.07f, 0.09f, 0.16f, 1f), TextAlignmentOptions.Center, 4f);

        var timerText = AddText(panel, "Timer", 100f, 634f, 800f, 26f, "Успейте забрать бонус: 5 сек.", bodyFont, 19f, new Color(0.84f, 0.87f, 0.96f, 1f), TextAlignmentOptions.Center, 0f);

        var bar = Place(panel, "TimerBar", 230f, 670f, 540f, 8f);
        AddImage(bar, Sp("UI_Round8.png"), new Color(0.16f, 0.14f, 0.27f, 0.88f), true, false);
        var fillRt = Stretch(bar, "Fill");
        var timerFill = AddImage(fillRt, Sp("UI_Round8.png"), new Color(1f, 0.82f, 0.44f, 1f), true, false);
        timerFill.type = Image.Type.Filled;
        timerFill.fillMethod = Image.FillMethod.Horizontal;
        timerFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        timerFill.fillAmount = 1f;

        var popup = rootGo.AddComponent<RewardOfferPopup>();
        var so = new SerializedObject(popup);
        SetObj(so, "earnedText", earnedText);
        SetObj(so, "bonusText", bonusText);
        SetObj(so, "totalText", totalText);
        SetObj(so, "multiplierText", multiplier);
        SetObj(so, "bonusBadgeText", bonusBadgeText);
        SetObj(so, "timerText", timerText);
        SetObj(so, "timerFill", timerFill);
        SetObj(so, "rewardButton", rewardButton);
        SetObj(so, "rewardButtonText", rewardButtonText);
        SetObj(so, "buttonGlow", buttonGlow);
        SetObj(so, "panel", panel);
        SetObj(so, "canvasGroup", cg);
        so.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(rootGo, RewardPrefabPath);
        UnityEngine.Object.DestroyImmediate(rootGo);
    }

    private static void SetSurfaceFallback(WinterPanelSurface surface, float width, float height)
    {
        var so = new SerializedObject(surface);
        so.FindProperty("fallbackWidth").floatValue = width;
        so.FindProperty("fallbackHeight").floatValue = height;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------------------------------------------------------------------
    // Serialized helpers
    // ---------------------------------------------------------------------

    private static void SetObj(SerializedObject so, string propertyName, UnityEngine.Object value)
    {
        var prop = so.FindProperty(propertyName);
        if (prop == null) throw new Exception("Serialized property not found: " + propertyName + " on " + so.targetObject.GetType().Name);
        prop.objectReferenceValue = value;
    }

    private static void SetObjArray(SerializedObject so, string propertyName, UnityEngine.Object[] values)
    {
        var prop = so.FindProperty(propertyName);
        if (prop == null) throw new Exception("Serialized array property not found: " + propertyName + " on " + so.targetObject.GetType().Name);
        prop.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    private static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var found = FindDeep(root.GetChild(i), name);
            if (found != null) return found;
        }
        return null;
    }

    private static T FindDeep<T>(Transform root, string name) where T : Component
    {
        var t = FindDeep(root, name);
        if (t == null) throw new Exception("Object not found: " + name);
        var c = t.GetComponent<T>();
        if (c == null) throw new Exception("Component " + typeof(T).Name + " not found on " + name);
        return c;
    }

    // ---------------------------------------------------------------------
    // Scene and prefab patching
    // ---------------------------------------------------------------------

    private static void UpdateGameControllerPrefab(RewardOfferPopup popup, StringBuilder log)
    {
        var contents = PrefabUtility.LoadPrefabContents(GameControllerPrefabPath);
        try
        {
            var gc = contents.GetComponent<GameController>();
            if (gc == null) throw new Exception("GameController not found in prefab");
            var so = new SerializedObject(gc);
            SetObj(so, "RewardOfferPopupPrefab", popup);
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(contents, GameControllerPrefabPath);
            log.AppendLine("Patched " + GameControllerPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    private static void PatchScene(string scenePath, GameObject settingsPrefab, RewardOfferPopup popup, StringBuilder log)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var ui = GameObject.Find("UI");
        if (ui == null) throw new Exception("UI canvas not found in " + scenePath);

        var gs = ui.GetComponent<GraphicsSettingsMenu>();
        if (gs == null) throw new Exception("GraphicsSettingsMenu not found on UI in " + scenePath);

        var oldSettings = ui.transform.Find("Settings");
        if (oldSettings != null) UnityEngine.Object.DestroyImmediate(oldSettings.gameObject);

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(settingsPrefab, ui.transform);
        inst.name = "Settings";
        inst.transform.SetSiblingIndex(ui.transform.childCount - 1);
        inst.SetActive(false);

        var closeButton = FindDeep<Button>(inst.transform, "CloseButton");
        var doneButton = FindDeep<Button>(inst.transform, "DoneButton");
        var qualityButtons = new List<UnityEngine.Object>();
        var highlights = new List<UnityEngine.Object>();
        var labels = new List<UnityEngine.Object>();
        for (int i = 0; i < 4; i++)
        {
            var q = FindDeep(inst.transform, "Quality_" + i);
            qualityButtons.Add(q.GetComponent<Button>());
            highlights.Add(q.Find("Selected").gameObject);
            labels.Add(q.Find("Label").GetComponent<TMP_Text>());
        }

        var gso = new SerializedObject(gs);
        SetObj(gso, "panelRoot", inst);
        SetObjArray(gso, "closeButtons", new UnityEngine.Object[] { closeButton, doneButton });
        SetObj(gso, "qualityDropdown", null);
        SetObjArray(gso, "qualityButtons", qualityButtons.ToArray());
        SetObjArray(gso, "qualitySelectionHighlights", highlights.ToArray());
        SetObjArray(gso, "qualityButtonLabels", labels.ToArray());
        SetObj(gso, "renderScaleSlider", FindDeep<Slider>(inst.transform, "RenderSlider"));
        SetObj(gso, "renderScaleValueText", FindDeep<TMP_Text>(inst.transform, "RenderValue"));
        SetObj(gso, "masterVolumeSlider", FindDeep<Slider>(inst.transform, "VolumeSlider"));
        SetObj(gso, "masterVolumeValueText", FindDeep<TMP_Text>(inst.transform, "VolumeValue"));
        SetObj(gso, "shadowsToggle", FindDeep<Toggle>(inst.transform, "ShadowsToggle"));
        SetObj(gso, "vfxToggle", FindDeep<Toggle>(inst.transform, "VfxToggle"));
        SetObj(gso, "particleToggle", FindDeep<Toggle>(inst.transform, "ParticlesToggle"));
        SetObj(gso, "qualityValueText", FindDeep<TMP_Text>(inst.transform, "QualityValue"));
        SetObj(gso, "shadowsValueText", FindDeep<TMP_Text>(inst.transform, "ShadowsValue"));
        SetObj(gso, "vfxValueText", FindDeep<TMP_Text>(inst.transform, "VfxValue"));
        SetObj(gso, "particlesValueText", FindDeep<TMP_Text>(inst.transform, "ParticlesValue"));
        SetObj(gso, "summaryText", null);
        gso.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(gs);

        // Opening button: open the panel and keep the gear button alive underneath the dimmer.
        var settingsButtonTransform = ui.transform.Find("settings");
        if (settingsButtonTransform != null)
        {
            var settingsButton = settingsButtonTransform.GetComponent<Button>();
            if (settingsButton != null)
            {
                // Clear all persistent listeners (including any stale ones pointing at the old panel).
                var bso = new SerializedObject(settingsButton);
                var calls = bso.FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
                calls.arraySize = 0;
                bso.ApplyModifiedPropertiesWithoutUndo();
                UnityEventTools.AddPersistentListener(settingsButton.onClick, gs.OpenPanel);
                EditorUtility.SetDirty(settingsButton);
            }
        }

        var controllers = UnityEngine.Object.FindObjectsByType<GameController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var gc in controllers)
        {
            var gcso = new SerializedObject(gc);
            SetObj(gcso, "RewardOfferPopupPrefab", popup);
            gcso.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(gc);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("Patched scene " + scenePath + " (controllers=" + controllers.Length + ")");
    }
}
