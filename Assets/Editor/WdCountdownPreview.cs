using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class WdCountdownPreview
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
        cam.backgroundColor = new Color(0.16f, 0.22f, 0.34f, 1f);
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 100f;
        cam.transform.position = new Vector3(0f, 0f, -10f);
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ACC_Lite/Prefabs/Contreollers/GameControllerTrack1.prefab");
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        var canvas = inst.GetComponentInChildren<Canvas>(true);
        var scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(W, H);
            scaler.matchWidthOrHeight = 0.5f;
        }
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 5f;
        var crt = (RectTransform)canvas.transform;
        crt.anchorMin = Vector2.zero; crt.anchorMax = Vector2.one;
        crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;

        foreach (string label in new[] { "3", "GO" })
        {
            foreach (string n in new[] { "1", "2", "3", "GO" })
            {
                var ct = canvas.transform.Find(n);
                if (ct != null) ct.gameObject.SetActive(n == label);
            }
            Canvas.ForceUpdateCanvases();
            cam.Render();
            Save(rt, "E:/proj/unityp/wd_work/preview_countdown_" + (label == "GO" ? "go" : "3") + ".png");
        }
        cam.targetTexture = null;
        Debug.Log("COUNTDOWN_PREVIEW_OK");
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
