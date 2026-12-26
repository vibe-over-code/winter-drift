using UnityEngine;

/// <summary>
/// Data for one selectable race map. Create one asset per map and assign it to the selector.
/// </summary>
[CreateAssetMenu(fileName = "MapDefinition", menuName = "Winter Drift/Map Definition")]
public sealed class MapDefinition : ScriptableObject
{
    [Header("Map")]
    public string displayName;
    [TextArea(2, 4)] public string description;
    public Sprite preview;

    [Tooltip("Scene name exactly as it appears in Build Settings / Build Profiles.")]
    public string sceneName;

    [Header("Unlock")]
    public bool unlockedByDefault;
    [Min(0)] public int unlockCost = 1000;
}
