using UnityEngine;

/// <summary>
/// Algo que flota y sube y baja con la marea, entre dos topes. Sirve de plataforma y también de tapón:
/// con el agua alta puede cerrar un paso y con el agua baja dejarlo libre.
/// </summary>
public class FlotaMarea : PlataformaMovil
{
    [Tooltip("Lo que asoma del agua (la parte que se pisa está en el origen)")]
    public float asoma = 0.35f;
    [Tooltip("Altura del suelo donde se queda apoyado sin agua, y techo contra el que se para")]
    public float minimo = -50f;
    public float maximo = 200f;
    public float hundimiento = 0.35f;

    private float y, hundido, ladeo, contacto = -10f, contactoX;
    private bool puesta;

    protected override Vector3 Destino(float t)
    {
        Marea m = Marea.En(origen.x, origen.y);
        float quiere = m != null ? m.Altura + asoma + Mathf.Sin(t * 1.3f + origen.x) * 0.07f : origen.y;
        quiere = Mathf.Clamp(quiere, minimo, maximo);
        if (!puesta) { y = quiere; puesta = true; }
        y = Mathf.MoveTowards(y, quiere, 6f * Time.fixedDeltaTime);

        bool encima = t - contacto < 0.12f;
        hundido = Mathf.MoveTowards(hundido, encima && y > minimo + 0.1f ? hundimiento : 0f, 0.9f * Time.fixedDeltaTime);
        ladeo = Mathf.Lerp(ladeo, encima && y > minimo + 0.1f ? Mathf.Clamp((origen.x - contactoX) * 3.5f, -5f, 5f) : 0f, Time.fixedDeltaTime * 3f);
        return new Vector3(origen.x, Mathf.Max(minimo, y - hundido), origen.z);
    }

    protected override Quaternion Giro(float t)
    {
        float flota = y > minimo + 0.1f ? 1f : 0f;
        return Quaternion.Euler(0f, 0f, ladeo + Mathf.Sin(t * 1.1f + origen.x * 2f) * 1.3f * flota);
    }

    void OnCollisionStay(Collision c)
    {
        if (!c.gameObject.CompareTag("Player") || c.contactCount == 0 || c.GetContact(0).normal.y > -0.5f) return;
        contacto = Time.fixedTime;
        contactoX = c.transform.position.x;
    }
}
