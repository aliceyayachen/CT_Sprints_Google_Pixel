
Shader "Custom/SpriteGlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HDR] _Color ("Tint", Color) = (1,1,1,1)

        _Intensity ("Glow Intensity", Range(0,10)) = 2
        _Softness ("Glow Softness", Range(1,10)) = 3
        _CoreSize ("Core Size", Range(0.01,0.5)) = 0.09
        _CoreIntensity ("Core Intensity", Range(0,5)) = 1.5
        _Opacity ("Opacity", Range(0,1)) = 1

        _GlowRadius ("Glow Radius", Range(0.1,0.95)) = 0.8
        _EdgeFade ("Edge Fade", Range(0.01,0.5)) = 0.2
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "CanUseSpriteAtlas" = "False"
            "PreviewType" = "Plane"
        }

        Blend One One
        ZWrite Off
        Cull Off
        Lighting Off

        Pass
        {
            CGPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            float4 _Color;
            float _Intensity;
            float _Softness;
            float _CoreSize;
            float _CoreIntensity;
            float _Opacity;
            float _GlowRadius;
            float _EdgeFade;

            v2f vert(appdata v)
            {
                v2f o;

                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;

                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                // Centered sprite coordinates
                float2 uv = i.uv * 2.0 - 1.0;

                float dist = length(uv);

                // Keep glow inside sprite boundaries
                float radius = max(_GlowRadius, 0.001);
                float normalizedDist = dist / radius;

                // Soft radial glow
                float glow = pow(
                    saturate(1.0 - normalizedDist),
                    _Softness
                );

                // Bright center
                float d = dist / max(_CoreSize, 0.001);
                float core = exp(-d * d * 4.0);

                // Smooth boundary protection
                float edgeMask = 1.0 - smoothstep(
                    radius * (1.0 - _EdgeFade),
                    radius,
                    dist
                );

                float3 tint = i.color.rgb * _Color.rgb;

                float3 glowColor =
                    tint * glow * _Intensity;

                float3 coreColor =
                    lerp(tint, float3(1,1,1), 0.7)
                    * core * _CoreIntensity;

                float alpha =
                    i.color.a *
                    _Color.a *
                    _Opacity *
                    edgeMask;

                float3 finalColor =
                    (glowColor + coreColor) * alpha;

                return float4(finalColor, 0);
            }

            ENDCG
        }
    }
}

