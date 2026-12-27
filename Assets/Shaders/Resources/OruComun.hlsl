#ifndef ORU_COMUN
#define ORU_COMUN
// Piezas compartidas por SueloMundo y Decorado: luz de URP y oscurecido hacia la camara y hacia el fondo.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float OruHash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

float OruRuido(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(OruHash(i), OruHash(i + float2(1, 0)), f.x),
                lerp(OruHash(i + float2(0, 1)), OruHash(i + float2(1, 1)), f.x), f.y);
}

// El carril de juego (z = 0.5) queda a plena luz; el primer plano y la linea del horizonte se apagan
half3 OruProfundidad(half3 color, float z, half3 colorFondo, half fuerzaFrente, half fuerzaFondo)
{
    half frente = saturate((-1.2 - z) / 5.0) * fuerzaFrente;
    half fondo = smoothstep(2.0, 4.0, z) * fuerzaFondo;
    color = lerp(color, colorFondo, frente * frente * (3.0 - 2.0 * frente));
    return lerp(color, colorFondo, fondo);
}

half4 OruIluminar(float3 posWS, float4 posCS, half3 normalWS, half3 albedo, half suavidad, half oclusion, half3 emision, half3 colorFondo, half fuerzaFrente, half fuerzaFondo)
{
    InputData d = (InputData)0;
    d.positionWS = posWS;
    d.positionCS = posCS;
    d.normalWS = normalWS;
    d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(posWS);
    d.shadowCoord = TransformWorldToShadowCoord(posWS);
    d.bakedGI = SampleSH(normalWS);
    d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(posCS);
    d.shadowMask = half4(1, 1, 1, 1);

    SurfaceData s = (SurfaceData)0;
    s.albedo = albedo;
    s.smoothness = suavidad;
    s.occlusion = oclusion;
    s.normalTS = half3(0, 0, 1);
    s.alpha = 1;

    half4 c = UniversalFragmentPBR(d, s);
    c.rgb = OruProfundidad(c.rgb, posWS.z, colorFondo, fuerzaFrente, fuerzaFondo) + emision;
    return half4(c.rgb, 1);
}

float3 _LightDirection;
float3 _LightPosition;

float4 OruPosicionSombra(float3 posWS, float3 normalWS)
{
#if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 dir = normalize(_LightPosition - posWS);
#else
    float3 dir = _LightDirection;
#endif
    float4 cs = TransformWorldToHClip(ApplyShadowBias(posWS, normalWS, dir));
#if UNITY_REVERSED_Z
    cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
#else
    cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
#endif
    return cs;
}
#endif
