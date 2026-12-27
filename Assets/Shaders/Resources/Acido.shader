// Ácido del estómago. La malla la hace el script Acido: el frente (UV.y = metros bajo la superficie)
// y la superficie (UV.x = 1). Las olas mueven los vértices de arriba.
Shader "Oru/Acido"
{
    Properties
    {
        [HDR] _Superficie ("Superficie", Color) = (0.95,1.5,0.25,1)
        _Cerca ("Bajo la superficie", Color) = (0.35,0.62,0.08,0.86)
        _Hondo ("Profundo", Color) = (0.05,0.12,0.02,0.97)
        _Ola ("Altura de las olas", Range(0,0.4)) = 0.1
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
                half4 _Superficie, _Cerca, _Hondo;
                half _Ola;
            CBUFFER_END
            struct Entrada { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct Vario { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float2 uv : TEXCOORD1; };

            Vario vert(Entrada v)
            {
                Vario o;
                o.ws = TransformObjectToWorld(v.pos.xyz);
                float t = _Time.y;
                float ola = sin(o.ws.x * 0.9 + t * 1.7) * 0.6 + sin(o.ws.x * 2.1 - t * 2.3 + o.ws.z) * 0.4;
                o.ws.y += ola * _Ola * saturate(1.0 - v.uv.y);
                o.cs = TransformWorldToHClip(o.ws);
                o.uv = v.uv;
                return o;
            }

            half4 frag(Vario i) : SV_Target
            {
                float t = _Time.y;
                float hondo = i.uv.y;
                float2 q = i.ws.xy + float2(sin(t * 0.7 + i.ws.y) * 0.3, -t * 0.55);
                float r = OruRuido(q * 1.1) * 0.6 + OruRuido(q * 2.7 + 7.0) * 0.4;

                // Frente: banda encendida arriba y burbujas pequeñas que suben
                half4 c = lerp(_Cerca, _Hondo, saturate(hondo / 5.0));
                c.rgb *= 0.75 + 0.6 * r;
                half banda = exp(-hondo * 5.0) + 0.12 * smoothstep(0.55, 0.8, r) * exp(-hondo * 0.7);
                float2 b = float2(i.ws.x * 2.2, i.ws.y * 2.2 - t * 1.6);
                float2 celda = floor(b);
                float2 centro = frac(b) - 0.5 - (float2(OruHash(celda), OruHash(celda + 9.0)) - 0.5) * 0.6;
                half burbuja = smoothstep(0.13, 0.09, length(centro)) * step(0.8, OruHash(celda + 3.0)) * exp(-hondo * 0.45);
                half3 frente = c.rgb + _Superficie.rgb * (banda * 0.8 + burbuja * 0.45);

                // Superficie vista desde arriba: vetas finas que se deslizan, encendida en la orilla de cerca
                float2 m = i.ws.xz * float2(0.55, 1.3) + float2(t * 0.22, 0.0);
                m += (float2(OruRuido(m * 1.3 + 4.0), OruRuido(m * 1.3 + 11.0)) - 0.5) * 1.3;
                half veta = 1.0 - abs(OruRuido(m * 1.5 + float2(0.0, t * 0.12)) * 2.0 - 1.0);
                veta = pow(saturate(veta), 9.0);
                half orilla = exp(-max(0.0, i.ws.z + 1.05) * 1.5);
                half3 arriba = _Cerca.rgb * (0.95 - 0.09 * max(0.0, i.ws.z)) + _Superficie.rgb * (veta * 0.30 + orilla * 0.35);

                half3 color = lerp(frente, arriba, i.uv.x);
                return half4(color, lerp(saturate(c.a + banda), 0.92, i.uv.x));
            }
            ENDHLSL
        }
    }
}
