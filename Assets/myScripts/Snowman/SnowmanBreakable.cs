using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Breaks a snowman into physical snowballs when hit by the car.</summary>
public sealed class SnowmanBreakable : MonoBehaviour
{
    [Header("Snowman pieces")]
    [SerializeField] private Rigidbody[] pieces = new Rigidbody[3];

    [Header("Spawn")]
    [SerializeField] private bool playSpawnEffect = true;
    [SerializeField, Min(0.01f)] private float spawnDuration = 0.45f;

    [Header("Random look")]
    [SerializeField] private Texture2D[] outfitVariants;
    [SerializeField] private Transform head;
    [SerializeField] private Transform hat;
    [SerializeField] private Transform leftHand;
    [SerializeField] private Transform rightHand;
    [SerializeField, Range(0f, 45f)] private float headTurn = 26f;
    [SerializeField, Range(0f, 20f)] private float hatTilt = 14f;
    [SerializeField, Range(0f, 30f)] private float handAngle = 22f;
    [SerializeField, Range(0f, 0.15f)] private float shapeVariation = 0.07f;

    [Header("Impact")]
    [SerializeField, Min(0f)] private float minimumImpactSpeed = 2f;
    [Tooltip("How much of the car speed goes into the pieces")]
    [SerializeField, Min(0f)] private float speedTransfer = 0.9f;
    [Tooltip("Sideways scatter away from the hit point")]
    [SerializeField, Min(0f)] private float scatter = 0.35f;
    [SerializeField, Min(0f)] private float lift = 0.3f;
    [Tooltip("Random deviation of each piece, degrees")]
    [SerializeField, Range(0f, 60f)] private float randomAngle = 25f;
    [SerializeField, Min(0f)] private float spin = 1f;
    [SerializeField, Min(0f)] private float maxPieceSpeed = 25f;
    [SerializeField] private AudioClip impactSound;
    [SerializeField, Range(0f, 1f)] private float impactSoundVolume = 1f;

    [Header("Disappearance")]
    [SerializeField, Min(0f)] private float crumbleDelay = 2f;
    [SerializeField, Min(0.01f)] private float crumbleDuration = 0.5f;

    private static readonly int DissolveId = Shader.PropertyToID("_DissolveAmount");
    private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private readonly List<Material> createdMaterials = new List<Material>();
    private Renderer[] snowRenderers;
    private MaterialPropertyBlock propertyBlock;
    private Coroutine appearRoutine;
    private Texture2D outfitTexture;
    private Color lookTint = Color.white;
    private Vector3 fullScale;
    private Vector3 prefabScale;
    private Vector3 basePoint;
    private float size = 1f;
    private bool broken;

    private void Awake()
    {
        snowRenderers = GetComponentsInChildren<Renderer>(true);
        propertyBlock = new MaterialPropertyBlock();
        ApplyRandomLook();
        fullScale = transform.localScale;
        prefabScale = transform.localScale;
        MeasureSnowman();
        PrepareDissolveMaterials();
        SetDissolve(0f);

        // Trigger only: the intact snowman must not act as a wall.
        foreach (Collider ownCollider in GetComponents<Collider>())
            ownCollider.isTrigger = true;

        foreach (Rigidbody piece in pieces)
        {
            if (piece == null) continue;
            piece.isKinematic = true;
            piece.useGravity = false;
            piece.detectCollisions = false;
        }
    }

    private void Start()
    {
        if (playSpawnEffect && !broken)
            appearRoutine = StartCoroutine(Appear());
    }

    public void SetSpawnScale(float multiplier)
    {
        transform.localScale = prefabScale * multiplier;
        fullScale = transform.localScale;
        MeasureSnowman();
        SetDissolve(0f);
    }

    private IEnumerator Appear()
    {
        SnowFX.Spawn(basePoint, size);

        float elapsed = 0f;
        while (elapsed < spawnDuration)
        {
            // "Back out" easing: slight overshoot, then settle.
            float t = elapsed / spawnDuration - 1f;
            float k = 1f + t * t * (2.7f * t + 1.7f);
            transform.localScale = fullScale * Mathf.Max(0.01f, k);
            elapsed += Time.deltaTime;
            yield return null;
        }

        transform.localScale = fullScale;
        appearRoutine = null;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (broken) return;

        CarController car = other.GetComponentInParent<CarController>();
        if (car == null && !other.CompareTag("Car")) return;

        Rigidbody carBody = car != null ? car.GetComponent<Rigidbody>() : other.attachedRigidbody;
        if (carBody == null || carBody.linearVelocity.magnitude < minimumImpactSpeed) return;

        Vector3 center = basePoint + Vector3.up * size;
        Vector3 point = other is MeshCollider mesh && !mesh.convex || other is WheelCollider
            ? other.bounds.ClosestPoint(center)
            : other.ClosestPoint(center);

        // Point velocity includes rotation, so a drifting tail hits differently than the nose.
        Break(point, carBody.GetPointVelocity(point), other);
    }

