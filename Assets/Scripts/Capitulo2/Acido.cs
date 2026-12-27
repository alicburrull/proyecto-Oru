using UnityEngine;

/// <summary>
/// Balsa de ácido. Puede subir y bajar como una marea o, con "persigue", empezar a subir sin parar
/// cuando Oru entra en la zona (el BoxCollider trigger). Quema y hace saltar a Oru hacia arriba.
/// El objeto se coloca en la superficie, en el centro de la balsa.
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Acido : MonoBehaviour
{
    public float ancho = 30f;
    public float profundidad = 6f;
    public int danio = 1;
    [Tooltip("Velocidad con la que Oru sale despedido hacia arriba")]
    public float salto = 13f;

    [Header("Marea")]
    public float marea = 0f;
    public float segundosMarea = 7f;

    [Header("Persecución")]
    public bool persigue = false;
    public float velocidadSubida = 1.7f;
    [Tooltip("Si Oru se aleja más de estos metros, el ácido sube más deprisa")]
    public float distanciaMaxima = 9f;
    public float alturaFinal = 60f;
    [Tooltip("Altura de Oru a partir de la cual empieza a subir")]
    public float alturaDespertar = 0f;

    /// <summary>Metros que sube además de la marea. Lo usa el jefe del estómago para inundar su sala.</summary>
    [HideInInspector] public float extra;

    public float Altura => transform.position.y;
    public bool Subiendo { get; private set; }

    private Vector3 origen;
    private Collider oru;
    private Rigidbody cuerpoOru;
    private ColisionJugador vida;
    private MovimientoJugador movimiento;
    private Mesh malla;
    private float siguiente;

    void Awake()
    {
        origen = transform.position;
        CrearMalla();
    }

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p == null) return;
        oru = p.GetComponent<Collider>();
        cuerpoOru = p.GetComponent<Rigidbody>();
        vida = p.GetComponentInParent<ColisionJugador>();
        movimiento = p.GetComponent<MovimientoJugador>();
    }

    void OnDestroy()
    {
        if (malla != null) Destroy(malla);
    }

    void FixedUpdate()
    {
        Vector3 p = transform.position;
        if (persigue) p.y = Perseguir(p.y);
        else p.y = origen.y + extra + Mathf.Sin(Time.fixedTime / segundosMarea * Mathf.PI * 2f) * marea;
        transform.position = p;

        if (oru == null || vida == null) return;
        Bounds b = oru.bounds;
        if (b.center.x < p.x - ancho * 0.5f || b.center.x > p.x + ancho * 0.5f) return;
        if (b.min.y > p.y - 0.25f || b.min.y < p.y - profundidad - 2f) return;
        if (vida.VidaActual > 0) Quemar(new Vector3(b.center.x, p.y, 0.5f));
        else cuerpoOru.linearVelocity = new Vector3(0f, Mathf.Max(cuerpoOru.linearVelocity.y, -0.8f), 0f); // Se hunde despacio
    }

    float Perseguir(float y)
    {
        if (oru == null) return y;
        float pies = oru.bounds.min.y;
        if (!Subiendo)
        {
            bool dentro = Mathf.Abs(oru.bounds.center.x - transform.position.x) < ancho * 0.5f && pies > alturaDespertar;
            if (!dentro) return y;
            Subiendo = true;
            Efectos.Sacudir(0.5f);
            SonidosCapitulo.Tocar("anillo", 1f, 0.6f);
        }
        float v = velocidadSubida;
        float lejos = pies - y - distanciaMaxima;
        if (lejos > 0f) v += lejos * 0.7f;
        return Mathf.Min(alturaFinal, y + v * Time.fixedDeltaTime);
    }

    void Quemar(Vector3 sitio)
    {
        if (Time.time < siguiente) return;
        siguiente = Time.time + 0.35f;
        vida.RecibirDanio(danio, sitio, 0f, 0f, 0.05f);
        if (vida.VidaActual <= 0) return;
        movimiento.AplicarEmpuje(new Vector3(cuerpoOru.linearVelocity.x * 0.4f, salto, 0f), 0.12f);
        oru.GetComponent<SaltoJugador>()?.PonerSaltosGastados(1);
        Efectos.Salpicar(sitio, new Color(0.75f, 1f, 0.25f), 22, 6f, 0.35f, true);
        SonidosCapitulo.Tocar("acido", 0.8f, Random.Range(0.95f, 1.08f));
    }

    void CrearMalla()
    {
        const float zFrente = -1.05f, zFondo = 4.6f;
        int n = Mathf.Max(2, Mathf.CeilToInt(ancho / 0.6f));
        Vector3[] v = new Vector3[(n + 1) * 6];
        Vector2[] uv = new Vector2[v.Length];
        int[] tri = new int[n * 24];
        for (int i = 0; i <= n; i++)
        {
            float x = -ancho * 0.5f + ancho * i / n;
            // Frente: superficie, un metro más abajo y el fondo. Arriba: cerca, medio y lejos
            v[i * 6] = new Vector3(x, 0f, zFrente); uv[i * 6] = new Vector2(0f, 0f);
            v[i * 6 + 1] = new Vector3(x, -1f, zFrente); uv[i * 6 + 1] = new Vector2(0f, 1f);
            v[i * 6 + 2] = new Vector3(x, -profundidad, zFrente); uv[i * 6 + 2] = new Vector2(0f, profundidad);
            v[i * 6 + 3] = new Vector3(x, 0f, zFrente); uv[i * 6 + 3] = new Vector2(1f, 0f);
            v[i * 6 + 4] = new Vector3(x, 0f, 1.5f); uv[i * 6 + 4] = new Vector2(1f, 0f);
            v[i * 6 + 5] = new Vector3(x, 0f, zFondo); uv[i * 6 + 5] = new Vector2(1f, 0f);
        }
        int k = 0;
        for (int i = 0; i < n; i++)
        {
            foreach (int f in new[] { 0, 1, 3, 4 })
            {
                int a = i * 6 + f, b = a + 6;
                tri[k++] = a; tri[k++] = b; tri[k++] = a + 1;
                tri[k++] = b; tri[k++] = b + 1; tri[k++] = a + 1;
            }
        }
        malla = new Mesh { name = "Acido" };
        malla.vertices = v;
        malla.uv = uv;
        malla.triangles = tri;
        malla.RecalculateBounds();
        Bounds caja = malla.bounds;
        caja.Expand(1f);
        malla.bounds = caja;
        GetComponent<MeshFilter>().sharedMesh = malla;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.6f, 1f, 0.2f, 0.6f);
        Gizmos.DrawWireCube(transform.position + Vector3.down * profundidad * 0.5f, new Vector3(ancho, profundidad, 4f));
    }
}
