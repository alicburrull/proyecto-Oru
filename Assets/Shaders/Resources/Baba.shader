// Baba del Indigesto: gelatina que deja ver lo que lleva dentro, con el borde más opaco, brillos y temblor.
Shader "Oru/Baba"
{
    Properties
    {
        _Dentro ("Color del centro", Color) = (0.55,0.85,0.18,1)
        _Fuera ("Color del borde", Color) = (0.22,0.52,0.10,1)
        [HDR] _Luz ("Luz propia", Color) = (0.10,0.22,0.02,1)
        _Opaco ("Opacidad del centro", Range(0,1)) = 0.36
        _Tiembla ("Temblor", Range(0,0.4)) = 0.10
        _Golpe ("Destello al recibir un golpe", Range(0,1)) = 0
        _Fundir ("Desaparecer", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "OruComun.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Dentro, _Fuera, _Luz;
                half _Opaco, _Tiembla, _Golpe, _Fundir;
            CBUFFER_END
            struct Entrada { float4 pos : POSITION; float3 normal : NORMAL; };
            struct Vario { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 normal : TEXCOORD1; };

            Vario vert(Entrada v)
            {
                Vario o;
                o.normal = TransformObjectToWorldNormal(v.normal);
                float3 w = TransformObjectToWorld(v.pos.xyz);
                float t = _Time.y;
                float onda = sin(t * 2.3 + w.x * 0.9 + w.y * 0.7) * 0.6 + sin(t * 3.7 - w.x * 1.7 + w.y * 1.9 + w.z) * 0.4;
                w += o.normal * onda * _Tiembla;
                o.ws = w;
                o.cs = TransformWorldToHClip(w);
                return o;
            }

            half4 frag(Vario i) : SV_Target
            {
                half3 n = normalize(i.normal);
                n = normalize(n + 0.12 * half3(sin(i.ws.x * 3.1 + _Time.y), sin(i.ws.y * 2.7 - _Time.y * 1.3), 0));
                half3 v = GetWorldSpaceNormalizeViewDir(i.ws);
                half borde = pow(1.0 - saturate(dot(n, v)), 1.8);
                Light sol = GetMainLight();
                half luz = 0.55 + 0.45 * dot(n, sol.direction);
                half brillo = smoothstep(0.955, 0.985, dot(n, normalize(half3(-0.45, 0.65, -0.6)))) * 0.9 + 0.3 * smoothstep(0.95, 0.99, dot(n, normalize(half3(0.55, 0.1, -0.8))));
                half nube = OruRuido(i.ws.xy * 0.8 + _Time.y * 0.12);
                half3 c = lerp(_Dentro.rgb, _Fuera.rgb, borde) * (luz * sol.color + 0.35) * (0.85 + 0.3 * nube) + _Luz.rgb * (0.6 + borde);
                c += brillo + half3(0.8, 1.0, 0.5) * _Golpe * (0.25 + borde);
                half a = saturate(lerp(_Opaco, 0.95, borde) + brillo + 0.12 * nube) * (1.0 - _Fundir);
                return half4(c, a);
            }
            ENDHLSL
        }
    }
}
