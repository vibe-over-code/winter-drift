using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public static class WdInspect
{
    static StringBuilder sb;
    public static void DumpWiring()
    {
        sb = new StringBuilder();
        foreach (var s in new[] { "Assets/ACC_Lite/Scenes/Demo.unity", "Assets/Scenes/second.unity" })
        {
            var scene = EditorSceneManager.OpenScene(s, OpenSceneMode.Single);
            sb.AppendLine("=== " + s);
            DumpCalls("UI/settings");
            var gs = Object.FindFirstObjectByType<GraphicsSettingsMenu>();
            if (gs != null)
            {
                var so = new SerializedObject(gs);
                foreach (var p in new[] { "panelRoot", "qualityDropdown", "renderScaleSlider", "renderScaleValueText", "shadowsToggle", "vfxToggle", "particleToggle", "qualityValueText", "shadowsValueText", "vfxValueText", "particlesValueText", "summaryText", "toggleKey" })
                    sb.AppendLine("  GS." + p + " = " + ObjName(so.FindProperty(p).objectReferenceValue));
            }
            foreach (var gc in Object.FindObjectsByType<GameController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var so = new SerializedObject(gc);
                sb.AppendLine("  GC on " + gc.name + " prefab=" + (PrefabUtility.GetPrefabInstanceStatus(gc) + " / " + PrefabUtility.GetCorrespondingObjectFromSource(gc)) + " popup=" + ObjName(so.FindProperty("RewardOfferPopupPrefab").objectReferenceValue));
                foreach (var c in gc.GetComponents<Component>()) sb.AppendLine("    comp " + c.GetType().Name);
            }
            var old = GameObject.Find("UI/Settings");
            if (old != null)
            {
                sb.AppendLine("  Old Settings parent=" + old.transform.parent.name + " idx=" + old.transform.GetSiblingIndex() + " childCount=" + old.transform.childCount + " active=" + old.activeSelf + " prefab=" + (PrefabUtility.GetNearestPrefabInstanceRoot(old) != null ? AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromOriginalSource(PrefabUtility.GetNearestPrefabInstanceRoot(old))) : "none"));
                foreach (Transform t in old.transform) sb.AppendLine("    child " + t.name + " active=" + t.gameObject.activeSelf);
                DumpCalls("UI/Settings/exit");
            }
        }
        System.IO.File.WriteAllText("E:/proj/unityp/wd_work/wiring.txt", sb.ToString(), Encoding.UTF8);
    }

    static string ObjName(Object o) => o == null ? "null" : o.name + " (" + o.GetType().Name + ")";

    static void DumpCalls(string path)
    {
        var go = GameObject.Find(path);
        if (go == null) { sb.AppendLine("  NOT FOUND " + path); return; }
        var b = go.GetComponent<Button>();
        if (b == null) { sb.AppendLine("  no button " + path); return; }
        sb.AppendLine("  Button " + path + " interactable=" + b.interactable + " target=" + (b.targetGraphic != null ? b.targetGraphic.name : "null"));
        for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++)
        {
            var t = b.onClick.GetPersistentTarget(i);
            sb.AppendLine("    click " + i + ": target=" + (t != null ? t.name + ":" + t.GetType().Name : "null") + " method=" + b.onClick.GetPersistentMethodName(i));
        }
    }
}
