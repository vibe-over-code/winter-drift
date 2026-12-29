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

public static class WdScan
{
    static StringBuilder sb;

    public static void ScanAll()
    {
        sb = new StringBuilder();
        ScanScene("Assets/Scenes/SampleScene.unity");
        ScanScene("Assets/ACC_Lite/Scenes/Demo.unity");
        ScanScene("Assets/Scenes/second.unity");
        ScanPrefab("Assets/ACC_Lite/Prefabs/UI/UI.prefab");
        ScanPrefab("Assets/ACC_Lite/Prefabs/Contreollers/GameControllerTrack1.prefab");
        File.WriteAllText("E:/proj/unityp/wd_work/scan.txt", sb.ToString(), Encoding.UTF8);
        Debug.Log("SCAN_OK");
    }

    static void ScanScene(string path)
    {
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        sb.AppendLine("################################ SCENE " + path + " ################################");
        foreach (var root in scene.GetRootGameObjects())
            DumpDeep(root.transform, 0, true);
    }

    static void ScanPrefab(string path)
    {
        var contents = PrefabUtility.LoadPrefabContents(path);
        try
        {
            sb.AppendLine("################################ PREFAB " + path + " ################################");
            DumpDeep(contents.transform, 0, true);
        }
        finally { PrefabUtility.UnloadPrefabContents(contents); }
    }

    static bool IsUiLike(Transform t)
    {
        if (t.GetComponent<RectTransform>() != null) return true;
        if (t.GetComponent<Canvas>() != null) return true;
        if (t.GetComponent<CanvasGroup>() != null) return true;
        return false;
    }

    static bool HasUiChild(Transform t)
    {
        for (int i = 0; i < t.childCount; i++)
            if (IsUiLike(t.GetChild(i)) || HasUiChild(t.GetChild(i))) return true;
        return false;
    }

    static void DumpDeep(Transform t, int depth, bool root)
    {
        bool ui = IsUiLike(t) || HasUiChild(t);
        if (!ui) return;
        string path = GetPath(t);
        if (IsUiLike(t) || t.GetComponent<Graphic>() != null || t.GetComponent<Selectable>() != null || depth == 0)
            DumpNode(t, depth, path);
        for (int i = 0; i < t.childCount; i++)
            DumpDeep(t.GetChild(i), depth + 1, false);
    }

    static string GetPath(Transform t)
    {
        var parts = new List<string>();
        while (t != null) { parts.Add(t.name); t = t.parent; }
        parts.Reverse();
        return string.Join("/", parts);
    }

    static string F(float v) => v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

