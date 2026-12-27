// Cuerpo de los jefes del gusano. El color de cada zona va en los vértices (RGB, a la mitad) y A dice cuánto brilla.
// Con _Textura a 1 se mezcla con la textura de carne (tono y venas) usando los UV del modelo.
// _Golpe lo enciende JefeSala cuando Oru acierta; _Brillo, las zonas que se pueden golpear.
Shader "Oru/Jefe"
{
    Properties
    {
        [NoScaleOffset] _CarneMap ("Carne: tono (RGB) y venas (A)", 2D) = "gray" {}
        [NoScaleOffset][Normal] _CarneNormal ("Carne: relieve", 2D) = "bump" {}
        _Escala ("Repeticiones de la textura", Float) = 1
        _Textura ("Cuanto manda la textura", Range(0,1)) = 1
        _Oscuro ("Color de los pliegues", Color) = (0.42,0.13,0.15,1)
        _Claro ("Color de los relieves", Color) = (0.80,0.40,0.35,1)
        [HDR] _Vena ("Venas encendidas", Color) = (1.2,0.25,0.12,1)
        [HDR] _Borde ("Luz en los bordes", Color) = (0.5,0.12,0.07,1)
        _Relieve ("Fuerza del relieve", Range(0,2)) = 1
        _Humedad ("Brillo humedo", Range(0,1)) = 0.6
        _Brillo ("Zonas que brillan", Range(0,8)) = 1
        [HDR] _TinteBrillo ("Color de lo que brilla", Color) = (1,1,1,1)
        _Golpe ("Destello al recibir un golpe", Range(0,1)) = 0
        _Oscurecer ("Apagado", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Caras", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Cull [_Cull]

        HLSLINCLUDE
        #include "OruComun.hlsl"
        TEXTURE2D(_CarneMap); SAMPLER(sampler_CarneMap);
        TEXTURE2D(_CarneNormal); SAMPLER(sampler_CarneNormal);
        CBUFFER_START(UnityPerMaterial)
            half4 _Oscuro, _Claro, _Vena, _Borde, _TinteBrillo;
            float _Escala;
            half _Textura, _Relieve, _Humedad, _Brillo, _Golpe, _Oscurecer, _Cull;
        CBUFFER_END
        float _OruLatido;
        struct Entrada { float4 pos : POSITION; float3 normal : NORMAL; float4 tangente : TANGENT; float2 uv : TEXCOORD0; half4 color : COLOR; };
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

            struct Vario { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 normal : TEXCOORD1; float4 tangente : TEXCOORD2; float2 uv : TEXCOORD3; half4 color : COLOR; };

            Vario vert(Entrada v)
            {
                Vario o;
                o.ws = TransformObjectToWorld(v.pos.xyz);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.tangente = float4(TransformObjectToWorldDir(v.tangente.xyz), v.tangente.w);
                o.cs = TransformWorldToHClip(o.ws);
                o.uv = v.uv * _Escala;
                o.color = v.color;
                return o;
            }

            half4 frag(Vario i, half cara : VFACE) : SV_Target
            {
                half3 n = normalize(i.normal) * (cara >= 0 ? 1 : -1);
                half4 t = SAMPLE_TEXTURE2D(_CarneMap, sampler_CarneMap, i.uv);
                half3 b = UnpackNormalScale(SAMPLE_TEXTURE2D(_CarneNormal, sampler_CarneNormal, i.uv), _Relieve * _Textura);
                half3 tg = normalize(i.tangente.xyz + 1e-4), bt = cross(n, tg) * i.tangente.w;
                half3 nm = normalize(tg * b.x + bt * b.y + n * max(b.z, 0.2));

                half3 zona = i.color.rgb * 2.0;
                half3 carne = lerp(_Oscuro.rgb, _Claro.rgb, saturate(t.r * 1.15 - 0.08));
                half3 albedo = lerp(half3(1, 1, 1), carne, _Textura) * zona * (1.0 - _Oscurecer);

                half3 v = GetWorldSpaceNormalizeViewDir(i.ws);
                half canto = pow(1.0 - saturate(dot(n, v)), 2.5);
                half late = 0.3 + 0.12 * sin(_Time.y * 2.0 - i.ws.x * 0.3 - i.ws.y * 0.3) + 1.2 * _OruLatido;
                half3 luz = _Borde.rgb * canto * (0.6 + 0.5 * _OruLatido) + _Vena.rgb * t.a * late * _Textura;
                luz += zona * i.color.a * _Brillo * _TinteBrillo.rgb;
                luz *= 1.0 - _Oscurecer;
                luz += half3(0.95, 0.42, 0.28) * _Golpe * (0.3 + 0.7 * canto);

                return OruIluminar(i.ws, i.cs, nm, albedo, _Humedad, 1, luz, half3(0, 0, 0), 0, 0);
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
            Vario vert(Entrada v) { Vario o; o.normal = TransformObjectToWorldNormal(v.normal); o.cs = TransformObjectToHClip(v.pos.xyz); return o; }
            half4 frag(Vario i) : SV_Target { return half4(normalize(i.normal), 0); }
            ENDHLSL
        }
    }
}
