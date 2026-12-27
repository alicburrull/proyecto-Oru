// El Penúltimo: apenas se ve entre latido y latido (_OruLatido lo mueve LatidoCorazon); los ojos, siempre.
// Las grietas de la máscara se calculan sobre la propia pieza, así que no hace falta textura.
Shader "Oru/Penultimo"
{
    Properties
    {
        _Color ("Color", Color) = (0.2,0.14,0.3,1)
        _Mancha ("Color de las manchas", Color) = (0.12,0.08,0.2,1)
        _Escala ("Tamano de manchas y grietas", Float) = 2.4
        _Grietas ("Grietas", Range(0,1)) = 0
        _Humedad ("Brillo", Range(0,1)) = 0.45
        _Vertices ("Usa el color de los vertices", Range(0,1)) = 0
        [HDR] _Luz ("Luz propia (no se apaga)", Color) = (0,0,0,1)
        [HDR] _Borde ("Luz del borde con el latido", Color) = (0.55,0.35,0.9,1)
        _Minimo ("Lo que se ve entre latidos", Range(0,1)) = 0.05
        _Golpe ("Destello al recibir un golpe", Range(0,1)) = 0
        _Descubierto ("Se ve aunque no haya latido", Range(0,1)) = 0
        _Brillo ("Fuerza de la luz propia", Range(0,6)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "OruComun.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Color, _Mancha, _Luz, _Borde;
            float _Escala;
            half _Grietas, _Humedad, _Vertices, _Minimo, _Golpe, _Descubierto, _Brillo;
        CBUFFER_END
        float _OruLatido;
        struct Entrada { float4 pos : POSITION; float3 normal : NORMAL; half4 color : COLOR; };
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
            struct Vario { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 normal : TEXCOORD1; float3 local : TEXCOORD2; half4 color : COLOR; };
            Vario vert(Entrada v)
            {
                Vario o; o.ws = TransformObjectToWorld(v.pos.xyz); o.cs = TransformWorldToHClip(o.ws); o.normal = TransformObjectToWorldNormal(v.normal); o.local = v.pos.xyz; o.color = v.color; return o;
            }
            float3 Azar(float3 p) { p = float3(dot(p, float3(127.1, 311.7, 74.7)), dot(p, float3(269.5, 183.3, 246.1)), dot(p, float3(113.5, 271.9, 124.6))); return frac(sin(p) * 43758.5453); }
            float Ruido3(float3 p) { return OruRuido(p.xy + p.z * 3.7) * 0.5 + OruRuido(p.yz * 1.3 + p.x * 2.1) * 0.5; }
            // Distancia al borde entre celdas: de ahí salen las grietas
            float Celdas(float3 p)
            {
                float3 c = floor(p), f = frac(p); float a = 9, b = 9;
                for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++)
                {
                    float3 g = float3(x, y, z), r = g + Azar(c + g) - f; float d = dot(r, r);
                    if (d < a) { b = a; a = d; } else if (d < b) b = d;
                }
                return sqrt(b) - sqrt(a);
            }
            half4 frag(Vario i) : SV_Target
            {
                half3 n = normalize(i.normal);
                float3 p = i.local * _Escala;
                half m = smoothstep(0.35, 0.68, Ruido3(p * 1.1));
                half3 albedo = lerp(_Mancha.rgb, _Color.rgb, m);
                albedo = lerp(albedo, i.color.rgb * 2.0, _Vertices);
                #if defined(SHADER_API_MOBILE)
                #else
                if (_Grietas > 0.0)
                {
                    float3 q = p + 0.35 * (Ruido3(p * 2.3) - 0.5);
                    half raja = (1.0 - smoothstep(0.012, 0.05, Celdas(q * 0.9))) * smoothstep(0.42, 0.58, Ruido3(p * 0.6 + 4.0));
                    albedo *= 1.0 - raja * _Grietas * 0.95;
                }
                #endif
                half3 v = GetWorldSpaceNormalizeViewDir(i.ws);
                half canto = pow(1.0 - saturate(dot(n, v)), 2.5);
                half ve = lerp(_Minimo, 1.0, saturate(max(_OruLatido * 1.4, _Descubierto)));
                half4 c = OruIluminar(i.ws, i.cs, n, albedo, _Humedad, 1, 0, half3(0, 0, 0), 0, 0);
                c.rgb = (c.rgb + _Borde.rgb * canto) * ve + _Luz.rgb * _Brillo + half3(0.9, 0.4, 0.7) * _Golpe * (0.25 + canto);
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
