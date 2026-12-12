using UnityEngine;

/// <summary>
/// Stylized snow effects built entirely from code. All snowmen share two particle systems.
/// Requires SnowChunk.shader and SnowPuff.shader in a Resources folder (URP).
/// </summary>
public static class SnowFX
{
    private static ParticleSystem chunks;
    private static ParticleSystem puffs;

    private static readonly Color White = new Color(0.97f, 0.99f, 1f);
    private static readonly Color Blue = new Color(0.72f, 0.86f, 1f);

    /// <summary>Snow swirls up from the ground while the snowman pops in.</summary>
    public static void Spawn(Vector3 basePosition, float size)
    {
        Ensure();

        for (int i = 0; i < 16; i++)
        {
            float angle = i / 16f * Mathf.PI * 2f;
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 tangent = Vector3.Cross(Vector3.up, dir);
            Vector3 velocity = (tangent * 2f + dir * 0.4f + Vector3.up * Random.Range(1.5f, 4f)) * size;
            EmitChunk(basePosition + dir * (0.7f * size), velocity,
                Random.Range(0.1f, 0.22f) * size, Random.Range(0.45f, 0.75f));
        }

        for (int i = 0; i < 8; i++)
        {
            float angle = i / 8f * Mathf.PI * 2f;
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            EmitPuff(basePosition + dir * (0.4f * size), (dir * 1.8f + Vector3.up * 0.6f) * size,
                Random.Range(0.6f, 0.9f) * size, Random.Range(0.4f, 0.6f));
        }
    }

    /// <summary>Burst on hit. Stronger and more directed the faster the car goes.</summary>
    public static void Impact(Vector3 point, Vector3 velocity, float size)
    {
        Ensure();

        float strength = Mathf.InverseLerp(2f, 20f, velocity.magnitude);
        int chunkCount = Mathf.RoundToInt(Mathf.Lerp(16, 40, strength));

        for (int i = 0; i < chunkCount; i++)
        {
            Vector3 v = velocity * Random.Range(0.2f, 0.8f)
                        + Random.insideUnitSphere * Mathf.Lerp(2f, 6f, strength)
                        + Vector3.up * Random.Range(1f, 4f);
            EmitChunk(point + Random.insideUnitSphere * (0.35f * size), v,
                Random.Range(0.1f, 0.32f) * size, Random.Range(0.5f, 1f));
        }

        for (int i = 0; i < 10; i++)
        {
            Vector3 v = velocity * Random.Range(0.1f, 0.35f) + Random.insideUnitSphere * 2.5f;
            EmitPuff(point + Random.insideUnitSphere * (0.4f * size), v,
                Random.Range(0.8f, 1.5f) * size, Random.Range(0.4f, 0.75f));
        }
    }

    /// <summary>Small soft "poof" where a piece disappears.</summary>
    public static void Vanish(Vector3 center, float size)
    {
        Ensure();

        for (int i = 0; i < 6; i++)
        {
            Vector3 offset = Random.insideUnitSphere * (0.25f * size);
            EmitPuff(center + offset, offset * 2f + Vector3.up * Random.Range(0.4f, 1.2f),
                Random.Range(0.55f, 1f) * size, Random.Range(0.5f, 0.8f));
        }

        for (int i = 0; i < 8; i++)
        {
            Vector3 v = Random.onUnitSphere * 1.8f + Vector3.up * 2f;
            EmitChunk(center, v, Random.Range(0.08f, 0.16f) * size, Random.Range(0.35f, 0.65f));
        }
    }

    private static void EmitChunk(Vector3 position, Vector3 velocity, float particleSize, float lifetime)
    {
        if (GameController.ParticleOptimizationEnabled) particleSize *= 0.65f;
        var p = new ParticleSystem.EmitParams
        {
            position = position,
            velocity = velocity,
            startSize = particleSize,
            startLifetime = lifetime,
            startColor = Color.Lerp(White, Blue, Random.value),
            rotation3D = Random.insideUnitSphere * 180f,
            angularVelocity3D = Random.insideUnitSphere * 400f
        };
        chunks.Emit(p, 1);
    }

