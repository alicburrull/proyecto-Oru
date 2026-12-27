using UnityEngine;

/// <summary>Ráfagas de viento: soplan y paran. Empujan a Oru de lado (y en el aire, también hacia arriba).</summary>
[RequireComponent(typeof(BoxCollider))]
public class VientoZona : MonoBehaviour
{
    public Vector2 fuerza = new Vector2(-4.5f, 0f);
    [Tooltip("Segundos soplando y segundos en calma. Con calma 0 no para nunca")]
    public float sopla = 2.4f, calma = 1.8f;
    public float desfase = 0f;
    public ParticleSystem rayas;

    private MovimientoJugador oru;
    private Rigidbody rb;
    private bool dentro;
    private float k;

    void Start() { GetComponent<BoxCollider>().isTrigger = true; }

    void OnTriggerStay(Collider c)
    {
        if (!c.CompareTag("Player")) return;
        if (oru == null) { oru = c.GetComponent<MovimientoJugador>(); rb = c.GetComponent<Rigidbody>(); }
        dentro = true;
    }

    void FixedUpdate()
    {
        bool si = calma <= 0f || Mathf.Repeat(Time.time + desfase, sopla + calma) < sopla;
        k = Mathf.MoveTowards(k, si ? 1f : 0f, Time.fixedDeltaTime * 2.6f);
        if (rayas != null) { var e = rayas.emission; e.rateOverTimeMultiplier = 46f * k; }
        if (dentro && k > 0f)
        {
            oru.SumarViento(fuerza.x * k);
            if (fuerza.y > 0f) rb.linearVelocity = new Vector3(rb.linearVelocity.x, Mathf.MoveTowards(rb.linearVelocity.y, fuerza.y, 30f * k * Time.fixedDeltaTime), 0f);
        }
        dentro = false;
    }
}
