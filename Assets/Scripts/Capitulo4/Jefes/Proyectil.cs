using UnityEngine;

/// <summary>Algo que lanza un jefe: vuela, gira, hace daño a Oru si le da y se rompe contra el suelo.</summary>
public class Proyectil : MonoBehaviour
{
    public Color color = new Color(0.9f, 0.8f, 0.7f);
    public float tamanoRotura = 0.7f;
    public bool brilla;
    [Tooltip("Metros por debajo del suelo de la sala a los que se rompe")]
    public float extraSuelo = 0f;

    /// <summary>Si dice que sí, el proyectil se queda quieto en el aire (La Estatua).</summary>
    public System.Func<Proyectil, bool> parado;

    private Vector2 v;
    private float g, radio, suelo, gira, nace;
    private ColisionJugador vida;
    private Collider oru;
    private Vector3 tamano;

    void Awake() { tamano = transform.localScale; }

    public void Salir(Vector2 velocidad, float gravedad, float radioGolpe, float alturaSuelo, float giro, ColisionJugador v0, Collider c0)
    {
        v = velocidad;
        g = gravedad;
        radio = radioGolpe;
        suelo = alturaSuelo;
        gira = giro;
        vida = v0;
        oru = c0;
        nace = Time.time;
    }

    void Update()
    {
        if (parado != null && parado(this)) { nace += Time.deltaTime; return; }
        float dt = Time.deltaTime, t = Time.time - nace;
        v.y -= g * dt;
        transform.position += (Vector3)v * dt;
        transform.localScale = tamano * Mathf.Clamp01(0.25f + t * 6f);
        transform.Rotate(0f, 0f, -Mathf.Sign(v.x) * gira * dt, Space.World);
        if (oru != null && vida.VidaActual > 0)
        {
            Vector3 p = transform.position, q = oru.bounds.ClosestPoint(new Vector3(p.x, p.y, oru.bounds.center.z));
            if (Vector2.Distance(p, q) < radio)
            {
                vida.RecibirDanio(1, p, 6f, 4.5f, 0.25f);
                Romper();
                return;
            }
        }
        if (transform.position.y < suelo - extraSuelo || t > 9f) Romper();
    }

    void Romper()
    {
        Efectos.Salpicar(transform.position, color, 12, 4.5f, 0.24f, brilla);
        if (!brilla) Efectos.Rotura(transform.position, tamanoRotura);
        Destroy(gameObject);
    }
}
