using UnityEngine;

/// <summary>
/// Vuela hacia la luz de la cáscara. Si toca a Oru le hace daño y le apaga la luz unos segundos.
/// Cada latido la deslumbra y la echa hacia atrás un momento.
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(VidaEnemigo))]
public class Polilla : MonoBehaviour
{
    public float velocidad = 3f;
    public float distanciaVista = 9f;
    public float segundosSinLuz = 4.5f;
    public Transform alaDerecha, alaIzquierda, visual;

    private Rigidbody cuerpo;
    private Transform oru;
    private Vector3 casa;
    private float deslumbrada, retirada, fase, proximoRuido;

    void Start()
    {
        cuerpo = GetComponent<Rigidbody>();
        cuerpo.useGravity = false;
        cuerpo.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) oru = p.transform;
        casa = transform.position;
        fase = casa.x * 2.3f;
        if (LatidoCorazon.Actual != null) LatidoCorazon.Actual.AlLatir += AlLatir;
    }

    void OnDestroy()
    {
        if (LatidoCorazon.Actual != null) LatidoCorazon.Actual.AlLatir -= AlLatir;
    }

    void AlLatir()
    {
        if (oru == null || LatidoCorazon.Actual.Apagada) return;
        if (Vector2.Distance(oru.position, transform.position) < 7f) deslumbrada = Time.time + 0.7f;
    }

    void FixedUpdate()
    {
        if (oru == null) return;
        Vector3 pecho = oru.position + Vector3.up * 1.4f;
        Vector3 d = pecho - transform.position;
        d.z = 0f;
        bool ve = d.magnitude < distanciaVista && Vector2.Distance(casa, pecho) < distanciaVista + 6f;

        Vector3 quiere;
        if (Time.time < retirada) quiere = new Vector3(-Mathf.Sign(d.x) * 2.5f, 2.6f, 0f);
        else if (Time.time < deslumbrada) quiere = -d.normalized * 2.2f;
        else if (ve) quiere = d.normalized * velocidad;
        else quiere = Vector3.ClampMagnitude(casa - transform.position, 1f) * 2f;

        float t = Time.time * 3.1f + fase;
        quiere += new Vector3(Mathf.Sin(t * 0.8f), Mathf.Sin(t * 1.7f), 0f) * 1.1f;
        cuerpo.linearVelocity = Vector3.Lerp(cuerpo.linearVelocity, quiere, Time.fixedDeltaTime * 4.5f);

        if (ve && Time.time > proximoRuido)
        {
            proximoRuido = Time.time + Random.Range(1.4f, 2.6f);
            SonidosCapitulo.TocarEn("polilla", transform.position, 0.3f, Random.Range(0.9f, 1.15f));
        }
    }

    void OnCollisionEnter(Collision c)
    {
        if (!c.gameObject.CompareTag("Player")) return;
        retirada = Time.time + 1.1f;
        if (LatidoCorazon.Actual != null) LatidoCorazon.Actual.Apagar(segundosSinLuz);
    }

    void Update()
    {
        float aleteo = Mathf.Sin(Time.time * (Time.time < deslumbrada ? 34f : 24f) + fase) * 52f + 12f;
        if (alaDerecha != null) alaDerecha.localRotation = Quaternion.Euler(0f, aleteo, 0f);
        if (alaIzquierda != null) alaIzquierda.localRotation = Quaternion.Euler(0f, -aleteo, 0f);
        if (visual != null && cuerpo != null) visual.localRotation = Quaternion.Slerp(visual.localRotation, Quaternion.Euler(0f, 0f, -cuerpo.linearVelocity.x * 7f), Time.deltaTime * 6f);
    }
}
