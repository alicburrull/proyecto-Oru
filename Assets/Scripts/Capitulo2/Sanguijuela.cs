using UnityEngine;

/// <summary>
/// Cuelga del techo de un hilo de baba, se deja caer cuando Oru pasa por debajo y repta detrás de él.
/// El cuerpo son varios anillos sueltos (hijos llamados "Anillo_0", "Anillo_1"...) que siguen a la cabeza en onda.
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(VidaEnemigo))]
public class Sanguijuela : MonoBehaviour
{
    public float distanciaCaida = 3.2f;
    public float velocidad = 2.6f;
    public float distanciaVista = 11f;
    [Tooltip("Empieza en el suelo en lugar de colgada")]
    public bool empiezaEnSuelo = false;

    private enum Estado { Colgada, Cayendo, Reptando }

    private Estado estado;
    private Rigidbody cuerpo;
    private Collider colision;
    private Transform oru, hilo;
    private Transform[] anillos;
    private Vector3 techo;
    private float direccion = -1f, aturdida;
    private float reloj;

    void Start()
    {
        cuerpo = GetComponent<Rigidbody>();
        colision = GetComponent<Collider>();
        cuerpo.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) oru = p.transform;

        System.Collections.Generic.List<Transform> lista = new System.Collections.Generic.List<Transform>();
        foreach (Transform h in transform)
        {
            if (h.name.StartsWith("Anillo_")) lista.Add(h);
            else if (h.name == "Hilo") hilo = h;
        }
        anillos = lista.ToArray();
        techo = transform.position;
        reloj = Random.value * 10f;

        estado = empiezaEnSuelo ? Estado.Reptando : Estado.Colgada;
        cuerpo.useGravity = empiezaEnSuelo;
        cuerpo.isKinematic = !empiezaEnSuelo;
        if (hilo != null)
        {
            hilo.gameObject.SetActive(!empiezaEnSuelo);
            // El hilo llega justo hasta el techo que tenga encima
            float alto = Physics.Raycast(techo, Vector3.up, out RaycastHit choque, 12f, ~(1 << gameObject.layer | 1 << ConfiguracionCapas.LAYER_JUGADOR), QueryTriggerInteraction.Ignore) ? choque.distance + 0.15f : 2.5f;
            float desde = Mathf.Min(0.8f, alto - 0.05f);
            hilo.localPosition = new Vector3(0f, (desde + alto) * 0.5f, 0f);
            hilo.localScale = new Vector3(hilo.localScale.x, (alto - desde) * 0.5f, hilo.localScale.z);
        }
    }

    void FixedUpdate()
    {
        if (oru == null) return;
        Vector3 d = oru.position - transform.position;

        switch (estado)
        {
            case Estado.Colgada:
                cuerpo.MovePosition(techo + new Vector3(Mathf.Sin(Time.time * 1.1f + techo.x) * 0.12f, Mathf.Sin(Time.time * 1.7f + techo.x) * 0.12f, 0f));
                if (Mathf.Abs(d.x) < distanciaCaida && d.y < 0f && d.y > -14f) Soltarse();
                break;

            case Estado.Cayendo:
                if (cuerpo.linearVelocity.y > -0.2f && EnSuelo())
                {
                    estado = Estado.Reptando;
                    aturdida = Time.time + 0.45f;
                    Efectos.Salpicar(new Vector3(transform.position.x, colision.bounds.min.y, 0.5f), new Color(0.75f, 0.3f, 0.3f), 8, 3f, 0.4f);
                    SonidosCapitulo.TocarEn("baba", transform.position, 0.6f, Random.Range(0.9f, 1.2f));
                }
                break;

            case Estado.Reptando:
                if (Time.time < aturdida) break;
                if (Mathf.Abs(d.x) < distanciaVista && Mathf.Abs(d.y) < 4f && Mathf.Abs(d.x) > 0.3f) direccion = Mathf.Sign(d.x);
                if (EnSuelo() && HayBorde()) direccion = -direccion;
                // Avanza a tirones, como una oruga
                float tiron = 0.45f + 0.55f * Mathf.Max(0f, Mathf.Sin(reloj * 6f));
                cuerpo.linearVelocity = new Vector3(direccion * velocidad * tiron, cuerpo.linearVelocity.y, 0f);
                break;
        }
    }

    void Soltarse()
    {
        estado = Estado.Cayendo;
        cuerpo.isKinematic = false;
        cuerpo.useGravity = true;
        cuerpo.linearVelocity = Vector3.down * 3f;
        if (hilo != null) hilo.gameObject.SetActive(false);
        SonidosCapitulo.TocarEn("baba", transform.position, 0.5f, 1.3f);
    }

    bool EnSuelo()
    {
        return Physics.Raycast(colision.bounds.center, Vector3.down, colision.bounds.extents.y + 0.18f, ~(1 << gameObject.layer | 1 << ConfiguracionCapas.LAYER_JUGADOR), QueryTriggerInteraction.Ignore);
    }

    bool HayBorde()
    {
        Vector3 delante = colision.bounds.center + Vector3.right * direccion * (colision.bounds.extents.x + 0.25f);
        int capas = ~(1 << gameObject.layer | 1 << ConfiguracionCapas.LAYER_JUGADOR);
        bool pared = Physics.Raycast(colision.bounds.center, Vector3.right * direccion, colision.bounds.extents.x + 0.3f, capas, QueryTriggerInteraction.Ignore);
        return pared || !Physics.Raycast(delante, Vector3.down, colision.bounds.extents.y + 0.9f, capas, QueryTriggerInteraction.Ignore);
    }

    void OnCollisionEnter(Collision c)
    {
        if (c.gameObject.CompareTag("Player")) aturdida = Time.time + 0.5f;
    }

    void Update()
    {
        reloj += Time.deltaTime;
        if (anillos == null) return;
        for (int i = 0; i < anillos.Length; i++)
        {
            float f = i * 0.5f;
            if (estado == Estado.Reptando)
            {
                float encoge = 0.78f + 0.22f * Mathf.Sin(reloj * 6f - 1.2f);
                float onda = Mathf.Max(0f, Mathf.Sin(reloj * 6f - f * 1.5f)) * 0.2f;
                Vector3 destino = new Vector3(-direccion * i * 0.27f * encoge + direccion * 0.5f, onda, 0f);
                anillos[i].localPosition = Vector3.Lerp(anillos[i].localPosition, destino, Time.deltaTime * 14f);
                anillos[i].localRotation = Quaternion.Slerp(anillos[i].localRotation, Quaternion.Euler(0f, 0f, direccion > 0f ? -90f : 90f), Time.deltaTime * 12f);
            }
            else
            {
                // Colgada boca abajo, balanceándose
                Vector3 destino = new Vector3(Mathf.Sin(reloj * 2.2f - f) * 0.05f * i, i * 0.25f - 0.6f, 0f);
                anillos[i].localPosition = Vector3.Lerp(anillos[i].localPosition, destino, Time.deltaTime * 10f);
                anillos[i].localRotation = Quaternion.Slerp(anillos[i].localRotation, Quaternion.Euler(0f, 0f, 180f), Time.deltaTime * 10f);
            }
        }
    }
}
