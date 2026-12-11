Shader "WinterDrift/Snow Dissolve"
{
    Properties
    {
        _BaseMap("Snow Texture", 2D) = "white" {}
        _BaseColor("Snow Color", Color) = (1,1,1,1)
        _DissolveAmount("Dissolve", Range(0,1)) = 0
        _EdgeColor("Dissolve Edge", Color) = (0.7,0.9,1,1)
        _EdgeWidth("Edge Width", Range(0.001,0.2)) = 0.045
        _NoiseScale("Noise Scale", Range(1,30)) = 8
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" }
        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _EdgeColor;
                float _DissolveAmount;
                float _EdgeWidth;
                float _NoiseScale;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionHCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionOS : TEXCOORD1; };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.positionOS = input.positionOS.xyz;
                return output;
            }

            float hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            half4 frag(Varyings input) : SV_Target
            {
                float noise = hash31(floor(input.positionOS * _NoiseScale));
                float threshold = _DissolveAmount * 1.15 - 0.075;
                clip(noise - threshold);

                half4 baseColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                float edge = 1.0 - smoothstep(0.0, _EdgeWidth, noise - threshold);
                baseColor.rgb = lerp(baseColor.rgb, _EdgeColor.rgb, edge * step(0.001, _DissolveAmount));
                return baseColor;
            }
            ENDHLSL
        }
    }
}
