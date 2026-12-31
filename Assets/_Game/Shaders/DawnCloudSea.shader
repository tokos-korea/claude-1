Shader "Dawn/CloudSea"
{
    Properties
    {
        _Deep ("Deep", Color) = (0.03,0.07,0.14,1)
        _Cloud ("Cloud", Color) = (0.11,0.27,0.38,1)
        _Crest ("Crest", Color) = (0.35,0.6,0.75,1)
        _Horizon ("Horizon", Color) = (0.18,0.43,0.56,1)
        _Scale ("Scale", Float) = 0.045
        _Speed ("Speed", Float) = 0.5
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-100" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "DawnCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Deep;
                half4 _Cloud;
                half4 _Crest;
                half4 _Horizon;
                float _Scale;
                float _Speed;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.positionWS.xz * _Scale;
                float t = _Time.y * _Speed * 0.1;
                float2 warp = float2(DawnNoise(p * 0.8 + t), DawnNoise(p * 0.8 - t + 9.1));
                float low = DawnNoise(p + warp * 1.6 + float2(t, t * 0.4));
                float high = DawnNoise(p * 2.7 + warp * 2.2 - float2(t * 1.6, 0));
                float curls = DawnNoise(p * 6.5 + warp * 3.8 + t);
                float cloud = low * 0.56 + high * 0.28 + curls * 0.16;
                half3 color = lerp(_Deep.rgb, _Cloud.rgb, smoothstep(0.22, 0.62, cloud));
                color = lerp(color, _Crest.rgb, smoothstep(0.6, 0.85, cloud) * 0.75);
                half silver = smoothstep(0.52, 0.58, cloud) * (1.0 - smoothstep(0.58, 0.69, cloud));
                color += _Crest.rgb * (0.13h * silver + 0.025h * curls);
                float dist = length(i.positionWS.xz);
                color = lerp(color, _Horizon.rgb, smoothstep(60, 230, dist) * 0.6);
                return half4(color, 1 - smoothstep(70, 260, dist));
            }
            ENDHLSL
        }
    }
}
