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

        HLSLINCLUDE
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

        float HashSnow(float3 p)
        {
            p = frac(p * 0.1031);
            p += dot(p, p.yzx + 33.33);
            return frac((p.x + p.y) * p.z);
        }

        void ClipSnow(float3 positionOS)
        {
            float noise = HashSnow(floor(positionOS * _NoiseScale));
            clip(noise - (_DissolveAmount * 1.15 - 0.075));
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                half3 normalWS : TEXCOORD3;
                float4 shadowCoord : TEXCOORD4;
                half fogFactor : TEXCOORD5;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionHCS = pos.positionCS;
                output.positionWS = pos.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.positionOS = input.positionOS.xyz;
                output.shadowCoord = TransformWorldToShadowCoord(pos.positionWS);
                output.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                ClipSnow(input.positionOS);
                half3 normal = NormalizeNormalPerPixel(input.normalWS);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                Light light = GetMainLight(input.shadowCoord);
                half ndotl = saturate(dot(normal, light.direction));
                half3 ambient = SampleSH(normal);
                half3 color = tex.rgb * (ambient + light.color * ndotl * light.shadowAttenuation);

                #if defined(_ADDITIONAL_LIGHTS) || USE_FORWARD_PLUS
                    InputData inputData = (InputData)0;
                    inputData.positionWS = input.positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionHCS);
                    uint additionalLightsCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(additionalLightsCount)
                        Light additionalLight = GetAdditionalLight(lightIndex, input.positionWS);
                        half additionalNdotL = saturate(dot(normal, additionalLight.direction));
                        color += tex.rgb * additionalLight.color * additionalNdotL
                               * additionalLight.distanceAttenuation * additionalLight.shadowAttenuation;
                    LIGHT_LOOP_END
                #endif

                float noise = HashSnow(floor(input.positionOS * _NoiseScale));
                float threshold = _DissolveAmount * 1.15 - 0.075;
                float edge = 1.0 - smoothstep(0.0, _EdgeWidth, noise - threshold);
                color = lerp(color, _EdgeColor.rgb, edge * step(0.001, _DissolveAmount));
                color = MixFog(color, input.fogFactor);
                return half4(color, tex.a);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            // Explicit declarations required by newer URP versions for
            // custom punctual-light shadow caster passes.
            float3 _LightDirection;
            float3 _LightPosition;

            struct ShadowAttributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct ShadowVaryings { float4 positionHCS : SV_POSITION; float3 positionOS : TEXCOORD0; };

            ShadowVaryings ShadowVert(ShadowAttributes input)
            {
                ShadowVaryings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif
                positionWS = ApplyShadowBias(positionWS, normalWS, lightDirectionWS);
                output.positionHCS = TransformWorldToHClip(positionWS);
                #if UNITY_REVERSED_Z
                    output.positionHCS.z = min(output.positionHCS.z, output.positionHCS.w * UNITY_NEAR_CLIP_VALUE);
                #else
                    output.positionHCS.z = max(output.positionHCS.z, output.positionHCS.w * UNITY_NEAR_CLIP_VALUE);
                #endif
                output.positionOS = input.positionOS.xyz;
                return output;
            }

            half4 ShadowFrag(ShadowVaryings input) : SV_Target
            {
                ClipSnow(input.positionOS);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            struct DepthAttributes { float4 positionOS : POSITION; };
            struct DepthVaryings { float4 positionHCS : SV_POSITION; float3 positionOS : TEXCOORD0; };
            DepthVaryings DepthVert(DepthAttributes input)
            {
                DepthVaryings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.positionOS = input.positionOS.xyz;
                return output;
            }
            half4 DepthFrag(DepthVaryings input) : SV_Target
            {
                ClipSnow(input.positionOS);
                return 0;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
