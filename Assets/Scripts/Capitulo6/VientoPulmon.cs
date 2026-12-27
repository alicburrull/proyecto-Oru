using UnityEngine;

/// <summary>Columna de aire de los pulmones: con el aire entrando empuja hacia un lado; al soltarlo, hacia el contrario.</summary>
[RequireComponent(typeof(BoxCollider))]
public class VientoPulmon : MonoBehaviour
{
    [Tooltip("Velocidad del aire cuando la madre inspira")]
    public Vector2 aire = new Vector2(0f, 7.5f);
    [Tooltip("Parte de esa velocidad, del revés, cuando espira")]
    public float vuelta = 0.6f;
    public ParticleSystem motas;

    private MovimientoJugador oru;
    private SaltoJugador salto;
    private Rigidbody rb;
    private bool dentro;
    private float k;

    void Start() { GetComponent<BoxCollider>().isTrigger = true; }

    void OnTriggerStay(Collider c)
    {
        if (!c.CompareTag("Player")) return;
        if (oru == null)
        {
            oru = c.GetComponent<MovimientoJugador>();
            salto = c.GetComponent<SaltoJugador>();
            rb = c.GetComponent<Rigidbody>();
        }
        dentro = true;
    }

    void FixedUpdate()
    {
        PulsoMadre p = PulsoMadre.Actual;
        if (p == null) return;
        k = Mathf.MoveTowards(k, p.Numero == 0 ? 0f : p.Inspira ? 1f : -vuelta, Time.fixedDeltaTime * 3f);
        if (motas != null)
        {
            var v = motas.velocityOverLifetime;
            v.x = new ParticleSystem.MinMaxCurve(aire.x * k);
            v.y = new ParticleSystem.MinMaxCurve(aire.y * k);
            v.z = new ParticleSystem.MinMaxCurve(0f);
        }
        if (dentro && Mathf.Abs(k) > 0.05f && !oru.Bloqueado)
        {
            oru.SumarViento(aire.x * k);
            if (aire.y != 0f && (k > 0f || !salto.EstaEnSuelo)) rb.linearVelocity = new Vector3(rb.linearVelocity.x, Mathf.MoveTowards(rb.linearVelocity.y, aire.y * k, 38f * Time.fixedDeltaTime), 0f);
        }
        dentro = false;
    }
}
