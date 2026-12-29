using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class WdGaragePreview
{
    public static void Render()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        var cam = Camera.main;
        var canvas = Object.FindFirstObjectByType<Canvas>();
        var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.nearClipPlane = 0.49f;
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 0.5f;
        Canvas.ForceUpdateCanvases();
        cam.Render();
        Save(rt, "E:/proj/unityp/wd_work/preview_garage_before.png");

        // Map window preview (simulates MapSelectionPanel hiding the garage HUD)
        var c = canvas.transform;
        foreach (string hidden in new[] { "prew", "next", "play", "score", "car_price", "reset" })
            c.Find(hidden).gameObject.SetActive(false);
        var win = c.Find("mapselect_window");
        win.gameObject.SetActive(true);
        var preview = win.Find("Image").GetComponent<Image>();
        var map = AssetDatabase.LoadAssetAtPath<MapDefinition>("Assets/maps/first.asset");
        if (map != null)
        {
            preview.sprite = map.preview;
            preview.color = Color.white;
            preview.enabled = map.preview != null;
            win.Find("title").GetComponent<TMP_Text>().text = map.displayName;
        }
        var price = win.Find("map_price/Text (TMP) (1)").GetComponent<TMP_Text>();
        price.text = "Цена: 500";
        win.Find("map_price").gameObject.SetActive(true);
        win.Find("buy (1)").gameObject.SetActive(true);
        win.Find("reward (1)").gameObject.SetActive(false);
        Canvas.ForceUpdateCanvases();
        cam.Render();
        Save(rt, "E:/proj/unityp/wd_work/preview_garage_map.png");

        cam.targetTexture = null;
        Debug.Log("GARAGE_PREVIEW_OK");
    }

    private static void Save(RenderTexture rt, string path)
    {
        RenderTexture.active = rt;
        var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }
}
