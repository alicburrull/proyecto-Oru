using UnityEngine;

/// <summary>
/// Medusa: sube y baja a impulsos dentro del agua y pica al tocarla. Si la marea la deja en la superficie,
/// se puede rebotar en ella con el golpe en picado. Fuera del agua cae despacio y se queda aplastada.
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(VidaEnemigo))]
public class Medusa : MonoBehaviour, IRebotable
{
    public float recorrido = 3f;
    public float ancho = 0f;
    public float ritmo = 2.6f;
    public float desfase = 0f;
    public float impulsoRebote = 13f;
    public Transform campana, brazos;
    public Light luz;

    private Rigidbody rb;
    private Vector3 casa;
    private float late, aplasta;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        casa = transform.position;
    }

    public float AlRebotar()
    {
        aplasta = 1f;
        Efectos.Salpicar(transform.position + Vector3.up * 0.4f, new Color(1f, 0.7f, 0.95f), 14, 4f, 0.2f, true);
        return impulsoRebote;
    }

    void FixedUpdate()
    {
        float t = Time.time / ritmo + desfase, golpe = Mathf.Repeat(t, 1f);
        late = golpe < 0.25f ? Mathf.Sin(golpe / 0.25f * Mathf.PI) : 0f;

        Marea m = Marea.En(casa.x, casa.y);
        Vector3 quiere = casa + new Vector3(Mathf.Sin(t * 0.9f) * ancho, Mathf.Sin(t * 0.8f) * recorrido, 0f);
        float techo = m != null ? m.Altura - 0.35f : casa.y;
        bool fuera = m == null || transform.position.y > m.Altura + 0.2f;
        quiere.y = Mathf.Min(quiere.y, techo);

        Vector3 d = quiere - transform.position;
        Vector3 v = Vector3.ClampMagnitude(d * 1.4f, 2.2f) * (0.55f + 1.3f * late);
        if (fuera) v = new Vector3(0f, -2.5f, 0f);
        v.z = 0f;
        rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, v, Time.fixedDeltaTime * 5f);
    }

    void Update()
    {
        aplasta = Mathf.MoveTowards(aplasta, 0f, Time.deltaTime * 2.5f);
        float a = 1f - 0.22f * late - 0.45f * aplasta;
        campana.localScale = new Vector3(1f + 0.12f * (1f - a) - 0.16f * late, 1f + 0.25f * late - 0.5f * aplasta, 1f + 0.12f * (1f - a) - 0.16f * late);
        brazos.localScale = new Vector3(1f - 0.25f * late, 1f + 0.12f * late, 1f - 0.25f * late);
        float x = rb.linearVelocity.x;
        transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.Euler(0f, 0f, -x * 9f), Time.deltaTime * 3f);
        if (luz != null) luz.intensity = 5f + 9f * late;
    }
}
