// Plantas, piedras y cristales de Decorado.fbx. El color va en los vertices, el alfa dice cuanto se mece
// con el viento y la coordenada U cuanto brilla por si mismo.
Shader "Oru/Decorado"
{
    Properties
    {
        _Tinte ("Tinte", Color) = (1,1,1,1)
        _Viento ("Viento", Range(0, 1)) = 0.35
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
            half _Viento, _Brillo, _Suavidad, _FrenteFuerza, _FondoFuerza;
        CBUFFER_END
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
                half3 n = normalize(i.normal);
                if (dot(n, GetWorldSpaceNormalizeViewDir(i.ws)) < 0) n = -n;
                n = normalize(lerp(n, half3(0, 1, 0), i.color.a * 0.55)); // las hojas cogen la luz del suelo
                half3 color = i.color.rgb * _Tinte.rgb;
                half late = 0.85 + 0.15 * sin(_Time.y * 1.7 + i.ws.x * 0.8);
                return OruIluminar(i.ws, i.cs, n, color, _Suavidad, 1, color * i.brillo * _Brillo * late, _FondoColor.rgb, _FrenteFuerza, _FondoFuerza);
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
            float4 vert(Entrada v) : SV_POSITION { return OruPosicionSombra(Mecer(TransformObjectToWorld(v.pos.xyz), v.color.a), TransformObjectToWorldNormal(v.normal)); }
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
            float4 vert(Entrada v) : SV_POSITION { return TransformWorldToHClip(Mecer(TransformObjectToWorld(v.pos.xyz), v.color.a)); }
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
            Vario vert(Entrada v) { Vario o; o.cs = TransformWorldToHClip(Mecer(TransformObjectToWorld(v.pos.xyz), v.color.a)); o.normal = TransformObjectToWorldNormal(v.normal); return o; }
            half4 frag(Vario i) : SV_Target { return half4(normalize(i.normal), 0); }
            ENDHLSL
        }
    }
}
