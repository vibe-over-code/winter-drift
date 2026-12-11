using UnityEngine;

/// <summary>Small build and performance readout at the top center of the screen.</summary>
public sealed class BuildInfoOverlay : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float refreshInterval = 0.25f;
    [SerializeField] private bool showInEditor = true;

    private float fps;
    private float refreshTimer;
    private int frames;
    private GUIStyle labelStyle;
    private GUIStyle fpsStyle;
    private GUIStyle boxStyle;

    private void Update()
    {
        frames++;
        refreshTimer += Time.unscaledDeltaTime;
        if (refreshTimer < refreshInterval) return;

        fps = refreshTimer > 0f ? frames / refreshTimer : 0f;
        frames = 0;
        refreshTimer = 0f;
    }

    private void OnGUI()
    {
#if UNITY_EDITOR
        if (!showInEditor) return;
#endif
        EnsureStyles();

        Rect safe = Screen.safeArea;
        float width = Mathf.Min(safe.width - 16f, 520f);
        float height = labelStyle.lineHeight * 3f + fpsStyle.lineHeight + 20f;
        float x = (Screen.width - width) * 0.5f;
        float y = Screen.height - safe.yMax + 8f;
        Rect panel = new Rect(x, y, width, height);

        GUI.Box(panel, GUIContent.none, boxStyle);
        GUILayout.BeginArea(new Rect(panel.x + 8f, panel.y + 6f, panel.width - 16f, panel.height - 12f));
        GUILayout.Label($"BUILD {Application.version}", labelStyle);
        GUILayout.Label(SystemInfo.deviceModel, labelStyle);
        GUILayout.Label($"{Screen.width} × {Screen.height}", labelStyle);
        GUILayout.Label($"{fps:0} FPS", fpsStyle);
        GUILayout.EndArea();
    }

    private void EnsureStyles()
    {
        if (labelStyle != null) return;

        labelStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.Clamp(Screen.width / 28, 18, 32),
            normal = { textColor = Color.white }
        };
        fpsStyle = new GUIStyle(labelStyle)
        {
            fontSize = Mathf.Clamp(Screen.width / 18, 26, 44),
            fontStyle = FontStyle.Bold
        };
        boxStyle = new GUIStyle(GUI.skin.box);
        boxStyle.normal.background = MakePixel(new Color(0f, 0f, 0f, 0.58f));
    }

    private static Texture2D MakePixel(Color color)
    {
        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }
}
