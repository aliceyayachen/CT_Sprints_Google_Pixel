
Shader "Custom/SilkTrail"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _Intensity ("Intensity", Range(0,5)) = 1.5
        _EdgeSharpness ("Edge Sharpness", Range(1,40)) = 12
        _BodyOpacity ("Body Opacity", Range(0,1)) = 0.2
        _TwistFrequency ("Twist Frequency", Range(0,30)) = 12
        _FlowSpeed ("Flow Speed", Range(0,5)) = 0.8
        _Highlight ("Highlight Strength", Range(0,2)) = 0.8
        _EdgeFade ("Edge Fade", Range(0.01, 0.5)) = 0.15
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
            float _EdgeSharpness;
            float _BodyOpacity;
            float _TwistFrequency;
            float _FlowSpeed;
            float _Highlight;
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
                float u = i.uv.x;
                float v = saturate(i.uv.y);

                float phase =
                    u * _TwistFrequency
                    - _Time.y * _FlowSpeed;

                float wave = sin(phase) * 0.5 + 0.5;

                // Two luminous ribbon edges
                float edgeA = pow(1.0 - v, _EdgeSharpness);
                float edgeB = pow(v, _EdgeSharpness);

                // Alternate which edge is illuminated
                float edges =
                    edgeA * lerp(0.15, 1.0, wave) +
                    edgeB * lerp(1.0, 0.15, wave);

                // Translucent silk surface
                float body = sin(v * UNITY_PI);
                body *= _BodyOpacity;
                body *= lerp(0.3, 1.0, wave);

                // Moving highlight across the ribbon
                float highlightPosition =
                    0.5 + sin(phase) * 0.35;

                float highlight = exp(
                    -pow((v - highlightPosition) * 8.0, 2.0)
                ) * _Highlight;

                float3 baseColor =
                    i.color.rgb * _Color.rgb;

                float3 finalColor = lerp(
                    baseColor,
                    float3(1,1,1),
                    saturate(edges * 0.65 + highlight * 0.2)
                );

                float alpha = saturate(
                    edges + body + highlight * 0.25
                );

                // Fade both sides of the ribbon
                float edgeMask =
                    smoothstep(0.0, _EdgeFade, v) *
                    smoothstep(0.0, _EdgeFade, 1.0 - v);

                alpha *= edgeMask * i.color.a * _Color.a;

                return float4(
                    finalColor * _Intensity,
                    alpha
                );
            }
            ENDCG
        }
    }
}
