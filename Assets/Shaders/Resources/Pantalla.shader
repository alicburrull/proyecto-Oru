// Efecto de pantalla completa de los capítulos 4 a 8 (lo dibuja EfectoPantalla):
// lo que queda bajo el agua se ondula, y en el capítulo 5 el mundo pierde el color salvo alrededor de Oru.
Shader "Oru/Pantalla"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off
        Pass
        {
            Name "Pantalla"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float4 _OruAguaLinea;   // x: altura en pantalla de la superficie, y: fuerza, z: metros por pantalla
            float4 _OruAguaTinte;   // rgb: multiplica lo que está bajo el agua
            float4 _OruGris;        // x: cuánto color se pierde, y: contraste del gris, z: luz del gris, w: grano
            float4 _OruGrisFaro;    // xy: centro en pantalla, z: radio, w: ancho del borde (en altos de pantalla)
            float4 _OruVelo;        // rgb: color, a: cuánto tapa

            float Azar(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = i.texcoord;
                float t = _Time.y;

                // Bajo el agua
                float debajo = saturate((_OruAguaLinea.x - uv.y) * 30.0) * _OruAguaLinea.y;
                float2 onda = float2(sin(uv.y * 38.0 + t * 2.3) + sin(uv.y * 71.0 - t * 1.7) * 0.5, cos(uv.x * 31.0 + t * 1.9)) * 0.0016;
                half3 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, saturate(uv + onda * debajo)).rgb;
                c = lerp(c, c * _OruAguaTinte.rgb, debajo);

                // Sin color: un borde irregular, como tinta que se seca
                if (_OruGris.x > 0.001)
                {
                    float aspecto = _ScreenParams.x / _ScreenParams.y;
                    float2 d = (uv - _OruGrisFaro.xy) * float2(aspecto, 1.0);
                    float an = atan2(d.y, d.x);
                    float borde = sin(an * 5.0 + t * 0.7) * 0.012 + sin(an * 11.0 - t * 1.1) * 0.007;
                    float fuera = smoothstep(_OruGrisFaro.z - _OruGrisFaro.w, _OruGrisFaro.z + _OruGrisFaro.w, length(d) + borde * saturate(_OruGrisFaro.z * 8.0));
                    half g = dot(c, half3(0.30, 0.55, 0.15));
                    half s = saturate((sqrt(max(g, 0.0)) - 0.5) * _OruGris.y + 0.5 + _OruGris.z);
                    half3 gris = (s * s).xxx * half3(0.97, 0.98, 1.0);
                    gris += (Azar(uv * _ScreenParams.xy + frac(t)) - 0.5) * _OruGris.w;
                    c = lerp(c, max(gris, 0.0), fuera * _OruGris.x);
                    float aro = exp(-abs(length(d) + borde - _OruGrisFaro.z) / max(0.004, _OruGrisFaro.w * 0.35)) * step(0.02, _OruGrisFaro.z);
                    c += half3(1.0, 0.72, 0.35) * aro * 0.10 * _OruGris.x;
                }

                c = lerp(c, _OruVelo.rgb, _OruVelo.a);
                return half4(c, 1.0);
            }
            ENDHLSL
        }
    }
}
