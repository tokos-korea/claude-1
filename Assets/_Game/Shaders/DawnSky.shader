Shader "Dawn/Sky"
{
    Properties
    {
        _SkyTop ("Top", Color) = (0.04,0.07,0.19,1)
        _SkyHorizon ("Horizon", Color) = (0.18,0.43,0.56,1)
        _SkyCloud ("Below", Color) = (0.1,0.27,0.38,1)
        [HDR] _OrbColor ("Orb", Color) = (2,2.4,3,1)
        _OrbDirection ("Orb Direction", Vector) = (0.2,0.35,1,0)
        _OrbSize ("Orb Size", Range(0.005, 0.2)) = 0.05
        _Eclipse ("Eclipse", Range(0, 1)) = 0
        _Stars ("Stars", Range(0, 1)) = 1
        _Aurora ("Aurora", Range(0, 1)) = 0.6
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "DawnCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _SkyTop;
                half4 _SkyHorizon;
                half4 _SkyCloud;
                half4 _OrbColor;
                float4 _OrbDirection;
                half _OrbSize;
                half _Eclipse;
                half _Stars;
                half _Aurora;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.dir = positionOS.xyz;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float up = saturate(d.y);
                half3 color = lerp(_SkyHorizon.rgb, _SkyTop.rgb, pow(up, 0.55));
                color = lerp(color, _SkyCloud.rgb, smoothstep(0.02, -0.12, d.y));

                float2 sky = d.xz / (abs(d.y) + 0.25);
                float2 cell = floor(sky * 60);
                float2 local = frac(sky * 60) - 0.5;
                float star = DawnHash(cell);
                float twinkle = 0.6 + 0.4 * sin(_Time.y * 2 + star * 80);
                color += step(0.965, star) * smoothstep(0.28, 0, length(local)) * twinkle * _Stars * smoothstep(0.05, 0.4, d.y) * 1.6;

                float band = DawnNoise(float2(sky.x * 1.4 + _Time.y * 0.03, sky.y * 0.5));
                float curtain = pow(saturate(1 - abs(band - 0.5) * 5), 2) * DawnNoise(float2(sky.x * 9 + _Time.y * 0.15, 1.5));
                color += _SkyHorizon.rgb * curtain * _Aurora * smoothstep(0.08, 0.45, d.y) * 1.4;

                float3 orb = normalize(_OrbDirection.xyz);
                float ang = acos(clamp(dot(d, orb), -1, 1));
                float disc = smoothstep(_OrbSize, _OrbSize * 0.94, ang);
                float halo = exp(-ang / max(_OrbSize * 2.4, 0.001));
                float corona = exp(-max(ang - _OrbSize, 0) * 38);
                half3 normalOrb = _OrbColor.rgb * (disc + halo * 0.35);
                half3 eclipseOrb = _OrbColor.rgb * (corona * (1 - disc) * 1.6 + halo * 0.4);
                color *= lerp(1, 1 - disc, _Eclipse);
                color += lerp(normalOrb, eclipseOrb, _Eclipse);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
