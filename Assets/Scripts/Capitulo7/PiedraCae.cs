using UnityEngine;

/// <summary>Piedra que cae en los terremotos. Avisa con una sombra de polvo en el suelo, hace daño al caer y se rompe.</summary>
[RequireComponent(typeof(Rigidbody))]
public class PiedraCae : MonoBehaviour
{
    public float espera = 0.75f;
    private Rigidbody rb;
    private float nace, siguiente, suelo;
    private bool cae;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        nace = Time.time;
        suelo = Physics.Raycast(transform.position, Vector3.down, out RaycastHit h, 40f, ~(1 << ConfiguracionCapas.LAYER_JUGADOR), QueryTriggerInteraction.Ignore) ? h.point.y : transform.position.y - 30f;
    }

    void Update()
    {
        if (cae)
        {
            if (transform.position.y < suelo - 25f) Destroy(gameObject);
            return;
        }
        transform.localScale = Vector3.one * Mathf.SmoothStep(0.2f, 1f, (Time.time - nace) / espera);
        if (Time.time > siguiente)
        {
            siguiente = Time.time + 0.09f;
            Efectos.Salpicar(new Vector3(transform.position.x + Random.Range(-0.6f, 0.6f), suelo + 0.05f, 0f), new Color(0.78f, 0.66f, 0.45f), 2, 1.4f, 0.22f);
        }
        if (Time.time - nace < espera) return;
        cae = true;
        rb.isKinematic = false;
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezePositionX;
        rb.linearVelocity = Vector3.down * 7f;
        rb.angularVelocity = new Vector3(0f, 0f, Random.Range(-4f, 4f));
    }

    void OnCollisionEnter(Collision c)
    {
        if (!cae) return;
        ColisionJugador v = c.gameObject.GetComponentInParent<ColisionJugador>();
        if (v != null) v.RecibirDanio(1, transform.position, 5f, 3f, 0.25f);
        Efectos.Rotura(transform.position, 0.9f);
        Destroy(gameObject);
    }
}
