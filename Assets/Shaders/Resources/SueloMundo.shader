// Suelos y plataformas. La textura se coloca segun la posicion en el mundo, asi que nunca se estira
// por mucho que se escale el cubo: una textura para la cara de arriba y otra para los lados.
// La capa de arriba (hierba o arena) cuelga por los bordes con un contorno irregular.
Shader "Oru/SueloMundo"
{
    Properties
    {
        [NoScaleOffset] _TopeMap ("Arriba: color", 2D) = "white" {}
        [NoScaleOffset][Normal] _TopeNormal ("Arriba: relieve", 2D) = "bump" {}
        _TopeEscala ("Arriba: metros por repeticion", Float) = 4
        _TopeColor ("Arriba: tinte", Color) = (1,1,1,1)
        [NoScaleOffset] _LadoMap ("Lados: color", 2D) = "white" {}
        [NoScaleOffset][Normal] _LadoNormal ("Lados: relieve", 2D) = "bump" {}
        _LadoEscala ("Lados: metros por repeticion", Float) = 3
        _LadoColor ("Lados: tinte", Color) = (1,1,1,1)
        _Relieve ("Fuerza del relieve", Range(0, 2)) = 1
        _Suavidad ("Brillo humedo", Range(0, 1)) = 0.08
        _Cuelga ("Metros que cuelga la capa de arriba", Range(0, 1)) = 0.2
        _Tapa ("Parte del cubo que ya cubre la tapa de cesped", Range(0, 0.5)) = 0
        _Manchas ("Variacion a gran escala", Range(0, 1)) = 0.35
        _FondoColor ("Color del primer plano y del horizonte", Color) = (0.01,0.02,0.015,1)
        _FrenteFuerza ("Oscurecer hacia la camara", Range(0, 1)) = 0.8
        _FondoFuerza ("Fundir con el fondo", Range(0, 1)) = 0.8
        _Hondo ("Oscurecer los lados con la profundidad", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "OruComun.hlsl"
        TEXTURE2D(_TopeMap); SAMPLER(sampler_TopeMap);
        TEXTURE2D(_TopeNormal); SAMPLER(sampler_TopeNormal);
        TEXTURE2D(_LadoMap);
        TEXTURE2D(_LadoNormal);
        CBUFFER_START(UnityPerMaterial)
            half4 _TopeColor, _LadoColor, _FondoColor;
            float _TopeEscala, _LadoEscala;
            half _Relieve, _Suavidad, _Cuelga, _Tapa, _Manchas, _FrenteFuerza, _FondoFuerza, _Hondo;
        CBUFFER_END
        struct Entrada { float4 pos : POSITION; float3 normal : NORMAL; };
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION

            struct Vario { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 normal : TEXCOORD1; float2 alto : TEXCOORD2; };

            Vario vert(Entrada v)
            {
                Vario o;
                o.ws = TransformObjectToWorld(v.pos.xyz);
                o.cs = TransformWorldToHClip(o.ws);
                o.normal = TransformObjectToWorldNormal(v.normal);
                float altura = length(float3(UNITY_MATRIX_M[0].y, UNITY_MATRIX_M[1].y, UNITY_MATRIX_M[2].y));
                o.alto = float2((0.5 - v.pos.y) * altura, altura); // metros hasta el borde de arriba
                return o;
            }

            half4 frag(Vario i) : SV_Target
            {
                float3 p = i.ws;
                half3 n = normalize(i.normal);
                half3 color, nm;
                half oclusion = 1;

                // Arriba: dos escalas mezcladas con ruido para que no se note la repeticion
                float2 uvT = p.xz / _TopeEscala;
                float2 uvT2 = float2(uvT.y, -uvT.x) * 0.63 + 0.37;
                half mezcla = smoothstep(0.35, 0.65, OruRuido(p.xz * 0.42));

                if (n.y > 0.5)
                {
                    color = lerp(SAMPLE_TEXTURE2D(_TopeMap, sampler_TopeMap, uvT).rgb, SAMPLE_TEXTURE2D(_TopeMap, sampler_TopeMap, uvT2).rgb, mezcla) * _TopeColor.rgb;
                    half3 a = UnpackNormalScale(SAMPLE_TEXTURE2D(_TopeNormal, sampler_TopeNormal, uvT), _Relieve);
                    nm = normalize(half3(a.x, a.z, a.y));
                }
                else
                {
                    bool ladoX = abs(n.x) > abs(n.z);
                    float2 uv = ladoX ? p.zy : p.xy;
                    color = SAMPLE_TEXTURE2D(_LadoMap, sampler_TopeMap, uv / _LadoEscala).rgb * _LadoColor.rgb;
                    half3 a = UnpackNormalScale(SAMPLE_TEXTURE2D(_LadoNormal, sampler_TopeNormal, uv / _LadoEscala), _Relieve);
                    nm = normalize(ladoX ? half3(a.z * sign(n.x), a.y, a.x) : half3(a.x, a.y, a.z * sign(n.z)));
                    if (n.y < -0.5) { color *= 0.6; nm = n; }

                    // La capa de arriba cuelga en mechones de distinto largo
                    float d = i.alto.x - _Tapa * i.alto.y;
                    float u = uv.x;
                    float mechon = abs(frac(u * 5.3 + OruRuido(float2(u * 2.1, 3.0))) - 0.5) * 2.0;
                    float fino = abs(frac(u * 13.0 + 0.3) - 0.5) * 2.0;
                    float largo = _Cuelga * (0.30 + 0.75 * OruRuido(float2(u * 1.7, 7.0)) * (1.0 - 0.55 * mechon) + 0.18 * fino);
                    half cuelga = n.y > -0.5 ? smoothstep(0.012, -0.012, d - largo) : 0;
                    half sombra = saturate(1.0 - (d - largo) / 0.16) * (1 - cuelga) * step(0.001, _Cuelga);
                    half3 capa = SAMPLE_TEXTURE2D(_TopeMap, sampler_TopeMap, uv / _TopeEscala).rgb * _TopeColor.rgb * (0.78 + 0.5 * saturate(d / max(largo, 0.01)));
                    color = lerp(color * (1.0 - 0.55 * sombra), capa, cuelga);
                    nm = normalize(lerp(nm, n + half3(0, 0.35, 0), cuelga));
                    color *= lerp(1.0, pow(saturate(1.0 + p.y / 5.5), 1.6), _Hondo);
                }

                half macro = OruRuido(p.xz * 0.16 + p.y * 0.21) * 0.65 + OruRuido(p.xz * 0.55 + 11.0) * 0.35;
                color *= 1.0 + (macro - 0.5) * 1.5 * _Manchas;
                return OruIluminar(p, i.cs, nm, color, _Suavidad, oclusion, 0, _FondoColor.rgb, _FrenteFuerza, _FondoFuerza);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float4 vert(Entrada v) : SV_POSITION { return OruPosicionSombra(TransformObjectToWorld(v.pos.xyz), TransformObjectToWorldNormal(v.normal)); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(Entrada v) : SV_POSITION { return TransformObjectToHClip(v.pos.xyz); }
            half4 frag(float4 cs : SV_POSITION) : SV_Target { return cs.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Vario { float4 cs : SV_POSITION; float3 normal : TEXCOORD0; };
            Vario vert(Entrada v) { Vario o; o.cs = TransformObjectToHClip(v.pos.xyz); o.normal = TransformObjectToWorldNormal(v.normal); return o; }
            half4 frag(Vario i) : SV_Target { return half4(normalize(i.normal), 0); }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
