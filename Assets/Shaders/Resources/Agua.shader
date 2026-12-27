// Agua del capítulo 4. Malla de MallaAgua: el frente (UV.y = metros bajo la superficie) y la superficie (UV.x = 1).
Shader "Oru/Agua"
{
    Properties
    {
        [HDR] _Espuma ("Orilla y destellos", Color) = (0.55,1.3,1.25,1)
        _Cerca ("Bajo la superficie", Color) = (0.05,0.30,0.32,0.36)
        _Hondo ("Profundo", Color) = (0.01,0.07,0.10,0.72)
        _Metros ("Metros hasta el color profundo", Float) = 9
        _Ola ("Altura de las olas", Range(0,0.4)) = 0.09
        _Rayos ("Fuerza de los rayos de luz", Range(0,2)) = 0.6
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "OruComun.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Espuma, _Cerca, _Hondo;
                half _Ola, _Rayos;
                float _Metros;
            CBUFFER_END
            float4 _OruPaso, _OruFaro;
            struct Entrada { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct Vario { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float2 uv : TEXCOORD1; };

            Vario vert(Entrada v)
            {
                Vario o;
                o.ws = TransformObjectToWorld(v.pos.xyz);
                float t = _Time.y;
                float ola = sin(o.ws.x * 0.8 + t * 1.5) * 0.6 + sin(o.ws.x * 1.9 - t * 2.1 + o.ws.z) * 0.4;
                // La estela de Oru al moverse por la superficie
                float d = o.ws.x - _OruPaso.x;
                ola += sin(abs(d) * 4.0 - t * 7.0) * exp(-abs(d) * 0.9) * 0.8 * saturate(1.6 - abs(_OruPaso.y + 0.8 - o.ws.y));
                o.ws.y += ola * _Ola * saturate(1.0 - v.uv.y);
                o.cs = TransformWorldToHClip(o.ws);
                o.uv = v.uv;
                return o;
            }

            half4 frag(Vario i) : SV_Target
            {
                float t = _Time.y;
                float hondo = i.uv.y;

                // Frente: color que se cierra con la profundidad, rayos que bajan y red de luz cerca de la superficie
                half4 c = lerp(_Cerca, _Hondo, saturate(hondo / _Metros));
                float2 q = i.ws.xy * float2(0.45, 0.10) + float2(t * 0.10 + i.ws.y * 0.10, 0);
                half rayo = smoothstep(0.55, 0.95, OruRuido(q) * 0.65 + OruRuido(q * 2.3 + 5.0) * 0.35) * exp(-hondo * 0.16) * _Rayos;
                float2 r = i.ws.xy * 0.9 + float2(sin(t * 0.6 + i.ws.y) * 0.3, t * 0.25);
                half red = 1.0 - abs(OruRuido(r + OruRuido(r * 1.7 + t * 0.2) * 1.2) * 2.0 - 1.0);
                red = pow(saturate(red), 10.0) * exp(-hondo * 0.45);
                float2 b = float2(i.ws.x * 1.7, i.ws.y * 1.7 - t * 1.1);
                float2 celda = floor(b);
                float2 centro = frac(b) - 0.5 - (float2(OruHash(celda), OruHash(celda + 9.0)) - 0.5) * 0.6;
                half burbuja = smoothstep(0.10, 0.07, length(centro)) * smoothstep(0.03, 0.07, length(centro)) * step(0.88, OruHash(celda + 3.0));
                half banda = exp(-hondo * 9.0);
                half faro = exp(-dot(i.ws.xy - _OruFaro.xy, i.ws.xy - _OruFaro.xy) / max(1.0, _OruFaro.w * _OruFaro.w * 0.35)) * step(0.5, _OruFaro.w);
                half3 luz = _Espuma.rgb * (banda * 0.75 + rayo * 0.16 + red * 0.22 + burbuja * 0.35) + half3(1.0, 0.86, 0.66) * faro * 0.045;
                half af = saturate(c.a + banda * 0.5 + rayo * 0.05 + red * 0.12 + burbuja * 0.3);
                half3 frente = c.rgb + luz;

                // Superficie vista desde arriba
                float2 m = i.ws.xz * float2(0.5, 1.5) + float2(t * 0.18, 0.0);
                m += (float2(OruRuido(m * 1.3 + 4.0), OruRuido(m * 1.3 + 11.0)) - 0.5) * 1.4;
                half veta = pow(saturate(1.0 - abs(OruRuido(m * 1.6 + float2(0.0, t * 0.1)) * 2.0 - 1.0)), 8.0);
                half orilla = exp(-max(0.0, i.ws.z + 0.35) * 1.8);
                half3 arriba = _Cerca.rgb * 1.5 + _Espuma.rgb * (veta * 0.30 + orilla * 0.30);

                return half4(lerp(frente, arriba, i.uv.x), lerp(af, 0.72, i.uv.x));
            }
            ENDHLSL
        }
    }
}
