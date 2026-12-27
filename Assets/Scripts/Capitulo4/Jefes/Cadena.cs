using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Un cuerpo largo que sigue a su cabeza (la serpiente y el gusano). Guarda por dónde ha pasado la cabeza
/// y coloca cada tramo a su distancia sobre ese rastro.
/// </summary>
public class Cadena
{
    private readonly List<Vector3> rastro = new List<Vector3>();
    private readonly float largo;

    public Vector3 Cabeza => rastro[rastro.Count - 1];

    public Cadena(float metros) { largo = metros; }

    /// <summary>Empieza de nuevo con el cuerpo recto detrás de la cabeza.</summary>
    public void Reiniciar(Vector3 cabeza, Vector3 haciaLaCola)
    {
        rastro.Clear();
        Vector3 d = haciaLaCola.normalized;
        for (float s = largo + 3f; s > 0f; s -= 1f) rastro.Add(cabeza + d * s);
        rastro.Add(cabeza);
    }

    public void Avanzar(Vector3 p)
    {
        int n = rastro.Count;
        if (n > 1 && (p - rastro[n - 2]).sqrMagnitude < 0.05f) rastro[n - 1] = p;
        else rastro.Add(p);
        if (rastro.Count > 900) rastro.RemoveRange(0, 300);
    }

    /// <summary>Coloca los tramos: x local hacia la cabeza, y local hacia "arriba".</summary>
    public void Colocar(IList<Transform> tramos, float primero, float paso, Vector3 arriba)
    {
        int i = rastro.Count - 1;
        float hecho = 0f;
        for (int k = 0; k < tramos.Count; k++)
        {
            float quiere = primero + paso * k;
            while (i > 0)
            {
                float l = (rastro[i] - rastro[i - 1]).magnitude;
                if (hecho + l >= quiere) break;
                hecho += l;
                i--;
            }
            if (i <= 0) { tramos[k].position = rastro[0]; continue; }
            Vector3 a = rastro[i], b = rastro[i - 1], d = a - b;
            float m = d.magnitude;
            tramos[k].position = Vector3.Lerp(a, b, m > 0.0001f ? (quiere - hecho) / m : 0f);
            if (m > 0.0001f) Orientar(tramos[k], d, arriba, 14f);
        }
    }

    public static void Orientar(Transform t, Vector3 adelante, Vector3 arriba, float rapidez)
    {
        Vector3 z = Vector3.Cross(adelante, arriba);
        if (z.sqrMagnitude < 0.0004f * adelante.sqrMagnitude) return;
        Quaternion q = Quaternion.LookRotation(z, Vector3.Cross(z, adelante));
        t.rotation = Quaternion.Slerp(t.rotation, q, 1f - Mathf.Exp(-rapidez * Time.deltaTime));
    }

    /// <summary>Punto de una curva suave que pasa por todos los puntos. u va de 0 a puntos-1.</summary>
    public static Vector3 Curva(IList<Vector3> p, float u)
    {
        int n = p.Count, i = Mathf.Clamp((int)u, 0, n - 2);
        float t = u - i;
        Vector3 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Mathf.Min(n - 1, i + 2)];
        return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
    }
}
