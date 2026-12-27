using UnityEngine;

/// <summary>
/// Malla de una masa de agua: el frente (UV.y = metros bajo la superficie) y la superficie (UV.x = 1).
/// El origen está en la superficie, en el centro.
/// </summary>
public static class MallaAgua
{
    public const float Frente = -0.35f, Fondo = 4.6f;

    public static Mesh Crear(float ancho, float profundidad)
    {
        int n = Mathf.Max(2, Mathf.CeilToInt(ancho / 0.6f));
        Vector3[] v = new Vector3[(n + 1) * 6];
        Vector2[] uv = new Vector2[v.Length];
        int[] tri = new int[n * 24];
        for (int i = 0; i <= n; i++)
        {
            float x = -ancho * 0.5f + ancho * i / n;
            Poner(v, uv, i * 6, new Vector3(x, 0f, Frente), 0f, 0f);
            Poner(v, uv, i * 6 + 1, new Vector3(x, -1f, Frente), 0f, 1f);
            Poner(v, uv, i * 6 + 2, new Vector3(x, -profundidad, Frente), 0f, profundidad);
            Poner(v, uv, i * 6 + 3, new Vector3(x, 0f, Frente), 1f, 0f);
            Poner(v, uv, i * 6 + 4, new Vector3(x, 0f, 1.5f), 1f, 0f);
            Poner(v, uv, i * 6 + 5, new Vector3(x, 0f, Fondo), 1f, 0f);
        }

        int k = 0;
        for (int i = 0; i < n; i++)
        {
            foreach (int f in new[] { 0, 1, 3, 4 })
            {
                int a = i * 6 + f, b = a + 6;
                tri[k++] = a; tri[k++] = b; tri[k++] = a + 1;
                tri[k++] = b; tri[k++] = b + 1; tri[k++] = a + 1;
            }
        }

        Mesh m = new Mesh { name = "Agua" };
        if (v.Length > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.vertices = v;
        m.uv = uv;
        m.triangles = tri;
        m.RecalculateBounds();
        Bounds caja = m.bounds;
        caja.Expand(1f);
        m.bounds = caja;
        return m;
    }

    static void Poner(Vector3[] v, Vector2[] uv, int i, Vector3 p, float arriba, float hondo)
    {
        v[i] = p;
        uv[i] = new Vector2(arriba, hondo);
    }
}
