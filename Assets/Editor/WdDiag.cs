using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class WdDiag
{
    public static void Run()
    {
        var sb = new StringBuilder();
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        var canvas = GameObject.Find("Canvas");
        Canvas.ForceUpdateCanvases();
        var c = canvas.transform;
        foreach (string n in new[] { "score", "car_price", "prew", "next", "play", "buy", "reward", "reset", "mapselect_window" })
        {
            var t = c.Find(n);
            if (t == null) { sb.AppendLine(n + " MISSING"); continue; }
            Log(sb, t, 0);
        }
        System.IO.File.WriteAllText("E:/proj/unityp/wd_work/diag.txt", sb.ToString());
    }
    static void Log(StringBuilder sb, Transform t, int d)
    {
        var rt = t as RectTransform;
        string extra = "";
        if (rt != null)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            extra = string.Format(" rect={0} apos={1} anchors={2}-{3} pivot={4} worldBL={5} worldTR={6} active={7}", rt.rect, rt.anchoredPosition, rt.anchorMin, rt.anchorMax, rt.pivot, corners[0], corners[2], t.gameObject.activeInHierarchy);
        }
        var img = t.GetComponent<Image>();
        if (img != null) extra += string.Format(" img(sprite={0},color={1},enabled={2},mat={3})", img.sprite != null ? img.sprite.name : "null", img.color, img.enabled, img.material != null ? img.material.name : "null");
        sb.AppendLine(new string(' ', d * 2) + t.name + extra);
        foreach (Transform ch in t) Log(sb, ch, d + 1);
    }
}
