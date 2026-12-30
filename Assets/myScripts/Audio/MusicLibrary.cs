using UnityEngine;

/// <summary>Playlists for the persistent music manager. Edit in Inspector.</summary>
[CreateAssetMenu(fileName = "MusicLibrary", menuName = "Winter Drift/Music Library")]
public sealed class MusicLibrary : ScriptableObject
{
    [Header("Menu / Garage")]
    public AudioClip[] menuTracks;

    [Header("Race")]
    public AudioClip[] raceTracks;
}