    private static void EmitPuff(Vector3 position, Vector3 velocity, float particleSize, float lifetime)
    {
        if (GameController.ParticleOptimizationEnabled) particleSize *= 0.65f;
        var p = new ParticleSystem.EmitParams
        {
            position = position,
            velocity = velocity,
            startSize = particleSize,
            startLifetime = lifetime,
            startColor = Color.Lerp(White, Blue, Random.value * 0.6f),
            rotation = Random.Range(0f, 360f)
        };
        puffs.Emit(p, 1);
    }

    private static void Ensure()
    {
        // Unity's null check also covers systems destroyed by a scene reload.
        if (chunks == null) chunks = CreateChunks();
        if (puffs == null) puffs = CreatePuffs();
    }

    private static ParticleSystem CreateChunks()
    {
        ParticleSystem ps = CreateSystem("SnowFX Chunks", "SnowChunk", 400);

        var main = ps.main;
        main.gravityModifier = 1.5f;
        main.startRotation3D = true;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 1f), new Keyframe(0.6f, 0.9f), new Keyframe(1f, 0f)));

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = CreateChunkMesh();
        renderer.alignment = ParticleSystemRenderSpace.World;
        renderer.enableGPUInstancing = false;

        ps.Play();
        return ps;
    }

    private static ParticleSystem CreatePuffs()
    {
        ParticleSystem ps = CreateSystem("SnowFX Puffs", "SnowPuff", 150);

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.4f), new Keyframe(0.35f, 1f), new Keyframe(1f, 1.15f)));

        var color = ps.colorOverLifetime;
        color.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.8f, 0.4f), new GradientAlphaKey(0f, 1f) });
        color.color = gradient;

        var limit = ps.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.limit = 100f;
        limit.drag = 3f;
        limit.multiplyDragByParticleSize = false;
        limit.multiplyDragByParticleVelocity = false;

        ps.Play();
        return ps;
    }

    private static ParticleSystem CreateSystem(string name, string shaderName, int maxParticles)
    {
        var go = new GameObject(name);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.startSpeed = 0f;
        main.maxParticles = maxParticles;
        if (GameController.ParticleOptimizationEnabled)
            main.maxParticles = Mathf.Max(1, Mathf.RoundToInt(maxParticles * 0.25f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

        var emission = ps.emission;
        emission.enabled = false;
        var shape = ps.shape;
        shape.enabled = false;

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        Shader shader = Resources.Load<Shader>(shaderName);
        if (shader == null) Debug.LogError($"SnowFX: put {shaderName}.shader into Assets/Resources");
        else renderer.sharedMaterial = new Material(shader);
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        return ps;
    }

    /// <summary>Flat-shaded icosahedron: 20 triangles.</summary>
    private static Mesh CreateChunkMesh()
    {
        float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
        Vector3[] points =
        {
            new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
            new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
            new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
        };
        int[] faces =
        {
            0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
            3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
        };

        var vertices = new Vector3[faces.Length];
        var normals = new Vector3[faces.Length];
        var triangles = new int[faces.Length];

        for (int i = 0; i < faces.Length; i += 3)
        {
            Vector3 a = points[faces[i]].normalized * 0.5f;
            Vector3 b = points[faces[i + 1]].normalized * 0.5f;
            Vector3 c = points[faces[i + 2]].normalized * 0.5f;
            Vector3 normal = (a + b + c).normalized;
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0f) (b, c) = (c, b);

            vertices[i] = a;
            vertices[i + 1] = b;
            vertices[i + 2] = c;
            for (int k = i; k < i + 3; k++)
            {
                normals[k] = normal;
                triangles[k] = k;
            }
        }

        return new Mesh { name = "SnowChunk", vertices = vertices, normals = normals, triangles = triangles };
    }
}
