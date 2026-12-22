using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class Garage2TextureMaterialApplier
{
    private const string Root = "Assets/materials/garage2";
    private const string TextureRoot = Root + "/textures";

    [MenuItem("Tools/Garage2/Apply Textures To Materials")]
    public static void ApplyTextures()
    {
        var materials = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { Root }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) materials[Normalize(mat.name)] = mat;
        }

        int assigned = 0, unmatched = 0, unsupported = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TextureRoot }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string stem = Path.GetFileNameWithoutExtension(path);
            string key = Normalize(stem);
            if (key.StartsWith("ims")) key = key.Substring(3);
            string mapKind = GetMapKind(key);
            key = RemoveMapSuffix(key);
            string materialKey = ResolveMaterialKey(key);
            if (materialKey == null || !materials.TryGetValue(materialKey, out var mat)) { unmatched++; continue; }
            string slot = mapKind == "normal" ? First(mat, "_BumpMap", "_NormalMap")
                : mapKind == "ao" ? First(mat, "_OcclusionMap")
                : mapKind == "rough" ? First(mat, "_SmoothnessTextureChannel") // deliberately never a texture slot
                : First(mat, "_BaseMap", "_MainTex");

            // Roughness textures cannot be assigned as metallic maps: their channel meaning is inverted.
            if (mapKind == "rough") { unsupported++; continue; }
            if (slot == null) { unsupported++; continue; }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null) continue;
            mat.SetTexture(slot, tex);
            if (mapKind == "normal" && mat.HasProperty("_BumpScale")) mat.EnableKeyword("_NORMALMAP");
            if (mapKind == "ao" && mat.HasProperty("_OcclusionStrength")) mat.SetFloat("_OcclusionStrength", 1f);
            EditorUtility.SetDirty(mat);
            assigned++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"Garage2: назначено {assigned}, не найден материал {unmatched}, пропущено неподдерживаемых карт {unsupported}.");
    }

    private static string ResolveMaterialKey(string key)
    {
        // Texture names and material names differ for these assets.
        if (key.StartsWith("paintchippedchair")) return Normalize("M_Chair");
        if (key.StartsWith("paintchippeddoor")) return Normalize("M_DoorPanel");
        if (key.StartsWith("paintchipped")) return Normalize("M_LockerDoor");
        if (key.StartsWith("concretepolished")) return Normalize("M_Floor");
        if (key.StartsWith("woodplankssolidgreen")) return Normalize("M_WoodTrim");
        if (key.StartsWith("woodplanks")) return Normalize("M_Shelf");
        if (key.StartsWith("woodplantssolid")) return Normalize("M_WoodTrim");
        if (key.StartsWith("jackstand")) return Normalize("IMS_MetalGasCan_VR_M_JackStand");
        if (key.StartsWith("lineseedoil")) return Normalize("M_LinseedOil");
        if (key.StartsWith("ellbeelube")) return Normalize("M_ElBeeLube");
        if (key.StartsWith("elroit an".Replace(" ", ""))) return Normalize("M_ElRoiTan");
        foreach (string mk in _materialKeys) if (key.StartsWith(mk, StringComparison.OrdinalIgnoreCase)) return mk;
        return null;
    }

    private static readonly string[] _materialKeys = BuildMaterialKeys();
    private static string[] BuildMaterialKeys()
    {
        var list = new List<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { Root }))
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (mat == null) continue;
            string k = Normalize(mat.name);
            if (k.StartsWith("m")) k = k.Substring(1);
            list.Add(k);
        }
        list.Sort((a, b) => b.Length.CompareTo(a.Length));
        return list.ToArray();
    }

    private static string First(Material m, params string[] props)
    { foreach (string p in props) if (m.HasProperty(p)) return p; return null; }

    private static string GetMapKind(string key)
    {
        if (key.Contains("normal")) return "normal";
        if (key.Contains("roughness")) return "rough";
        if (key.Contains("occlusion") || key.Contains("ambientocclusion") || key.Contains("_ao")) return "ao";
        return "color";
    }

    private static string RemoveMapSuffix(string s)
    {
        string[] suffixes = { "color2k", "color", "normal2k", "normal", "roughness2k", "roughness", "ambientocclusion2k", "ao2k", "ao", "2k" };
        foreach (string suffix in suffixes) if (s.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) return s.Substring(0, s.Length - suffix.Length);
        return s;
    }

    private static string Normalize(string s)
    { var chars = s.ToLowerInvariant().ToCharArray(); return new string(Array.FindAll(chars, char.IsLetterOrDigit)); }
}