    /// <summary>Can also be called directly by gameplay code.</summary>
    public void Break(Vector3 impactPoint, Vector3 impactVelocity)
    {
        Break(impactPoint, impactVelocity, null);
    }

    private void Break(Vector3 impactPoint, Vector3 impactVelocity, Collider carCollider)
    {
        if (broken) return;
        broken = true;
        if (carCollider != null)
        {
            CarController car = carCollider.GetComponentInParent<CarController>();
            if (car != null) DriftScoreManager.RegisterSnowmanHit(car);
        }

        if (appearRoutine != null) StopCoroutine(appearRoutine);
        transform.localScale = fullScale;

        if (impactSound != null && impactSoundVolume > 0f)
            AudioSource.PlayClipAtPoint(impactSound, impactPoint, impactSoundVolume);

        Collider[] carColliders = System.Array.Empty<Collider>();
        if (carCollider != null)
        {
            CarController car = carCollider.GetComponentInParent<CarController>();
            Transform carRoot = car != null ? car.transform : carCollider.transform.root;
            carColliders = carRoot.GetComponentsInChildren<Collider>();
        }

        SnowFX.Impact(impactPoint, impactVelocity, size);

        float speed = impactVelocity.magnitude;
        Vector3 flat = Vector3.ProjectOnPlane(impactVelocity, Vector3.up);
        Vector3 hitDirection = flat.sqrMagnitude > 0.001f ? flat.normalized : transform.forward;
        Vector3 side = Vector3.Cross(Vector3.up, hitDirection);

        foreach (Rigidbody piece in pieces)
        {
            if (piece == null) continue;

            piece.transform.SetParent(null, true);

            // Dynamic non-convex mesh colliders are unsupported. Make them convex at runtime.
            foreach (MeshCollider meshCollider in piece.GetComponentsInChildren<MeshCollider>())
                meshCollider.convex = true;

            piece.isKinematic = false;
            piece.useGravity = true;
            piece.detectCollisions = true;
            piece.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            piece.maxAngularVelocity = 30f;

            foreach (Collider pieceCollider in piece.GetComponentsInChildren<Collider>())
            foreach (Collider vehicleCollider in carColliders)
                if (vehicleCollider != null)
                    Physics.IgnoreCollision(pieceCollider, vehicleCollider, true);

            Vector3 offset = piece.worldCenterOfMass - impactPoint;
            // 1 = hit right into this piece, 0 = far from the hit.
            float closeness = 1f - Mathf.Clamp01(offset.magnitude / (size * 2f));

            Vector3 away = Vector3.ProjectOnPlane(offset, Vector3.up);
            away = away.sqrMagnitude > 0.001f
                ? away.normalized
                : side * (Random.value < 0.5f ? -1f : 1f);

            Vector3 velocity = hitDirection * (speed * speedTransfer * Mathf.Lerp(0.45f, 1.1f, closeness))
                               + away * (speed * scatter * Random.Range(0.4f, 1.4f));

            Quaternion deviation = Quaternion.AngleAxis(Random.Range(-randomAngle, randomAngle), Vector3.up);
            velocity = deviation * velocity;

            // Higher pieces get thrown up more.
            float height = Mathf.Clamp01((piece.worldCenterOfMass.y - basePoint.y) / (size * 2f));
            velocity += Vector3.up * (speed * lift * (0.35f + height) * Random.Range(0.6f, 1.4f));

            piece.linearVelocity = Vector3.ClampMagnitude(velocity, maxPieceSpeed);
            piece.angularVelocity = (side * (height - 0.35f) + Random.insideUnitSphere) * (speed * spin);
        }

        StartCoroutine(CrumbleAndCleanup());
    }

    private IEnumerator CrumbleAndCleanup()
    {
        yield return new WaitForSeconds(crumbleDelay);

        var startScales = new Vector3[pieces.Length];
        for (int i = 0; i < pieces.Length; i++)
        {
            Rigidbody piece = pieces[i];
            if (piece == null) continue;
            startScales[i] = piece.transform.localScale;
            SnowFX.Vanish(piece.worldCenterOfMass, size);
            piece.isKinematic = true;
            piece.detectCollisions = false;
        }

        float elapsed = 0f;
        while (elapsed < crumbleDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / crumbleDuration);
            SetDissolve(t);
            for (int i = 0; i < pieces.Length; i++)
                if (pieces[i] != null)
                    pieces[i].transform.localScale = startScales[i] * (1f - 0.5f * t);
            yield return null;
        }

