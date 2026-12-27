using UnityEngine;

/// <summary>Goterón que sale por el aire y cae en un punto. Hace daño si alcanza a Oru.</summary>
public class GotaBaba : MonoBehaviour
{
    public int danio = 1;
    public float radio = 0.6f;
    public Color color = new Color(0.65f, 1f, 0.25f);

    private Vector3 velocidad;
    private float suelo;
    private Acido acido;
    private Collider oru;
    private const float GRAVEDAD = 16f;

    public void Lanzar(Vector3 destino, float segundos, float alturaSuelo, Acido charca)
    {
        Vector3 d = destino - transform.position;
        velocidad = new Vector3(d.x / segundos, d.y / segundos + 0.5f * GRAVEDAD * segundos, 0f);
        suelo = alturaSuelo;
        acido = charca;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) oru = p.GetComponent<Collider>();
    }

    void Update()
    {
        velocidad.y -= GRAVEDAD * Time.deltaTime;
        transform.position += velocidad * Time.deltaTime;
        float e = 1f + 0.03f * velocidad.magnitude;
        transform.rotation = Quaternion.LookRotation(velocidad);
        transform.localScale = new Vector3(1.15f / e, 1.15f / e, 1.15f * e);

        if (oru != null && oru.bounds.SqrDistance(new Vector3(transform.position.x, transform.position.y, oru.bounds.center.z)) < radio * radio)
        {
            oru.GetComponentInParent<ColisionJugador>()?.RecibirDanio(danio, transform.position, 6f, 4f, 0.2f);
            Romper();
            return;
        }
        float nivel = acido != null ? Mathf.Max(suelo, acido.Altura) : suelo;
        if (transform.position.y < nivel) Romper();
    }

    void Romper()
    {
        Efectos.Salpicar(transform.position, color, 12, 4.5f, 0.32f);
        SonidosCapitulo.TocarEn("baba", transform.position, 0.5f, 1.3f);
        Destroy(gameObject);
    }
}
