using UnityEngine;

/// <summary>
/// Snowfall around the camera: one mesh, one draw call, all motion is computed in the vertex shader.
/// Also drives the global _SnowCover value that whitens surfaces using "WinterDrift/Snow Cover Lit".
/// Put SnowfallFlakes.shader into Assets/Resources (or assign a material manually).
/// </summary>
[DefaultExecutionOrder(1000)]
[DisallowMultipleComponent]
public sealed class Snowfall : MonoBehaviour
{
    [Header("Follow")]
    [SerializeField] private Camera targetCamera;
    [Tooltip("Shifts the snow box ahead of the camera so fewer flakes are wasted behind it")]
    [SerializeField, Range(0f, 0.5f)] private float forwardBias = 0.3f;

    [Header("Flakes")]
    [Tooltip("Optional. If empty, a material is created from Resources/SnowfallFlakes")]
    [SerializeField] private Material material;
    [SerializeField, Range(100, 4000)] private int flakeCount = 900;
    [SerializeField] private Vector3 boxSize = new Vector3(26f, 14f, 26f);
    [SerializeField] private Vector2 fallSpeed = new Vector2(1.4f, 2.6f);
    [SerializeField] private Vector2 flakeSize = new Vector2(0.035f, 0.1f);
    [Tooltip("Wind along world X and Z")]
    [SerializeField] private Vector2 wind = new Vector2(0.7f, 0.2f);
    [SerializeField, Min(0f)] private float swayAmount = 0.35f;
    [SerializeField, Min(0f)] private float swayFrequency = 1f;
    [SerializeField] private Color flakeColor = new Color(1f, 1f, 1f, 0.9f);

    [Header("Intensity")]
    [SerializeField, Range(0f, 1f)] private float intensity = 1f;

    [Header("Surface whitening")]
    [SerializeField] private bool accumulateCover = true;
    [SerializeField, Range(0f, 1f)] private float cover;
    [SerializeField, Range(0f, 1f)] private float maxCover = 1f;
    [SerializeField, Min(1f)] private float secondsToFullCover = 90f;

    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int BoxId = Shader.PropertyToID("_Box");
    private static readonly int SpeedId = Shader.PropertyToID("_Speed");
    private static readonly int SizeId = Shader.PropertyToID("_Size");
    private static readonly int WindId = Shader.PropertyToID("_Wind");
    private static readonly int SwayId = Shader.PropertyToID("_Sway");
    private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
    private static readonly int CoverId = Shader.PropertyToID("_SnowCover");

    private GameObject flakeObject;
    private Mesh mesh;
    private Material runtimeMaterial;
    private float currentIntensity;
    private float intensityRate;
    private int builtCount;
    private Vector3 builtBox;

    public float Cover => cover;

    /// <summary>Smoothly changes snowfall strength (0 = stopped, 1 = full).</summary>
    public void SetIntensity(float target, float fadeSeconds = 3f)
    {
        intensity = Mathf.Clamp01(target);
        intensityRate = fadeSeconds > 0.01f ? 1f / fadeSeconds : 1000f;
    }

    /// <summary>Sets surface whitening instantly (0..1).</summary>
    public void SetCover(float value)
    {
        cover = Mathf.Clamp01(value);
        Shader.SetGlobalFloat(CoverId, cover);
    }

    private void Awake()
    {
        currentIntensity = intensity;
        intensityRate = 0.33f;
        CreateRenderer();
    }

    private void OnEnable()
    {
        Shader.SetGlobalFloat(CoverId, cover);
        if (flakeObject != null) flakeObject.SetActive(true);
    }

    private void OnDisable()
    {
        if (flakeObject != null) flakeObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (flakeObject != null) Destroy(flakeObject);
        if (mesh != null) Destroy(mesh);
        if (runtimeMaterial != null) Destroy(runtimeMaterial);
    }

