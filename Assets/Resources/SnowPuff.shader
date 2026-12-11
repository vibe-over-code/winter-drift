Shader "WinterDrift/Snow Puff"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = input.uv * 2.0 - 1.0;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 p = input.uv;
                float angle = atan2(p.y, p.x);
                // Lumpy cartoon cloud outline.
                float edge = 0.82 + 0.1 * sin(angle * 5.0) + 0.05 * sin(angle * 3.0 + 1.7);
                float dist = length(p);
                half alpha = 1.0 - smoothstep(edge - 0.15, edge, dist);

                // Fake sphere shading gives the puff volume.
                half shade = saturate(1.0 - length(p - float2(-0.25, 0.3)) * 0.65);
                half3 rgb = input.color.rgb * lerp(half3(0.74, 0.83, 0.96), half3(1.05, 1.05, 1.05), shade);
                return half4(rgb, alpha * input.color.a);
            }
            ENDHLSL
        }
    }
}
