using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class WdDemoPreview
{
    private const int W = 1920;
    private const int H = 1080;

    public static void Render()
    {
        RenderScene("Assets/ACC_Lite/Scenes/Demo.unity", "E:/proj/unityp/wd_work/preview_demo_hud.png", "E:/proj/unityp/wd_work/preview_demo_settings.png");
        RenderScene("Assets/Scenes/second.unity", "E:/proj/unityp/wd_work/preview_second_hud.png", null);
        Debug.Log("DEMO_PREVIEW_OK");
    }

    private static void RenderScene(string scenePath, string hudOut, string settingsOut)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var ui = GameObject.Find("UI");
        var cam = Camera.main;
        if (ui == null || cam == null) { Debug.LogError("DEMO missing ui/cam in " + scenePath); return; }
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        var canvas = ui.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = cam.nearClipPlane + 0.012f;

        // Runtime ShowHideMobileUI disables the PC hint on all platforms.
        var pcHint = ui.transform.Find("PcConcoleUI");
        if (pcHint != null) pcHint.gameObject.SetActive(false);

        var score = ui.transform.Find("CarStateCanvas/score");
        if (score != null) score.GetComponent<TMP_Text>().text = "SCORE 1240  x1.5";
        var gearButton = ui.transform.Find("settings");
        if (gearButton != null) gearButton.gameObject.SetActive(true);
        var settings = ui.transform.Find("Settings");
        if (settings != null) settings.gameObject.SetActive(false);
        Canvas.ForceUpdateCanvases();
        cam.Render();
        Save(rt, hudOut);

        if (settingsOut != null && settings != null)
        {
            settings.gameObject.SetActive(true);
            settings.SetAsLastSibling();
            Canvas.ForceUpdateCanvases();
            cam.Render();
            Save(rt, settingsOut);
        }
        cam.targetTexture = null;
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
