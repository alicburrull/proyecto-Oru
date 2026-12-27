// Lo que existe solo en el pasado (o solo en el presente) en el capitulo 5: como Oru/Decorado, pero se recorta con el
// circulo del recuerdo (_OruRecuerdo, lo mueve Memoria). Fuera del circulo queda un rastro de puntos.
// Con _Modo 1 no mira el circulo sino _Ver (SueloMirado).
Shader "Oru/Recuerdo"
{
    Properties
    {
        _Tinte ("Tinte", Color) = (1,1,1,1)
        _Viento ("Viento", Range(0, 1)) = 0.35
        [Toggle] _Inverso ("Al reves: es del presente", Float) = 0
        [Toggle] _Modo ("Segun _Ver y no segun el recuerdo", Float) = 0
        _Ver ("Cuanto se ve", Range(0, 1)) = 1
        [HDR] _Canto ("Color del borde", Color) = (2.2,1.3,0.5,1)
        _Brillo ("Fuerza de lo que brilla", Range(0, 6)) = 2
        _Suavidad ("Brillo humedo", Range(0, 1)) = 0.1
        _FondoColor ("Color del primer plano y del horizonte", Color) = (0.01,0.02,0.015,1)
        _FrenteFuerza ("Oscurecer hacia la camara", Range(0, 1)) = 0.9
        _FondoFuerza ("Fundir con el fondo", Range(0, 1)) = 0.65
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Cull Off

        HLSLINCLUDE
        #include "OruComun.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Tinte, _FondoColor;
            half _Viento, _Brillo, _Suavidad, _FrenteFuerza, _FondoFuerza, _Inverso, _Modo, _Ver;
            half4 _Canto;
        CBUFFER_END
        float4 _OruRecuerdo; // centro y radio

        // Mayor que 0: existe. Cerca de 0: el borde que arde
        float Cuanto(float3 ws)
        {
            float ruido = OruRuido(ws.xy * 1.9 + ws.z) * 0.65 + OruRuido(ws.xy * 5.3) * 0.35;
            float porRadio = _OruRecuerdo.w - distance(ws.xy, _OruRecuerdo.xy) - ruido * 1.1;
            porRadio = _OruRecuerdo.w < 0.2 ? -9.0 : porRadio;
            porRadio = lerp(porRadio, -porRadio, _Inverso);
            return lerp(porRadio, (_Ver * 1.25 - ruido - 0.05) * 1.4, _Modo);
        }
        float4 _OruPaso; // posicion de Oru: la hierba se aparta a su paso

        struct Entrada { float4 pos : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; };

        float3 Mecer(float3 ws, half peso)
        {
            float t = _Time.y;
            float r = sin(t * 1.3 + ws.x * 0.7 + ws.z * 0.9) + 0.45 * sin(t * 3.1 + ws.x * 2.3);
            ws.x += r * peso * _Viento * 0.22;
            float2 d = ws.xy - _OruPaso.xy;
            float dz = ws.z - _OruPaso.z;
            float cerca = saturate(1.0 - (d.x * d.x + dz * dz * 0.5) / 1.4) * saturate(1.5 - abs(d.y));
            ws.x += sign(d.x + 0.001) * cerca * peso * 0.35;
            ws.y -= cerca * peso * 0.12;
            return ws;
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            struct Vario { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 normal : TEXCOORD1; half4 color : COLOR; half brillo : TEXCOORD2; };

            Vario vert(Entrada v)
            {
                Vario o;
                o.ws = Mecer(TransformObjectToWorld(v.pos.xyz), v.color.a);
                o.cs = TransformWorldToHClip(o.ws);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.color = v.color;
                o.brillo = v.uv.x;
                return o;
            }

            half4 frag(Vario i, bool cara : SV_IsFrontFace) : SV_Target
            {
                float k = Cuanto(i.ws);
                if (k < 0.0)
                {
                    // Rastro: unos pocos puntos claros que dibujan la silueta de lo que hubo aqui
                    clip(OruHash(floor(i.cs.xy * 0.5)) - lerp(0.80, 0.93, _Inverso));
                    half g = dot(i.color.rgb, half3(0.3, 0.6, 0.1));
                    return half4(lerp(half3(0.30, 0.31, 0.34), half3(0.62, 0.62, 0.66), g) * (1.0 - _FrenteFuerza * 0.4 * step(i.ws.z, -1.2)), 1);
                }
                half3 n = normalize(i.normal);
                if (dot(n, GetWorldSpaceNormalizeViewDir(i.ws)) < 0) n = -n;
                n = normalize(lerp(n, half3(0, 1, 0), i.color.a * 0.55)); // las hojas cogen la luz del suelo
                half3 color = i.color.rgb * _Tinte.rgb;
                half late = 0.85 + 0.15 * sin(_Time.y * 1.7 + i.ws.x * 0.8);
                return OruIluminar(i.ws, i.cs, n, color, _Suavidad, 1, color * i.brillo * _Brillo * late + _Canto.rgb * exp(-k * 7.0), _FondoColor.rgb, _FrenteFuerza, _FondoFuerza);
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
            struct Vario { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; };
            Vario vert(Entrada v) { Vario o; o.ws = Mecer(TransformObjectToWorld(v.pos.xyz), v.color.a); o.cs = OruPosicionSombra(o.ws, TransformObjectToWorldNormal(v.normal)); return o; }
            half4 frag(Vario i) : SV_Target { clip(Cuanto(i.ws)); return 0; }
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
            struct Vario { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; };
            Vario vert(Entrada v) { Vario o; o.ws = Mecer(TransformObjectToWorld(v.pos.xyz), v.color.a); o.cs = TransformWorldToHClip(o.ws); return o; }
            half4 frag(Vario i) : SV_Target { clip(Cuanto(i.ws)); return i.cs.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Vario { float4 cs : SV_POSITION; float3 normal : TEXCOORD0; float3 ws : TEXCOORD1; };
            Vario vert(Entrada v) { Vario o; o.ws = Mecer(TransformObjectToWorld(v.pos.xyz), v.color.a); o.cs = TransformWorldToHClip(o.ws); o.normal = TransformObjectToWorldNormal(v.normal); return o; }
            half4 frag(Vario i) : SV_Target { clip(Cuanto(i.ws)); return half4(normalize(i.normal), 0); }
            ENDHLSL
        }
    }
}
