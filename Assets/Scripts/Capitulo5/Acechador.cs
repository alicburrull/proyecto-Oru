using UnityEngine;

/// <summary>
/// Estatua del pueblo olvidado: de piedra mientras Oru la mira. En cuanto le da la espalda, salta hacia él.
/// De piedra no hace daño y se le puede golpear.
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(VidaEnemigo))]
public class Acechador : MonoBehaviour
{
    public float distanciaVista = 11f;
    public float velocidad = 5.4f;
    public float salto = 3.4f;
    public Transform cuerpo;
    public Light ojos;

    private Rigidbody rb;
    private MovimientoJugador oru;
    private float siguiente, estira, mira = -1f;
    private bool suelo;

    public bool DePiedra { get; private set; } = true;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        oru = FindAnyObjectByType<MovimientoJugador>();
    }

    void FixedUpdate()
    {
        if (oru == null) return;
        Vector3 d = oru.transform.position - transform.position;
        bool lejos = Mathf.Abs(d.x) > distanciaVista || Mathf.Abs(d.y) > 5f;
        DePiedra = lejos || oru.DireccionActual * -d.x > 0f;
        suelo = Physics.Raycast(transform.position + Vector3.up * 0.25f, Vector3.down, 0.4f, ~(1 << gameObject.layer), QueryTriggerInteraction.Ignore);

        if (DePiedra)
        {
            // Se queda clavada, aunque la pillen en el aire
            rb.linearVelocity = new Vector3(0f, Mathf.Min(rb.linearVelocity.y, 0f), 0f);
            siguiente = Time.time + 0.18f;
            return;
        }
        mira = Mathf.Sign(d.x);
        if (suelo && Time.time > siguiente)
        {
            siguiente = Time.time + 0.55f;
            if (HaySuelo(mira)) rb.linearVelocity = new Vector3(mira * velocidad, salto, 0f);
        }
        else if (suelo && rb.linearVelocity.y <= 0.1f) rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
    }

    bool HaySuelo(float s)
    {
        return Physics.Raycast(transform.position + new Vector3(s * 2.6f, 1f, 0f), Vector3.down, 3f, ~(1 << gameObject.layer), QueryTriggerInteraction.Ignore);
    }

    void Update()
    {
        estira = Mathf.MoveTowards(estira, DePiedra ? 0f : suelo ? -0.6f : 1f, Time.deltaTime * 9f);
        cuerpo.localScale = new Vector3(1f - 0.10f * estira, 1f + 0.16f * estira, 1f - 0.10f * estira);
        if (!DePiedra) cuerpo.localRotation = Quaternion.Slerp(cuerpo.localRotation, Quaternion.Euler(0f, mira > 0f ? 0f : 180f, 0f), Time.deltaTime * 14f);
        if (ojos != null) ojos.intensity = Mathf.MoveTowards(ojos.intensity, DePiedra ? 0f : 9f, Time.deltaTime * 40f);
    }
}
