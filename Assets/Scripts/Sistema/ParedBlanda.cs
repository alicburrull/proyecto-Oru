using UnityEngine;

/// <summary>
/// Pared donde Oru puede clavar la espada fuera del gusano: corteza, tierra o carne, según el material del nivel que se le ponga.
/// El dibujo se hace solo a partir de "tamano" (también en el editor) y lleva las venas encendidas para distinguirla del resto.
/// El objeto va en el suelo, en el centro de la base; con "cuelga", en el techo.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider))]
public class ParedBlanda : MonoBehaviour
{
    [Tooltip("Ancho y alto en metros")]
    public Vector2 tamano = new Vector2(2f, 8f);
    [Tooltip("Baja desde el techo en vez de subir desde el suelo")]
    public bool cuelga = false;
    [Tooltip("Cuánto más brillan las venas que en el resto del nivel")]
    public float brilloVenas = 1.5f;

    // El terreno de los niveles va de z = -1,6 a z = 4
    private const float Delante = -1.5f, Detras = 3.9f, Anillo = 0.45f;
    private const int Lados = 36;

    private Mesh malla;
    private bool cambiada;
    private static readonly int Vena = Shader.PropertyToID("_Vena"), Borde = Shader.PropertyToID("_Borde");

    void OnEnable()
    {
        Construir();
    }

    void OnDisable()
    {
        if (malla == null) return;
        if (Application.isPlaying) Destroy(malla);
        else DestroyImmediate(malla);
        malla = null;
    }

    void OnValidate()
    {
        cambiada = true;
    }

    void Update()
    {
        if (cambiada) Construir();
    }

    void Construir()
    {
        cambiada = false;
        float alto = Mathf.Max(1f, tamano.y), medio = Mathf.Max(0.4f, tamano.x * 0.5f), sentido = cuelga ? -1f : 1f;

        BoxCollider caja = GetComponent<BoxCollider>();
        caja.center = new Vector3(0f, sentido * alto * 0.5f, (Delante + Detras) * 0.5f);
        caja.size = new Vector3(medio * 2f, alto, Detras - Delante);

        if (malla == null) malla = new Mesh { name = "ParedBlanda", hideFlags = HideFlags.DontSave };
        malla.Clear();

        int anillos = Mathf.Max(3, Mathf.CeilToInt(alto / Anillo)), fila = Lados + 1, n = fila * (anillos + 1);
        Vector3[] v = new Vector3[n + 1];
        Color[] c = new Color[n + 1];
        int[] tri = new int[anillos * Lados * 6 + Lados * 3];
        float profundo = (Detras - Delante) * 0.5f, centroZ = (Delante + Detras) * 0.5f, semilla = transform.position.x * 0.37f + transform.position.y * 0.21f;

        for (int j = 0; j <= anillos; j++)
        {
            float k = j / (float)anillos, y = k * alto;
            // La punta se redondea en los últimos 35 centímetros
            float punta = Mathf.Clamp01((alto - y) / 0.35f), encoge = 0.3f * (1f - Mathf.Sqrt(1f - (1f - punta) * (1f - punta)));
            for (int i = 0; i <= Lados; i++)
            {
                // Empieza por detrás, para que la costura no se vea
                float a = (i / (float)Lados + 0.25f) * Mathf.PI * 2f, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                // Rectángulo de esquinas redondas: los costados quedan planos, que es donde se clava la espada
                float x = Mathf.Sign(ca) * Mathf.Pow(Mathf.Abs(ca), 0.35f), z = Mathf.Sign(sa) * Mathf.Pow(Mathf.Abs(sa), 0.35f);
                float bulto = (Mathf.PerlinNoise(semilla + x * 1.3f + 7f, y * 0.7f + z * 1.1f + 3f) - 0.5f) * 0.22f;
                float ex = Mathf.Max(0.1f, medio - encoge + bulto * 0.6f), ez = Mathf.Max(0.1f, profundo - encoge + bulto);
                int q = j * fila + i;
                v[q] = new Vector3(x * ex, sentido * y, centroZ + z * ez);
                // R: lo hondo que está. G: hueso. B: variación de tono. A: cuánto late (quieta donde se junta con el nivel y donde se pisa)
                c[q] = new Color(0.12f * (1f - Mathf.Clamp01(y / 0.6f)), 0f, Mathf.PerlinNoise(semilla + y * 0.5f, x * 0.9f + z), 0.5f * Mathf.Sin(k * Mathf.PI));
            }
        }
        v[n] = new Vector3(0f, sentido * alto, centroZ);
        c[n] = new Color(0f, 0f, 0.5f, 0f);

        int t = 0;
        for (int j = 0; j < anillos; j++)
        {
            for (int i = 0; i < Lados; i++)
            {
                int a = j * fila + i, b = a + fila;
                Cara(tri, ref t, a, b, a + 1);
                Cara(tri, ref t, a + 1, b, b + 1);
            }
        }
        for (int i = 0; i < Lados; i++) Cara(tri, ref t, n, anillos * fila + i + 1, anillos * fila + i);

        malla.vertices = v;
        malla.colors = c;
        malla.triangles = tri;
        malla.RecalculateNormals();
        malla.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = malla;

        MeshRenderer r = GetComponent<MeshRenderer>();
        Material m = r.sharedMaterial;
        if (m == null || !m.HasProperty(Vena)) return;
        MaterialPropertyBlock bloque = new MaterialPropertyBlock();
        r.GetPropertyBlock(bloque);
        bloque.SetColor(Vena, m.GetColor(Vena) * brilloVenas);
        bloque.SetColor(Borde, m.GetColor(Borde) * (0.5f + 0.5f * brilloVenas));
        r.SetPropertyBlock(bloque);
    }

    /// <summary>Colgando, la malla está del revés: se cambia el orden para que se siga viendo por fuera.</summary>
    void Cara(int[] tri, ref int t, int a, int b, int c)
    {
        tri[t++] = a;
        tri[t++] = cuelga ? c : b;
        tri[t++] = cuelga ? b : c;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.75f, 0.3f);
        Gizmos.DrawWireCube(transform.position + new Vector3(0f, (cuelga ? -0.5f : 0.5f) * tamano.y, 1.2f), new Vector3(tamano.x, tamano.y, 5.4f));
    }
}
