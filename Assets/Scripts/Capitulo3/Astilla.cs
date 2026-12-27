using UnityEngine;

/// <summary>
/// Insecto palo que se hace pasar por una rama tirada. Cuando Oru se acerca se levanta y salta a morderlo.
/// La luz de la cáscara lo delata: le brillan los ojos y se le mueven las patas.
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(VidaEnemigo))]
public class Astilla : MonoBehaviour
{
    public float velocidad = 3.4f;
    public float distanciaSusto = 4.3f;
    public float distanciaVista = 10f;
    public Transform cuerpo;
    [Tooltip("Muslo y caña de cada pata, seguidos: seis patas, tres por lado")]
    public Transform[] patas;
    public Light ojos;

    private enum Estado { Rama, Levanta, Anda, Encoge, Salta }

    private Estado estado;
    private Rigidbody rb;
    private Collider col;
    private Transform oru;
    private float direccion = -1f, giro = 180f, alza, desde, paso, siguienteSalto, delatada;
    private Vector3[] pies;
    private Vector3[] piesDe;
    private float[] andando;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) oru = p.transform;
        int n = patas.Length / 2;
        pies = new Vector3[n];
        piesDe = new Vector3[n];
        andando = new float[n];
        for (int i = 0; i < n; i++) pies[i] = piesDe[i] = Reposo(i);
    }

    void Pasar(Estado e)
    {
        estado = e;
        desde = Time.time;
    }

    float Desde => Time.time - desde;

    void FixedUpdate()
    {
        if (oru == null) return;
        Vector3 d = oru.position - transform.position;
        bool suelo = Physics.Raycast(col.bounds.center, Vector3.down, col.bounds.extents.y + 0.2f, ~(1 << gameObject.layer | 1 << ConfiguracionCapas.LAYER_JUGADOR), QueryTriggerInteraction.Ignore);
        float vx = 0f;

        switch (estado)
        {
            case Estado.Rama:
                if (Mathf.Abs(d.x) < distanciaSusto && Mathf.Abs(d.y) < 3f)
                {
                    direccion = Mathf.Sign(d.x);
                    Pasar(Estado.Levanta);
                    Efectos.Salpicar(transform.position, new Color(0.5f, 0.42f, 0.25f), 10, 3f, 0.25f);
                    SonidosCapitulo.TocarEn("espinas", transform.position, 0.7f, 0.8f);
                }
                break;

            case Estado.Levanta:
                if (Desde > 0.6f)
                {
                    siguienteSalto = Time.time + 0.5f;
                    Pasar(Estado.Anda);
                }
                break;

            case Estado.Anda:
                if (Mathf.Abs(d.x) < distanciaVista && Mathf.Abs(d.y) < 5f && Mathf.Abs(d.x) > 0.6f) direccion = Mathf.Sign(d.x);
                vx = direccion * velocidad;
                if (suelo && Borde()) vx = 0f;
                if (suelo && Time.time > siguienteSalto && Mathf.Abs(d.x) < 5.2f && Mathf.Abs(d.y) < 3f) Pasar(Estado.Encoge);
                break;

            case Estado.Encoge:
                if (Desde > 0.45f)
                {
                    Pasar(Estado.Salta);
                    float lejos = Mathf.Clamp(Mathf.Abs(d.x), 2f, 5f);
                    rb.linearVelocity = new Vector3(direccion * lejos * 1.75f, 5.6f, 0f);
                }
                break;

            case Estado.Salta:
                if (Desde > 0.25f && suelo)
                {
                    siguienteSalto = Time.time + Random.Range(1.5f, 2.3f);
                    Pasar(Estado.Anda);
                }
                return;
        }
        rb.linearVelocity = new Vector3(Mathf.MoveTowards(rb.linearVelocity.x, vx, 40f * Time.fixedDeltaTime), rb.linearVelocity.y, 0f);
    }

    bool Borde()
    {
        Bounds b = col.bounds;
        int capas = ~(1 << gameObject.layer | 1 << ConfiguracionCapas.LAYER_JUGADOR);
        if (Physics.Raycast(b.center, Vector3.right * direccion, b.extents.x + 0.25f, capas, QueryTriggerInteraction.Ignore)) return true;
        return !Physics.Raycast(new Vector3(b.center.x + direccion * (b.extents.x + 0.35f), b.min.y + 0.3f, b.center.z), Vector3.down, 1.1f, capas, QueryTriggerInteraction.Ignore);
    }

    void Update()
    {
        bool ve = FocoLuz.En(transform.position, 0.5f);
        delatada = Mathf.MoveTowards(delatada, ve || estado != Estado.Rama ? 1f : 0f, Time.deltaTime * 3f);
        ojos.intensity = 5f * delatada;

        float quiere = estado == Estado.Rama ? 0f : estado == Estado.Encoge ? 0.42f : estado == Estado.Salta ? 0.8f : 1f;
        alza = Mathf.MoveTowards(alza, quiere, Time.deltaTime * 4.5f);
        giro = Mathf.MoveTowardsAngle(giro, direccion > 0f ? 0f : 180f, Time.deltaTime * 620f);
        float tirita = estado == Estado.Rama ? delatada * Mathf.Sin(Time.time * 34f) * 1.6f : estado == Estado.Encoge ? Mathf.Sin(Time.time * 48f) * 2.5f : 0f;
        float cabeceo = estado == Estado.Salta ? Mathf.Clamp(rb.linearVelocity.y * 6f, -34f, 34f) : estado == Estado.Encoge ? 12f : 4f * Mathf.Sin(paso * 2f) * alza;
        cuerpo.localPosition = new Vector3(0f, 0.16f + 0.62f * alza + 0.04f * Mathf.Sin(paso * 4f) * alza, 0f);
        cuerpo.localRotation = Quaternion.Euler(0f, giro, cabeceo + tirita);
        paso += Mathf.Abs(rb.linearVelocity.x) * Time.deltaTime * 1.7f;
    }

    // Las patas se colocan solas: cada pie se queda clavado hasta que se queda atrás
    Vector3 Reposo(int i)
    {
        float lado = i % 2 == 0 ? -1f : 1f, largo = (i / 2 - 1) * 0.62f;
        return transform.position + new Vector3(direccion * largo, 0f, lado * 0.62f);
    }

    void LateUpdate()
    {
        for (int i = 0; i < pies.Length; i++)
        {
            Vector3 casa = Reposo(i) + Vector3.right * rb.linearVelocity.x * 0.10f;
            if (estado == Estado.Salta)
            {
                pies[i] = Vector3.Lerp(pies[i], casa + new Vector3(-direccion * 0.35f, 0.25f, 0f), Time.deltaTime * 14f);
                andando[i] = 1f;
            }
            else if (andando[i] < 1f)
            {
                andando[i] = Mathf.Min(1f, andando[i] + Time.deltaTime / 0.13f);
                pies[i] = Vector3.Lerp(piesDe[i], casa, andando[i]) + Vector3.up * Mathf.Sin(andando[i] * Mathf.PI) * 0.26f;
            }
            else if (Vector3.Distance(pies[i], casa) > 0.48f && !(i >= 2 && andando[i - 2] < 0.5f))
            {
                piesDe[i] = pies[i];
                andando[i] = 0f;
            }
            else pies[i].y = Mathf.Lerp(pies[i].y, casa.y, Time.deltaTime * 14f);

            float lado = i % 2 == 0 ? -1f : 1f, largo = (i / 2 - 1) * 0.40f;
            Vector3 cadera = cuerpo.TransformPoint(new Vector3(largo, 0f, 0f)) + Vector3.forward * lado * 0.09f;
            PataDoble.Poner(patas[i * 2], patas[i * 2 + 1], cadera, pies[i], 0.62f, 0.72f, new Vector3(0f, 1f, lado * 0.55f));
        }
    }
}
