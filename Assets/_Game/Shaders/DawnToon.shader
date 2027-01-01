Shader "Dawn/Toon"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        [HDR] _RimColor ("Rim Color", Color) = (0.5,0.7,1,1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 3
        _EmissionBoost ("Emission Boost", Range(0, 20)) = 5
        [HDR] _FlashColor ("Flash Color", Color) = (1.7,1.55,1.4,1)
        _Flash ("Flash", Range(0, 1)) = 0
        [HDR] _DissolveColor ("Dissolve Edge", Color) = (6,2,3,1)
        _Dissolve ("Dissolve", Range(0, 1.1)) = 0
        _Alpha ("Alpha", Range(0, 1)) = 1
        [HideInInspector] _SrcBlend ("Source Blend", Float) = 1
        [HideInInspector] _DstBlend ("Target Blend", Float) = 0
        _Wind ("Wind", Range(0, 1)) = 0
        [NoScaleOffset] _Pavement ("Island paintings", 2D) = "white" {}
        _IslandUV ("Atlas scale and center", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "DawnCommon.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            half4 _RimColor;
            half4 _FlashColor;
            half4 _DissolveColor;
            half _RimPower;
            half _EmissionBoost;
            half _Flash;
            half _Dissolve;
            half _Alpha;
            half _Wind;
            float4 _IslandUV;
        CBUFFER_END

        TEXTURE2D(_Pavement);
        SAMPLER(sampler_Pavement);

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float4 color : COLOR;
            float2 uv : TEXCOORD0;
        };

        float3 DawnWorldPosition(Attributes v)
        {
            float3 ws = TransformObjectToWorld(v.positionOS.xyz);
            float sway = sin(_Time.y * 1.7 + ws.x * 0.6 + ws.z * 0.4) + 0.5 * sin(_Time.y * 3.1 + ws.z * 1.3);
            ws.xz += float2(0.16, 0.09) * sway * v.uv.x * _Wind;
            return ws;
        }

        float DawnDissolve(float3 positionOS)
        {
            float n = DawnNoise(positionOS.xy * 5.0 + positionOS.z * 3.0) * 0.7 + DawnNoise(positionOS.zy * 11.0) * 0.3;
            return n - _Dissolve;
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend], One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local_fragment _ _PAINTED_FLOOR
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 color : TEXCOORD2;
                float3 positionOS : TEXCOORD3;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = DawnWorldPosition(v);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.positionOS = v.positionOS.xyz;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float cut = 1;
                if (_Dissolve > 0.001)
                {
                    cut = DawnDissolve(i.positionOS);
                    clip(cut);
                }

                half3 n = normalize(i.normalWS);
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half3 albedo = i.color.rgb * _Tint.rgb;

                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = n;
                inputData.viewDirectionWS = view;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);

                half ao = 1;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                ao = SampleAmbientOcclusion(inputData.normalizedScreenSpaceUV);
                #endif

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(i.positionWS), i.positionWS, half4(1,1,1,1));
                half ndl = dot(n, mainLight.direction);
                half ramp = smoothstep(-0.05, 0.3, ndl) * 0.6 + saturate(ndl) * 0.4;
                half3 light = mainLight.color * ramp * mainLight.shadowAttenuation;
                light += lerp(_DawnAmbientGround.rgb, _DawnAmbientSky.rgb, n.y * 0.5 + 0.5) * ao;

                #if defined(_ADDITIONAL_LIGHTS)
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light extra = GetAdditionalLight(lightIndex, i.positionWS, half4(1,1,1,1));
                    half extraNdl = saturate(dot(n, extra.direction) * 0.7 + 0.3);
                    light += extra.color * extra.distanceAttenuation * extraNdl;
                LIGHT_LOOP_END
                #endif

                half3 color = albedo * light * lerp(0.75, 1, ao);
                #if defined(_PAINTED_FLOOR)
                    float2 uv = i.positionOS.xz * _IslandUV.xy + _IslandUV.zw;
                    half3 paint = SAMPLE_TEXTURE2D(_Pavement, sampler_Pavement, uv).rgb;
                    half3 stone = paint * _Tint.rgb * (0.46h + 0.54h * light) * lerp(0.65h, 1, ao);
                    color = lerp(color, stone * i.color.r, saturate(n.y));
                #endif

                half fresnel = pow(1 - saturate(dot(n, view)), _RimPower);
                color += _RimColor.rgb * fresnel * (0.35 + 0.65 * saturate(n.y * 0.5 + 0.5));
                color += albedo * i.color.a * _EmissionBoost;
                color = DawnApplyFog(color, i.positionWS);
                color = lerp(color, _FlashColor.rgb * (0.15 + 0.85 * pow(saturate(dot(n, view)), 2)), _Flash * 0.8);
                color += _DissolveColor.rgb * step(cut, 0.07) * step(0.001, _Dissolve);
                return half4(color, _Alpha);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Varyings { float4 positionCS : SV_POSITION; float3 positionOS : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 ws = DawnWorldPosition(v);
                float3 n = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, n, _LightDirection)));
                o.positionOS = v.positionOS.xyz;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                if (_Dissolve > 0.001) clip(DawnDissolve(i.positionOS));
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            struct Varyings { float4 positionCS : SV_POSITION; float3 positionOS : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformWorldToHClip(DawnWorldPosition(v));
                o.positionOS = v.positionOS.xyz;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                if (_Dissolve > 0.001) clip(DawnDissolve(i.positionOS));
                return i.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            struct Varyings { float4 positionCS : SV_POSITION; half3 normalWS : TEXCOORD0; float3 positionOS : TEXCOORD1; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformWorldToHClip(DawnWorldPosition(v));
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionOS = v.positionOS.xyz;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                if (_Dissolve > 0.001) clip(DawnDissolve(i.positionOS));
                return half4(normalize(i.normalWS), 0);
            }
            ENDHLSL
        }
    }
}
