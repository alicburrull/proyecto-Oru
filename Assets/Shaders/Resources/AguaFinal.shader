// Agua invisible del final: solo se ve cuando Oru pisa. Cada pisada dibuja anillos y
// descubre durante un instante su reflejo. Se suma sobre el fondo negro (Blend One One).
Shader "Oru/AguaFinal"
{
    Properties
    {
        _Reflejo ("Reflejo (camara espejo)", 2D) = "black" {}
        _Presencia ("Presencia", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        ZTest LEqual
        Blend One One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            #define MAX_ONDAS 16

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 mundo : TEXCOORD0; };

            sampler2D _Reflejo;
            float _Presencia;
            float _Reloj;
            float _NumOndas;
            float4 _Ondas[MAX_ONDAS];      // x, z, instante, intensidad
            float4x4 _MatrizReflejo;       // mundo -> recorte de la camara espejo

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.mundo = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float2 pendiente = 0;
                float brillo = 0;
                float oculto = 1;

                for (int k = 0; k < MAX_ONDAS; k++)
                {
                    float4 onda = _Ondas[k];
                    float edad = _Reloj - onda.z;
                    if (k >= _NumOndas || edad <= 0 || edad > 2.4) continue;

                    float2 d = i.mundo.xz - onda.xy;
                    float r = length(d) + 1e-4;
                    float2 dir = d / r;
                    float entrada = min(1, edad / 0.05);

                    // Anillos que se abren desde el pie
                    float frente = 1.05 * edad * (onda.w > 1 ? 1.5 : 1.0);
                    float ancho = (r - frente * 0.72) / (0.14 + 0.40 * edad);
                    float anillo = cos((r - frente) * 6.2831853 / (0.20 + 0.08 * edad))
                                 * exp(-ancho * ancho) * exp(-1.5 * edad) * entrada * onda.w;

                    // Temblor general de la superficie, que ondula el reflejo
                    float temblor = sin(r * 11.4 - edad * 11.0) * exp(-1.8 * edad) * entrada * 0.55;

                    pendiente += dir * (anillo + temblor);
                    float cresta = max(anillo, 0);
                    brillo += cresta * cresta * (0.6 + 0.4 * (dir.y * 0.6 - dir.x * 0.5));

                    // Zona donde asoma el reflejo: alargada hacia la camara y muy breve
                    float2 e = float2(d.x, d.y < 0 ? d.y * 0.27 : d.y);
                    float zona = 1 - smoothstep(0.45, 2.0 + 0.5 * edad, length(e));
                    oculto *= 1 - zona * min(1, edad / 0.06) * exp(-2.5 * edad) * 0.95;
                }

                float3 p = i.mundo + float3(pendiente.x * 0.13, 0, pendiente.y * 0.40);
                float4 recorte = mul(_MatrizReflejo, float4(p, 1));
                float2 uv = recorte.xy / max(recorte.w, 0.01) * 0.5 + 0.5;
                float3 reflejo = tex2D(_Reflejo, uv).rgb * (1 - oculto) * 0.80;

                float3 color = reflejo + brillo * float3(0.64, 0.82, 0.95) * 0.85;
                return float4(color * _Presencia, 0);
            }
            ENDCG
        }
    }
}
