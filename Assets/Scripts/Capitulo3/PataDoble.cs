using UnityEngine;

/// <summary>Coloca una pata de dos piezas (muslo y caña, dibujadas a lo largo de su eje X y de 1 m) entre la cadera y el pie.</summary>
public static class PataDoble
{
    public static void Poner(Transform muslo, Transform cana, Vector3 cadera, Vector3 pie, float a, float b, Vector3 haciaRodilla)
    {
        Vector3 d = pie - cadera;
        float l = Mathf.Clamp(d.magnitude, Mathf.Abs(a - b) + 0.01f, a + b - 0.01f);
        Vector3 n = d.sqrMagnitude > 0.0001f ? d.normalized : Vector3.down;
        // Cuánto avanza la rodilla sobre la línea cadera-pie, y cuánto se separa
        float x = (l * l + a * a - b * b) / (2f * l), y = Mathf.Sqrt(Mathf.Max(0f, a * a - x * x));
        Vector3 fuera = haciaRodilla - n * Vector3.Dot(haciaRodilla, n);
        fuera = fuera.sqrMagnitude > 0.0001f ? fuera.normalized : Vector3.up;
        Vector3 rodilla = cadera + n * x + fuera * y;
        Vector3 punta = rodilla + (cadera + n * l - rodilla).normalized * b;
        Tramo(muslo, cadera, rodilla, a);
        Tramo(cana, rodilla, punta, b);
    }

    static void Tramo(Transform t, Vector3 de, Vector3 hasta, float largo)
    {
        Vector3 d = hasta - de;
        t.position = de;
        t.rotation = Quaternion.LookRotation(d, Vector3.up) * Quaternion.Euler(0f, -90f, 0f);
        Vector3 e = t.localScale;
        float padre = t.parent != null ? t.parent.lossyScale.x : 1f;
        t.localScale = new Vector3(largo / Mathf.Max(0.0001f, padre), e.y, e.z);
    }
}
