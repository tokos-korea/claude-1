Shader "Dawn/Telegraph"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1.9,0.1,0.07,1)
        [Enum(Circle,0,Line,1,Ring,2)] _Shape ("Shape", Float) = 0
        _Fill ("Fill", Range(0, 1)) = 0
        _Alpha ("Alpha", Range(0, 1)) = 1
        _Aspect ("Length / Width", Float) = 1
        _Inner ("Ring Inner Radius", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Shape;
                half _Fill;
                half _Alpha;
                half _Aspect;
                half _Inner;
            CBUFFER_END
            // 섬보다 큰 예고가 허공에 뜨지 않게 자른다.
            float _DawnFloorRadius;

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float2 floorXZ : TEXCOORD1; half2 size : TEXCOORD2; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.floorXZ = TransformObjectToWorld(v.positionOS.xyz).xz;
                float3 across = float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20);
                // 아주 큰 예고는 테두리가 두꺼워지지 않게 줄인다. x는 줄, y는 고리.
                float halfWidth = length(across) * 0.5;
                o.size = half2(min(1, 1.5 / max(halfWidth, 0.01)), min(1, 14 / max(halfWidth, 0.01)));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                clip(_DawnFloorRadius + 1 - length(i.floorXZ));
                float2 p = i.uv * 2 - 1;
                float a;
                float rim;
                if (_Shape < 0.5)
                {
                    float r = length(p);
                    float w = fwidth(r) * 1.5;
                    float inside = 1 - smoothstep(1 - w, 1, r);
                    rim = smoothstep(0.93, 0.965, r) * inside;
                    float fill = 1 - smoothstep(_Fill - w, _Fill + w, r);
                    a = inside * (0.26 + 0.14 * r) + fill * inside * 0.4 + rim;
                }
                else if (_Shape > 1.5)
                {
                    float r = length(p);
                    float w = fwidth(r) * 1.5;
                    float inside = (1 - smoothstep(1 - w, 1, r)) * smoothstep(_Inner - w, _Inner, r);
                    rim = max(smoothstep(0.95, 0.975, r), 1 - smoothstep(_Inner + 0.025 * i.size.y, _Inner + 0.05 * i.size.y, r)) * inside;
                    float edge = lerp(_Inner, 1, _Fill);
                    float fill = 1 - smoothstep(edge - w, edge + w, r);
                    a = inside * 0.3 + fill * inside * 0.4 + rim;
                }
                else
                {
                    float side = abs(p.x);
                    float edgeY = min(i.uv.y, 1 - i.uv.y) * _Aspect * 2;
                    rim = max(smoothstep(1 - 0.14 * i.size.x, 1 - 0.06 * i.size.x, side), 1 - smoothstep(0.05, 0.13, edgeY));
                    float fill = step(i.uv.y, _Fill);
                    float chevron = step(0.72, frac(i.uv.y * _Aspect * 1.2 + side * 0.5 - _Time.y * 1.5));
                    a = 0.26 + fill * 0.4 + rim + chevron * 0.16;
                }
                return half4(_Color.rgb * lerp(0.5, 1.6, saturate(rim)), saturate(a) * _Alpha * _Color.a);
            }
            ENDHLSL
        }
    }
}