    private void LateUpdate()
    {
        if (flakeObject == null) return;

        if (builtCount != flakeCount || builtBox != boxSize)
            RebuildMesh();

        currentIntensity = Mathf.MoveTowards(currentIntensity, intensity, intensityRate * Time.deltaTime);

        if (accumulateCover && cover < maxCover)
        {
            cover = Mathf.MoveTowards(cover, maxCover, currentIntensity * Time.deltaTime / secondsToFullCover);
            Shader.SetGlobalFloat(CoverId, cover);
        }

        Camera cam = targetCamera != null ? targetCamera : Camera.main;
        if (cam != null)
        {
            Transform camTransform = cam.transform;
            flakeObject.transform.position = camTransform.position + camTransform.forward * (boxSize.z * forwardBias);
        }

        ApplyMaterial();
    }

    private void CreateRenderer()
    {
        Material source = material;
        if (source == null)
        {
            Shader shader = Resources.Load<Shader>("SnowfallFlakes");
            if (shader == null)
            {
                Debug.LogError("Snowfall: put SnowfallFlakes.shader into Assets/Resources or assign a material.");
                enabled = false;
                return;
            }
            runtimeMaterial = new Material(shader);
            source = runtimeMaterial;
        }

        flakeObject = new GameObject("Snowfall Flakes") { hideFlags = HideFlags.DontSave };
        flakeObject.transform.SetParent(transform, false);
        flakeObject.layer = gameObject.layer;

        var filter = flakeObject.AddComponent<MeshFilter>();
        var meshRenderer = flakeObject.AddComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = source;
        meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
        meshRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        meshRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        meshRenderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        meshRenderer.allowOcclusionWhenDynamic = false;

        mesh = new Mesh { name = "Snowfall Flakes" };
        filter.sharedMesh = mesh;
        RebuildMesh();
    }

    private void RebuildMesh()
    {
        builtCount = flakeCount;
        builtBox = boxSize;

        int count = Mathf.Clamp(flakeCount, 1, 10000);
        var vertices = new Vector3[count * 4];
        var corners = new Vector2[count * 4];
        var random = new Vector4[count * 4];
        var triangles = new int[count * 6];
        Vector2[] quad = { new Vector2(-1, -1), new Vector2(-1, 1), new Vector2(1, 1), new Vector2(1, -1) };

        var rng = new System.Random(12345);
        float Next() => (float)rng.NextDouble();

        for (int i = 0; i < count; i++)
        {
            var seed = new Vector3(Next(), Next(), Next());
            var rnd = new Vector4(Next(), Next(), Next(), Next());
            for (int k = 0; k < 4; k++)
            {
                int v = i * 4 + k;
                vertices[v] = seed;
                corners[v] = quad[k];
                random[v] = rnd;
            }

            int t = i * 6;
            int b = i * 4;
            triangles[t] = b; triangles[t + 1] = b + 1; triangles[t + 2] = b + 2;
            triangles[t + 3] = b; triangles[t + 4] = b + 2; triangles[t + 5] = b + 3;
        }

        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, corners);
        mesh.SetUVs(1, random);
        mesh.SetTriangles(triangles, 0);
        // Vertices hold random seeds, not positions, so the culling bounds are set by hand.
        mesh.bounds = new Bounds(Vector3.zero, boxSize * 1.2f);
    }

    private void ApplyMaterial()
    {
        Material target = flakeObject.GetComponent<MeshRenderer>().sharedMaterial;
        target.SetColor(ColorId, flakeColor);
        target.SetVector(BoxId, new Vector4(boxSize.x, boxSize.y, boxSize.z, 0f));
        target.SetVector(SpeedId, new Vector4(fallSpeed.x, fallSpeed.y, 0f, 0f));
        target.SetVector(SizeId, new Vector4(flakeSize.x, flakeSize.y, 0f, 0f));
        target.SetVector(WindId, new Vector4(wind.x, wind.y, 0f, 0f));
        target.SetVector(SwayId, new Vector4(swayAmount, swayFrequency, 0f, 0f));
        target.SetFloat(IntensityId, currentIntensity);
    }
}
