// Particulas y brillos: color por vertice, sin luz. _Suma = 1 suma luz (chispas), 0 mezcla (polvo).
Shader "Oru/Particula"
{
    Properties
    {
        _MainTex ("Textura", 2D) = "white" {}
        [HDR] _Color ("Color", Color) = (1,1,1,1)
        _Suma ("Suma luz", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _Profundidad ("Que lo tapen los objetos (4 = si, 8 = no)", Float) = 4
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        ZTest [_Profundidad]
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                half _Suma, _Profundidad;
            CBUFFER_END
            struct Entrada { float4 pos : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Vario { float4 cs : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            Vario vert(Entrada v) { Vario o; o.cs = TransformObjectToHClip(v.pos.xyz); o.color = v.color * _Color; o.uv = TRANSFORM_TEX(v.uv, _MainTex); return o; }
            half4 frag(Vario i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.color;
                return half4(c.rgb * c.a, c.a * (1.0 - _Suma));
            }
            ENDHLSL
        }
    }
}
