Shader "Dawn/Slash"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (6,3.5,1.4,1)
        [HDR] _CoreColor ("Core", Color) = (9,8,6,1)
        _Progress ("Progress", Range(0, 1)) = 0.5
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" }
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
            #include "DawnCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _CoreColor;
                half _Progress;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float head = saturate(_Progress * 3.6);
                float tail = saturate(_Progress * 1.7 - 0.55);
                float along = i.uv.x;
                float inside = step(along, head) * smoothstep(tail - 0.05, tail + 0.35, along);
                float edge = i.uv.y;
                float streak = DawnNoise(float2(along * 3 - _Progress * 4, edge * 26));
                float taper = max(sin(saturate(along) * 3.14159), 1e-4);
                float body = pow(max(edge, 1e-4), 2.2) * (0.35 + 0.9 * streak);
                float core = smoothstep(0.8, 0.95, edge) * smoothstep(1.0, 0.97, edge);
                float fade = inside * pow(taper, 0.45) * (1 - smoothstep(0.55, 1, _Progress));
                return half4((_Color.rgb * body + _CoreColor.rgb * core) * fade, 1);
            }
            ENDHLSL
        }
    }
}
