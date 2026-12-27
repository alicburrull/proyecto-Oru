using UnityEngine;

/// <summary>
/// Sombra del bosque enterrado. A oscuras se desliza hacia Oru y la espada la atraviesa;
/// con la luz encima se queda tiesa y entonces sí se la puede golpear.
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(VidaEnemigo))]
public class Umbria : MonoBehaviour
{
    public float velocidad = 3.1f;
    public float distanciaVista = 10f;
    public Transform cuerpo, ojos, manoDerecha, manoIzquierda;

    private Rigidbody rb;
    private Collider col;
    private VidaEnemigo vida;
    private Transform oru;
    private Renderer[] dibujos;
    private MaterialPropertyBlock bloque;
    private Vector3 casa;
    private float direccion = -1f, tiesa, giro, reloj, aturdida;
    private static readonly int Tinte = Shader.PropertyToID("_Tinte");

    /// <summary>0-1: cuánto la tiene parada la luz.</summary>
    public float Tiesa => tiesa;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
        vida = GetComponent<VidaEnemigo>();
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) oru = p.transform;
        dibujos = GetComponentsInChildren<Renderer>(true);
        bloque = new MaterialPropertyBlock();
        casa = transform.position;
        reloj = casa.x * 1.7f;
        giro = 142f;
    }

    void FixedUpdate()
    {
        if (oru == null) return;
        bool luz = FocoLuz.En(col.bounds.center, 0.4f);
        tiesa = Mathf.MoveTowards(tiesa, luz ? 1f : 0f, Time.fixedDeltaTime * (luz ? 5f : 1.4f));
        vida.protegido = tiesa < 0.5f;

        Vector3 d = oru.position - transform.position;
        bool ve = Mathf.Abs(d.x) < distanciaVista && Mathf.Abs(d.y) < 4f;
        if (tiesa > 0.3f || Time.time < aturdida)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            return;
        }

        float quiere = 0f;
        if (ve && Mathf.Abs(d.x) > 0.4f)
        {
            direccion = Mathf.Sign(d.x);
            quiere = direccion * velocidad;
        }
        else if (Mathf.Abs(casa.x - transform.position.x) > 0.6f)
        {
            direccion = Mathf.Sign(casa.x - transform.position.x);
            quiere = direccion * velocidad * 0.45f;
        }
        if (quiere != 0f && Borde()) quiere = 0f;
        // Avanza en oleadas: se estira y se recoge
        float ola = 0.55f + 0.45f * Mathf.Sin(reloj * 3.4f);
        rb.linearVelocity = new Vector3(Mathf.MoveTowards(rb.linearVelocity.x, quiere * ola * 1.35f, 26f * Time.fixedDeltaTime), rb.linearVelocity.y, 0f);
    }

    bool Borde()
    {
        Bounds b = col.bounds;
        int capas = ~(1 << gameObject.layer | 1 << ConfiguracionCapas.LAYER_JUGADOR);
        if (Physics.Raycast(b.center, Vector3.right * direccion, b.extents.x + 0.25f, capas, QueryTriggerInteraction.Ignore)) return true;
        return !Physics.Raycast(new Vector3(b.center.x + direccion * (b.extents.x + 0.3f), b.min.y + 0.3f, b.center.z), Vector3.down, 1.1f, capas, QueryTriggerInteraction.Ignore);
    }

    // La espada pasa a través
    void AlPararGolpe()
    {
        Efectos.Salpicar(col.bounds.center, new Color(0.35f, 0.3f, 0.7f), 7, 3.2f, 0.3f);
        aturdida = Time.time + 0.25f;
    }

    void OnCollisionEnter(Collision c)
    {
        if (c.gameObject.CompareTag("Player")) aturdida = Time.time + 0.7f;
    }

    void Update()
    {
        reloj += Time.deltaTime * (1f - tiesa * 0.94f);
        giro = Mathf.MoveTowards(giro, direccion > 0f ? 38f : 142f, Time.deltaTime * 520f * (1f - tiesa));
        float ola = Mathf.Sin(reloj * 3.4f), tirita = tiesa > 0.2f ? Mathf.Sin(Time.time * 46f) * 0.025f * tiesa : 0f;
        cuerpo.localRotation = Quaternion.Euler(0f, giro, 0f);
        cuerpo.localPosition = new Vector3(tirita, 0.06f + 0.07f * Mathf.Sin(reloj * 2.1f), 0f);
        cuerpo.localScale = new Vector3(1f + 0.10f * ola, 1f - 0.08f * ola - 0.10f * tiesa, 1f);
        if (manoDerecha != null)
        {
            manoDerecha.localPosition = new Vector3(0.52f + 0.12f * ola, 0.72f + 0.10f * Mathf.Sin(reloj * 2.7f) + 0.35f * tiesa, -0.34f);
            manoIzquierda.localPosition = new Vector3(0.52f - 0.12f * ola, 0.68f + 0.10f * Mathf.Sin(reloj * 2.7f + 2f) + 0.35f * tiesa, 0.34f);
        }
        float parpadeo = Mathf.Repeat(reloj * 0.31f, 1f) > 0.96f ? 0.12f : 1f;
        ojos.localScale = new Vector3(1f, Mathf.Lerp(parpadeo, 0.35f, tiesa), 1f);
        ojos.localPosition = new Vector3(0f, 1.12f * (1f - ojos.localScale.y), 0f);

        // Con luz se le ve la carne: gris claro, como ceniza
        Color t = Color.Lerp(Color.white, new Color(7.5f, 6.6f, 3.6f), tiesa);
        bloque.SetVector(Tinte, t);
        foreach (Renderer r in dibujos)
        {
            if (r != null && r.transform != ojos) r.SetPropertyBlock(bloque);
        }
    }
}
