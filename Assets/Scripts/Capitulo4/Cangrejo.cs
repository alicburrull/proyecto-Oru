using UnityEngine;

/// <summary>
/// Cangrejo de la playa enterrada. Con marea baja patrulla y embiste de lado con las pinzas abiertas.
/// Cuando lo cubre el agua, o si Oru se le acerca de frente, se cierra dentro del caparazón y la espada rebota.
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(VidaEnemigo))]
public class Cangrejo : MonoBehaviour
{
    public float velocidad = 1.8f;
    public float embestida = 7.5f;
    public float distanciaVista = 7f;
    public Transform cuerpo, pinzaDerecha, pinzaIzquierda;
    [Tooltip("De dos en dos: muslo y caña")]
    public Transform[] patas;

    private enum Estado { Ronda, Aviso, Embiste, Cerrado }

    private Estado estado;
    private Rigidbody rb;
    private Collider col;
    private VidaEnemigo vida;
    private Transform oru;
    private float desde, dir = 1f, cierre, paso, siguiente;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
        vida = GetComponent<VidaEnemigo>();
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) oru = p.transform;
        dir = transform.position.x % 2f > 1f ? 1f : -1f;
    }

    void Pasar(Estado e)
    {
        estado = e;
        desde = Time.time;
    }

    void FixedUpdate()
    {
        if (oru == null) return;
        Vector3 d = oru.position - transform.position;
        float t = Time.time - desde, vx = 0f;
        bool mojado = Marea.Cubre(transform.position + Vector3.up * 0.4f);

        switch (estado)
        {
            case Estado.Ronda:
                if (mojado) { Pasar(Estado.Cerrado); break; }
                if (!PuedeSeguir(dir)) dir = -dir;
                vx = dir * velocidad;
                if (Mathf.Abs(d.x) < distanciaVista && Mathf.Abs(d.y) < 1.8f && Time.time > siguiente)
                {
                    dir = Mathf.Sign(d.x);
                    Pasar(Estado.Aviso);
                }
                break;

            case Estado.Aviso:
                if (mojado) { Pasar(Estado.Cerrado); break; }
                vx = -dir * 0.6f;
                if (t > 0.65f) Pasar(Estado.Embiste);
                break;

            case Estado.Embiste:
                vx = dir * embestida * Mathf.Clamp01(1.25f - t);
                if (t > 1.05f || !PuedeSeguir(dir) || mojado)
                {
                    siguiente = Time.time + 1.4f;
                    Pasar(mojado ? Estado.Cerrado : Estado.Ronda);
                }
                break;

            case Estado.Cerrado:
                if (!mojado && t > 1.1f) Pasar(Estado.Ronda);
                break;
        }

        vida.protegido = estado == Estado.Cerrado;
        Vector3 v = rb.linearVelocity;
        v.x = Mathf.MoveTowards(v.x, vx, 40f * Time.fixedDeltaTime);
        rb.linearVelocity = new Vector3(v.x, mojado ? Mathf.Max(v.y, -2f) : v.y, 0f);
    }

    bool PuedeSeguir(float s)
    {
        Bounds b = col.bounds;
        Vector3 pie = new Vector3(b.center.x + s * (b.extents.x + 0.25f), b.min.y + 0.3f, transform.position.z);
        if (Physics.Raycast(new Vector3(b.center.x, b.center.y, transform.position.z), Vector3.right * s, out RaycastHit h, b.extents.x + 0.35f, Physics.AllLayers, QueryTriggerInteraction.Ignore) && !h.collider.CompareTag("Player")) return false;
        return Physics.Raycast(pie, Vector3.down, 0.9f, Physics.AllLayers, QueryTriggerInteraction.Ignore);
    }

    // Lo llama VidaEnemigo cuando la espada da en el caparazón
    void AlPararGolpe()
    {
        Efectos.Clavada(transform.position + Vector3.up * 0.7f, -dir);
        SonidosCapitulo.Tocar("babosa_escudo", 0.7f, 1.1f);
    }

    void Update()
    {
        cierre = Mathf.MoveTowards(cierre, estado == Estado.Cerrado ? 1f : 0f, Time.deltaTime * 5f);
        float vx = rb.linearVelocity.x;
        paso += Mathf.Abs(vx) * Time.deltaTime * 3.2f;

        float tiembla = estado == Estado.Aviso ? Mathf.Sin(Time.time * 55f) * 0.035f : 0f;
        cuerpo.localPosition = new Vector3(tiembla, Mathf.Lerp(0.62f + 0.03f * Mathf.Sin(paso * 2f), 0.30f, cierre), 0f);
        float giro = dir > 0f ? 0f : 180f;
        cuerpo.localRotation = Quaternion.Slerp(cuerpo.localRotation, Quaternion.Euler(0f, giro, 0f), Time.deltaTime * 10f);

        float abre = estado == Estado.Aviso ? 62f : estado == Estado.Embiste ? 18f + 26f * Mathf.Sin(Time.time * 26f) : 14f + 6f * Mathf.Sin(Time.time * 2.4f);
        Pinza(pinzaDerecha, -1f, abre);
        Pinza(pinzaIzquierda, 1f, abre);
        for (int i = 0; i < patas.Length / 2; i++) Pata(i, giro);
    }

    void Pinza(Transform p, float lado, float sube)
    {
        p.localPosition = Vector3.Lerp(new Vector3(0.62f, 0.02f, lado * 0.46f), new Vector3(0.34f, -0.05f, lado * 0.30f), cierre);
        p.localRotation = Quaternion.Euler(0f, -lado * Mathf.Lerp(16f, 70f, cierre), Mathf.Lerp(sube, -12f, cierre));
        p.localScale = Vector3.one * Mathf.Lerp(1f, 0.75f, cierre);
    }

    void Pata(int i, float giro)
    {
        int par = i / 2;
        float lado = i % 2 == 0 ? -1f : 1f, fase = paso + par * 2.1f + (lado > 0f ? Mathf.PI : 0f);
        Vector3 cadera = cuerpo.localPosition + Quaternion.Euler(0f, giro, 0f) * new Vector3(-0.30f + 0.26f * par, -0.08f, lado * 0.36f);
        Vector3 pie = new Vector3(cadera.x + (par - 1) * 0.34f + 0.20f * Mathf.Cos(fase), 0.05f + 0.16f * Mathf.Max(0f, Mathf.Sin(fase)), lado * 0.95f);
        pie = Vector3.Lerp(pie, new Vector3(cadera.x, 0.05f, lado * 0.42f), cierre);
        PataDoble.Poner(patas[i * 2], patas[i * 2 + 1], transform.TransformPoint(cadera), transform.TransformPoint(pie), 0.58f, 0.62f, new Vector3(0f, 1f, lado * 0.5f));
    }
}
