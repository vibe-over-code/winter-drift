using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class WdScanMb
{
    public static void Scan()
    {
        var sb = new StringBuilder();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        foreach (var root in scene.GetRootGameObjects())
            Walk(root.transform, sb);
        File.WriteAllText("E:/proj/unityp/wd_work/garage_mbs.txt", sb.ToString(), Encoding.UTF8);
    }

    static void Walk(Transform t, StringBuilder sb)
    {
        foreach (var mb in t.GetComponents<MonoBehaviour>())
        {
            if (mb == null) continue;
            if (mb is MapSelectionPanel || mb is MapCardUI) { }
            sb.AppendLine("MB " + mb.GetType().Name + " on " + GetPath(t) + " script=" + (mb is UnityEngine.EventSystems.EventSystem ? "eventsystem" : ""));
            var so = new SerializedObject(mb);
            var it = so.GetIterator();
            bool enter = true;
            while (it.NextVisible(enter))
            {
                enter = false;
                if (it.propertyPath == "m_Script" || it.propertyPath == "m_ObjectHideFlags" || it.propertyPath == "m_CorrespondingSourceObject" || it.propertyPath == "m_PrefabInstance" || it.propertyPath == "m_PrefabAsset" || it.propertyPath == "m_Name" || it.propertyPath == "m_EditorClassIdentifier" || it.propertyPath == "m_Enabled" || it.propertyPath == "m_GameObject" || it.propertyPath == "m_EditorHideFlags") continue;
                if (it.propertyType == SerializedPropertyType.ObjectReference)
                {
                    var o = it.objectReferenceValue;
                    sb.AppendLine("   " + it.propertyPath + " = " + (o == null ? "null" : GetPath(o is Component co ? co.transform : (o is GameObject go ? go.transform : null)) + " (" + o.GetType().Name + ")"));
                }
                else if (it.propertyType == SerializedPropertyType.Integer || it.propertyType == SerializedPropertyType.Boolean || it.propertyType == SerializedPropertyType.Float || it.propertyType == SerializedPropertyType.String)
                    sb.AppendLine("   " + it.propertyPath + " = " + it.stringValue);
                else if (it.propertyType == SerializedPropertyType.ArraySize)
                    sb.AppendLine("   " + it.propertyPath + " = [array size " + it.intValue + "]");
            }
        }
        for (int i = 0; i < t.childCount; i++) Walk(t.GetChild(i), sb);
    }

    static string GetPath(Transform t)
    {
        var parts = new List<string>();
        while (t != null) { parts.Add(t.name); t = t.parent; }
        parts.Reverse();
        return string.Join("/", parts);
    }
}
