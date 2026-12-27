using UnityEngine;

/// <summary>Respiradero del fondo: suelta burbujas grandes de aire. Oru respira al tocarlas.</summary>
public class Burbujero : MonoBehaviour
{
    public Transform burbuja;
    public float cadaCuanto = 3.4f;
    public float sube = 5f;
    public float velocidad = 1.5f;
    public float desfase = 0f;

    private float nace = -10f;
    private bool viva;
    private Vector3 escala;

    void Start()
    {
        escala = burbuja.localScale;
        burbuja.gameObject.SetActive(false);
        nace = Time.time - cadaCuanto + desfase;
    }

    void Update()
    {
        float t = Time.time - nace;
        if (!viva && t > cadaCuanto)
        {
            viva = true;
            nace = Time.time;
            t = 0f;
            burbuja.gameObject.SetActive(true);
        }
        if (!viva) return;

        float y = Mathf.Max(0f, t - 0.7f) * velocidad;
        float crece = Mathf.SmoothStep(0.1f, 1f, t / 0.7f);
        burbuja.localPosition = new Vector3(Mathf.Sin(t * 2.2f) * 0.18f, 0.4f + y, 0f);
        burbuja.localScale = Vector3.Scale(escala, new Vector3(1f + 0.05f * Mathf.Sin(t * 5f), 1f - 0.05f * Mathf.Sin(t * 5f), 1f)) * crece;

        Vector3 p = burbuja.position;
        if (y > sube || !Marea.Cubre(p)) { Romper(p); return; }
        Nadar n = Nadar.Actual;
        if (n != null && Vector2.Distance(n.transform.position + Vector3.up * 0.9f, p) < 1.25f)
        {
            Aire.Actual?.Rellenar(0.65f);
            SonidosCapitulo.Tocar("burbuja", 0.7f, 1.1f);
            Romper(p);
        }
    }

    void Romper(Vector3 p)
    {
        viva = false;
        burbuja.gameObject.SetActive(false);
        Efectos.Salpicar(p, new Color(0.82f, 0.96f, 1f), 14, 3f, 0.2f, true);
    }
}
