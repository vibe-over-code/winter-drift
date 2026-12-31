using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class WinterAllUIBuilder
{
    private const string ThemeDir = "Assets/UI/WinterTheme";
    private const string SpritesDir = ThemeDir + "/Sprites";
    private const string MaterialsDir = ThemeDir + "/Materials";
    private const string RobotoFontPath = ThemeDir + "/Fonts/Roboto-Bold SDF.asset";
    private const string RubikFontPath = "Assets/fonts/russian/RubikDoodleShadow-Regular SDF.asset";
    private const string SnowburstFontPath = "Assets/fonts/Snowburst_One/SnowburstOne-Regular SDF.asset";
    private const string SettingsPrefabPath = "Assets/myprefs/Settings.prefab";
    private const string RewardPrefabPath = "Assets/myprefs/ad.prefab";
    private const string UiPrefabPath = "Assets/ACC_Lite/Prefabs/UI/UI.prefab";
    private const string CountdownPrefabPath = "Assets/ACC_Lite/Prefabs/Contreollers/GameControllerTrack1.prefab";

    private static TMP_FontAsset FontBody, FontTitle, FontNumber;
    private static StringBuilder Log;

    // Palette
    private static readonly Color IceWhite = new Color(0.95f, 0.985f, 1f, 1f);
    private static readonly Color IceCyan = new Color(0.68f, 0.93f, 1f, 1f);
    private static readonly Color IceMuted = new Color(0.62f, 0.82f, 0.95f, 1f);
    private static readonly Color Gold = new Color(1f, 0.86f, 0.5f, 1f);
    private static readonly Color GoldSoft = new Color(1f, 0.9f, 0.66f, 1f);
    private static readonly Color DarkText = new Color(0.03f, 0.09f, 0.15f, 1f);
    private static readonly Color GlassDark = new Color(0.045f, 0.11f, 0.21f, 0.76f);
    private static readonly Color CardFill = new Color(0.07f, 0.17f, 0.29f, 0.62f);
    private static readonly Color OutlineCyan = new Color(0.50f, 0.82f, 1f, 0.30f);

    public static void BuildAll()
    {
        Log = new StringBuilder();
        try
        {
            ConfigureNewSprites();
            FontBody = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RobotoFontPath);
            FontTitle = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RubikFontPath);
            FontNumber = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(SnowburstFontPath);
            if (FontBody == null || FontTitle == null || FontNumber == null)
                throw new Exception("Missing theme fonts");

            UpdateMaterials();
            UpdateSettingsPrefab();
            Log.AppendLine("Settings updated");
            UpdateRewardPrefab();
            Log.AppendLine("Reward updated");
            UpdateHudPrefab();
            Log.AppendLine("HUD prefab updated");
            PatchGameplayScene("Assets/ACC_Lite/Scenes/Demo.unity");
            PatchGameplayScene("Assets/Scenes/second.unity");
            Log.AppendLine("Gameplay scenes patched");
            RestyleGarageScene();
            Log.AppendLine("Garage scene restyled");
            UpdateCountdownPrefab();
            Log.AppendLine("Countdown updated");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Log.AppendLine("ALL_UI_OK");
        }
        catch (Exception e)
        {
            Log.AppendLine("ALL_UI_FAILED: " + e);
            Debug.LogError(e);
            File.WriteAllText("E:/proj/unityp/wd_work/allui_out.txt", Log.ToString(), Encoding.UTF8);
            throw;
        }
        File.WriteAllText("E:/proj/unityp/wd_work/allui_out.txt", Log.ToString(), Encoding.UTF8);
    }

    // ------------------------------------------------------------------ sprites / materials
    private static void ConfigureNewSprites()
    {
        string[] files =
        {
            "icon_arrow_left.png", "icon_arrow_right.png", "icon_arrow_up.png", "icon_arrow_down.png",
            "UI_CircleGlass.png", "WinterTahometerDial.png", "WinterTahometerInside.png", "WinterTahometerNeedle.png"
        };
        AssetDatabase.Refresh();
        foreach (string name in files)
        {
            string path = SpritesDir + "/" + name;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                importer = AssetImporter.GetAtPath(path) as TextureImporter;
            }
            if (importer == null) throw new Exception("No importer for " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.spriteBorder = Vector4.zero;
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
    }

    private static void UpdateMaterials()
    {
        UpdateSettingsMat("M_FrostedPanel_Settings", 1240f, 900f, 52f);
        UpdateSettingsMat("M_FrostedPanel_Shadow", 1264f, 924f, 58f);
        UpdateRewardMat("M_FrostedPanel_Reward", 1100f, 840f, 56f);
        UpdateRewardMat("M_FrostedPanel_ShadowGold", 1128f, 868f, 62f);

        // Map panel material is a copy of the settings palette tuned for 1320x920.
        string mapPath = MaterialsDir + "/M_FrostedPanel_Map.mat";
        var mapMat = AssetDatabase.LoadAssetAtPath<Material>(mapPath);
        if (mapMat == null)
        {
            var baseMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/M_FrostedPanel_Settings.mat");
            mapMat = new Material(baseMat);
            mapMat.name = "M_FrostedPanel_Map";
            AssetDatabase.CreateAsset(mapMat, mapPath);
        }
        mapMat.SetVector("_RectSize", new Vector4(1320f, 920f, 0f, 0f));
        mapMat.SetFloat("_CornerRadius", 52f);
        EditorUtility.SetDirty(mapMat);
    }

    private static void UpdateSettingsMat(string name, float w, float h, float radius)
    {
        string path = MaterialsDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) throw new Exception("Missing material " + path);
        mat.SetVector("_RectSize", new Vector4(w, h, 0f, 0f));
        mat.SetFloat("_CornerRadius", radius);
        EditorUtility.SetDirty(mat);
    }

    private static void UpdateRewardMat(string name, float w, float h, float radius)
    {
        string path = MaterialsDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) throw new Exception("Missing material " + path);
        mat.SetVector("_RectSize", new Vector4(w, h, 0f, 0f));
        mat.SetFloat("_CornerRadius", radius);
        EditorUtility.SetDirty(mat);
    }

    // ------------------------------------------------------------------ generic helpers
    private static Sprite Sp(string file)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesDir + "/" + file);
        if (s == null) throw new Exception("Missing sprite " + file);
        return s;
    }

    private static Material Mat(string file)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/" + file);
        if (m == null) throw new Exception("Missing material " + file);
        return m;
    }

    private static Transform Child(Transform root, string path)
    {
        var t = root.Find(path);
        if (t == null) throw new Exception("Child not found: " + path + " under " + root.name);
        return t;
    }

    private static RectTransform RectT(Transform root, string path)
    {
        return (RectTransform)Child(root, path);
    }

    private static void SetTL(RectTransform rt, float x, float top, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -top);
        rt.sizeDelta = new Vector2(w, h);
        rt.localScale = Vector3.one;
    }

    private static void SetTR(RectTransform rt, float right, float top, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-right, -top);
        rt.sizeDelta = new Vector2(w, h);
        rt.localScale = Vector3.one;
    }

    private static void SetCenter(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
        rt.localScale = Vector3.one;
    }

    private static void StretchRect(RectTransform rt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
        rt.localScale = Vector3.one;
    }

    private static RectTransform MakeRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static RectTransform EnsureChild(Transform parent, string name)
    {
        var existing = parent.Find(name);
        if (existing != null) return (RectTransform)existing;
        return MakeRect(name, parent);
    }

    private static Image EnsureImage(Transform parent, string name)
    {
        var rt = EnsureChild(parent, name);
        var img = rt.GetComponent<Image>();
        if (img == null) img = rt.gameObject.AddComponent<Image>();
        return img;
    }

    private static void StyleImage(Image img, Sprite sprite, Color color, bool sliced, bool raycast, bool preserveAspect = false, Material mat = null)
    {
        img.sprite = sprite;
        img.color = color;
        img.material = mat;
        img.raycastTarget = raycast;
        img.preserveAspect = preserveAspect;
        img.type = (sliced && sprite != null && sprite.border.sqrMagnitude > 0f) ? Image.Type.Sliced : Image.Type.Simple;
        if (img.type == Image.Type.Sliced) img.pixelsPerUnitMultiplier = 1f;
    }

    private static void StyleText(TMP_Text t, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align, float spacing = 0f, string text = null)
    {
        t.font = font;
        if (font != null && font.material != null) t.fontSharedMaterial = font.material;
        t.fontSize = size;
        t.enableAutoSizing = false;
        t.color = color;
        t.alignment = align;
        t.characterSpacing = spacing;
        t.raycastTarget = false;
        t.richText = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.margin = Vector4.zero;
        if (text != null) t.text = text;
    }

    private static void StyleTextAt(Transform root, string path, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align, float spacing = 0f, string text = null)
    {
        var t = Child(root, path).GetComponent<TMP_Text>();
        if (t == null) throw new Exception("No TMP_Text at " + path);
        StyleText(t, font, size, color, align, spacing, text);
    }

    private static void ApplyButton(Button btn, Graphic target, Color normal, Color highlight, Color pressed, float fade = 0.08f)
    {
        btn.targetGraphic = target;
        btn.transition = Selectable.Transition.ColorTint;
        btn.spriteState = default(SpriteState);
        var cb = ColorBlock.defaultColorBlock;
        cb.normalColor = normal;
        cb.highlightedColor = highlight;
        cb.pressedColor = pressed;
        cb.selectedColor = normal;
        cb.disabledColor = new Color(0.55f, 0.55f, 0.6f, 0.5f);
        cb.colorMultiplier = 1f;
        cb.fadeDuration = fade;
        btn.colors = cb;
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
    }

    private static void SetSurface(Graphic g, float w, float h)
    {
        var surf = g.GetComponent<WinterPanelSurface>();
        if (surf == null) surf = g.gameObject.AddComponent<WinterPanelSurface>();
        var so = new SerializedObject(surf);
        var tg = so.FindProperty("targetGraphic");
        if (tg != null) tg.objectReferenceValue = g;
        var fw = so.FindProperty("fallbackWidth");
        if (fw != null) fw.floatValue = w;
        var fh = so.FindProperty("fallbackHeight");
        if (fh != null) fh.floatValue = h;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnsureOutline(Transform parent, string name, string spriteFile, Color color)
    {
        var img = EnsureImage(parent, name);
        StyleImage(img, Sp(spriteFile), color, true, false);
        StretchRect((RectTransform)img.transform);
        img.transform.SetAsFirstSibling();
    }

    // ------------------------------------------------------------------ Settings prefab
    private static void UpdateSettingsPrefab()
    {
        var root = PrefabUtility.LoadPrefabContents(SettingsPrefabPath);
        try
        {
            // Remove tiny/inessential captions
            DestroyChildIfExists(root.transform, "Panel/EffectsHint");
            DestroyChildIfExists(root.transform, "Panel/InfoIcon");
            DestroyChildIfExists(root.transform, "Panel/FooterInfo");
            DestroyChildIfExists(root.transform, "Panel/RenderCard/Hint");
            DestroyChildIfExists(root.transform, "Panel/VolumeCard/Hint");

            // Backdrop / panel sizes
            var backdrop = (Image)Child(root.transform, "Backdrop").GetComponent<Image>();
            SetSurface(backdrop, 1920f, 1080f);

            var shadowRt = RectT(root.transform, "PanelShadow");
            SetCenter(shadowRt, 0f, -18f, 1264f, 924f);
            var shadow = shadowRt.GetComponent<Image>();
            shadow.material = Mat("M_FrostedPanel_Shadow.mat");
            SetSurface(shadow, 1264f, 924f);

            var panelRt = RectT(root.transform, "Panel");
            SetCenter(panelRt, 0f, 0f, 1240f, 900f);
            var panel = panelRt.GetComponent<Image>();
            panel.material = Mat("M_FrostedPanel_Settings.mat");
            SetSurface(panel, 1240f, 900f);
            var panelT = panelRt;

            // Header
            var iconTile = RectT(panelT, "HeaderIconTile");
            SetTL(iconTile, 60f, 34f, 76f, 76f);
            StyleImage(iconTile.GetComponent<Image>(), Sp("UI_Round16.png"), new Color(0.42f, 0.82f, 1f, 0.16f), true, false);
            var headerIcon = RectT(iconTile, "Icon");
            SetCenter(headerIcon, 0f, 0f, 44f, 44f);
            StyleImage(headerIcon.GetComponent<Image>(), Sp("icon_settings.png"), new Color(0.78f, 0.96f, 1f, 1f), false, false);

            var titleRt = RectT(panelT, "Title");
            SetTL(titleRt, 162f, 24f, 760f, 64f);
            StyleText(titleRt.GetComponent<TMP_Text>(), FontTitle, 58f, IceWhite, TextAlignmentOptions.MidlineLeft, 2f, "НАСТРОЙКИ");

            var subRt = RectT(panelT, "Subtitle");
            SetTL(subRt, 164f, 90f, 600f, 34f);
            StyleText(subRt.GetComponent<TMP_Text>(), FontBody, 26f, IceMuted, TextAlignmentOptions.MidlineLeft, 8f, "ГРАФИКА И ЗВУК");

            var closeRt = RectT(panelT, "CloseButton");
            SetTL(closeRt, 1108f, 38f, 72f, 72f);
            StyleImage(closeRt.GetComponent<Image>(), Sp("UI_Round16.png"), new Color(0.36f, 0.58f, 0.80f, 0.22f), true, true);
            var closeIcon = RectT(closeRt, "Icon");
            SetCenter(closeIcon, 0f, 0f, 30f, 30f);
            StyleImage(closeIcon.GetComponent<Image>(), Sp("icon_close.png"), new Color(0.88f, 0.96f, 1f, 1f), false, false);
            ApplyButton(closeRt.GetComponent<Button>(), closeRt.GetComponent<Image>(), Color.white, new Color(0.95f, 0.99f, 1f, 1f), new Color(0.75f, 0.9f, 1f, 1f));

            var divider = RectT(panelT, "Divider");
            SetTL(divider, 60f, 154f, 1120f, 2f);

            // Quality
            var qLabel = RectT(panelT, "QualityLabel");
            SetTL(qLabel, 60f, 172f, 640f, 38f);
            StyleText(qLabel.GetComponent<TMP_Text>(), FontBody, 26f, IceCyan, TextAlignmentOptions.MidlineLeft, 6f, "КАЧЕСТВО ГРАФИКИ");
            var qValue = RectT(panelT, "QualityValue");
            SetTL(qValue, 860f, 170f, 320f, 42f);
            StyleText(qValue.GetComponent<TMP_Text>(), FontBody, 30f, new Color(0.74f, 0.95f, 1f, 1f), TextAlignmentOptions.MidlineRight, 1f, "Высокое");

            var qGroup = RectT(panelT, "QualityGroup");
            SetTL(qGroup, 60f, 222f, 1120f, 88f);
            StyleImage(qGroup.GetComponent<Image>(), Sp("UI_Round24.png"), new Color(0.03f, 0.08f, 0.15f, 0.58f), true, true);
            string[] qualityNames = { "Низкое", "Среднее", "Высокое", "Ультра" };
            for (int i = 0; i < 4; i++)
            {
                var q = RectT(qGroup, "Quality_" + i);
                SetTL(q, 8f + i * 278f, 8f, 270f, 72f);
                var qImg = q.GetComponent<Image>();
                StyleImage(qImg, Sp("UI_Round16.png"), new Color(0.55f, 0.78f, 0.96f, 0.045f), true, true);
                ApplyButton(q.GetComponent<Button>(), qImg, Color.white, new Color(0.95f, 0.99f, 1f, 1f), new Color(0.78f, 0.92f, 1f, 1f));
                StyleImage(Child(q, "Outline").GetComponent<Image>(), Sp("UI_RoundOutline16.png"), new Color(0.55f, 0.8f, 1f, 0.14f), true, false);
                var sel = RectT(q, "Selected");
                ScoreStretch(sel);
                var selImg = sel.GetComponent<Image>();
                if (selImg == null) selImg = sel.gameObject.AddComponent<Image>();
                StyleImage(selImg, Sp("UI_ButtonCyan.png"), Color.white, true, false);
                sel.gameObject.SetActive(i == 2);
                var lbl = RectT(q, "Label");
                ScoreStretch(lbl);
                var lt = lbl.GetComponent<TMP_Text>();
                StyleText(lt, FontBody, 30f, i == 2 ? DarkText : new Color(0.85f, 0.94f, 0.99f, 1f), TextAlignmentOptions.Center, 2f, qualityNames[i]);
            }

            // Slider cards
            UpdateSliderCard(panelT, "RenderCard", 60f, 332f, 548f, 186f, "icon_render.png", "МАСШТАБ РЕНДЕРА", "RenderSlider", "RenderValue");
            UpdateSliderCard(panelT, "VolumeCard", 632f, 332f, 548f, 186f, "icon_volume.png", "ГРОМКОСТЬ", "VolumeSlider", "VolumeValue");

            // Effects
            var effLabel = RectT(panelT, "EffectsLabel");
            SetTL(effLabel, 60f, 538f, 500f, 38f);
            StyleText(effLabel.GetComponent<TMP_Text>(), FontBody, 26f, IceCyan, TextAlignmentOptions.MidlineLeft, 6f, "ЭФФЕКТЫ");

            UpdateToggleCard(panelT, "ShadowsToggle", 60f, 582f, 362f, 188f, "icon_shadows.png", "ТЕНИ", "ShadowsValue", "Включены", "Тени от источников света");
            UpdateToggleCard(panelT, "VfxToggle", 439f, 582f, 362f, 188f, "icon_vfx.png", "ЭФФЕКТЫ", "VfxValue", "Все эффекты", "VFX, искры, дым и снег");
            UpdateToggleCard(panelT, "ParticlesToggle", 818f, 582f, 362f, 188f, "icon_particles.png", "ЧАСТИЦЫ", "ParticlesValue", "Полные", "Плотность и размер частиц");

            // Done button
            var doneRt = RectT(panelT, "DoneButton");
            SetTL(doneRt, 860f, 792f, 320f, 80f);
            var doneImg = doneRt.GetComponent<Image>();
            StyleImage(doneImg, Sp("UI_ButtonCyan.png"), Color.white, true, true);
            ApplyButton(doneRt.GetComponent<Button>(), doneImg, Color.white, new Color(0.95f, 1f, 1f, 1f), new Color(0.78f, 0.93f, 1f, 1f));
            var check = RectT(doneRt, "CheckIcon");
            SetTL(check, 68f, 26f, 28f, 28f);
            StyleImage(check.GetComponent<Image>(), Sp("icon_check.png"), new Color(0.03f, 0.12f, 0.19f, 1f), false, false);
            var doneLabel = RectT(doneRt, "Label");
            StretchRect(doneLabel, 86f, 0f, 14f, 0f);
            StyleText(doneLabel.GetComponent<TMP_Text>(), FontBody, 30f, DarkText, TextAlignmentOptions.Center, 3f, "ГОТОВО");

            PrefabUtility.SaveAsPrefabAsset(root, SettingsPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void DestroyChildIfExists(Transform root, string path)
    {
        var t = root.Find(path);
        if (t != null) UnityEngine.Object.DestroyImmediate(t.gameObject);
    }

    private static void UpdateSliderCard(Transform panel, string name, float x, float top, float w, float h, string iconFile, string title, string sliderName, string valueName)
    {
        var card = RectT(panel, name);
        SetTL(card, x, top, w, h);
        StyleImage(card.GetComponent<Image>(), Sp("UI_Round24.png"), CardFill, true, false);
        StyleImage(Child(card, "Outline").GetComponent<Image>(), Sp("UI_RoundOutline24.png"), OutlineCyan, true, false);

        var tile = RectT(card, "IconTile");
        SetTL(tile, 24f, 24f, 60f, 60f);
        StyleImage(tile.GetComponent<Image>(), Sp("UI_Round16.png"), new Color(0.38f, 0.75f, 1f, 0.18f), true, false);
        var icon = RectT(tile, "Icon");
        SetCenter(icon, 0f, 0f, 34f, 34f);
        StyleImage(icon.GetComponent<Image>(), Sp(iconFile), new Color(0.74f, 0.96f, 1f, 1f), false, false);

        var titleRt = RectT(card, "Title");
        SetTL(titleRt, 102f, 22f, 300f, 40f);
        StyleText(titleRt.GetComponent<TMP_Text>(), FontBody, 24f, IceWhite, TextAlignmentOptions.MidlineLeft, 1f, title);

        var valueRt = RectT(card, valueName);
        SetTL(valueRt, w - 24f - 130f, 10f, 130f, 60f);
        StyleText(valueRt.GetComponent<TMP_Text>(), FontNumber, 46f, new Color(0.74f, 0.95f, 1f, 1f), TextAlignmentOptions.MidlineRight, 0f);

        var sliderRt = RectT(card, sliderName);
        SetTL(sliderRt, 24f, 118f, w - 48f, 48f);
        var slider = sliderRt.GetComponent<Slider>();
        if (slider != null)
        {
            slider.targetGraphic.raycastTarget = true;
            var catchImg = sliderRt.GetComponent<Image>();
            if (catchImg != null) StyleImage(catchImg, Sp("UI_Round8.png"), new Color(0f, 0f, 0f, 0.001f), true, true);
        }
        var track = RectT(sliderRt, "Track");
        track.sizeDelta = new Vector2(0f, 16f);
        StyleImage(track.GetComponent<Image>(), Sp("UI_Round8.png"), new Color(0.025f, 0.07f, 0.14f, 0.92f), true, false);
        StyleImage(Child(track, "TrackOutline").GetComponent<Image>(), Sp("UI_RoundOutline8.png"), new Color(0.5f, 0.78f, 1f, 0.22f), true, false);

        var fillArea = RectT(sliderRt, "Fill Area");
        fillArea.sizeDelta = new Vector2(0f, 16f);
        var fill = RectT(fillArea, "Fill");
        StyleImage(fill.GetComponent<Image>(), Sp("UI_Round8.png"), new Color(0.33f, 0.84f, 1f, 0.96f), true, false);

        var handleArea = RectT(sliderRt, "Handle Slide Area");
        handleArea.offsetMin = new Vector2(20f, 0f);
        handleArea.offsetMax = new Vector2(-20f, 0f);
        var handle = RectT(handleArea, "Handle");
        handle.sizeDelta = new Vector2(40f, 0f);
        var glow = RectT(handle, "Glow");
        SetCenter(glow, 0f, 0f, 84f, 84f);
        StyleImage(glow.GetComponent<Image>(), Sp("UI_Glow.png"), new Color(0.45f, 0.86f, 1f, 0.42f), false, false);
        var knob = RectT(handle, "Knob");
        SetCenter(knob, 0f, 0f, 40f, 40f);
        StyleImage(knob.GetComponent<Image>(), Sp("UI_Circle.png"), new Color(0.94f, 0.985f, 1f, 1f), false, false);
    }

    private static void UpdateToggleCard(Transform panel, string name, float x, float top, float w, float h, string iconFile, string title, string valueName, string value, string description)
    {
        var card = RectT(panel, name);
        SetTL(card, x, top, w, h);
        var bg = card.GetComponent<Image>();
        StyleImage(bg, Sp("UI_Round24.png"), CardFill, true, true);
        StyleImage(Child(card, "Outline").GetComponent<Image>(), Sp("UI_RoundOutline24.png"), OutlineCyan, true, false);
        var toggle = card.GetComponent<Toggle>();
        toggle.targetGraphic = bg;
        toggle.graphic = null;

        var tile = RectT(card, "IconTile");
        SetTL(tile, 24f, 24f, 60f, 60f);
        StyleImage(tile.GetComponent<Image>(), Sp("UI_Round16.png"), new Color(0.38f, 0.75f, 1f, 0.18f), true, false);
        var icon = RectT(tile, "Icon");
        SetCenter(icon, 0f, 0f, 34f, 34f);
        StyleImage(icon.GetComponent<Image>(), Sp(iconFile), new Color(0.74f, 0.96f, 1f, 1f), false, false);

        var titleRt = RectT(card, "Title");
        SetTL(titleRt, 100f, 22f, 154f, 36f);
        StyleText(titleRt.GetComponent<TMP_Text>(), FontBody, 25f, IceWhite, TextAlignmentOptions.MidlineLeft, 2f, title);

        var valueRt = RectT(card, valueName);
        SetTL(valueRt, 100f, 58f, 150f, 34f);
        StyleText(valueRt.GetComponent<TMP_Text>(), FontBody, 22f, new Color(0.66f, 0.93f, 1f, 1f), TextAlignmentOptions.MidlineLeft, 0f, value);

        var descRt = RectT(card, "Description");
        SetTL(descRt, 24f, 134f, w - 48f, 38f);
        StyleText(descRt.GetComponent<TMP_Text>(), FontBody, 22f, new Color(0.62f, 0.82f, 0.95f, 1f), TextAlignmentOptions.MidlineLeft, 0f, description);

        var sw = RectT(card, "Switch");
        SetTL(sw, w - 24f - 84f, 28f, 84f, 46f);
        var track = RectT(sw, "Track");
        StretchRect(track);
        var trackImg = track.GetComponent<Image>();
        StyleImage(trackImg, Sp("UI_Round16.png"), new Color(0.1f, 0.27f, 0.43f, 0.95f), true, false);
        var fill = RectT(sw, "Fill");
        StretchRect(fill);
        var fillImg = fill.GetComponent<Image>();
        StyleImage(fillImg, Sp("UI_Round16.png"), new Color(0.33f, 0.84f, 1f, 0.95f), true, false);
        var border = RectT(sw, "Border");
        StretchRect(border);
        var borderImg = border.GetComponent<Image>();
        StyleImage(borderImg, Sp("UI_RoundOutline16.png"), new Color(0.62f, 0.94f, 1f, 0.85f), true, false);
        var knob = RectT(sw, "Knob");
        SetCenter(knob, 21f, 0f, 34f, 34f);
        StyleImage(knob.GetComponent<Image>(), Sp("UI_Circle.png"), new Color(0.96f, 0.99f, 1f, 1f), false, false);

        var visual = card.GetComponent<WinterToggleVisual>();
        if (visual != null)
        {
            var so = new SerializedObject(visual);
            SetSerializedObj(so, "knob", knob);
            SetSerializedObj(so, "track", trackImg);
            SetSerializedObj(so, "fill", fillImg);
            SetSerializedObj(so, "border", borderImg);
            so.FindProperty("knobOnX").floatValue = 21f;
            so.FindProperty("knobOffX").floatValue = -21f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void SetSerializedObj(SerializedObject so, string prop, UnityEngine.Object value)
    {
        var p = so.FindProperty(prop);
        if (p == null) throw new Exception("Missing serialized property " + prop + " on " + so.targetObject);
        p.objectReferenceValue = value;
    }

    // ------------------------------------------------------------------ Reward prefab
    private static void UpdateRewardPrefab()
    {
        var root = PrefabUtility.LoadPrefabContents(RewardPrefabPath);
        try
        {
            var backdrop = Child(root.transform, "Backdrop").GetComponent<Image>();
            SetSurface(backdrop, 1920f, 1080f);

            var shadowRt = RectT(root.transform, "PanelShadow");
            SetCenter(shadowRt, 0f, -18f, 1128f, 868f);
            var shadow = shadowRt.GetComponent<Image>();
            shadow.material = Mat("M_FrostedPanel_ShadowGold.mat");
            SetSurface(shadow, 1128f, 868f);

            var panelRt = RectT(root.transform, "Panel");
            SetCenter(panelRt, 0f, 0f, 1100f, 840f);
            var panel = panelRt.GetComponent<Image>();
            panel.material = Mat("M_FrostedPanel_Reward.mat");
            SetSurface(panel, 1100f, 840f);

            var badge = RectT(panelRt, "TopBadge");
            SetTL(badge, 370f, 36f, 360f, 48f);
            StyleImage(badge.GetComponent<Image>(), Sp("UI_Round16.png"), new Color(1f, 0.8f, 0.42f, 0.14f), true, false);
            StyleImage(Child(badge, "Outline").GetComponent<Image>(), Sp("UI_RoundOutline16.png"), new Color(1f, 0.83f, 0.46f, 0.5f), true, false);
            var star = RectT(badge, "Star");
            SetTL(star, 28f, 12f, 24f, 24f);
            StyleImage(star.GetComponent<Image>(), Sp("icon_star.png"), new Color(1f, 0.86f, 0.52f, 1f), false, false);
            var badgeLabel = RectT(badge, "Label");
            SetTL(badgeLabel, 60f, 0f, 286f, 48f);
            StyleText(badgeLabel.GetComponent<TMP_Text>(), FontBody, 24f, new Color(1f, 0.87f, 0.56f, 1f), TextAlignmentOptions.MidlineLeft, 4f, "НАГРАДА ЗА ЗАЕЗД");

            var titleRt = RectT(panelRt, "Title");
            SetTL(titleRt, 70f, 94f, 960f, 74f);
            StyleText(titleRt.GetComponent<TMP_Text>(), FontTitle, 54f, new Color(0.97f, 0.98f, 1f, 1f), TextAlignmentOptions.Center, 2f, "УВЕЛИЧЬ НАГРАДУ");

            var subRt = RectT(panelRt, "Subtitle");
            SetTL(subRt, 90f, 170f, 920f, 38f);
            StyleText(subRt.GetComponent<TMP_Text>(), FontBody, 28f, new Color(0.78f, 0.86f, 0.97f, 1f), TextAlignmentOptions.Center, 0f, "Короткая реклама умножит очки в 1.5 раза");

            var glowRt = RectT(panelRt, "HeroGlow");
            SetTL(glowRt, 280f, 192f, 540f, 286f);
            var mult = RectT(panelRt, "Multiplier");
            SetTL(mult, 200f, 204f, 700f, 206f);
            StyleText(mult.GetComponent<TMP_Text>(), FontNumber, 172f, new Color(1f, 0.86f, 0.48f, 1f), TextAlignmentOptions.Center, 0f, "x1.5");

            var bonusBadge = RectT(panelRt, "BonusBadge");
            SetTL(bonusBadge, 400f, 392f, 300f, 52f);
            StyleImage(bonusBadge.GetComponent<Image>(), Sp("UI_Round16.png"), new Color(0.09f, 0.07f, 0.17f, 0.84f), true, false);
            StyleImage(Child(bonusBadge, "Outline").GetComponent<Image>(), Sp("UI_RoundOutline16.png"), new Color(1f, 0.82f, 0.45f, 0.65f), true, false);
            var bonusLabel = RectT(bonusBadge, "Label");
            StretchRect(bonusLabel);
            StyleText(bonusLabel.GetComponent<TMP_Text>(), FontBody, 26f, new Color(1f, 0.86f, 0.5f, 1f), TextAlignmentOptions.Center, 3f, "БОНУС +50%");

            var breakdown = RectT(panelRt, "Breakdown");
            SetTL(breakdown, 70f, 462f, 960f, 140f);
            StyleImage(breakdown.GetComponent<Image>(), Sp("UI_Round24.png"), new Color(0.035f, 0.045f, 0.12f, 0.64f), true, false);
            StyleImage(Child(breakdown, "Outline").GetComponent<Image>(), Sp("UI_RoundOutline24.png"), new Color(1f, 0.82f, 0.45f, 0.28f), true, false);
            string[] colLabels = { "ЗАРАБОТАНО", "БОНУС x1.5", "С БОНУСОМ" };
            Color[] labelColors =
            {
                new Color(0.68f, 0.8f, 0.95f, 1f),
                new Color(1f, 0.82f, 0.48f, 1f),
                new Color(1f, 0.88f, 0.6f, 1f)
            };
            float colW = 320f;
            for (int i = 0; i < 3; i++)
            {
                var cl = RectT(breakdown, "ColLabel_" + i);
                SetTL(cl, colW * i + 160f - 155f, 14f, 310f, 34f);
                StyleText(cl.GetComponent<TMP_Text>(), FontBody, 24f, labelColors[i], TextAlignmentOptions.Center, 3f, colLabels[i]);
            }
            for (int i = 1; i < 3; i++)
            {
                var sep = RectT(breakdown, "Separator_" + i);
                SetTL(sep, colW * i - 1f, 26f, 2f, 88f);
                StyleImage(sep.GetComponent<Image>(), Sp("UI_Round8.png"), new Color(1f, 0.82f, 0.5f, 0.18f), true, false);
            }
            var earned = RectT(breakdown, "EarnedValue");
            SetTL(earned, 160f - 155f, 50f, 310f, 76f);
            StyleText(earned.GetComponent<TMP_Text>(), FontNumber, 54f, new Color(0.95f, 0.97f, 1f, 1f), TextAlignmentOptions.Center, 0f, "1 240");
            var bonus = RectT(breakdown, "BonusValue");
            SetTL(bonus, 480f - 155f, 50f, 310f, 76f);
            StyleText(bonus.GetComponent<TMP_Text>(), FontNumber, 54f, new Color(1f, 0.82f, 0.46f, 1f), TextAlignmentOptions.Center, 0f, "+620");
            var total = RectT(breakdown, "TotalValue");
            SetTL(total, 800f - 155f, 50f, 310f, 76f);
            StyleText(total.GetComponent<TMP_Text>(), FontNumber, 56f, new Color(1f, 0.91f, 0.64f, 1f), TextAlignmentOptions.Center, 0f, "1 860");

            var btnGlow = RectT(panelRt, "ButtonGlow");
            SetTL(btnGlow, 150f, 584f, 800f, 170f);
            var rewardBtnRt = RectT(panelRt, "RewardButton");
            SetTL(rewardBtnRt, 140f, 640f, 820f, 100f);
            var btnImg = rewardBtnRt.GetComponent<Image>();
            StyleImage(btnImg, Sp("UI_ButtonGold.png"), Color.white, true, true);
            ApplyButton(rewardBtnRt.GetComponent<Button>(), btnImg, Color.white, new Color(1f, 0.99f, 0.94f, 1f), new Color(1f, 0.9f, 0.72f, 1f));
            var play = RectT(rewardBtnRt, "PlayIcon");
            SetTL(play, 64f, 32f, 36f, 36f);
            StyleImage(play.GetComponent<Image>(), Sp("icon_play.png"), new Color(0.07f, 0.09f, 0.16f, 1f), false, false);
            var btnLabel = RectT(rewardBtnRt, "Label");
            StretchRect(btnLabel);
            StyleText(btnLabel.GetComponent<TMP_Text>(), FontBody, 32f, new Color(0.07f, 0.09f, 0.16f, 1f), TextAlignmentOptions.Center, 3f, "СМОТРЕТЬ РЕКЛАМУ  x1.5");

            var timer = RectT(panelRt, "Timer");
            SetTL(timer, 100f, 744f, 900f, 36f);
            StyleText(timer.GetComponent<TMP_Text>(), FontBody, 24f, new Color(0.86f, 0.89f, 0.97f, 1f), TextAlignmentOptions.Center, 0f, "Успейте забрать бонус: 5 сек.");

            var bar = RectT(panelRt, "TimerBar");
            SetTL(bar, 260f, 792f, 580f, 10f);
            StyleImage(bar.GetComponent<Image>(), Sp("UI_Round8.png"), new Color(0.16f, 0.14f, 0.27f, 0.88f), true, false);
            var fillRt = Child(bar, "Fill");
            StretchRect((RectTransform)fillRt);
            StyleImage(fillRt.GetComponent<Image>(), Sp("UI_Round8.png"), new Color(1f, 0.82f, 0.44f, 1f), true, false);
            var fillImg = fillRt.GetComponent<Image>();
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImg.fillAmount = 1f;

            PrefabUtility.SaveAsPrefabAsset(root, RewardPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // ------------------------------------------------------------------ HUD prefab
    private static void UpdateHudPrefab()
    {
        var root = PrefabUtility.LoadPrefabContents(UiPrefabPath);
        try
        {
            var rt = root.transform;

            // ---------------- Tahometer
            var taho = RectT(rt, "CarStateCanvas/Tahometer");
            SetTR(taho, 28f, 28f, 340f, 340f);
            StyleImage(taho.GetComponent<Image>(), Sp("WinterTahometerDial.png"), Color.white, false, false, true);

            var arrow = RectT(taho, "TahometerArrow");
            SetCenter(arrow, 0f, 0f, 100f, 100f);
            var needle = RectT(arrow, "Image");
            needle.anchorMin = needle.anchorMax = new Vector2(0.5f, 0.5f);
            needle.pivot = new Vector2(0.5f, 0.5f);
            needle.anchoredPosition = new Vector2(0f, -112f);
            needle.sizeDelta = new Vector2(50f, 78f);
            StyleImage(needle.GetComponent<Image>(), Sp("WinterTahometerNeedle.png"), Color.white, false, false, true);

            var inside = RectT(taho, "TahometerInside");
            SetCenter(inside, 0f, 0f, 214f, 214f);
            StyleImage(inside.GetComponent<Image>(), Sp("WinterTahometerInside.png"), Color.white, false, false, true);

            var speedBack = RectT(inside, "SpeedBackText");
            SetCenter(speedBack, 2f, 10f, 190f, 92f);
            StyleText(speedBack.GetComponent<TMP_Text>(), FontNumber, 80f, new Color(0.01f, 0.04f, 0.10f, 0.9f), TextAlignmentOptions.Center, 0f, "888");
            var speed = RectT(inside, "SpeedText");
            SetCenter(speed, 0f, 12f, 190f, 92f);
            StyleText(speed.GetComponent<TMP_Text>(), FontNumber, 80f, new Color(0.58f, 0.93f, 1f, 1f), TextAlignmentOptions.Center, 0f, "000");

            var gearBack = RectT(inside, "GearBackText");
            SetCenter(gearBack, 2f, -58f, 90f, 58f);
            StyleText(gearBack.GetComponent<TMP_Text>(), FontNumber, 46f, new Color(0.01f, 0.04f, 0.10f, 0.9f), TextAlignmentOptions.Center, 0f, "8");
            var gear = RectT(inside, "GearText");
            SetCenter(gear, 0f, -56f, 90f, 58f);
            StyleText(gear.GetComponent<TMP_Text>(), FontNumber, 46f, Gold, TextAlignmentOptions.Center, 0f, "0");

            // ---------------- Mobile controls
            StyleMobileButton(RectT(rt, "MobileControl/TurnLeft"), new Vector2(0f, 0f), new Vector2(200f, 200f), "icon_arrow_left.png");
            StyleMobileButton(RectT(rt, "MobileControl/TurnRight"), new Vector2(0f, 0f), new Vector2(500f, 200f), "icon_arrow_right.png");
            StyleMobileButton(RectT(rt, "MobileControl/Acceleration"), new Vector2(1f, 0f), new Vector2(-200f, 500f), "icon_arrow_up.png");
            StyleMobileButton(RectT(rt, "MobileControl/Deceleration"), new Vector2(1f, 0f), new Vector2(-200f, 200f), "icon_arrow_down.png");

            // ---------------- Next camera / car dev buttons
            StyleDevButton(RectT(rt, "MobileControl/NextCameraButton"), 36f, 150f, "Камера");
            StyleDevButton(RectT(rt, "MobileControl/NextCarButton"), 36f, 226f, "Машина");

            // ---------------- Pc console hint
            var pc = Child(rt, "PcConcoleUI");
            var pcTextRt = RectT(pc, "TextMeshPro Text");
            pcTextRt.anchorMin = pcTextRt.anchorMax = new Vector2(0.5f, 1f);
            pcTextRt.pivot = new Vector2(0.5f, 1f);
            pcTextRt.anchoredPosition = new Vector2(100f, -44f);
            pcTextRt.sizeDelta = new Vector2(560f, 84f);
            pcTextRt.localScale = Vector3.one;
            var pcText = pcTextRt.GetComponent<TMP_Text>();
            StyleText(pcText, FontBody, 26f, new Color(0.9f, 0.97f, 1f, 1f), TextAlignmentOptions.Top, 0f, "N — следующая машина\nC — следующая камера");
            pcText.textWrappingMode = TextWrappingModes.Normal;
            pcText.lineSpacing = 6f;

            var pcBack = EnsureImage(pc, "Backdrop");
            pcBack.transform.SetAsFirstSibling();
            SetTL((RectTransform)pcBack.transform, 0f, 28f, 640f, 108f);
            var pcBackRt = (RectTransform)pcBack.transform;
            pcBackRt.anchorMin = pcBackRt.anchorMax = new Vector2(0.5f, 1f);
            pcBackRt.pivot = new Vector2(0.5f, 1f);
            pcBackRt.anchoredPosition = new Vector2(100f, -28f);
            pcBackRt.sizeDelta = new Vector2(640f, 108f);
            StyleImage(pcBack, Sp("UI_Round24.png"), GlassDark, true, false);
            var pcOutline = EnsureImage(pcBack.transform, "Outline");
            StyleImage(pcOutline, Sp("UI_RoundOutline24.png"), OutlineCyan, true, false);
            StretchRect((RectTransform)pcOutline.transform);

            PrefabUtility.SaveAsPrefabAsset(root, UiPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void StyleMobileButton(RectTransform rt, Vector2 anchor, Vector2 pos, string iconFile)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(210f, 210f);
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
        var img = rt.GetComponent<Image>();
        StyleImage(img, Sp("UI_CircleGlass.png"), Color.white, false, true, true);
        var btn = rt.GetComponent<Button>();
        ApplyButton(btn, img, Color.white, new Color(0.96f, 0.99f, 1f, 1f), new Color(0.64f, 0.86f, 1f, 1f));

        var icon = EnsureImage(rt, "Icon");
        icon.transform.SetAsLastSibling();
        SetCenter((RectTransform)icon.transform, 0f, 0f, 92f, 92f);
        StyleImage(icon, Sp(iconFile), new Color(0.92f, 0.98f, 1f, 1f), false, false, true);
    }

    private static void StyleDevButton(RectTransform rt, float x, float top, string label)
    {
        SetTL(rt, x, top, 250f, 64f);
        var img = rt.GetComponent<Image>();
        StyleImage(img, Sp("UI_Round16.png"), new Color(0.06f, 0.15f, 0.28f, 0.86f), true, true);
        var btn = rt.GetComponent<Button>();
        ApplyButton(btn, img, Color.white, new Color(0.95f, 0.99f, 1f, 1f), new Color(0.72f, 0.9f, 1f, 1f));
        EnsureOutline(rt, "Outline", "UI_RoundOutline16.png", new Color(0.54f, 0.86f, 1f, 0.36f));
        var textRt = RectT(rt, "Text (TMP)");
        StretchRect(textRt);
        StyleText(textRt.GetComponent<TMP_Text>(), FontBody, 24f, new Color(0.9f, 0.97f, 1f, 1f), TextAlignmentOptions.Center, 1f, label);
    }

    // ------------------------------------------------------------------ Gameplay scenes
    private static void PatchGameplayScene(string scenePath)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var ui = GameObject.Find("UI");
        if (ui == null) throw new Exception("UI not found in " + scenePath);
        var carState = Child(ui.transform, "CarStateCanvas");

        // ---- score pill + text
        var scoreT = Child(carState, "score");
        var scoreRt = (RectTransform)scoreT;
        var scoreTmp = scoreT.GetComponent<TMP_Text>();

        var oldPanel = carState.Find("ScorePanel");
        if (oldPanel != null) UnityEngine.Object.DestroyImmediate(oldPanel.gameObject);
        var scorePanelRt = MakeRect("ScorePanel", carState);
        scorePanelRt.SetSiblingIndex(scoreT.GetSiblingIndex());
        SetTL(scorePanelRt, 148f, 34f, 580f, 92f);
        var panelImg = scorePanelRt.gameObject.AddComponent<Image>();
        StyleImage(panelImg, Sp("UI_Round24.png"), GlassDark, true, false);
        var panelOutline = MakeRect("Outline", scorePanelRt);
        StretchRect(panelOutline);
        StyleImage(panelOutline.gameObject.AddComponent<Image>(), Sp("UI_RoundOutline24.png"), OutlineCyan, true, false);
        var starRt = MakeRect("Star", scorePanelRt);
        SetTL(starRt, 24f, 26f, 40f, 40f);
        StyleImage(starRt.gameObject.AddComponent<Image>(), Sp("icon_star.png"), new Color(1f, 0.86f, 0.52f, 1f), false, false);

        scoreT.SetSiblingIndex(scorePanelRt.GetSiblingIndex() + 1);
        scoreRt.anchorMin = scoreRt.anchorMax = new Vector2(0f, 1f);
        scoreRt.pivot = new Vector2(0f, 1f);
        scoreRt.anchoredPosition = new Vector2(232f, -46f);
        scoreRt.sizeDelta = new Vector2(470f, 68f);
        scoreRt.localScale = Vector3.one;
        StyleText(scoreTmp, FontNumber, 46f, IceWhite, TextAlignmentOptions.MidlineLeft, 0f);

        // ---- settings gear button
        var gearT = Child(ui.transform, "settings");
        var gearRt = (RectTransform)gearT;
        gearRt.anchorMin = gearRt.anchorMax = new Vector2(0f, 1f);
        gearRt.pivot = new Vector2(0f, 1f);
        gearRt.anchoredPosition = new Vector2(36f, -34f);
        gearRt.sizeDelta = new Vector2(92f, 92f);
        gearRt.localScale = Vector3.one;
        var gearImg = gearT.GetComponent<Image>();
        StyleImage(gearImg, Sp("UI_CircleGlass.png"), Color.white, false, true, true);
        var gearBtn = gearT.GetComponent<Button>();
        ApplyButton(gearBtn, gearImg, Color.white, new Color(0.96f, 0.99f, 1f, 1f), new Color(0.68f, 0.88f, 1f, 1f));
        var gearIcon = EnsureImage(gearT, "Icon");
        SetCenter((RectTransform)gearIcon.transform, 0f, 0f, 44f, 44f);
        StyleImage(gearIcon, Sp("icon_settings.png"), new Color(0.86f, 0.97f, 1f, 1f), false, false, true);
        EditorUtility.SetDirty(gearT.gameObject);

        // Re-assert values that scenes previously overrode on prefab children.
        var gearTextT = Child(carState, "Tahometer/TahometerInside/GearText");
        var gearTmp = gearTextT.GetComponent<TMP_Text>();
        StyleText(gearTmp, FontNumber, 46f, Gold, TextAlignmentOptions.Center, 0f, "0");
        EditorUtility.SetDirty(gearTmp);
        PrefabUtility.RecordPrefabInstancePropertyModifications(gearTmp);

        foreach (string btnName in new[] { "NextCameraButton", "NextCarButton" })
        {
            var labelT = Child(ui.transform, "MobileControl/" + btnName + "/Text (TMP)");
            var labelTmp = labelT.GetComponent<TMP_Text>();
            StyleText(labelTmp, FontBody, 24f, new Color(0.9f, 0.97f, 1f, 1f), TextAlignmentOptions.Center, 1f, btnName == "NextCameraButton" ? "Камера" : "Машина");
            EditorUtility.SetDirty(labelTmp);
            PrefabUtility.RecordPrefabInstancePropertyModifications(labelTmp);
        }

        // Both scenes keep the PC hint text disabled; hide its new frosted backdrop too.
        var pcRoot = Child(ui.transform, "PcConcoleUI");
        var pcTextGo = Child(pcRoot, "TextMeshPro Text").gameObject;
        var pcBackGo = Child(pcRoot, "Backdrop").gameObject;
        if (!pcTextGo.activeSelf && pcBackGo.activeSelf)
        {
            pcBackGo.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(pcBackGo);
            PrefabUtility.RecordPrefabInstancePropertyModifications(pcBackGo.transform);
            EditorUtility.SetDirty(pcBackGo);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // ------------------------------------------------------------------ Garage scene
    private static void RestyleGarageScene()
    {
        const string scenePath = "Assets/Scenes/SampleScene.unity";
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var canvasGo = GameObject.Find("Canvas");
        if (canvasGo == null) throw new Exception("Garage Canvas not found");
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        scaler.referencePixelsPerUnit = 100f;

        var c = canvasGo.transform;

        // ---- points pill (score)
        var scoreT = Child(c, "score");
        var scoreRt = (RectTransform)scoreT;
        SetTL(scoreRt, 36f, 32f, 340f, 84f);
        var scoreImg = scoreT.GetComponent<Image>();
        StyleImage(scoreImg, Sp("UI_Round24.png"), GlassDark, true, false);
        scoreImg.transform.SetAsFirstSibling();
        var scoreOutline = EnsureImage(scoreT, "Outline");
        ScoreStretch(scoreOutline);
        StyleImage(scoreOutline, Sp("UI_RoundOutline24.png"), OutlineCyan, true, false);
        var scoreStar = EnsureImage(scoreT, "Star");
        SetTL((RectTransform)scoreStar.transform, 24f, 22f, 40f, 40f);
        StyleImage(scoreStar, Sp("icon_star.png"), new Color(1f, 0.86f, 0.52f, 1f), false, false);
        scoreOutline.transform.SetSiblingIndex(0);
        scoreStar.transform.SetSiblingIndex(1);
        var scoreTmp = Child(scoreT, "Text (TMP) (1)").GetComponent<TMP_Text>();
        var scoreTextRt = (RectTransform)scoreTmp.transform;
        scoreTextRt.anchorMin = Vector2.zero; scoreTextRt.anchorMax = Vector2.one;
        scoreTextRt.pivot = new Vector2(0.5f, 0.5f);
        scoreTextRt.offsetMin = new Vector2(84f, 0f);
        scoreTextRt.offsetMax = new Vector2(-20f, 0f);
        StyleText(scoreTmp, FontNumber, 46f, IceWhite, TextAlignmentOptions.MidlineLeft, 0f, "1000");

        // ---- car price pill
        var priceT = Child(c, "car_price");
        var priceRt = (RectTransform)priceT;
        priceRt.anchorMin = priceRt.anchorMax = new Vector2(0.5f, 1f);
        priceRt.pivot = new Vector2(0.5f, 1f);
        priceRt.anchoredPosition = new Vector2(0f, -32f);
        priceRt.sizeDelta = new Vector2(430f, 84f);
        StyleImage(priceT.GetComponent<Image>(), Sp("UI_Round24.png"), new Color(0.09f, 0.075f, 0.17f, 0.86f), true, false);
        var priceOutline = EnsureImage(priceT, "Outline");
        ScoreStretch(priceOutline);
        StyleImage(priceOutline, Sp("UI_RoundOutline24.png"), new Color(1f, 0.84f, 0.5f, 0.5f), true, false);
        priceOutline.transform.SetSiblingIndex(0);
        var priceTmp = Child(priceT, "Text (TMP) (1)").GetComponent<TMP_Text>();
        var priceTextRt = (RectTransform)priceTmp.transform;
        priceTextRt.anchorMin = Vector2.zero; priceTextRt.anchorMax = Vector2.one;
        priceTextRt.offsetMin = new Vector2(16f, 0f); priceTextRt.offsetMax = new Vector2(-16f, 0f);
        StyleText(priceTmp, FontBody, 34f, GoldSoft, TextAlignmentOptions.Center, 0f, "Цена: 500");

        // ---- nav buttons
        StyleGarageNav(RectT(c, "prew"), new Vector2(0f, 0f), new Vector2(112f, 132f), "icon_arrow_left.png");
        StyleGarageNav(RectT(c, "next"), new Vector2(1f, 0f), new Vector2(-112f, 132f), "icon_arrow_right.png");

        // ---- play
        var playRt = RectT(c, "play");
        playRt.anchorMin = playRt.anchorMax = new Vector2(0.5f, 0f);
        playRt.pivot = new Vector2(0.5f, 0.5f);
        playRt.anchoredPosition = new Vector2(0f, 132f);
        playRt.sizeDelta = new Vector2(440f, 120f);
        var playImg = playRt.GetComponent<Image>();
        StyleImage(playImg, Sp("UI_ButtonCyan.png"), Color.white, true, true);
        ApplyButton(playRt.GetComponent<Button>(), playImg, Color.white, new Color(0.95f, 1f, 1f, 1f), new Color(0.76f, 0.92f, 1f, 1f));
        var playIcon = EnsureImage(playRt, "Icon");
        SetTL((RectTransform)playIcon.transform, 54f, 38f, 44f, 44f);
        StyleImage(playIcon, Sp("icon_play.png"), new Color(0.04f, 0.11f, 0.18f, 1f), false, false, true);
        var playTmp = Child(playRt, "Text (TMP)").GetComponent<TMP_Text>();
        ScoreStretch((RectTransform)playTmp.transform);
        ((RectTransform)playTmp.transform).offsetMin = new Vector2(70f, 0f);
        StyleText(playTmp, FontTitle, 66f, DarkText, TextAlignmentOptions.Center, 1f, "Играть");

        // ---- buy (gold)
        StyleGarageAction(RectT(c, "buy"), 0f, 270f, 440f, 104f, "UI_ButtonGold.png", "Купить", 42f, "icon_star.png", new Color(0.09f, 0.08f, 0.16f, 1f));
        // ---- reward (gold, wider)
        StyleGarageAction(RectT(c, "reward"), 0f, 270f, 540f, 104f, "UI_ButtonGold.png", "Реклама +1500", 38f, "icon_play.png", new Color(0.09f, 0.08f, 0.16f, 1f));

        // ---- reset dev button
        var resetRt = RectT(c, "reset");
        resetRt.anchorMin = resetRt.anchorMax = new Vector2(0f, 0f);
        resetRt.pivot = new Vector2(0f, 0f);
        resetRt.anchoredPosition = new Vector2(36f, 276f);
        resetRt.sizeDelta = new Vector2(176f, 64f);
        var resetImg = resetRt.GetComponent<Image>();
        StyleImage(resetImg, Sp("UI_Round16.png"), new Color(0.06f, 0.15f, 0.28f, 0.86f), true, true);
        ApplyButton(resetRt.GetComponent<Button>(), resetImg, Color.white, new Color(0.95f, 0.99f, 1f, 1f), new Color(0.72f, 0.9f, 1f, 1f));
        var resetOutline = EnsureImage(resetRt, "Outline");
        ScoreStretch(resetOutline);
        StyleImage(resetOutline, Sp("UI_RoundOutline16.png"), OutlineCyan, true, false);
        resetOutline.transform.SetSiblingIndex(0);
        var resetTmp = Child(resetRt, "Text (TMP)").GetComponent<TMP_Text>();
        ScoreStretch((RectTransform)resetTmp.transform);
        StyleText(resetTmp, FontBody, 24f, IceWhite, TextAlignmentOptions.Center, 0f, "Сброс");

        // ---- map selection window
        RestyleMapWindow(Child(c, "mapselect_window"));
        HideGarageHudWhileMapOpen(c);

        // Old garage buttons carried 180-degree rotations (with counter-rotated labels).
        // Normalize every UI rotation so icons, labels and hit areas stay upright.
        foreach (var t in canvasGo.GetComponentsInChildren<Transform>(true))
            t.localRotation = Quaternion.identity;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void ScoreStretch(Image img)
    {
        ScoreStretch((RectTransform)img.transform);
    }

    private static void HideGarageHudWhileMapOpen(Transform canvas)
    {
        var controller = Child(canvas, "mapselect_controller");
        foreach (var comp in controller.GetComponents<Component>())
        {
            if (comp == null) continue;
            var so = new SerializedObject(comp);
            var prop = so.FindProperty("objectsToHideWhileOpen");
            if (prop == null || !prop.isArray) continue;
            foreach (string name in new[] { "score", "car_price", "reset" })
            {
                var go = Child(canvas, name).gameObject;
                bool exists = false;
                for (int i = 0; i < prop.arraySize; i++)
                    if (prop.GetArrayElementAtIndex(i).objectReferenceValue == go) { exists = true; break; }
                if (exists) continue;
                prop.InsertArrayElementAtIndex(prop.arraySize);
                prop.GetArrayElementAtIndex(prop.arraySize - 1).objectReferenceValue = go;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(comp);
        }
    }

    private static void ScoreStretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void StyleGarageNav(RectTransform rt, Vector2 anchor, Vector2 pos, string iconFile)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(132f, 132f);
        rt.localScale = Vector3.one;
        var img = rt.GetComponent<Image>();
        StyleImage(img, Sp("UI_CircleGlass.png"), Color.white, false, true, true);
        ApplyButton(rt.GetComponent<Button>(), img, Color.white, new Color(0.96f, 0.99f, 1f, 1f), new Color(0.64f, 0.86f, 1f, 1f));
        var icon = EnsureImage(rt, "Icon");
        SetCenter((RectTransform)icon.transform, 0f, 0f, 72f, 72f);
        StyleImage(icon, Sp(iconFile), new Color(0.92f, 0.98f, 1f, 1f), false, false, true);
    }

    private static void StyleGarageAction(RectTransform rt, float x, float bottom, float w, float h, string buttonSprite, string label, float fontSize, string iconFile, Color iconColor)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, bottom);
        rt.sizeDelta = new Vector2(w, h);
        rt.localScale = Vector3.one;
        var img = rt.GetComponent<Image>();
        StyleImage(img, Sp(buttonSprite), Color.white, true, true);
        ApplyButton(rt.GetComponent<Button>(), img, Color.white, new Color(1f, 0.99f, 0.95f, 1f), new Color(1f, 0.9f, 0.72f, 1f));
        var icon = EnsureImage(rt, "Icon");
        SetTL((RectTransform)icon.transform, 48f, h * 0.5f - 20f, 40f, 40f);
        StyleImage(icon, Sp(iconFile), iconColor, false, false, true);
        var tmp = Child(rt, "Text (TMP)").GetComponent<TMP_Text>();
        ScoreStretch((RectTransform)tmp.transform);
        ((RectTransform)tmp.transform).offsetMin = new Vector2(88f, 0f);
        StyleText(tmp, FontBody, fontSize, new Color(0.07f, 0.09f, 0.16f, 1f), TextAlignmentOptions.Center, 1f, label);
    }

    private static void RestyleMapWindow(Transform win)
    {
        var winRt = (RectTransform)win;
        winRt.anchorMin = winRt.anchorMax = new Vector2(0.5f, 0.5f);
        winRt.pivot = new Vector2(0.5f, 0.5f);
        winRt.anchoredPosition = Vector2.zero;
        winRt.sizeDelta = new Vector2(1320f, 920f);
        winRt.localScale = Vector3.one;

        var winImg = win.GetComponent<Image>();
        StyleImage(winImg, null, Color.white, false, true, false, Mat("M_FrostedPanel_Map.mat"));
        SetSurface(winImg, 1320f, 920f);

        // Preview frame behind the two preview images
        var frame = EnsureImage(win, "PreviewFrame");
        ScoreStretch(frame);
        frame.rectTransform.anchorMin = frame.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        frame.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        frame.rectTransform.anchoredPosition = Vector2.zero;
        frame.rectTransform.sizeDelta = new Vector2(782f, 422f);
        StyleImage(frame, Sp("UI_Round24.png"), new Color(0.03f, 0.075f, 0.15f, 0.78f), true, false);
        EnsureOutline(frame.transform, "Outline", "UI_RoundOutline24.png", new Color(0.52f, 0.84f, 1f, 0.35f));

        var preview = Child(win, "Image");
        var previewRt = (RectTransform)preview;
        previewRt.anchorMin = previewRt.anchorMax = new Vector2(0.5f, 0.5f);
        previewRt.pivot = new Vector2(0.5f, 0.5f);
        previewRt.anchoredPosition = Vector2.zero;
        previewRt.sizeDelta = new Vector2(760f, 400f);
        StyleImage(preview.GetComponent<Image>(), null, Color.white, false, false, true);

        var trans = Child(win, "Image (1)");
        var transRt = (RectTransform)trans;
        transRt.anchorMin = transRt.anchorMax = new Vector2(0.5f, 0.5f);
        transRt.pivot = new Vector2(0.5f, 0.5f);
        transRt.anchoredPosition = Vector2.zero;
        transRt.sizeDelta = new Vector2(760f, 400f);
        var transImg = trans.GetComponent<Image>();
        StyleImage(transImg, null, Color.white, false, false, true);
        transImg.enabled = false;

        var previewOutline = EnsureImage(win, "PreviewOutline");
        previewOutline.rectTransform.anchorMin = previewOutline.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        previewOutline.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        previewOutline.rectTransform.anchoredPosition = Vector2.zero;
        previewOutline.rectTransform.sizeDelta = new Vector2(760f, 400f);
        StyleImage(previewOutline, Sp("UI_RoundOutline24.png"), new Color(0.66f, 0.92f, 1f, 0.55f), true, false);

        // Title
        var titleRt = RectT(win, "title");
        titleRt.anchorMin = titleRt.anchorMax = new Vector2(0.5f, 1f);
        titleRt.pivot = new Vector2(0.5f, 1f);
        titleRt.anchoredPosition = new Vector2(0f, -24f);
        titleRt.sizeDelta = new Vector2(900f, 72f);
        StyleText(titleRt.GetComponent<TMP_Text>(), FontTitle, 56f, IceWhite, TextAlignmentOptions.Center, 2f, "Парковка");

        // Close button
        var exitRt = RectT(win, "exit");
        exitRt.anchorMin = exitRt.anchorMax = new Vector2(1f, 1f);
        exitRt.pivot = new Vector2(1f, 1f);
        exitRt.anchoredPosition = new Vector2(-40f, -26f);
        exitRt.sizeDelta = new Vector2(72f, 72f);
        exitRt.localScale = Vector3.one;
        var exitImg = exitRt.GetComponent<Image>();
        StyleImage(exitImg, Sp("UI_Round16.png"), new Color(0.36f, 0.58f, 0.80f, 0.22f), true, true);
        ApplyButton(exitRt.GetComponent<Button>(), exitImg, Color.white, new Color(0.95f, 0.99f, 1f, 1f), new Color(0.75f, 0.9f, 1f, 1f));
        var exitOutline = EnsureImage(exitRt, "Outline");
        ScoreStretch(exitOutline);
        StyleImage(exitOutline, Sp("UI_RoundOutline16.png"), new Color(0.56f, 0.86f, 1f, 0.36f), true, false);
        exitOutline.transform.SetAsFirstSibling();
        var exitIcon = EnsureImage(exitRt, "Icon");
        SetCenter((RectTransform)exitIcon.transform, 0f, 0f, 30f, 30f);
        StyleImage(exitIcon, Sp("icon_close.png"), new Color(0.88f, 0.96f, 1f, 1f), false, false, true);

        // Nav
        var prewRt = RectT(win, "prew (1)");
        StyleMapNav(prewRt, new Vector2(0f, 0f), new Vector2(130f, 86f), "icon_arrow_left.png");
        var nextRt = RectT(win, "next (1)");
        StyleMapNav(nextRt, new Vector2(1f, 0f), new Vector2(-130f, 86f), "icon_arrow_right.png");

        // Play / confirm
        var playRt = RectT(win, "play (1)");
        playRt.anchorMin = playRt.anchorMax = new Vector2(0.5f, 0f);
        playRt.pivot = new Vector2(0.5f, 0.5f);
        playRt.anchoredPosition = new Vector2(0f, 84f);
        playRt.sizeDelta = new Vector2(440f, 84f);
        var playImg = playRt.GetComponent<Image>();
        StyleImage(playImg, Sp("UI_ButtonCyan.png"), Color.white, true, true);
        ApplyButton(playRt.GetComponent<Button>(), playImg, Color.white, new Color(0.95f, 1f, 1f, 1f), new Color(0.76f, 0.92f, 1f, 1f));
        var playTmp = Child(playRt, "Text (TMP)").GetComponent<TMP_Text>();
        ScoreStretch((RectTransform)playTmp.transform);
        StyleText(playTmp, FontTitle, 46f, DarkText, TextAlignmentOptions.Center, 1f, "Играть");

        // Price pill over the preview corner
        var priceRt = RectT(win, "map_price");
        priceRt.anchorMin = priceRt.anchorMax = new Vector2(1f, 1f);
        priceRt.pivot = new Vector2(1f, 0.5f);
        priceRt.anchoredPosition = new Vector2(-312f, -300f);
        priceRt.sizeDelta = new Vector2(300f, 64f);
        StyleImage(priceRt.GetComponent<Image>(), Sp("UI_Round24.png"), new Color(0.08f, 0.07f, 0.16f, 0.9f), true, false);
        var mapPriceOutline = EnsureImage(priceRt, "Outline");
        ScoreStretch(mapPriceOutline);
        StyleImage(mapPriceOutline, Sp("UI_RoundOutline24.png"), new Color(1f, 0.84f, 0.5f, 0.55f), true, false);
        mapPriceOutline.transform.SetAsFirstSibling();
        var mapPriceTmp = Child(priceRt, "Text (TMP) (1)").GetComponent<TMP_Text>();
        ScoreStretch((RectTransform)mapPriceTmp.transform);
        StyleText(mapPriceTmp, FontBody, 32f, GoldSoft, TextAlignmentOptions.Center, 0f, "Цена: 500");

        // Buy / reward buttons (buy cyan, reward gold)
        var buyRt = RectT(win, "buy (1)");
        StyleMapAction(buyRt, 190f, 440f, 72f, "UI_ButtonCyan.png", "Купить", 34f, DarkText, new Color(0.76f, 0.92f, 1f, 1f));
        var rewardRt = RectT(win, "reward (1)");
        StyleMapAction(rewardRt, 190f, 520f, 72f, "UI_ButtonGold.png", "Реклама +1500", 34f, new Color(0.07f, 0.09f, 0.16f, 1f), new Color(1f, 0.9f, 0.72f, 1f));

        // Sibling order
        frame.transform.SetSiblingIndex(0);
        preview.SetSiblingIndex(1);
        trans.SetSiblingIndex(2);
        previewOutline.transform.SetSiblingIndex(3);
        titleRt.SetSiblingIndex(4);
        prewRt.SetSiblingIndex(5);
        nextRt.SetSiblingIndex(6);
        playRt.SetSiblingIndex(7);
        exitRt.SetSiblingIndex(8);
        priceRt.SetSiblingIndex(9);
        buyRt.SetSiblingIndex(10);
        rewardRt.SetSiblingIndex(11);
    }

    private static void StyleMapNav(RectTransform rt, Vector2 anchor, Vector2 pos, string iconFile)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(112f, 112f);
        rt.localScale = Vector3.one;
        var img = rt.GetComponent<Image>();
        StyleImage(img, Sp("UI_CircleGlass.png"), Color.white, false, true, true);
        ApplyButton(rt.GetComponent<Button>(), img, Color.white, new Color(0.96f, 0.99f, 1f, 1f), new Color(0.64f, 0.86f, 1f, 1f));
        var icon = EnsureImage(rt, "Icon");
        SetCenter((RectTransform)icon.transform, 0f, 0f, 62f, 62f);
        StyleImage(icon, Sp(iconFile), new Color(0.92f, 0.98f, 1f, 1f), false, false, true);
    }

    private static void StyleMapAction(RectTransform rt, float bottom, float w, float h, string spriteFile, string label, float fontSize, Color textColor, Color pressedTint)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, bottom);
        rt.sizeDelta = new Vector2(w, h);
        rt.localScale = Vector3.one;
        var img = rt.GetComponent<Image>();
        StyleImage(img, Sp(spriteFile), Color.white, true, true);
        ApplyButton(rt.GetComponent<Button>(), img, Color.white, new Color(0.97f, 0.99f, 1f, 1f), pressedTint);
        var tmp = Child(rt, "Text (TMP)").GetComponent<TMP_Text>();
        ScoreStretch((RectTransform)tmp.transform);
        StyleText(tmp, FontBody, fontSize, textColor, TextAlignmentOptions.Center, 1f, label);
    }

    // ------------------------------------------------------------------ Countdown prefab
    private static Material EnsureCountdownMaterial()
    {
        const string mapMatPath = "Assets/UI/WinterTheme/Materials/M_FrostedPanel_Map.mat";
        const string countdownMatPath = "Assets/UI/WinterTheme/Materials/M_FrostedPanel_Countdown.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(countdownMatPath);
        if (mat == null)
        {
            AssetDatabase.CopyAsset(mapMatPath, countdownMatPath);
            AssetDatabase.Refresh();
            mat = AssetDatabase.LoadAssetAtPath<Material>(countdownMatPath);
        }
        if (mat == null) throw new Exception("Countdown material missing");
        mat.SetColor("_Color", new Color(0.045f, 0.11f, 0.21f, 0.88f));
        mat.SetColor("_Color2", new Color(0.015f, 0.045f, 0.11f, 0.92f));
        mat.SetFloat("_CornerRadius", 56f);
        mat.SetVector("_RectSize", new Vector4(900f, 480f, 0f, 0f));
        mat.SetFloat("_SnowAmount", 0.38f);
        mat.SetFloat("_FrostAmount", 0.5f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void UpdateCountdownPrefab()
    {
        var root = PrefabUtility.LoadPrefabContents(CountdownPrefabPath);
        try
        {
            var canvasT = Child(root.transform, "CountdownCanvas");
            var scaler = canvasT.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
                scaler.referencePixelsPerUnit = 100f;
            }

            var mat = EnsureCountdownMaterial();
            var plateRt = canvasT.Find("Plate") as RectTransform;
            if (plateRt == null)
            {
                plateRt = MakeRect("Plate", canvasT);
                plateRt.SetAsFirstSibling();
                var pimg = plateRt.gameObject.AddComponent<Image>();
                pimg.sprite = Sp("UI_Round24.png");
                pimg.type = Image.Type.Sliced;
                pimg.material = mat;
                pimg.color = Color.white;
                pimg.raycastTarget = false;
                var surf = plateRt.gameObject.AddComponent<WinterPanelSurface>();
                var so = new SerializedObject(surf);
                so.FindProperty("targetGraphic").objectReferenceValue = pimg;
                so.FindProperty("fallbackWidth").floatValue = 900f;
                so.FindProperty("fallbackHeight").floatValue = 480f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            SetCenter(plateRt, 0f, 0f, 900f, 480f);

            foreach (string childName in new[] { "1", "2", "3", "GO" })
            {
                var ct = canvasT.Find(childName);
                if (ct == null) continue;
                var crt = (RectTransform)ct;
                SetCenter(crt, 0f, 0f, 900f, 420f);
                var tmp = ct.GetComponent<TMP_Text>();
                bool go = childName == "GO";
                StyleText(tmp, FontNumber, go ? 230f : 300f, go ? Gold : IceWhite, TextAlignmentOptions.Center, 0f,
                    go ? "GO!!!" : childName);
                EditorUtility.SetDirty(tmp);
            }
            PrefabUtility.SaveAsPrefabAsset(root, CountdownPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
