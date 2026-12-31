using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Feeds real rect size and unscaled time into the WinterDrift/UI/FrostedGlassPanel shader.
/// Put it on any Image that uses a material based on that shader.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class WinterPanelSurface : MonoBehaviour
{
    private static readonly int RectSizeId = Shader.PropertyToID("_RectSize");
    private static readonly int AnimTimeId = Shader.PropertyToID("_AnimTime");

    [SerializeField] private Image targetGraphic;
    [SerializeField] private float fallbackWidth = 1120f;
    [SerializeField] private float fallbackHeight = 760f;

    private Material runtimeMaterial;
    private RectTransform rectTransform;

    private void OnEnable()
    {
        Bind();
        ApplySize();
    }

    private void OnRectTransformDimensionsChange()
    {
        if (!Application.isPlaying) return;
        if (runtimeMaterial == null) Bind();
        ApplySize();
    }

    private void Update()
    {
        if (!Application.isPlaying) return;
        if (runtimeMaterial == null) Bind();
        if (runtimeMaterial != null)
            runtimeMaterial.SetFloat(AnimTimeId, Time.unscaledTime);
    }

    private void OnDestroy()
    {
        if (runtimeMaterial != null && Application.isPlaying)
            Destroy(runtimeMaterial);
        runtimeMaterial = null;
    }

    private void Bind()
    {
        if (targetGraphic == null)
            targetGraphic = GetComponent<Image>();

        if (rectTransform == null)
            rectTransform = transform as RectTransform;

        if (!Application.isPlaying || targetGraphic == null)
            return;

        // Never modify or destroy the shared material asset: other panels use the same
        // material and scene changes would leave them with a destroyed material (white UI).
        Material source = targetGraphic.material;
        if (source == null)
            return;

        runtimeMaterial = new Material(source);
        runtimeMaterial.name = source.name + " (Runtime)";
        targetGraphic.material = runtimeMaterial;
    }

    private void ApplySize()
    {
        if (!Application.isPlaying || runtimeMaterial == null)
            return;

        float width = fallbackWidth;
        float height = fallbackHeight;

        if (rectTransform == null)
            rectTransform = transform as RectTransform;

        if (rectTransform != null)
        {
            Rect rect = rectTransform.rect;
            if (rect.width > 0.5f) width = rect.width;
            if (rect.height > 0.5f) height = rect.height;
        }

        runtimeMaterial.SetVector(RectSizeId, new Vector4(width, height, 0f, 0f));
    }
}
