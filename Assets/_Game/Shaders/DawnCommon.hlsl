#ifndef DAWN_COMMON_INCLUDED
#define DAWN_COMMON_INCLUDED

float4 _DawnFogColor;
float4 _DawnFogParams;   // x: 시작 거리, y: 끝 거리, z: 높이 안개 시작, w: 높이 안개 두께
float4 _DawnAmbientSky;
float4 _DawnAmbientGround;

float DawnHash(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float DawnNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = DawnHash(i);
    float b = DawnHash(i + float2(1, 0));
    float c = DawnHash(i + float2(0, 1));
    float d = DawnHash(i + float2(1, 1));
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}

half3 DawnApplyFog(half3 color, float3 positionWS)
{
    float below = saturate((_DawnFogParams.z - positionWS.y) / max(_DawnFogParams.w, 0.01));
    float dist = length(positionWS.xz);
    float far = saturate((dist - _DawnFogParams.x) / max(_DawnFogParams.y - _DawnFogParams.x, 0.01));
    return lerp(color, _DawnFogColor.rgb, saturate(max(below * below, far)));
}

#endif