    static void DumpNode(Transform t, int depth, string path)
    {
        var go = t.gameObject;
        var rt = t as RectTransform;
        var indent = new string(' ', depth * 2);
        var sb2 = new StringBuilder();
        sb2.Append(indent).Append(go.activeSelf ? "[on] " : "[OFF] ").Append(go.name);
        if (rt != null)
        {
            sb2.Append($" rt aMin=({F(rt.anchorMin.x)},{F(rt.anchorMin.y)}) aMax=({F(rt.anchorMax.x)},{F(rt.anchorMax.y)}) piv=({F(rt.pivot.x)},{F(rt.pivot.y)}) pos=({F(rt.anchoredPosition.x)},{F(rt.anchoredPosition.y)}) size=({F(rt.sizeDelta.x)},{F(rt.sizeDelta.y)}) scale=({F(rt.localScale.x)},{F(rt.localScale.y)})");
            if (t.parent == null) sb2.Append($" rect=({F(rt.rect.width)}x{F(rt.rect.height)})");
        }
        var canvas = go.GetComponent<Canvas>();
        if (canvas != null)
            sb2.Append($" CANVAS mode={canvas.renderMode} sort={canvas.sortingOrder} override={(canvas.overrideSorting)}");
        var scaler = go.GetComponent<CanvasScaler>();
        if (scaler != null)
            sb2.Append($" SCALER mode={scaler.uiScaleMode} ref=({F(scaler.referenceResolution.x)}x{F(scaler.referenceResolution.y)}) match={F(scaler.matchWidthOrHeight)} ppu={F(scaler.referencePixelsPerUnit)} dynamic={scaler.dynamicPixelsPerUnit}");
        var cg = go.GetComponent<CanvasGroup>();
        if (cg != null)
            sb2.Append($" CG a={F(cg.alpha)} inter={cg.interactable} blocks={cg.blocksRaycasts}");
        sb.AppendLine(sb2.ToString());

        foreach (var c in go.GetComponents<Component>())
        {
            if (c == null) continue;
            if (c is RectTransform || c is CanvasRenderer || c is CanvasGroup) continue;
            if (c is Canvas || c is CanvasScaler || c is GraphicRaycaster) { sb.AppendLine(indent + "  # " + c.GetType().Name); continue; }
            if (c is Image img)
            {
                sb.AppendLine(indent + $"  IMG sprite={(img.sprite != null ? img.sprite.name + "@" + AssetDatabase.GetAssetPath(img.sprite) : "null")} color=({F(img.color.r)},{F(img.color.g)},{F(img.color.b)},{F(img.color.a)}) type={img.type} mat={(img.material != null ? img.material.name + "@" + AssetDatabase.GetAssetPath(img.material) : "null")} raycast={img.raycastTarget} fill={img.fillAmount} preserve={img.preserveAspect}");
                continue;
            }
            if (c is RawImage raw)
            {
                sb.AppendLine(indent + $"  RAW tex={(raw.texture != null ? raw.texture.name : "null")} color={raw.color} raycast={raw.raycastTarget}");
                continue;
            }
            if (c is TextMeshProUGUI tmp)
            {
                var font = tmp.font;
                string fontInfo = font != null ? font.name + "@" + AssetDatabase.GetAssetPath(font) : "null";
                sb.AppendLine(indent + $"  TMP font={fontInfo} sz={F(tmp.fontSize)} auto={(tmp.enableAutoSizing ? F(tmp.fontSizeMin) + "-" + F(tmp.fontSizeMax) : "no")} color=({F(tmp.color.r)},{F(tmp.color.g)},{F(tmp.color.b)},{F(tmp.color.a)}) align={tmp.alignment} wrap={tmp.textWrappingMode} overflow={tmp.overflowMode} margin=({F(tmp.margin.x)},{F(tmp.margin.y)},{F(tmp.margin.z)},{F(tmp.margin.w)}) text=\"{Esc(tmp.text)}\"");
                continue;
            }
            if (c is Button btn)
            {
                string calls = "";
                for (int i = 0; i < btn.onClick.GetPersistentEventCount(); i++)
                {
                    var target = btn.onClick.GetPersistentTarget(i);
                    calls += $" [{i}]{(target != null ? target.name + ":" + target.GetType().Name : "null")}.{btn.onClick.GetPersistentMethodName(i)}";
                }
                sb.AppendLine(indent + $"  BTN interact={btn.interactable} trans={btn.transition} target={(btn.targetGraphic != null ? btn.targetGraphic.name : "null")} persistent={calls}");
                continue;
            }
            if (c is Toggle tg)
                sb.AppendLine(indent + $"  TOGGLE isOn={tg.isOn} graphic={(tg.graphic != null ? tg.graphic.name : "null")} target={(tg.targetGraphic != null ? tg.targetGraphic.name : "null")} trans={tg.transition}");
            else if (c is Slider sl)
                sb.AppendLine(indent + $"  SLIDER min={F(sl.minValue)} max={F(sl.maxValue)} val={F(sl.value)} whole={sl.wholeNumbers} fill={(sl.fillRect != null ? sl.fillRect.name : "null")} handle={(sl.handleRect != null ? sl.handleRect.name : "null")} trans={sl.transition}");
            else if (c is CustomButton) { }
            else if (c is MonoBehaviour mb)
            {
                var so = new SerializedObject(mb);
                var fields = new List<string>();
                var it = so.GetIterator();
                bool enter = true;
                while (it.NextVisible(enter))
                {
                    enter = false;
                    if (it.propertyPath == "m_Script" || it.propertyPath == "m_ObjectHideFlags" || it.propertyPath == "m_CorrespondingSourceObject" || it.propertyPath == "m_PrefabInstance" || it.propertyPath == "m_PrefabAsset" || it.propertyPath == "m_Name" || it.propertyPath == "m_EditorClassIdentifier" || it.propertyPath == "m_Enabled" || it.propertyPath == "m_GameObject" || it.propertyPath == "m_EditorHideFlags") continue;
                    string val = SerializeProp(it);
                    if (val != null) fields.Add(it.propertyPath + "=" + val);
                }
                sb.AppendLine(indent + $"  MB {mb.GetType().Name} :: " + string.Join("; ", fields));
            }
            else
                sb.AppendLine(indent + "  COMP " + c.GetType().Name);
        }
    }

    static string SerializeProp(SerializedProperty p)
    {
        switch (p.propertyType)
        {
            case SerializedPropertyType.Integer: return p.intValue.ToString();
            case SerializedPropertyType.Boolean: return p.boolValue ? "true" : "false";
            case SerializedPropertyType.Float: return F(p.floatValue);
            case SerializedPropertyType.String: return "\"" + p.stringValue + "\"";
            case SerializedPropertyType.Enum: return p.enumValueIndex.ToString();
            case SerializedPropertyType.ObjectReference:
                if (p.objectReferenceValue == null) return "null";
                return p.objectReferenceValue.name + "(" + p.objectReferenceValue.GetType().Name + ")";
            case SerializedPropertyType.Color:
                var col = p.colorValue; return $"({F(col.r)},{F(col.g)},{F(col.b)},{F(col.a)})";
            case SerializedPropertyType.Vector2:
                var v2 = p.vector2Value; return $"({F(v2.x)},{F(v2.y)})";
            case SerializedPropertyType.Vector3:
                var v3 = p.vector3Value; return $"({F(v3.x)},{F(v3.y)},{F(v3.z)})";
            case SerializedPropertyType.Generic:
            case SerializedPropertyType.ArraySize:
                return null;
            default: return null;
        }
    }

    static string Esc(string s)
    {
        if (s == null) return "";
        return s.Replace("\n", "\\n").Replace("\"", "'");
    }
}
