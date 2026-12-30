using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Persistent background music player. Automatically created before the first scene starts,
/// crossfades between menu and race playlists and continues playing across scene loads.
/// </summary>
public sealed class MusicManager : MonoBehaviour
{
    private const string LibraryResourcePath = "MusicLibrary";

    private enum PlaylistKind
    {
        Menu,
        Race
    }

    public static MusicManager Instance { get; private set; }

    [SerializeField] private MusicLibrary library;
    [Tooltip("Crossfade duration between tracks. Longer values make the music enter and leave softly.")]
    [SerializeField, Range(0.1f, 10f)] private float fadeDuration = 4f;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.65f;

    private AudioSource sourceA;
    private AudioSource sourceB;
    private AudioSource activeSource;
    private AudioClip[] activePlaylist = new AudioClip[0];
    private int activeIndex = -1;
    private PlaylistKind activeKind;
    private bool hasActivePlaylist;
    private Coroutine transitionRoutine;
    private AudioClip savedMenuClip;
    private float savedMenuTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;

        GameObject host = new GameObject("MusicManager");
        host.AddComponent<MusicManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (library == null)
            library = Resources.Load<MusicLibrary>(LibraryResourcePath);

        sourceA = CreateSource();
        sourceB = CreateSource();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        EvaluateScene(SceneManager.GetActiveScene());
    }

    private void OnDestroy()
    {
        if (Instance != this) return;

        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (transitionRoutine != null) StopCoroutine(transitionRoutine);
        Instance = null;
    }

    private AudioSource CreateSource()
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.volume = 0f;
        return source;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EvaluateScene(scene);
    }

    private void EvaluateScene(Scene scene)
    {
        if (library == null)
            library = Resources.Load<MusicLibrary>(LibraryResourcePath);

        if (library == null)
        {
            Debug.LogWarning("[Music] MusicLibrary asset was not found in Resources.");
            return;
        }

        bool isRace = IsRaceScene(scene);
        PlaylistKind targetKind = isRace ? PlaylistKind.Race : PlaylistKind.Menu;

        // Keep the current menu/race playlist alive when another scene of the
        // same type is loaded. Do not start the menu track from zero again.
        if (hasActivePlaylist && activeKind == targetKind && activeSource != null &&
            activeSource.clip != null)
            return;

        AudioClip[] clips = isRace ? library.raceTracks : library.menuTracks;
        PlayPlaylist(targetKind, clips);
    }

    private static bool IsRaceScene(Scene scene)
    {
        GameController[] controllers = FindObjectsOfType<GameController>(true);
        for (int i = 0; i < controllers.Length; i++)
        {
            if (controllers[i] != null && controllers[i].gameObject.scene == scene)
                return true;
        }

        return false;
    }

    private void PlayPlaylist(PlaylistKind kind, AudioClip[] clips)
    {
        if (activeKind == PlaylistKind.Menu && kind == PlaylistKind.Race)
            SaveMenuPosition();

        activeKind = kind;
        hasActivePlaylist = true;
        activePlaylist = GetValidClips(clips);

        if (activePlaylist.Length == 0)
        {
            activeIndex = -1;
            StopPlaylistWithFade();
            return;
        }

        float startTime = 0f;
        AudioClip nextClip = null;

        // Menu music resumes from the exact position where it was left before
        // the race. Race music always starts from the beginning.
        if (kind == PlaylistKind.Menu && IsClipInPlaylist(savedMenuClip, activePlaylist))
        {
            nextClip = savedMenuClip;
            startTime = Mathf.Clamp(savedMenuTime, 0f, Mathf.Max(0f, nextClip.length - 0.01f));
            activeIndex = System.Array.IndexOf(activePlaylist, nextClip);
        }
        else
        {
            activeIndex = Random.Range(0, activePlaylist.Length);
            nextClip = activePlaylist[activeIndex];
        }

        PlayTrack(nextClip, startTime);
    }

    private static bool IsClipInPlaylist(AudioClip clip, AudioClip[] playlist)
    {
        if (clip == null || playlist == null) return false;
        for (int i = 0; i < playlist.Length; i++)
            if (playlist[i] == clip) return true;
        return false;
    }

    private void SaveMenuPosition()
    {
        if (activeKind != PlaylistKind.Menu || activeSource == null || activeSource.clip == null)
            return;

        savedMenuClip = activeSource.clip;
        savedMenuTime = activeSource.time;
    }

    private static AudioClip[] GetValidClips(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0)
            return new AudioClip[0];

        List<AudioClip> valid = new List<AudioClip>(clips.Length);
        for (int i = 0; i < clips.Length; i++)
            if (clips[i] != null) valid.Add(clips[i]);
        return valid.ToArray();
    }

    private void AdvanceTrack()
    {
        if (activePlaylist == null || activePlaylist.Length <= 1) return;

        activeIndex = (activeIndex + 1) % activePlaylist.Length;
        PlayTrack(activePlaylist[activeIndex]);
    }

    private void PlayTrack(AudioClip clip, float startTime = 0f)
    {
        if (clip == null) return;

        if (transitionRoutine != null)
        {
            StopCoroutine(transitionRoutine);
            transitionRoutine = null;
        }

        AudioSource from = activeSource;
        AudioSource to = from == sourceA ? sourceB : sourceA;

        to.Stop();
        to.clip = clip;
        to.loop = activePlaylist != null && activePlaylist.Length == 1;
        to.volume = 0f;
        to.Play();
        if (startTime > 0f && clip.length > 0f)
            to.time = Mathf.Clamp(startTime, 0f, Mathf.Max(0f, clip.length - 0.01f));
        activeSource = to;

        transitionRoutine = StartCoroutine(CrossfadeRoutine(from, to, GetFadeDuration(clip)));
    }

    private void StopPlaylistWithFade()
    {
        if (transitionRoutine != null)
        {
            StopCoroutine(transitionRoutine);
            transitionRoutine = null;
        }

        activeSource = null;
        transitionRoutine = StartCoroutine(FadeOutRoutine());
    }

    public IEnumerator FadeOutForSceneTransition()
    {
        SaveMenuPosition();

        if (transitionRoutine != null)
        {
            StopCoroutine(transitionRoutine);
            transitionRoutine = null;
        }

        float startA = sourceA != null ? sourceA.volume : 0f;
        float startB = sourceB != null ? sourceB.volume : 0f;
        float elapsed = 0f;
        float duration = Mathf.Max(0.05f, fadeDuration);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);
            if (sourceA != null) sourceA.volume = Mathf.Lerp(startA, 0f, t);
            if (sourceB != null) sourceB.volume = Mathf.Lerp(startB, 0f, t);
            yield return null;
        }

        if (sourceA != null) { sourceA.Stop(); sourceA.volume = 0f; }
        if (sourceB != null) { sourceB.Stop(); sourceB.volume = 0f; }
        transitionRoutine = null;
    }

    private IEnumerator CrossfadeRoutine(AudioSource from, AudioSource to, float fade)
    {
        float fromStart = (from != null && from != to) ? from.volume : 0f;
        float elapsed = 0f;

        while (elapsed < fade)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fade);
            t = t * t * (3f - 2f * t);

            if (from != null && from != to)
                from.volume = Mathf.Lerp(fromStart, 0f, t);
            if (to != null)
                to.volume = Mathf.Lerp(0f, musicVolume, t);

            yield return null;
        }

        if (from != null && from != to)
        {
            from.Stop();
            from.clip = null;
            from.volume = 0f;
        }

        if (to != null)
            to.volume = musicVolume;

        transitionRoutine = null;
    }

    private IEnumerator FadeOutRoutine()
    {
        float startA = sourceA != null ? sourceA.volume : 0f;
        float startB = sourceB != null ? sourceB.volume : 0f;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);

            if (sourceA != null) sourceA.volume = Mathf.Lerp(startA, 0f, t);
            if (sourceB != null) sourceB.volume = Mathf.Lerp(startB, 0f, t);
            yield return null;
        }

        if (sourceA != null) { sourceA.Stop(); sourceA.clip = null; sourceA.volume = 0f; }
        if (sourceB != null) { sourceB.Stop(); sourceB.clip = null; sourceB.volume = 0f; }
        transitionRoutine = null;
    }

    private float GetFadeDuration(AudioClip clip)
    {
        float fade = Mathf.Max(0.05f, fadeDuration);
        if (clip != null && clip.length > 0f)
            fade = Mathf.Min(fade, clip.length * 0.45f);
        return Mathf.Max(0.05f, fade);
    }

    private void Update()
    {
        if (transitionRoutine != null || activeSource == null || activeSource.clip == null)
            return;

        if (activePlaylist == null || activePlaylist.Length <= 1)
            return;

        if (!activeSource.isPlaying)
        {
            AdvanceTrack();
            return;
        }

        float remaining = activeSource.clip.length - activeSource.time;
        if (remaining <= GetFadeDuration(activeSource.clip))
            AdvanceTrack();
    }
}
