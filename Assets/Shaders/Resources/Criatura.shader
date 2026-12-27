// Jefes y criaturas de los capitulos 4 a 8. El color va en los vertices, la coordenada U dice cuanto brilla cada punto
// y _Detalle anade la textura de la piel (se proyecta en el espacio de la pieza, asi que no hacen falta UV).
// _Golpe lo enciende JefeSala; _Brillo, lo que se puede golpear; _Gris quita el color (capitulo 5) y _Disuelve deshace la pieza.
Shader "Oru/Criatura"
{
    Properties
    {
        [NoScaleOffset] _Detalle ("Piel: tono", 2D) = "gray" {}
        [NoScaleOffset][Normal] _DetalleNormal ("Piel: relieve", 2D) = "bump" {}
        _Escala ("Metros por repeticion", Float) = 2.5
        _Fuerza ("Cuanto manda la textura", Range(0,1)) = 0.6
        _Relieve ("Fuerza del relieve", Range(0,2)) = 0.9
        _Tinte ("Tinte", Color) = (1,1,1,1)
        [HDR] _Borde ("Luz en los bordes", Color) = (0.2,0.25,0.3,1)
        _Humedad ("Brillo humedo", Range(0,1)) = 0.35
        _Brillo ("Zonas que brillan", Range(0,8)) = 1
        [HDR] _TinteBrillo ("Color de lo que brilla", Color) = (1,1,1,1)
        _Golpe ("Destello al recibir un golpe", Range(0,1)) = 0
        _Gris ("Sin color", Range(0,1)) = 0
        _Disuelve ("Deshecho", Range(0,1)) = 0
        [HDR] _Canto ("Color del borde al deshacerse", Color) = (2,1.2,0.5,1)
        _Oscurecer ("Apagado", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Cull Off
        HLSLINCLUDE
        #include "OruComun.hlsl"
        TEXTURE2D(_Detalle); SAMPLER(sampler_Detalle);
        TEXTURE2D(_DetalleNormal); SAMPLER(sampler_DetalleNormal);
        CBUFFER_START(UnityPerMaterial)
            half4 _Tinte, _Borde, _TinteBrillo, _Canto;
            float _Escala;
            half _Fuerza, _Relieve, _Humedad, _Brillo, _Golpe, _Gris, _Disuelve, _Oscurecer;
        CBUFFER_END
        struct Entrada { float4 pos : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; };
        struct Vario { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 normal : TEXCOORD1; half4 color : COLOR; float3 os : TEXCOORD2; half3 nos : TEXCOORD3; half brillo : TEXCOORD4; };
        Vario vert(Entrada v)
        {
            Vario o;
            o.ws = TransformObjectToWorld(v.pos.xyz);
            o.cs = TransformWorldToHClip(o.ws);
            o.normal = TransformObjectToWorldNormal(v.normal);
            o.color = v.color;
            o.os = v.pos.xyz;
            o.nos = v.normal;
            o.brillo = v.uv.x;
            return o;
        }
        float Queda(float3 os) { return OruRuido(os.xy * 2.3 + os.z * 1.7) * 0.65 + OruRuido(os.zy * 6.1 + 3.0) * 0.35 - _Disuelve * 1.08 + 0.02; }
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
            half4 frag(Vario i) : SV_Target
            {
                float q = Queda(i.os);
                clip(q);
                half3 vista = GetWorldSpaceNormalizeViewDir(i.ws);
                half3 n = normalize(i.normal);
                if (dot(n, vista) < 0) n = -n;
                half3 w = pow(abs(normalize(i.nos)), 4.0);
                w /= w.x + w.y + w.z;
                float3 p = i.os / _Escala;
                half4 t = SAMPLE_TEXTURE2D(_Detalle, sampler_Detalle, p.zy) * w.x + SAMPLE_TEXTURE2D(_Detalle, sampler_Detalle, p.xz) * w.y + SAMPLE_TEXTURE2D(_Detalle, sampler_Detalle, p.xy) * w.z;
                half3 a = UnpackNormalScale(SAMPLE_TEXTURE2D(_DetalleNormal, sampler_DetalleNormal, p.zy), _Relieve);
                half3 b = UnpackNormalScale(SAMPLE_TEXTURE2D(_DetalleNormal, sampler_DetalleNormal, p.xz), _Relieve);
                half3 c = UnpackNormalScale(SAMPLE_TEXTURE2D(_DetalleNormal, sampler_DetalleNormal, p.xy), _Relieve);
                half3 bulto = half3(0, a.y, a.x) * w.x + half3(b.x, 0, b.y) * w.y + half3(c.x, c.y, 0) * w.z;
                half3 nm = normalize(n + TransformObjectToWorldDir(bulto + 1e-5) * length(bulto) * _Fuerza);

                half3 color = i.color.rgb * _Tinte.rgb * lerp(1.0, saturate(t.r * 1.5 + 0.12) * 1.25, _Fuerza) * (1.0 - _Oscurecer);
                half canto = pow(1.0 - saturate(dot(n, vista)), 2.6);
                half late = 0.86 + 0.14 * sin(_Time.y * 2.4 + i.ws.x * 0.6 + i.ws.y * 0.8);
                half3 luz = _Borde.rgb * canto + i.color.rgb * i.brillo * _Brillo * _TinteBrillo.rgb * late;
                half g1 = dot(color, half3(0.3, 0.6, 0.1)), g2 = dot(luz, half3(0.3, 0.6, 0.1));
                color = lerp(color, g1.xxx * half3(0.96, 0.98, 1.05), _Gris);
                luz = lerp(luz, g2.xxx, _Gris) * (1.0 - _Oscurecer);
                luz += half3(1.0, 0.5, 0.34) * _Golpe * (0.3 + 0.7 * canto) + _Canto.rgb * exp(-q * 16.0) * step(0.01, _Disuelve);
                return OruIluminar(i.ws, i.cs, nm, color, _Humedad, 1, luz, half3(0, 0, 0), 0, 0);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vertS
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            Vario vertS(Entrada v) { Vario o = vert(v); o.cs = OruPosicionSombra(o.ws, o.normal); return o; }
            half4 frag(Vario i) : SV_Target { clip(Queda(i.os)); return 0; }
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
            half4 frag(Vario i) : SV_Target { clip(Queda(i.os)); return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(Vario i) : SV_Target { clip(Queda(i.os)); return half4(normalize(i.normal), 0); }
            ENDHLSL
        }
    }
}
