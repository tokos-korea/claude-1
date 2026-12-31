Shader "Dawn/Glow"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1,1,1,1)
        [Enum(Disc,1,Ring,2,Spark,3,Beam,4,Silhouette,5)] _Shape ("Shape", Float) = 1
        _Softness ("Softness", Range(0.2, 6)) = 2
        _RingWidth ("Ring Width", Range(0.01, 0.5)) = 0.12
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Shape;
                half _Softness;
                half _RingWidth;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.uv * 2 - 1;
                float r = length(p);
                half mask = 1;
                if (_Shape > 4.5) return half4(_Color.rgb * _Color.a, 1);
                if (_Shape > 3.5) mask = pow(saturate(1 - abs(p.x)), _Softness) * saturate(1 - i.uv.y) * saturate(i.uv.y * 8);
                else if (_Shape > 2.5) mask = pow(saturate(1 - abs(p.y)), _Softness) * saturate(1 - p.x * p.x);
                else if (_Shape > 1.5) mask = smoothstep(_RingWidth, 0, abs(r - (1 - _RingWidth))) * step(r, 1);
                else if (_Shape > 0.5) mask = pow(saturate(1 - r), _Softness);
                half3 light = _Color.rgb * i.color.rgb * (mask * i.color.a * _Color.a);
                // Roll off overlapping additive highlights while retaining their hue.
                return half4(light / (1 + 0.17h * max(light.r, max(light.g, light.b))), 1);
            }
            ENDHLSL
        }
    }
}
