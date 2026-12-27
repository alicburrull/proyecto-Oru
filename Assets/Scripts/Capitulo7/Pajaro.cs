using UnityEngine;

/// <summary>Reptil volador: va y viene por el cielo y, cuando tiene a Oru debajo, se tira en picado. Se puede rebotar en él.</summary>
[RequireComponent(typeof(Rigidbody), typeof(VidaEnemigo))]
public class Pajaro : MonoBehaviour, IRebotable
{
    public float recorrido = 6f;
    public float velocidad = 3.4f;
    public float distanciaVista = 7f;
    public Transform cuerpo, alaDerecha, alaIzquierda;

    private Rigidbody rb;
    private Transform oru;
    private Vector3 casa, meta;
    private float dir = 1f, desde, siguiente;
    private int fase; // 0 ronda, 1 aviso, 2 picado, 3 vuelve

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        casa = transform.position;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) oru = p.transform;
    }

    public float AlRebotar() { fase = 3; desde = Time.time; return 13.5f; }

    void FixedUpdate()
    {
        if (oru == null) return;
        Vector3 p = transform.position, d = oru.position + Vector3.up * 0.9f - p, v;
        float t = Time.time - desde;
        switch (fase)
        {
            case 0:
                if (p.x > casa.x + recorrido) dir = -1f;
                else if (p.x < casa.x - recorrido) dir = 1f;
                v = new Vector3(dir * velocidad, (casa.y + 0.5f * Mathf.Sin(Time.time * 1.6f + casa.x) - p.y) * 2f, 0f);
                if (Time.time > siguiente && Mathf.Abs(d.x) < distanciaVista && d.y < -1f && d.y > -11f) { fase = 1; desde = Time.time; }
                break;
            case 1:
                v = new Vector3(-Mathf.Sign(d.x) * 1.2f, 1.6f, 0f);
                dir = Mathf.Sign(d.x);
                if (t > 0.55f) { fase = 2; desde = Time.time; meta = d.normalized; }
                break;
            case 2:
                v = meta * 12.5f;
                if (t > 0.8f) { fase = 3; desde = Time.time; siguiente = Time.time + 2.2f; }
                break;
            default:
                Vector3 c = casa - p;
                v = Vector3.ClampMagnitude(c * 2f, 6f);
                dir = Mathf.Abs(c.x) > 0.5f ? Mathf.Sign(c.x) : dir;
                if (c.magnitude < 0.8f) fase = 0;
                break;
        }
        v.z = 0f;
        rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, v, Time.fixedDeltaTime * (fase == 2 ? 14f : 5f));
    }

    void OnCollisionEnter(Collision c) { if (fase == 2) { fase = 3; desde = Time.time; siguiente = Time.time + 2.2f; } }

    void Update()
    {
        float a = fase == 2 ? -28f : Mathf.Sin(Time.time * (fase == 1 ? 26f : 9f)) * 34f;
        alaDerecha.localRotation = Quaternion.Euler(-a, 0f, 0f);
        alaIzquierda.localRotation = Quaternion.Euler(a, 0f, 0f);
        Vector3 v = rb.linearVelocity;
        cuerpo.localRotation = Quaternion.Slerp(cuerpo.localRotation, Quaternion.Euler(0f, dir > 0f ? 0f : 180f, Mathf.Clamp(v.y * 4f, -55f, 30f)), Time.deltaTime * 9f);
    }
}
