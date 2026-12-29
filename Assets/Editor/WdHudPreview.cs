using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public static class WdHudPreview
{
    private const int W = 1920;
    private const int H = 1080;

    public static void Render()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camGo = new GameObject("PreviewCamera");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.10f, 0.20f, 0.34f, 1f);
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 100f;
        cam.transform.position = new Vector3(0f, 0f, -10f);
        camGo.AddComponent<UniversalAdditionalCameraData>();

        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;

        var canvasGo = new GameObject("PreviewCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 5f;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(W, H);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        scaler.referencePixelsPerUnit = 100f;

        var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(canvasGo.transform, false);
        var brt = (RectTransform)bg.transform;
        brt.anchorMin = Vector2.zero;
        brt.anchorMax = Vector2.one;
        brt.offsetMin = Vector2.zero;
        brt.offsetMax = Vector2.zero;
        var bimg = bg.GetComponent<Image>();
        bimg.color = new Color(0.32f, 0.47f, 0.68f, 1f);

        var uiPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ACC_Lite/Prefabs/UI/UI.prefab");
        var ui = (GameObject)PrefabUtility.InstantiatePrefab(uiPrefab, canvasGo.transform);
        var usrt = (RectTransform)ui.transform;
        usrt.anchorMin = Vector2.zero;
        usrt.anchorMax = Vector2.one;
        usrt.offsetMin = Vector2.zero;
        usrt.offsetMax = Vector2.zero;
        usrt.pivot = new Vector2(0.5f, 0.5f);
        usrt.localScale = Vector3.one;
        var mobile = ui.transform.Find("MobileControl");
        if (mobile != null) mobile.gameObject.SetActive(true);

        // Scene-style score pill and settings gear for visual check
        var scoreRoot = new GameObject("MockScore", typeof(RectTransform), typeof(Image));
        scoreRoot.transform.SetParent(ui.transform, false);
        var srt = (RectTransform)scoreRoot.transform;
        srt.anchorMin = srt.anchorMax = new Vector2(0f, 1f);
        srt.pivot = new Vector2(0f, 1f);
        srt.anchoredPosition = new Vector2(148f, -34f);
        srt.sizeDelta = new Vector2(580f, 92f);
        var simg = scoreRoot.GetComponent<Image>();
        simg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/WinterTheme/Sprites/UI_Round24.png");
        simg.type = Image.Type.Sliced;
        simg.color = new Color(0.045f, 0.11f, 0.21f, 0.76f);
        var outlineGo = new GameObject("Outline", typeof(RectTransform), typeof(Image));
        outlineGo.transform.SetParent(scoreRoot.transform, false);
        var ort = (RectTransform)outlineGo.transform;
        ort.anchorMin = Vector2.zero; ort.anchorMax = Vector2.one; ort.offsetMin = Vector2.zero; ort.offsetMax = Vector2.zero;
        var oimg = outlineGo.GetComponent<Image>();
        oimg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/WinterTheme/Sprites/UI_RoundOutline24.png");
        oimg.type = Image.Type.Sliced;
        oimg.color = new Color(0.50f, 0.82f, 1f, 0.30f);
        var starGo = new GameObject("Star", typeof(RectTransform), typeof(Image));
        starGo.transform.SetParent(scoreRoot.transform, false);
        var stt = (RectTransform)starGo.transform;
        stt.anchorMin = stt.anchorMax = new Vector2(0f, 1f); stt.pivot = new Vector2(0f, 1f);
        stt.anchoredPosition = new Vector2(24f, -26f); stt.sizeDelta = new Vector2(40f, 40f);
        var sti = starGo.GetComponent<Image>();
        sti.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/WinterTheme/Sprites/icon_star.png");
        sti.color = new Color(1f, 0.86f, 0.52f, 1f);
        var scoreGo = new GameObject("ScoreText", typeof(RectTransform), typeof(TextMeshProUGUI));
        scoreGo.transform.SetParent(scoreRoot.transform, false);
        var sct = (RectTransform)scoreGo.transform;
        sct.anchorMin = new Vector2(0f, 0f); sct.anchorMax = new Vector2(1f, 1f);
        sct.offsetMin = new Vector2(84f, 0f); sct.offsetMax = new Vector2(-20f, 0f);
        var st = scoreGo.GetComponent<TextMeshProUGUI>();
        st.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/fonts/Snowburst_One/SnowburstOne-Regular SDF.asset");
        st.fontSize = 46f;
        st.alignment = TextAlignmentOptions.MidlineLeft;
        st.color = new Color(0.95f, 0.985f, 1f, 1f);
        st.text = "SCORE 1240  x1.5";
        st.enableAutoSizing = false;

        // Runtime state (as in Demo/second): mobile controls on, PC hint & dev buttons hidden.
        HideNamed(ui.transform, "PcConcoleUI");
        HideNamed(ui.transform, "NextCameraButton");
        HideNamed(ui.transform, "NextCarButton");
        Canvas.ForceUpdateCanvases();
        cam.Render();
        Save(rt, "E:/proj/unityp/wd_work/preview_hud.png");

        // Exercise the dev/PC-only widgets together to check they do not cover the score pill.
        var pc = ui.transform.Find("PcConcoleUI");
        if (pc != null) pc.gameObject.SetActive(true);
        var nc = ui.transform.Find("MobileControl/NextCameraButton");
        if (nc != null) nc.gameObject.SetActive(true);
        var ncar = ui.transform.Find("MobileControl/NextCarButton");
        if (ncar != null) ncar.gameObject.SetActive(true);
        Canvas.ForceUpdateCanvases();
        cam.Render();
        Save(rt, "E:/proj/unityp/wd_work/preview_hud_dev.png");

        cam.targetTexture = null;
        Debug.Log("HUD_PREVIEW_OK");
    }

    private static void HideNamed(Transform root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) t.gameObject.SetActive(false);
    }

    private static void Save(RenderTexture rt, string path)
    {
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }
}
