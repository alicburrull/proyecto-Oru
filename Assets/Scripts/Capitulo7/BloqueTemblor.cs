using System.Collections;
using UnityEngine;

/// <summary>
/// Trozo de tierra partido por el terremoto. Según el modo: Sube o Baja cuando Oru lo pisa, se Cae al rato de pisarlo
/// (y vuelve), Bascula con el peso, o va y viene (Vaiven).
/// </summary>
public class BloqueTemblor : PlataformaMovil
{
    public enum Modo { Mueve, Cae, Bascula, Vaiven }

    public Modo modo = Modo.Cae;
    [Tooltip("Mueve y Vaiven: hasta dónde llega")]
    public Vector3 hasta = new Vector3(0f, 6f, 0f);
    public float segundos = 1.6f;
    [Tooltip("Cae: lo que aguanta desde que se pisa")]
    public float aguanta = 0.65f;
    public float vuelve = 2.6f;
    public float ancho = 5f;
    [Tooltip("Es una hoja: se dobla en vez de romperse")]
    public bool blando = false;

    private float pisadoEn = -1f, k, inclina, peso, contacto = -10f;
    private bool cayendo;
    private float caida;

    protected override Vector3 Destino(float t)
    {
        bool encima = Time.time - contacto < 0.12f;
        float tiembla = 0f;
        Vector3 p = origen;
        switch (modo)
        {
            case Modo.Mueve:
                if (encima && pisadoEn < 0f) { pisadoEn = Time.time; Efectos.Sacudir(0.3f); }
                k = Mathf.MoveTowards(k, pisadoEn > 0f && Time.time - pisadoEn > 0.35f ? 1f : 0f, Time.fixedDeltaTime / segundos);
                if (pisadoEn > 0f && k < 1f) tiembla = 0.05f;
                p += hasta * Mathf.SmoothStep(0f, 1f, k);
                break;

            case Modo.Vaiven:
                p += hasta * (0.5f - 0.5f * Mathf.Cos(t * Mathf.PI / segundos + origen.x));
                break;

            case Modo.Bascula:
                peso = Mathf.MoveTowards(peso, encima ? Mathf.Clamp(inclina, -1f, 1f) : 0f, Time.fixedDeltaTime * 1.6f);
                p.y -= 0.25f * Mathf.Abs(peso);
                break;

            case Modo.Cae:
                if (encima && pisadoEn < 0f) pisadoEn = Time.time;
                if (pisadoEn > 0f)
                {
                    float u = Time.time - pisadoEn;
                    if (u < aguanta) { tiembla = (blando ? 0.02f : 0.07f) * u / aguanta; if (blando) p.y -= 0.35f * Mathf.SmoothStep(0f, 1f, u / aguanta); }
                    else if (u < aguanta + vuelve)
                    {
                        if (!cayendo) { cayendo = true; caida = 0f; if (!blando) Efectos.Rotura(cuerpo.position, 0.8f); }
                        caida += (blando ? 13f : 26f) * (u - aguanta) * Time.fixedDeltaTime;
                        p.y -= caida;
                    }
                    else { cayendo = false; pisadoEn = -1f; k = 0f; }
                }
                else
                {
                    // Vuelve subiendo desde abajo
                    k = Mathf.MoveTowards(k, 1f, Time.fixedDeltaTime * 1.4f);
                    if (caida > 0f) { p.y -= 14f * (1f - Mathf.SmoothStep(0f, 1f, k)); if (k >= 1f) caida = 0f; }
                }
                break;
        }
        if (tiembla > 0f) p += new Vector3(Mathf.Sin(t * 71f), Mathf.Sin(t * 57f), 0f) * tiembla;
        return p;
    }

    protected override Quaternion Giro(float t)
    {
        if (modo == Modo.Bascula) return Quaternion.Euler(0f, 0f, -17f * peso);
        return Quaternion.Euler(0f, 0f, modo == Modo.Vaiven ? 0f : 1.2f * Mathf.Sin(t * 0.9f + origen.x));
    }

    void OnCollisionStay(Collision c)
    {
        if (!c.gameObject.CompareTag("Player") || c.contactCount == 0 || c.GetContact(0).normal.y > -0.5f) return;
        contacto = Time.time;
        inclina = (c.transform.position.x - cuerpo.position.x) / (ancho * 0.5f);
    }
}
