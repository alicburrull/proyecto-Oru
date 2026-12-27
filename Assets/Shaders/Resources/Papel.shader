// La pagina en blanco (capitulo 5): todo es papel hasta que se pinta. _OruPintura dice que esta pintado (lo lleva Pintura).
// Lo pintado se ve como tinta y acuarela, sin luces. Con _Decorado 1 usa el color de los vertices; con 0, los dos tonos y la textura.
Shader "Oru/Papel"
{
    Properties
    {
        [NoScaleOffset] _Mapa ("Dibujo del suelo (gris)", 2D) = "gray" {}
        _Escala ("Metros por repeticion", Float) = 5
        _Papel ("Papel", Color) = (0.93,0.92,0.89,1)
        _Tinta ("Tinta", Color) = (0.05,0.045,0.09,1)
        _Tono1 ("Acuarela oscura", Color) = (0.20,0.24,0.42,1)
        _Tono2 ("Acuarela clara", Color) = (0.62,0.74,0.86,1)
        [Toggle] _Decorado ("Usa el color de los vertices", Float) = 0
        _Siempre ("Se ve sin pintar", Range(0,1)) = 0
        _Pulso ("Se mueve como dibujado a mano", Range(0,1)) = 0.5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Cull Off
        HLSLINCLUDE
        #include "OruComun.hlsl"
        TEXTURE2D(_Mapa); SAMPLER(sampler_Mapa);
        TEXTURE2D(_OruPintura); SAMPLER(sampler_OruPintura);
        CBUFFER_START(UnityPerMaterial)
            half4 _Papel, _Tinta, _Tono1, _Tono2;
            float _Escala;
            half _Decorado, _Siempre, _Pulso;
        CBUFFER_END
        float4 _OruPinturaMarco;
        struct Entrada { float4 pos : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; };
        struct Vario { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 normal : TEXCOORD1; half4 color : COLOR; float3 os : TEXCOORD2; };
        Vario vert(Entrada v)
        {
            Vario o;
            o.ws = TransformObjectToWorld(v.pos.xyz);
            float q = floor(_Time.y * 6.0);
            o.ws.xy += (float2(OruHash(floor(v.pos.xy * 3.0) + q), OruHash(floor(v.pos.yx * 3.0) - q)) - 0.5) * 0.035 * _Pulso * _Decorado;
            o.cs = TransformWorldToHClip(o.ws);
            o.normal = TransformObjectToWorldNormal(v.normal);
            o.color = v.color;
            o.os = v.pos.xyz;
            return o;
        }
        ENDHLSL
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(Vario i) : SV_Target
            {
                float2 u = (i.ws.xy - _OruPinturaMarco.xy) * _OruPinturaMarco.zw;
                float2 r = (float2(OruRuido(i.ws.xy * 2.1), OruRuido(i.ws.xy * 2.1 + 7.0)) - 0.5) * 0.5;
                half m = SAMPLE_TEXTURE2D(_OruPintura, sampler_OruPintura, u + r * _OruPinturaMarco.zw).r;
                m = max(smoothstep(0.25, 0.6, m), _Siempre);
                half3 n = normalize(i.normal);
                half frente = saturate(-n.z), arriba = saturate(n.y);
                half canto = 1.0 - abs(dot(n, normalize(GetWorldSpaceViewDir(i.ws))));

                // Terreno: acuarela por dentro y trazo de tinta en el borde
                half3 w = pow(abs(n), 4.0); w /= w.x + w.y + w.z;
                float3 p = i.ws / _Escala;
                half t = SAMPLE_TEXTURE2D(_Mapa, sampler_Mapa, p.zy).r * w.x + SAMPLE_TEXTURE2D(_Mapa, sampler_Mapa, p.xz).r * w.y + SAMPLE_TEXTURE2D(_Mapa, sampler_Mapa, p.xy).r * w.z;
                half agua = OruRuido(i.ws.xy * 0.45) * 0.6 + OruRuido(i.ws.xy * 1.3 + 3.0) * 0.4;
                half3 suelo = lerp(_Tono1.rgb, _Tono2.rgb, saturate(agua * 0.9 + 0.25 * arriba));
                suelo = lerp(suelo, _Tinta.rgb, smoothstep(0.42, 0.22, t) * 0.75);
                suelo = lerp(suelo, _Tinta.rgb, smoothstep(0.10, 0.03, i.color.r) * 0.0 + smoothstep(0.62, 0.9, canto) * 0.85);
                suelo = lerp(suelo, _Papel.rgb * 0.94, smoothstep(0.35, 0.85, i.color.r));

                half luz = 0.72 + 0.28 * saturate(dot(n, normalize(half3(-0.35, 0.8, -0.5))));
                half3 dibujo = lerp(i.color.rgb * luz, _Tinta.rgb, smoothstep(0.58, 0.88, canto) * 0.8);

                half3 c = lerp(suelo, dibujo, _Decorado);
                // La tinta se acumula en el borde de la mancha
                half anillo = m * (1.0 - m) * 4.0;
                c = lerp(c, _Tinta.rgb, anillo * 0.35);
                half grano = (OruHash(floor(i.cs.xy)) - 0.5) * 0.018;
                return half4(lerp(_Papel.rgb, c, m) + grano, 1);
            }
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
            half4 frag(Vario i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }
    }
}
