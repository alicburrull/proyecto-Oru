using UnityEngine;

/// <summary>Espora del Rey Hongo: sale despedida, se frena y baja flotando hacia Oru. El destello las quema todas.</summary>
public class Espora : MonoBehaviour
{
    public float vida = 6.5f;

    private Vector2 vel;
    private float suelo, nace, fase;
    private Transform oru;
    private ColisionJugador vidaOru;
    private Vector3 tamano;

    void Awake()
    {
        tamano = transform.localScale;
    }

    public void Soltar(Vector2 velocidad, float alturaSuelo, Transform hacia, ColisionJugador v)
    {
        vel = velocidad;
        suelo = alturaSuelo;
        oru = hacia;
        vidaOru = v;
        nace = Time.time;
        fase = Random.value * 6f;
    }

    void Update()
    {
        if (oru == null) return;
        float t = Time.time - nace, dt = Time.deltaTime;
        Vector2 p = transform.position, d = (Vector2)oru.position + Vector2.up * 1.2f - p;
        Vector2 quiere = new Vector2(Mathf.Clamp(d.x, -1f, 1f) * 1.5f + Mathf.Sin(t * 2.1f + fase) * 0.9f, -1.25f + Mathf.Sin(t * 3.1f + fase) * 0.7f);
        vel = Vector2.Lerp(vel, quiere, 1f - Mathf.Exp(-dt * 1.7f));
        p += vel * dt;
        transform.position = new Vector3(p.x, p.y, 0.5f);
        transform.localScale = tamano * Mathf.Clamp01(t * 5f) * (1f + 0.12f * Mathf.Sin(t * 6f + fase));
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.4f + fase) * 20f);

        if (d.magnitude < 0.95f && t > 0.25f && vidaOru.VidaActual > 0)
        {
            vidaOru.RecibirDanio(1, transform.position, 6f, 4.5f, 0.25f);
            Reventar();
        }
        else if (p.y < suelo + 0.25f || t > vida) Reventar();
    }

    void Reventar()
    {
        Efectos.Salpicar(transform.position, new Color(1f, 0.62f, 0.85f), 6, 2.4f, 0.2f, true);
        Destroy(gameObject);
    }
}