        // Pieces were detached from the root, so they must be destroyed separately.
        foreach (Rigidbody piece in pieces)
            if (piece != null)
                Destroy(piece.gameObject);

        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        foreach (Material material in createdMaterials)
            Destroy(material);
    }

    private void MeasureSnowman()
    {
        basePoint = transform.position;
        if (snowRenderers.Length == 0) return;

        Bounds bounds = snowRenderers[0].bounds;
        foreach (Renderer snowRenderer in snowRenderers)
            bounds.Encapsulate(snowRenderer.bounds);

        basePoint = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        // Effects are tuned for a 2 m snowman and scale with its height.
        size = Mathf.Max(0.1f, bounds.size.y * 0.5f);
    }

    private void ApplyRandomLook()
    {
        if (shapeVariation > 0f)
        {
            Vector3 baseScale = transform.localScale;
            float width = Random.Range(1f - shapeVariation, 1f + shapeVariation);
            float depth = Random.Range(1f - shapeVariation, 1f + shapeVariation);
            float height = Random.Range(1f - shapeVariation * 0.5f, 1f + shapeVariation);
            transform.localScale = Vector3.Scale(baseScale, new Vector3(width, height, depth));
        }

        if (head != null)
            head.localRotation = Quaternion.Euler(
                Random.Range(-5f, 5f),
                Random.Range(-headTurn, headTurn),
                Random.Range(-5f, 5f));

        if (hat != null)
        {
            hat.localRotation = Quaternion.Euler(
                Random.Range(-hatTilt, hatTilt),
                Random.Range(0f, 360f),
                Random.Range(-hatTilt, hatTilt));
            hat.localPosition += new Vector3(
                Random.Range(-0.06f, 0.06f),
                Random.Range(-0.02f, 0.05f),
                Random.Range(-0.06f, 0.06f));
        }

        if (leftHand != null)
            leftHand.localRotation = Quaternion.Euler(
                Random.Range(-handAngle * 0.5f, handAngle * 0.5f),
                Random.Range(-handAngle, handAngle),
                Random.Range(-handAngle, handAngle));

        if (rightHand != null)
            rightHand.localRotation = Quaternion.Euler(
                Random.Range(-handAngle * 0.5f, handAngle * 0.5f),
                Random.Range(-handAngle, handAngle),
                Random.Range(-handAngle, handAngle));

        // Subtle warm/cool snow tint and brightness variation so even the same outfit looks unique.
        float temperature = Random.Range(-1f, 1f);
        Color cool = new Color(0.88f, 0.94f, 1f, 1f);
        Color warm = new Color(1f, 0.96f, 0.90f, 1f);
        Color tint = temperature < 0f
            ? Color.Lerp(Color.white, cool, -temperature)
            : Color.Lerp(Color.white, warm, temperature);
        float brightness = Random.Range(0.90f, 1f);
        lookTint = new Color(tint.r * brightness, tint.g * brightness, tint.b * brightness, 1f);

        if (outfitVariants != null && outfitVariants.Length > 0)
            outfitTexture = outfitVariants[Random.Range(0, outfitVariants.Length)];
    }

    private void PrepareDissolveMaterials()
    {
        Shader dissolveShader = Shader.Find("WinterDrift/Snow Dissolve");
        if (dissolveShader == null) return;

        foreach (Renderer snowRenderer in snowRenderers)
        {
            if (snowRenderer == null) continue;
            Material[] sourceMaterials = snowRenderer.sharedMaterials;
            Material[] dissolveMaterials = new Material[sourceMaterials.Length];
            for (int i = 0; i < sourceMaterials.Length; i++)
            {
                Material source = sourceMaterials[i];
                Material material = new Material(dissolveShader);
                if (source != null)
                {
                    Texture baseMap = outfitTexture != null ? outfitTexture
                        : source.HasProperty(BaseMapId) ? source.GetTexture(BaseMapId)
                        : source.HasProperty(MainTexId) ? source.GetTexture(MainTexId) : null;
                    if (baseMap != null) material.SetTexture(BaseMapId, baseMap);

                    Color baseColor = Color.white;
                    if (source.HasProperty(BaseColorId)) baseColor = source.GetColor(BaseColorId);
                    else if (source.HasProperty(ColorId)) baseColor = source.GetColor(ColorId);
                    material.SetColor(BaseColorId, baseColor * lookTint);
                }
                else
                {
                    if (outfitTexture != null) material.SetTexture(BaseMapId, outfitTexture);
                    material.SetColor(BaseColorId, lookTint);
                }
                dissolveMaterials[i] = material;
                createdMaterials.Add(material);
            }
            snowRenderer.sharedMaterials = dissolveMaterials;
        }
    }

    private void SetDissolve(float amount)
    {
        foreach (Renderer snowRenderer in snowRenderers)
        {
            if (snowRenderer == null) continue;
            snowRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetFloat(DissolveId, amount);
            snowRenderer.SetPropertyBlock(propertyBlock);
        }
    }
}
