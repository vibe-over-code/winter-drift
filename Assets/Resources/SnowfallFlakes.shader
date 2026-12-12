Shader "WinterDrift/Snowfall Flakes"
{
    Properties
    {
        _Color("Color", Color) = (1, 1, 1, 0.9)
        _Box("Box Size", Vector) = (26, 14, 26, 0)
        _Speed("Fall Speed Min/Max", Vector) = (1.4, 2.6, 0, 0)
        _Size("Flake Size Min/Max", Vector) = (0.035, 0.1, 0, 0)
        _Wind("Wind X/Z", Vector) = (0.7, 0.2, 0, 0)
        _Sway("Sway Amount/Frequency", Vector) = (0.35, 1, 0, 0)
        _MinAngle("Min Angular Size", Float) = 0.002
        _Intensity("Intensity", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "Flakes"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _Box;
                float4 _Speed;
                float4 _Size;
                float4 _Wind;
                float4 _Sway;
                float _MinAngle;
                half _Intensity;
            CBUFFER_END

            struct Attributes
            {
                float3 seed : POSITION;   // random position inside the box, 0..1
                float2 corner : TEXCOORD0; // quad corner, -1..1
                float4 rnd : TEXCOORD1;   // x speed, y size, z phase, w visibility threshold
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 corner : TEXCOORD0;
                half alpha : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;

                // The renderer object is moved to the box center by Snowfall.cs.
                float3 center = GetObjectToWorldMatrix()._m03_m13_m23;
                float3 box = _Box.xyz;
                float t = _Time.y;

                float speed = lerp(_Speed.x, _Speed.y, input.rnd.x);
                float3 p = input.seed * box;
                p += float3(_Wind.x, -speed, _Wind.y) * t;

                float phase = input.rnd.z * 6.2831853;
                p.x += sin(t * _Sway.y * (0.6 + input.rnd.x) + phase) * _Sway.x;
                p.z += cos(t * _Sway.y * (0.5 + input.rnd.y) + phase * 1.7) * _Sway.x;

                // Flakes live in world space; the box only wraps around the camera.
                float3 local = frac((p - center) / box) * box - box * 0.5;
                float3 posWS = center + local;

                // Fade at the box edges to hide the wrap-around.
                float3 e = abs(local) / (box * 0.5);
                float edgeFade = saturate((1.0 - max(e.x, max(e.y, e.z))) * 5.0);

                float dist = length(posWS - _WorldSpaceCameraPos);
                float realSize = lerp(_Size.x, _Size.y, input.rnd.y * input.rnd.y);
                // Keep far flakes at least ~2 px so they do not shimmer.
                float size = max(realSize, dist * _MinAngle);
                float nearFade = saturate((dist - 0.5) / 1.5);
                float visible = saturate((_Intensity - input.rnd.w) * 8.0);

                float alpha = _Color.a * edgeFade * nearFade * visible * lerp(0.5, 1.0, saturate(realSize / size));
                // Collapse hidden flakes into degenerate quads.
                if (alpha < 0.004) size = 0;

                float3 right = UNITY_MATRIX_V[0].xyz;
                float3 up = UNITY_MATRIX_V[1].xyz;
                posWS += (right * input.corner.x + up * input.corner.y) * size;

                output.positionCS = TransformWorldToHClip(posWS);
                output.corner = input.corner;
                output.alpha = alpha;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half a = smoothstep(1.0, 0.35, length(input.corner)) * input.alpha;
                return half4(_Color.rgb, a);
            }
            ENDHLSL
        }
    }
}
