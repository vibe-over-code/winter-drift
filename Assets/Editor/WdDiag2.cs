using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public static class WdDiag2
{
    public static void Run()
    {
        var sb = new StringBuilder();
        EditorSceneManager.OpenScene("Assets/ACC_Lite/Scenes/Demo.unity", OpenSceneMode.Single);
        Canvas.ForceUpdateCanvases();
        var ui = GameObject.Find("UI");
        foreach (var root in new[] { "CarStateCanvas", "PcConcoleUI" })
        {
            var t = ui.transform.Find(root);
            if (t == null) { sb.AppendLine(root + " MISSING"); continue; }
            Log(sb, t, 0);
        }
        System.IO.File.WriteAllText("E:/proj/unityp/wd_work/diag2.txt", sb.ToString());
    }
    static void Log(StringBuilder sb, Transform t, int d)
    {
        var rt = t as RectTransform;
        string extra = "";
        if (rt != null)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            extra = string.Format(" rect={0} apos={1} anchors={2}-{3} pivot={4} worldBL={5} worldTR={6} active={7} sib={8}", rt.rect, rt.anchoredPosition, rt.anchorMin, rt.anchorMax, rt.pivot, corners[0], corners[2], t.gameObject.activeInHierarchy, t.GetSiblingIndex());
        }
        var img = t.GetComponent<Image>();
        if (img != null) extra += string.Format(" IMG(sprite={0},color={1},enabled={2},mat={3},type={4})", img.sprite != null ? img.sprite.name : "null", img.color, img.enabled, img.material != null ? img.material.name : "null", img.type);
        var tmp = t.GetComponent<TMP_Text>();
        if (tmp != null) extra += string.Format(" TMP(text='{0}',font={1},size={2},color={3},align={4},material={5})", tmp.text, tmp.font != null ? tmp.font.name : "null", tmp.fontSize, tmp.color, tmp.alignment, tmp.fontSharedMaterial != null ? tmp.fontSharedMaterial.name : "null");
        sb.AppendLine(new string(' ', d * 2) + t.name + extra);
        foreach (Transform ch in t) Log(sb, ch, d + 1);
    }
}
