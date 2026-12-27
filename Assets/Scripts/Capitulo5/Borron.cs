using UnityEngine;

/// <summary>Goma de borrar viva: se arrastra por la página borrando lo pintado. Al romperse revienta en tinta y pinta lo que tiene cerca.</summary>
[RequireComponent(typeof(Rigidbody), typeof(VidaEnemigo))]
public class Borron : MonoBehaviour, IRebotable
{
    public float velocidad = 2f;
    public float distanciaVista = 9f;
    public Transform cuerpo;

    private Rigidbody rb;
    private Collider col;
    private Transform oru;
    private float dir = -1f, siguiente, aplasta;
    private bool saliendo;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) oru = p.transform;
    }

    public float AlRebotar()
    {
        aplasta = 1f;
        return 11f;
    }

    void FixedUpdate()
    {
        if (oru == null) return;
        Vector3 d = oru.position - transform.position;
        if (Mathf.Abs(d.x) < distanciaVista && Mathf.Abs(d.y) < 2.5f && Mathf.Abs(d.x) > 0.5f) dir = Mathf.Sign(d.x);
        Bounds b = col.bounds;
        Vector3 borde = new Vector3(b.center.x + dir * (b.extents.x + 0.3f), b.min.y + 0.3f, transform.position.z);
        bool pared = Physics.Raycast(new Vector3(b.center.x, b.center.y, transform.position.z), Vector3.right * dir, b.extents.x + 0.25f, ~(1 << gameObject.layer | 1 << ConfiguracionCapas.LAYER_JUGADOR), QueryTriggerInteraction.Ignore);
        if (pared || !Physics.Raycast(borde, Vector3.down, 1f, ~(1 << gameObject.layer), QueryTriggerInteraction.Ignore)) dir = -dir;
        float ola = 0.6f + 0.4f * Mathf.Sin(Time.time * 7f);
        rb.linearVelocity = new Vector3(dir * velocidad * ola, rb.linearVelocity.y, 0f);
        if (Time.time > siguiente && Pintura.Actual != null)
        {
            siguiente = Time.time + 0.12f;
            Pintura.Actual.Manchar(new Vector3(b.center.x - dir * 0.3f, b.min.y, 0f), 1.15f, -1f);
        }
    }

    void Update()
    {
        aplasta = Mathf.MoveTowards(aplasta, 0f, Time.deltaTime * 3f);
        float o = Mathf.Sin(Time.time * 7f) * 0.12f;
        cuerpo.localScale = new Vector3(1f + o + 0.4f * aplasta, 1f - o - 0.5f * aplasta, 1f);
        cuerpo.localRotation = Quaternion.Euler(0f, dir > 0f ? 0f : 180f, 0f);
    }

    void OnApplicationQuit() { saliendo = true; }

    void OnDestroy()
    {
        if (saliendo || Pintura.Actual == null || !gameObject.scene.isLoaded) return;
        Vector3 p = transform.position + Vector3.up * 0.6f;
        Pintura.Actual.Manchar(p, 4.2f);
        Efectos.Salpicar(p, new Color(0.10f, 0.09f, 0.16f), 46, 9f, 0.3f);
    }
}
