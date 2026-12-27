using UnityEngine;

/// <summary>Glóbulo rojo que se pisa: avanza un paso por su camino con cada latido. Al llegar al final da la vuelta (o vuelve a empezar).</summary>
public class Globulo : PlataformaMovil
{
    [Tooltip("Paradas, respecto a donde está colocado. La primera es (0,0,0)")]
    public Vector3[] paradas = { Vector3.zero, new Vector3(4f, 0f, 0f) };
    [Tooltip("Recorre las paradas en círculo en vez de ida y vuelta")]
    public bool circulo = false;
    public int desfase = 0;
    public float segundosPaso = 0.55f;
    public Transform dibujo;

    private int actual, antes;
    private float desde = -10f, hundido, aplasta;
    private bool encima;

    protected override void Awake()
    {
        base.Awake();
        actual = antes = Indice(desfase);
    }

    void OnEnable() { if (PulsoMadre.Actual != null) PulsoMadre.Actual.AlLatir += Paso; }
    void Start() { OnDisable(); OnEnable(); }
    void OnDisable() { if (PulsoMadre.Actual != null) PulsoMadre.Actual.AlLatir -= Paso; }

    int Indice(int n)
    {
        if (paradas.Length < 2) return 0;
        if (circulo) return n % paradas.Length;
        int ida = 2 * (paradas.Length - 1), k = n % ida;
        return k < paradas.Length ? k : ida - k;
    }

    void Paso()
    {
        antes = actual;
        actual = Indice(PulsoMadre.Actual.Numero + desfase);
        desde = Time.time;
        aplasta = 1f;
    }

    protected override Vector3 Destino(float t)
    {
        float k = Mathf.Clamp01((Time.time - desde) / segundosPaso);
        k = 1f - Mathf.Pow(1f - k, 3f);
        hundido = Mathf.MoveTowards(hundido, encima ? 0.16f : 0f, Time.fixedDeltaTime * 1.2f);
        encima = false;
        return origen + Vector3.Lerp(paradas[antes], paradas[actual], k) + Vector3.up * (0.06f * Mathf.Sin(t * 1.6f + origen.x) - hundido);
    }

    void OnCollisionStay(Collision c)
    {
        if (c.gameObject.CompareTag("Player") && c.contactCount > 0 && c.GetContact(0).normal.y < -0.5f) encima = true;
    }

    void Update()
    {
        aplasta = Mathf.MoveTowards(aplasta, 0f, Time.deltaTime * 2.2f);
        if (dibujo != null) dibujo.localScale = new Vector3(1f + 0.10f * aplasta, 1f - 0.16f * aplasta, 1f + 0.10f * aplasta);
    }
}
