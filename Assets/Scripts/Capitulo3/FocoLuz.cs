using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Un sitio del que sale luz de verdad para las raíces, las setas y las sombras del bosque enterrado:
/// la cáscara de Oru cuando la enciende y los capullos que ha despertado.
/// Todo lo que reacciona a la luz pregunta con FocoLuz.En(punto).
/// </summary>
public class FocoLuz : MonoBehaviour
{
    private static readonly List<FocoLuz> todos = new List<FocoLuz>();

    [Tooltip("Metros a los que llega")]
    public float radio = 6f;
    [Tooltip("0-1. Por debajo de 0,35 no cuenta como encendido")]
    public float fuerza = 1f;

    public bool Encendido => isActiveAndEnabled && fuerza > 0.35f;

    void OnEnable() { todos.Add(this); }
    void OnDisable() { todos.Remove(this); }

    /// <summary>Le da la luz a este punto. Con margen positivo hay que estar algo más cerca.</summary>
    public static bool En(Vector2 p, float margen = 0f)
    {
        foreach (FocoLuz f in todos)
        {
            if (f.Encendido && Vector2.Distance(p, f.transform.position) < f.radio - margen) return true;
        }
        return false;
    }

    /// <summary>Le da la luz a algún punto de este tramo.</summary>
    public static bool EnTramo(Vector2 a, Vector2 b, float margen = 0f)
    {
        Vector2 d = b - a;
        float l = Mathf.Max(0.0001f, d.sqrMagnitude);
        foreach (FocoLuz f in todos)
        {
            if (!f.Encendido) continue;
            Vector2 c = f.transform.position;
            float t = Mathf.Clamp01(Vector2.Dot(c - a, d) / l);
            if (Vector2.Distance(c, a + d * t) < f.radio - margen) return true;
        }
        return false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, radio);
    }
}
