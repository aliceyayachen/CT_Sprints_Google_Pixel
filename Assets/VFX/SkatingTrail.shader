
Shader "Custom/SkatingTrail"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _Intensity ("Intensity", Range(0,5)) = 1.5
        _Softness ("Edge Softness", Range(0.1,5)) = 1.5
        _Core ("Core Brightness", Range(0,1)) = 0.5
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
        }

        Blend SrcAlpha One
        ZWrite Off
        Cull Off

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
            float _Core;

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
                float center = saturate(
                    1.0 - abs(i.uv.y * 2.0 - 1.0)
                );

                float glow = pow(center, _Softness);
                float core = pow(center, 8.0) * _Core;

                float3 color = lerp(
                    i.color.rgb * _Color.rgb,
                    float3(1,1,1),
                    core
                );

                return float4(
                    color * _Intensity,
                    glow * i.color.a * _Color.a
                );
            }

            ENDCG
        }
    }
}
