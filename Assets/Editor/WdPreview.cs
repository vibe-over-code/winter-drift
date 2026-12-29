using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public static class WdPreview
{
    private const int W = 1920;
    private const int H = 1080;

    public static void Render()
    {
        try
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("PreviewCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.08f, 0.16f, 1f);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 1;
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
            bimg.sprite = MakeBackgroundSprite();
            bimg.type = Image.Type.Simple;

            var settingsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/myprefs/Settings.prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(settingsPrefab, canvasGo.transform);
            instance.SetActive(true);
            var reveal = instance.GetComponent<WinterPanelReveal>();
            if (reveal != null) Object.DestroyImmediate(reveal);
            var cg = instance.GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = 1f;
            TuneShaderMaterials(instance.transform, 1.4f);
            Canvas.ForceUpdateCanvases();
            RenderTo(cam, rt, "E:/proj/unityp/wd_work/preview_settings.png");
            Object.DestroyImmediate(instance);

            var rewardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/myprefs/ad.prefab");
            var reward = (GameObject)PrefabUtility.InstantiatePrefab(rewardPrefab);
            reward.SetActive(true);
            var rcanvas = reward.GetComponent<Canvas>();
            rcanvas.renderMode = RenderMode.ScreenSpaceCamera;
            rcanvas.worldCamera = cam;
            rcanvas.planeDistance = 4f;
            rcanvas.sortingOrder = 10;
            var rcg = reward.GetComponent<CanvasGroup>();
            if (rcg != null) rcg.alpha = 1f;
            TuneShaderMaterials(reward.transform, 2.3f);
            Canvas.ForceUpdateCanvases();
            RenderTo(cam, rt, "E:/proj/unityp/wd_work/preview_reward.png");

            cam.targetTexture = null;
            Debug.Log("PREVIEW_OK");
        }
        catch (System.Exception e)
        {
            Debug.LogError("PREVIEW_FAILED " + e);
            throw;
        }
    }

    private static void TuneShaderMaterials(Transform root, float time)
    {
        foreach (var img in root.GetComponentsInChildren<Image>(true))
        {
            if (img.material == null || img.material.shader == null) continue;
            if (img.material.shader.name != "WinterDrift/UI/FrostedGlassPanel") continue;
            var mat = new Material(img.material);
            var rt = (RectTransform)img.transform;
            Vector2 size = rt.rect.size;
            if (size.x < 1f || size.y < 1f) size = rt.sizeDelta;
            mat.SetVector("_RectSize", new Vector4(Mathf.Abs(size.x), Mathf.Abs(size.y), 0f, 0f));
            mat.SetFloat("_AnimTime", time);
            img.material = mat;
        }
    }

    private static void RenderTo(Camera cam, RenderTexture rt, string path)
    {
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    private static Sprite MakeBackgroundSprite()
    {
        int w = 480, h = 270;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var pixels = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = y / (float)(h - 1);
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1);
                Color skyTop = new Color(0.07f, 0.16f, 0.32f);
                Color skyMid = new Color(0.19f, 0.36f, 0.55f);
                Color ground = new Color(0.62f, 0.78f, 0.92f);
                float ridge = 0.34f + 0.09f * Mathf.Sin(u * 12.9898f) + 0.05f * Mathf.Sin(u * 31.7f + 1.3f) + 0.04f * Mathf.Sin(u * 5.3f);
                float ridge2 = 0.24f + 0.06f * Mathf.Sin(u * 21.3f + 0.4f) + 0.03f * Mathf.Sin(u * 43.1f);
                Color c;
                if (v < ridge2) c = Color.Lerp(new Color(0.28f, 0.48f, 0.68f), ground, v / Mathf.Max(0.001f, ridge2));
                else if (v < ridge) c = Color.Lerp(skyMid, new Color(0.10f, 0.20f, 0.36f), (v - ridge2) / Mathf.Max(0.001f, ridge - ridge2));
                else c = Color.Lerp(new Color(0.08f, 0.17f, 0.34f), skyMid * 0.9f, (v - ridge) / Mathf.Max(0.001f, 1f - ridge));
                // fake snow specks
                float n = Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f;
                float rnd = n - Mathf.Floor(n);
                if (rnd > 0.9975f) c = Color.Lerp(c, Color.white, 0.75f);
                // horizon glow
                float glow = Mathf.Exp(-Mathf.Pow((v - ridge) * 9f, 2f));
                c += new Color(0.35f, 0.55f, 0.75f) * glow * 0.18f;
                pixels[y * w + x] = c;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }
}
