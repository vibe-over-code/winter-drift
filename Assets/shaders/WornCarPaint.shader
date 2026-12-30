Shader "WinterDrift/WornCarPaint"
{
    Properties
    {
        [Header(Paint)]
        _BaseColor ("Paint Color", Color) = (0.55, 0.04, 0.03, 1)
        _PaintMetallic ("Paint Metallic", Range(0,1)) = 0.55
        _PaintSmoothness ("Paint Smoothness", Range(0,1)) = 0.8

        [Header(Scratches and Chips)]
        _MetalColor ("Bare Metal Color", Color) = (0.56, 0.57, 0.58, 1)
        _ScratchAmount ("Scratches", Range(0,1)) = 0.2
        _ScratchScale ("Scratch Scale", Float) = 14
        _ChipAmount ("Paint Chips", Range(0,1)) = 0.1
        _ChipScale ("Chip Scale", Float) = 5

        [Header(Rust)]
        _RustColor ("Rust Color", Color) = (0.32, 0.13, 0.04, 1)
        _RustAmount ("Rust", Range(0,1)) = 0.08

        [Header(Dirt)]
        _DirtColor ("Dirt Color", Color) = (0.16, 0.12, 0.08, 1)
        _DirtAmount ("Dirt", Range(0,1)) = 0.2
        _DirtHeight ("Dirt Height (m from pivot)", Float) = 0.3

        [Header(Dents)]
        _DentStrength ("Dent Depth (m)", Range(0,0.05)) = 0.003
        _DentScale ("Dent Scale", Float) = 3
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _MetalColor, _RustColor, _DirtColor;
                half _PaintMetallic, _PaintSmoothness;
                half _ScratchAmount, _ChipAmount, _RustAmount, _DirtAmount;
                float _ScratchScale, _ChipScale, _DirtHeight, _DentStrength, _DentScale;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 localPos   : TEXCOORD2; // meters, sticks to the car
                half   fogFactor  : TEXCOORD3;
            };

            float Hash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float Noise(float3 x)
            {
                float3 i = floor(x);
                float3 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(lerp(Hash(i),                 Hash(i + float3(1,0,0)), f.x),
                         lerp(Hash(i + float3(0,1,0)), Hash(i + float3(1,1,0)), f.x), f.y),
                    lerp(lerp(Hash(i + float3(0,0,1)), Hash(i + float3(1,0,1)), f.x),
                         lerp(Hash(i + float3(0,1,1)), Hash(i + float3(1,1,1)), f.x), f.y),
                    f.z);
            }

            // Thin elongated lines: a narrow band of stretched noise
            float Scratch(float3 p, float amount)
            {
                float n = Noise(p);
                float width = 0.035 * amount;
                return 1.0 - smoothstep(width * 0.5, width + 0.0001, abs(n - 0.5));
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs pos = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = pos.positionCS;
                OUT.positionWS = pos.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);

                float3 scale = float3(
                    length(UNITY_MATRIX_M._m00_m10_m20),
                    length(UNITY_MATRIX_M._m01_m11_m21),
                    length(UNITY_MATRIX_M._m02_m12_m22));
                OUT.localPos = IN.positionOS.xyz * scale;

                OUT.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 p = IN.localPos;
                float3 N = normalize(IN.normalWS);

                float grain = Noise(p * 40.0);
                float blotch = Noise(p * 2.3 + 7.1);

                // Chips: ragged spots where paint is gone
                float chipNoise = Noise(p * _ChipScale) * 0.75 + Noise(p * _ChipScale * 4.0) * 0.25;
                float chipEdge = 1.0 - _ChipAmount * 0.45;
                float chip = smoothstep(chipEdge, chipEdge + 0.015, chipNoise);
                float primer = smoothstep(chipEdge - 0.035, chipEdge, chipNoise) * (1.0 - chip);

                // Scratches in two directions, only in patches
                float3 q = p * _ScratchScale;
                float s1 = Scratch(q * float3(1.0, 2.5, 0.12), _ScratchAmount);
                float3 r = float3(q.x, q.y * 0.8 + q.z * 0.6, q.z * 0.8 - q.y * 0.6);
                float s2 = Scratch(r * float3(1.7, 3.0, 0.2) + 31.4, _ScratchAmount);
                float scratch = max(s1, s2 * 0.6) * smoothstep(0.35, 0.65, blotch);

                float bare = saturate(chip + scratch);

                // Rust grows in and around chips
                float rustNoise = Noise(p * 6.0 + 13.7) * 0.7 + grain * 0.3;
                float rust = smoothstep(1.0 - _RustAmount, 1.15 - _RustAmount, rustNoise)
                             * saturate(chip + primer + scratch * 0.3);

                // Dirt: stronger near the bottom of the car
                float low = saturate((_DirtHeight - p.y) / max(abs(_DirtHeight), 0.1) + (blotch - 0.5));
                float dirtNoise = Noise(p * 11.0) * 0.6 + grain * 0.4;
                float dirt = saturate(low * 1.6 * smoothstep(0.25, 0.75, dirtNoise) + (dirtNoise - 0.6)) * _DirtAmount;

                // Layering
                half3 albedo = _BaseColor.rgb * lerp(0.93, 1.03, blotch); // slightly faded paint
                half metallic = _PaintMetallic;
                half smoothness = _PaintSmoothness * lerp(0.9, 1.0, blotch);

                albedo = lerp(albedo, half3(0.35, 0.34, 0.32), primer);
                metallic = lerp(metallic, 0.0, primer);
                smoothness = lerp(smoothness, 0.25, primer);

                albedo = lerp(albedo, _MetalColor.rgb * lerp(0.8, 1.1, grain), bare);
                metallic = lerp(metallic, 0.95, bare);
                smoothness = lerp(smoothness, 0.55, bare);

                albedo = lerp(albedo, _RustColor.rgb * lerp(0.55, 1.35, grain), rust);
                metallic = lerp(metallic, 0.1, rust);
                smoothness = lerp(smoothness, 0.12, rust);

                albedo = lerp(albedo, _DirtColor.rgb, dirt);
                metallic = lerp(metallic, 0.0, dirt);
                smoothness = lerp(smoothness, 0.08, dirt);

                // Relief: dents, chip edges, rust bumps
                float height = (Noise(p * _DentScale + 3.3) - 0.5) * 2.0 * _DentStrength
                             - chip * 0.0015
                             - scratch * 0.0004
                             + rust * grain * 0.003;

                float3 dpdx = ddx(IN.positionWS);
                float3 dpdy = ddy(IN.positionWS);
                float3 r1 = cross(dpdy, N);
                float3 r2 = cross(N, dpdx);
                float det = dot(dpdx, r1);
                float3 grad = sign(det) * (ddx(height) * r1 + ddy(height) * r2);
                N = normalize(abs(det) * N - grad);

                InputData input = (InputData)0;
                input.positionWS = IN.positionWS;
                input.positionCS = IN.positionCS;
                input.normalWS = N;
                input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                input.shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                input.fogCoord = IN.fogFactor;
                input.bakedGI = SampleSH(N);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.positionCS);
                input.shadowMask = half4(1,1,1,1);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.metallic = metallic;
                surface.smoothness = smoothness;
                surface.occlusion = 1;
                surface.alpha = 1;

                half4 color = UniversalFragmentPBR(input, surface);
                color.rgb = MixFog(color.rgb, IN.fogFactor);
                return color;
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }

    FallBack "Universal Render Pipeline/Lit"
}
