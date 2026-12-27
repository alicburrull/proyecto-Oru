using UnityEngine;

/// <summary>Curva suave que pasa por varios puntos y se recorre en metros. Se alarga en línea recta por los dos extremos.</summary>
public class Recorrido
{
    public float Largo { get; private set; }

    private readonly Vector3[] p;
    private readonly float[] metros;

    public Recorrido(params Vector3[] puntos)
    {
        const int trozos = 14;
        int n = (puntos.Length - 1) * trozos + 1;
        p = new Vector3[n];
        metros = new float[n];
        for (int i = 0; i < n; i++)
        {
            int k = Mathf.Min(i / trozos, puntos.Length - 2);
            float t = (i - k * trozos) / (float)trozos;
            Vector3 a = puntos[Mathf.Max(0, k - 1)], b = puntos[k], c = puntos[k + 1], d = puntos[Mathf.Min(puntos.Length - 1, k + 2)];
            p[i] = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
            if (i > 0) metros[i] = metros[i - 1] + Vector3.Distance(p[i], p[i - 1]);
        }
        Largo = metros[n - 1];
    }

    public Vector3 Punto(float m)
    {
        int n = p.Length;
        if (m <= 0f) return p[0] + (p[0] - p[1]).normalized * -m;
        if (m >= Largo) return p[n - 1] + (p[n - 1] - p[n - 2]).normalized * (m - Largo);
        int a = 0, b = n - 1;
        while (b - a > 1)
        {
            int c = (a + b) / 2;
            if (metros[c] <= m) a = c; else b = c;
        }
        return Vector3.Lerp(p[a], p[b], Mathf.InverseLerp(metros[a], metros[b], m));
    }
}
