using UnityEngine;

/// <summary>
/// Avispa farol: va a por la luz. Mientras Oru la lleva encendida la persigue y se lanza en picado; a oscuras le pierde la pista.
/// Si le pica, le deja la cáscara apagada un momento.
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(VidaEnemigo))]
public class Candil : MonoBehaviour
{
    public float velocidad = 2.6f;
    public float embestida = 11f;
    public float distanciaVista = 11f;
    public float segundosSinLuz = 2.5f;
    public Transform visual, alaDerecha, alaIzquierda;
    public Light luz;

    private enum Estado { Ronda, Apunta, Embiste, Vuelve }

    private Estado estado;
    private Rigidbody rb;
    private Transform oru;
    private Vector3 casa, tiro;
    private float desde, fase, siguiente, mira = 1f;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) oru = p.transform;
        casa = transform.position;
        fase = casa.x * 1.9f + casa.y;
    }

    void Pasar(Estado e)
    {
        estado = e;
        desde = Time.time;
    }

    void FixedUpdate()
    {
        if (oru == null) return;
        Vector3 pecho = oru.position + Vector3.up * 1.3f, d = pecho - transform.position;
        d.z = 0f;
        LuzCascara l = LuzCascara.Actual;
        bool atrae = l != null && l.Encendida && d.magnitude < distanciaVista;
        float t = Time.time * 2.3f + fase;
        Vector3 vaiven = new Vector3(Mathf.Sin(t * 0.7f), Mathf.Sin(t * 1.3f) * 0.8f, 0f) * 1.3f, quiere;

        switch (estado)
        {
            case Estado.Apunta:
                quiere = -d.normalized * 1.6f;
                mira = Mathf.Sign(d.x);
                if (Time.time - desde > 0.62f)
                {
                    tiro = d.normalized;
                    Pasar(Estado.Embiste);
                    rb.linearVelocity = tiro * embestida;
                    SonidosCapitulo.TocarEn("polilla", transform.position, 0.7f, 1.5f);
                }
                rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, quiere, Time.fixedDeltaTime * 6f);
                return;

            case Estado.Embiste:
                rb.linearVelocity = tiro * embestida * Mathf.Lerp(1f, 0.55f, (Time.time - desde) / 0.75f);
                if (Time.time - desde > 0.75f) Pasar(Estado.Vuelve);
                return;

            case Estado.Vuelve:
                quiere = new Vector3(-Mathf.Sign(d.x) * 1.5f, 3f, 0f) + vaiven;
                if (Time.time - desde > 1f)
                {
                    siguiente = Time.time + 0.7f;
                    Pasar(Estado.Ronda);
                }
                break;

            default:
                if (atrae)
                {
                    mira = Mathf.Sign(d.x);
                    Vector3 sitio = pecho + new Vector3(-mira * 3.6f, 2.1f, 0f) - transform.position;
                    quiere = Vector3.ClampMagnitude(sitio, 1f) * velocidad * 1.35f + vaiven * 0.6f;
                    if (d.magnitude < 6f && Time.time > siguiente) Pasar(Estado.Apunta);
                }
                else
                {
                    Vector3 v = casa - transform.position;
                    quiere = Vector3.ClampMagnitude(v, 1f) * velocidad * 0.7f + vaiven;
                    if (Mathf.Abs(rb.linearVelocity.x) > 0.5f) mira = Mathf.Sign(rb.linearVelocity.x);
                }
                break;
        }
        rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, quiere, Time.fixedDeltaTime * 4f);
    }

    void OnCollisionEnter(Collision c)
    {
        if (estado == Estado.Embiste) Pasar(Estado.Vuelve);
        if (c.gameObject.CompareTag("Player") && LuzCascara.Actual != null) LuzCascara.Actual.Ahogar(segundosSinLuz);
    }

    void Update()
    {
        float bate = Mathf.Sin(Time.time * 88f + fase) * 34f + 12f;
        if (alaDerecha != null) alaDerecha.localRotation = Quaternion.Euler(-bate, 0f, 0f);
        if (alaIzquierda != null) alaIzquierda.localRotation = Quaternion.Euler(bate, 0f, 0f);
        float giro = mira > 0f ? 0f : 180f;
        float baja = estado == Estado.Embiste ? Mathf.Atan2(tiro.y, Mathf.Abs(tiro.x)) * Mathf.Rad2Deg : estado == Estado.Apunta ? 24f + Mathf.Sin(Time.time * 50f) * 4f : Mathf.Sin(Time.time * 2f + fase) * 6f;
        visual.localRotation = Quaternion.Slerp(visual.localRotation, Quaternion.Euler(0f, giro, baja), Time.deltaTime * 12f);
        if (luz != null) luz.intensity = estado == Estado.Apunta ? 14f + 10f * Mathf.Sin(Time.time * 40f) : 6f;
    }
}
