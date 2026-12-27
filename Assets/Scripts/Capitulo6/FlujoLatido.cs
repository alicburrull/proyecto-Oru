using UnityEngine;

/// <summary>La sangre que pasa con cada latido: durante un momento empuja a Oru en su dirección. Entre latido y latido, nada.</summary>
[RequireComponent(typeof(BoxCollider))]
public class FlujoLatido : MonoBehaviour
{
    public Vector2 empuje = new Vector2(9f, 0f);
    public float dura = 0.75f;
    public ParticleSystem gotas;

    private MovimientoJugador oru;
    private Rigidbody rb;
    private int dentro;

    void Start() { GetComponent<BoxCollider>().isTrigger = true; }

    void OnTriggerEnter(Collider c)
    {
        if (!c.CompareTag("Player")) return;
        oru = c.GetComponent<MovimientoJugador>();
        rb = c.GetComponent<Rigidbody>();
        dentro++;
    }

    void OnTriggerExit(Collider c) { if (c.CompareTag("Player")) dentro = Mathf.Max(0, dentro - 1); }

    void FixedUpdate()
    {
        PulsoMadre p = PulsoMadre.Actual;
        if (p == null) return;
        float k = p.Numero > 0 && p.Desde < dura ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(p.Desde / dura * 0.8f + 0.2f)) : 0f;
        if (gotas != null)
        {
            var e = gotas.emission;
            e.rateOverTimeMultiplier = k > 0.1f ? 90f : 3f;
        }
        if (dentro == 0 || oru == null || k <= 0f) return;
        oru.SumarViento(empuje.x * k);
        if (empuje.y != 0f) rb.linearVelocity = new Vector3(rb.linearVelocity.x, Mathf.MoveTowards(rb.linearVelocity.y, empuje.y, 60f * k * Time.fixedDeltaTime), 0f);
    }
}
