// Paredes, suelos y techos del interior del gusano (Terreno_*.fbx y las piezas de carne).
// La textura se coloca según la posición en el mundo. En los vértices va: R lo lejos que está del borde
// (el interior del tejido se oscurece hasta el negro), G si es hueso, B variación de tono y A cuánto late.
// _OruLatido (global, 0-1) lo mueve LatidoCorazon o el propio ambiente del nivel.
Shader "Oru/Carne"
{
    Properties
    {
        [NoScaleOffset] _CarneMap ("Carne: tono (RGB) y venas (A)", 2D) = "gray" {}
        [NoScaleOffset][Normal] _CarneNormal ("Carne: relieve", 2D) = "bump" {}
        [NoScaleOffset] _HuesoMap ("Hueso: color", 2D) = "white" {}
        [NoScaleOffset][Normal] _HuesoNormal ("Hueso: relieve", 2D) = "bump" {}
        _Escala ("Metros por repeticion", Float) = 5
        _Oscuro ("Carne: color de los pliegues", Color) = (0.25,0.05,0.06,1)
        _Claro ("Carne: color de los relieves", Color) = (0.85,0.36,0.30,1)
        _HuesoTinte ("Hueso: tinte", Color) = (1,1,1,1)
        [HDR] _Vena ("Venas encendidas", Color) = (1.2,0.25,0.12,1)
        [HDR] _Borde ("Luz que atraviesa los bordes", Color) = (0.9,0.22,0.12,1)
        _Interior ("Color del interior", Color) = (0.03,0.005,0.008,1)
        _Relieve ("Fuerza del relieve", Range(0,2)) = 1
        _Humedad ("Brillo humedo", Range(0,1)) = 0.55
        _Respira ("Movimiento", Range(0,0.3)) = 0.06
        _Aviso ("Aviso de peligro", Range(0,1)) = 0
        _Musgo ("Musgo en lo que mira hacia arriba", Range(0,1)) = 0
        _MusgoOscuro ("Musgo: color hondo", Color) = (0.05,0.15,0.08,1)
        _MusgoClaro ("Musgo: color de las puntas", Color) = (0.3,0.6,0.25,1)
        [Toggle] _EspacioLocal ("La textura va pegada a la pieza (para lo que se mueve)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "OruComun.hlsl"
        TEXTURE2D(_CarneMap); SAMPLER(sampler_CarneMap);
        TEXTURE2D(_CarneNormal); SAMPLER(sampler_CarneNormal);
        TEXTURE2D(_HuesoMap);
        TEXTURE2D(_HuesoNormal);
        CBUFFER_START(UnityPerMaterial)
            half4 _Oscuro, _Claro, _HuesoTinte, _Vena, _Borde, _Interior, _MusgoOscuro, _MusgoClaro;
            float _Escala;
            half _Relieve, _Humedad, _Respira, _Aviso, _EspacioLocal, _Musgo;
        CBUFFER_END
        float _OruLatido;
        float4 _OruFaro; // capítulo 3: centro (xyz) y alcance (w) de la luz de la cáscara
        struct Entrada { float4 pos : POSITION; float3 normal : NORMAL; half4 color : COLOR; };

        float3 Respirar(float3 ws, float3 n, half peso)
        {
            float t = _Time.y;
            float o = sin(t * 1.1 + ws.x * 0.35 + ws.y * 0.5) * 0.6 + sin(t * 1.9 - ws.x * 0.8 + ws.y * 0.3) * 0.4;
            return ws + n * (o * _Respira + _OruLatido * 0.08) * peso;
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
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION

            struct Vario { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 normal : TEXCOORD1; half4 color : COLOR; float3 tex : TEXCOORD2; half3 ntex : TEXCOORD3; };

            Vario vert(Entrada v)
            {
                Vario o;
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.ws = Respirar(TransformObjectToWorld(v.pos.xyz), o.normal, v.color.a);
                o.cs = TransformWorldToHClip(o.ws);
                o.color = v.color;
                o.tex = lerp(o.ws, v.pos.xyz, _EspacioLocal);
                o.ntex = lerp(o.normal, v.normal, _EspacioLocal);
                return o;
            }

            half4 Mirar(TEXTURE2D_PARAM(tex, sam), float3 p, half3 w)
            {
                return SAMPLE_TEXTURE2D(tex, sam, p.zy) * w.x + SAMPLE_TEXTURE2D(tex, sam, p.xz) * w.y + SAMPLE_TEXTURE2D(tex, sam, p.xy) * w.z;
            }

            half3 Relieve(TEXTURE2D_PARAM(tex, sam), float3 p, half3 w, half3 n)
            {
                half3 a = UnpackNormalScale(SAMPLE_TEXTURE2D(tex, sam, p.zy), _Relieve);
                half3 b = UnpackNormalScale(SAMPLE_TEXTURE2D(tex, sam, p.xz), _Relieve);
                half3 c = UnpackNormalScale(SAMPLE_TEXTURE2D(tex, sam, p.xy), _Relieve);
                return normalize(n + half3(0, a.y, a.x) * w.x + half3(b.x, 0, b.y) * w.y + half3(c.x, c.y, 0) * w.z);
            }

            half4 frag(Vario i) : SV_Target
            {
                half3 n = normalize(i.normal);
                half3 w = pow(abs(normalize(i.ntex)), 4.0);
                w /= w.x + w.y + w.z;
                float3 p = i.tex / _Escala;

                half4 t = Mirar(TEXTURE2D_ARGS(_CarneMap, sampler_CarneMap), p, w);
                half tono = saturate(t.r * 1.15 - 0.08 + (OruRuido(i.tex.xy * 0.33 + i.tex.z * 0.2) - 0.5) * 0.35);
                half3 carne = lerp(_Oscuro.rgb, _Claro.rgb, tono);
                half3 hueso = Mirar(TEXTURE2D_ARGS(_HuesoMap, sampler_CarneMap), p * 1.6, w).rgb * _HuesoTinte.rgb;
                half h = i.color.g;
                half3 nm = lerp(Relieve(TEXTURE2D_ARGS(_CarneNormal, sampler_CarneNormal), p, w, n), Relieve(TEXTURE2D_ARGS(_HuesoNormal, sampler_CarneNormal), p * 1.6, w, n), h);

                half hondo = i.color.r;
                half3 albedo = lerp(carne, hueso, h) * lerp(0.85, 1.15, i.color.b) * (1.0 - hondo);

                // Musgo: crece en lo que mira hacia arriba y se descuelga un poco por el borde
                half mancha = OruRuido(i.tex.xz * 0.55 + i.tex.y * 0.4);
                half musgo = smoothstep(0.30, 0.72, n.y + (mancha - 0.5) * 0.7 + (t.r - 0.5) * 0.35) * _Musgo * (1.0 - hondo);
                half pelo = saturate(t.r * 0.75 + (OruRuido(i.tex.xz * 5.0 + i.tex.y * 3.0) - 0.5) * 0.8 + 0.12);
                albedo = lerp(albedo, lerp(_MusgoOscuro.rgb, _MusgoClaro.rgb, pelo), musgo);

                half3 v = GetWorldSpaceNormalizeViewDir(i.ws);
                half canto = pow(1.0 - saturate(dot(n, v)), 2.5) * (1.0 - h) * (1.0 - hondo);
                half late = 0.16 + 0.10 * sin(_Time.y * 1.6 - i.ws.x * 0.25 - i.ws.y * 0.3) + 1.5 * _OruLatido;
                half faro = smoothstep(1.0, 0.25, distance(i.ws.xy, _OruFaro.xy) / max(_OruFaro.w, 0.01)) * step(0.05, _OruFaro.w);
                late = late * (1.0 - 0.7 * musgo) + faro * 1.6;
                half3 luz = _Borde.rgb * canto * (0.55 + 0.5 * _OruLatido) + _Vena.rgb * t.a * late * (1.0 - h) * saturate(1.0 - hondo * 0.75);
                luz += half3(1.6, 0.5, 0.2) * _Aviso * (0.25 + 0.75 * t.r) * (0.6 + 0.4 * sin(_Time.y * 30.0));

                half4 c = OruIluminar(i.ws, i.cs, nm, albedo, _Humedad * lerp(1.0, 0.35, h) * (1.0 - hondo), 1, luz, _Interior.rgb, 0, 0);
                c.rgb = lerp(c.rgb, _Interior.rgb, smoothstep(0.55, 1.0, hondo));
                return c;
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
            float4 vert(Entrada v) : SV_POSITION { return TransformWorldToHClip(Respirar(TransformObjectToWorld(v.pos.xyz), TransformObjectToWorldNormal(v.normal), v.color.a)); }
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
            Vario vert(Entrada v) { Vario o; o.normal = TransformObjectToWorldNormal(v.normal); o.cs = TransformWorldToHClip(Respirar(TransformObjectToWorld(v.pos.xyz), o.normal, v.color.a)); return o; }
            half4 frag(Vario i) : SV_Target { return half4(normalize(i.normal), 0); }
            ENDHLSL
        }
    }
}
