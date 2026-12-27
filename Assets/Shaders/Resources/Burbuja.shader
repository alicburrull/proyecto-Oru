// Burbujas del estómago: borde encendido, centro casi transparente y un brillo arriba.
Shader "Oru/Burbuja"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (0.75,1.3,0.3,1)
        _Dentro ("Opacidad del centro", Range(0,1)) = 0.12
        _Tiembla ("Temblor", Range(0,0.2)) = 0.05
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+30" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "OruComun.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Dentro, _Tiembla;
            CBUFFER_END
            struct Entrada { float4 pos : POSITION; float3 normal : NORMAL; };
            struct Vario { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 normal : TEXCOORD1; };

            Vario vert(Entrada v)
            {
                Vario o;
                float t = _Time.y * 3.0 + unity_ObjectToWorld._m03 * 1.7;
                v.pos.xyz *= 1.0 + _Tiembla * (sin(t + v.pos.y * 3.0) * float3(1, -1, 1) + 0.5 * sin(t * 1.7 + v.pos.x * 4.0));
                o.ws = TransformObjectToWorld(v.pos.xyz);
                o.cs = TransformWorldToHClip(o.ws);
                o.normal = TransformObjectToWorldNormal(v.normal);
                return o;
            }

            half4 frag(Vario i) : SV_Target
            {
                half3 n = normalize(i.normal);
                half3 v = GetWorldSpaceNormalizeViewDir(i.ws);
                half borde = pow(1.0 - saturate(dot(n, v)), 2.2);
                half brillo = smoothstep(0.93, 0.97, dot(n, normalize(half3(-0.45, 0.65, -0.6)))) + 0.35 * smoothstep(0.95, 0.985, dot(n, normalize(half3(0.5, -0.5, -0.7))));
                half a = saturate(_Dentro + borde * 0.95 + brillo);
                return half4(_Color.rgb * (0.35 + borde) + brillo, a);
            }
            ENDHLSL
        }
    }
}
