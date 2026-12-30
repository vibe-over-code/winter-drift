Shader "WinterDrift/WornCarGlass"
{
    Properties
    {
        _BaseColor ("Glass Tint (A = opacity)", Color) = (0.08, 0.12, 0.15, 0.35)
        _Smoothness ("Smoothness", Range(0,1)) = 0.95
        _EdgeOpacity ("Edge Reflection (Fresnel)", Range(0,1)) = 0.4

        [Header(Wear)]
        _ScratchAmount ("Scratches", Range(0,1)) = 0.15
        _ScratchScale ("Scratch Scale", Float) = 12
        _DirtColor ("Dirt Color", Color) = (0.35, 0.3, 0.24, 1)
        _DirtAmount ("Dirt", Range(0,1)) = 0.2
        _DirtHeight ("Dirt Height (m from pivot)", Float) = 0.9
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            Blend One OneMinusSrcAlpha
            ZWrite Off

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

            #define _SURFACE_TYPE_TRANSPARENT 1
            #define _ALPHAPREMULTIPLY_ON 1

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _DirtColor;
                half _Smoothness, _EdgeOpacity, _ScratchAmount, _DirtAmount;
                float _ScratchScale, _DirtHeight;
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

                float3 q = p * _ScratchScale;
                float scratch = Scratch(q * float3(1.0, 2.5, 0.12), _ScratchAmount)
                                * smoothstep(0.4, 0.7, blotch);

                float low = saturate((_DirtHeight - p.y) / max(abs(_DirtHeight), 0.1) + (blotch - 0.5));
                float dirt = saturate(low * (Noise(p * 11.0) * 0.6 + grain * 0.6)) * _DirtAmount;

                float3 V = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                float fresnel = pow(1.0 - saturate(dot(N, V)), 4.0);

                half3 albedo = lerp(_BaseColor.rgb, half3(0.8, 0.85, 0.9), scratch * 0.6);
                albedo = lerp(albedo, _DirtColor.rgb, dirt);
                half alpha = saturate(_BaseColor.a + fresnel * _EdgeOpacity + scratch * 0.25 + dirt * 0.6);
                half smoothness = lerp(_Smoothness, 0.2, saturate(dirt + scratch));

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
                surface.metallic = 0;
                surface.smoothness = smoothness;
                surface.occlusion = 1;
                surface.alpha = alpha;

                half4 color = UniversalFragmentPBR(input, surface);
                // premultiplied alpha: fog color has to be scaled by alpha too
                color.rgb = MixFogColor(color.rgb, unity_FogColor.rgb * color.a, IN.fogFactor);
                return color;
            }
            ENDHLSL
        }
    }
}
