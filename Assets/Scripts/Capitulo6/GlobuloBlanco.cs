using UnityEngine;

/// <summary>
/// Glóbulo blanco: la defensa de la Gran Madre toma a Oru por un intruso. Solo se mueve con los latidos: a cada uno, un empujón hacia él.
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(VidaEnemigo))]
public class GlobuloBlanco : MonoBehaviour, IRebotable
{
    public float distanciaVista = 11f;
    public float zancada = 7.5f;
    public Transform cuerpo, nucleo;
    public Light luz;

    private Rigidbody rb;
    private Transform oru;
    private Vector3 casa, dir = Vector3.up;
    private float estira;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        casa = transform.position;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) oru = p.transform;
        if (PulsoMadre.Actual != null) PulsoMadre.Actual.AlLatir += Empujon;
    }

    void OnDestroy() { if (PulsoMadre.Actual != null) PulsoMadre.Actual.AlLatir -= Empujon; }

    public float AlRebotar() { estira = -1f; return 12f; }

    void Empujon()
    {
        if (oru == null || !isActiveAndEnabled) return;
        Vector3 d = oru.position + Vector3.up * 0.9f - transform.position;
        d.z = 0f;
        if (d.magnitude > distanciaVista) d = casa - transform.position;
        if (d.magnitude < 0.4f) return;
        dir = d.normalized;
        rb.linearVelocity = dir * zancada * Mathf.Clamp01(d.magnitude / 2f);
        estira = 1f;
    }

    void FixedUpdate() { rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, Vector3.zero, Time.fixedDeltaTime * 3.4f); }

    void Update()
    {
        estira = Mathf.MoveTowards(estira, 0f, Time.deltaTime * 2.4f);
        float r = 0.05f * Mathf.Sin(Time.time * 3f + casa.x);
        cuerpo.rotation = Quaternion.Slerp(cuerpo.rotation, Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg), Time.deltaTime * 8f);
        cuerpo.localScale = new Vector3(1f + 0.32f * estira + r, 1f - 0.18f * estira - r, 1f - 0.1f * estira);
        nucleo.localPosition = Vector3.Lerp(nucleo.localPosition, new Vector3(-0.16f * estira, 0f, -0.1f), Time.deltaTime * 6f);
        if (luz != null) luz.intensity = 3f + 9f * Mathf.Max(0f, estira);
    }
}
