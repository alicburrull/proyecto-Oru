using UnityEngine;

/// <summary>
/// Pez de la fosa. A oscuras nada despacio por su zona; en cuanto Oru enciende la cáscara cerca, se lanza a por la luz.
/// Si se apaga, sigue hasta el último sitio donde la vio y vuelve a lo suyo. Un destello en la cara lo espanta.
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(VidaEnemigo))]
public class Abisal : MonoBehaviour
{
    public float velocidad = 1.6f;
    public float caza = 6.4f;
    public float distanciaVista = 10f;
    public Vector2 zona = new Vector2(5f, 1.5f);
    public Transform cuerpo, mandibula;
    public Light ojos;

    private Rigidbody rb;
    private Transform oru;
    private LuzCascara oida;
    private Vector3 casa, ultima;
    private float persigueHasta = -1f, espantado = -1f, fase, mira = 1f, boca;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        casa = transform.position;
        fase = casa.x * 1.3f + casa.y;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) oru = p.transform;
        oida = LuzCascara.Actual;
        if (oida != null) oida.AlDestellar += AlDestellar;
    }

    void OnDestroy()
    {
        if (oida != null) oida.AlDestellar -= AlDestellar;
    }

    void AlDestellar(Vector3 c, float radio)
    {
        if (Vector2.Distance(c, transform.position) > radio) return;
        espantado = Time.time + 2.4f;
        persigueHasta = -1f;
        Efectos.Salpicar(transform.position, new Color(0.5f, 0.95f, 1f), 16, 5f, 0.18f, true);
    }

    void FixedUpdate()
    {
        if (oru == null) return;
        Vector3 pecho = oru.position + Vector3.up * 0.9f, d = pecho - transform.position;
        d.z = 0f;
        LuzCascara l = LuzCascara.Actual;
        if (l != null && l.Encendida && d.magnitude < distanciaVista && Time.time > espantado)
        {
            persigueHasta = Time.time + 1.1f;
            ultima = pecho;
        }

        Vector3 quiere;
        if (Time.time < espantado) quiere = -d.normalized * caza;
        else if (Time.time < persigueHasta) quiere = (ultima - transform.position).normalized * caza;
        else
        {
            float t = Time.time * 0.45f + fase;
            Vector3 sitio = casa + new Vector3(Mathf.Sin(t) * zona.x, Mathf.Sin(t * 1.7f) * zona.y, 0f);
            quiere = Vector3.ClampMagnitude((sitio - transform.position) * 0.9f, velocidad);
        }
        quiere.z = 0f;
        Marea m = Marea.En(transform.position.x, transform.position.y);
        if (m != null && transform.position.y > m.Altura - 0.7f) quiere.y = Mathf.Min(quiere.y, -0.5f);
        rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, quiere, Time.fixedDeltaTime * 2.6f);
        if (Mathf.Abs(rb.linearVelocity.x) > 0.3f) mira = Mathf.Sign(rb.linearVelocity.x);
    }

    void Update()
    {
        bool cazando = Time.time < persigueHasta;
        boca = Mathf.MoveTowards(boca, cazando ? 1f : 0.15f, Time.deltaTime * 4f);
        mandibula.localRotation = Quaternion.Euler(0f, 0f, -34f * boca - (cazando ? 8f * Mathf.Sin(Time.time * 18f) : 0f));
        Vector3 v = rb.linearVelocity;
        float baja = Mathf.Clamp(Mathf.Atan2(v.y, Mathf.Abs(v.x) + 0.4f) * Mathf.Rad2Deg, -50f, 50f);
        float colea = Mathf.Sin(Time.time * (cazando ? 16f : 5f) + fase) * (cazando ? 11f : 6f);
        cuerpo.localRotation = Quaternion.Slerp(cuerpo.localRotation, Quaternion.Euler(0f, (mira > 0f ? 0f : 180f) + colea, baja), Time.deltaTime * 9f);
        if (ojos != null) ojos.intensity = Mathf.Lerp(1.5f, 9f, boca);
    }
}
