Shader "WinterDrift/UI/FrostedGlassPanel"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Top Color", Color) = (0.05, 0.13, 0.24, 0.94)
        _Color2 ("Bottom Color", Color) = (0.02, 0.06, 0.13, 0.96)
        _Accent ("Accent Color", Color) = (0.52, 0.9, 1.0, 1.0)
        _Accent2 ("Accent Color 2", Color) = (0.32, 0.6, 1.0, 1.0)

        _CornerRadius ("Corner Radius (px)", Float) = 48
        _RectSize ("Rect Size (px)", Vector) = (1120, 760, 0, 0)
        _BorderWidth ("Border Width (px)", Float) = 2.5
        _BorderSoftness ("Border Softness (px)", Float) = 1.2
        _BorderGlow ("Border Glow", Range(0, 3)) = 1.0

        _FrostAmount ("Frost Pattern", Range(0, 1)) = 0.45
        _FrostScale ("Frost Scale", Float) = 4.5
        _FrostSpeed ("Frost Drift Speed", Float) = 0.06

        _SnowAmount ("Snow / Sparkles", Range(0, 1)) = 0.5
        _SnowScale ("Snow Scale", Float) = 13
        _SnowSpeed ("Snow Fall Speed", Float) = 0.16

        _Shimmer ("Shimmer Strength", Range(0, 1)) = 0.25
        _ShimmerSpeed ("Shimmer Speed", Float) = 0.14
        _InnerGlow ("Inner Glow", Range(0, 1)) = 0.45
        _Vignette ("Vignette", Range(0, 1)) = 0.4
        _Grain ("Grain", Range(0, 0.2)) = 0.025

        _AnimTime ("Animation Time Override", Float) = 0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "FrostedGlow"

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed4 _Color2;
            fixed4 _Accent;
            fixed4 _Accent2;
            float _CornerRadius;
            float4 _RectSize;
            float _BorderWidth;
            float _BorderSoftness;
            float _BorderGlow;
            float _FrostAmount;
            float _FrostScale;
            float _FrostSpeed;
            float _SnowAmount;
            float _SnowScale;
            float _SnowSpeed;
            float _Shimmer;
            float _ShimmerSpeed;
            float _InnerGlow;
            float _Vignette;
            float _Grain;
            float _AnimTime;
            float4 _ClipRect;

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float valueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float fbm(float2 p)
            {
                float sum = 0.0;
                float amp = 0.5;
                for (int k = 0; k < 4; k++)
                {
                    sum += amp * valueNoise(p);
                    p = p * 2.03 + float2(17.1, 9.2);
                    amp *= 0.5;
                }
                return sum;
            }

            float sdRoundedBox(float2 p, float2 halfSize, float radius)
            {
                float2 q = abs(p) - (halfSize - radius);
                return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - radius;
            }

            float snowLayer(float2 uv, float scale, float speed, float threshold, float size, float time, float seed)
            {
                float2 sp = uv * scale + float2(time * speed * 0.18 + seed, -time * speed + seed);
                float2 id = floor(sp);
                float2 f = frac(sp) - 0.5;
                float rnd = hash21(id + seed * 13.1);
                float2 offset = (float2(hash21(id + 3.7), hash21(id + 9.1)) - 0.5) * 0.62;
                float dist = length(f - offset);
                float circle = 1.0 - smoothstep(size * 0.35, size, dist);
                float twinkle = 0.55 + 0.45 * sin(time * 1.7 + rnd * 6.2831);
                float present = smoothstep(1.0 - threshold, 1.0 - threshold + 0.08, rnd);
                return circle * present * twinkle;
            }

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 rect = max(_RectSize.xy, float2(1.0, 1.0));
                float2 halfRect = rect * 0.5;
                float2 p = (i.uv - 0.5) * rect;

                float radius = min(_CornerRadius, min(halfRect.x, halfRect.y));
                float sd = sdRoundedBox(p, halfRect, radius);
                float aa = max(fwidth(sd), 0.75);
                float shape = smoothstep(aa, -aa, sd);

                float time = _AnimTime > 0.0001 ? _AnimTime : _Time.y;
                float aspect = rect.x / rect.y;
                float2 auv = float2(i.uv.x * aspect, i.uv.y);

                // Vertical base gradient.
                float grad = smoothstep(0.0, 1.0, i.uv.y);
                float3 col = lerp(_Color2.rgb, _Color.rgb, grad);
                float alpha = lerp(_Color2.a, _Color.a, grad);

                // Large soft aurora / frost clouds.
                float cloud = fbm(auv * _FrostScale + float2(time * _FrostSpeed, -time * _FrostSpeed * 0.55));
                float cloud2 = fbm(auv * _FrostScale * 1.9 - float2(time * _FrostSpeed * 0.7, time * _FrostSpeed * 0.3) + 7.3);
                float aurora = smoothstep(0.42, 0.88, cloud * 0.72 + cloud2 * 0.42);
                float3 frostTint = lerp(_Accent2.rgb, _Accent.rgb, saturate(i.uv.y * 0.55 + i.uv.x * 0.45));
                col = lerp(col, col + frostTint * 0.32, aurora * _FrostAmount);

                // Soft light concentrated in the top-left corner.
                float topLeft = saturate(1.0 - (i.uv.x * 0.55 + (1.0 - i.uv.y) * 0.68));
                col += frostTint * pow(topLeft, 2.2) * _InnerGlow * 0.36;

                // Diagonal shimmer sweep.
                float sweepPos = frac(time * _ShimmerSpeed + 0.15) * 1.7 - 0.35;
                float sweepCoord = i.uv.x * 0.58 + (1.0 - i.uv.y) * 0.42;
                float sweep = exp(-pow((sweepCoord - sweepPos) * 5.2, 2.0));
                col += _Accent.rgb * sweep * _Shimmer * 0.42;

                // Two layers of softly falling snow / glints.
                float flakesFar = snowLayer(auv, _SnowScale, _SnowSpeed, _SnowAmount * 0.55, 0.075, time, 1.0);
                float flakesNear = snowLayer(auv + 3.1, _SnowScale * 0.56, _SnowSpeed * 0.72, _SnowAmount * 0.34, 0.12, time, 5.7);
                float flakes = flakesFar * 0.75 + flakesNear * 0.95;
                col += lerp(_Accent.rgb, float3(1.0, 1.0, 1.0), 0.55) * flakes * 1.15;

                // Subtle outer-edge halo inside the shape.
                float edgeDist = max(-sd, 0.0);
                float halo = exp(-edgeDist / 26.0);
                col += frostTint * _Accent.rgb * halo * _BorderGlow * 0.22;

                // Vignette.
                float2 vuv = (i.uv - 0.5) * float2(1.05, 1.15);
                float vignette = smoothstep(0.3, 1.05, length(vuv));
                col *= 1.0 - vignette * _Vignette * 0.5;

                // Fine grain to break up banding.
                col += (hash21(floor(i.uv * rect * 0.65)) - 0.5) * _Grain;

                // Gradient border.
                float border = smoothstep(aa, -aa, sd) *
                               smoothstep(-_BorderWidth - aa, -_BorderWidth + aa, sd);
                float borderGrad = saturate(i.uv.y * 0.55 + (1.0 - i.uv.x) * 0.35 + 0.18 * sin(time * 0.45 + i.uv.x * 3.2 + i.uv.y * 1.5));
                float3 borderCol = lerp(_Accent2.rgb, _Accent.rgb, borderGrad) * 1.12;
                col = lerp(col, borderCol, border);

                col *= i.color.rgb;
                alpha *= shape * i.color.a;

                #ifdef UNITY_UI_CLIP_RECT
                alpha *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(alpha - 0.001);
                #endif

                return fixed4(col, saturate(alpha));
            }
            ENDCG
        }
    }
    FallBack "UI/Default"
}
