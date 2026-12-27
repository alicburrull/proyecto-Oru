using UnityEngine;

/// <summary>
/// La página en blanco (capítulo 5): el mundo no se ve hasta que se pinta. Guarda en una textura qué partes están pintadas
/// y la comparte con los shaders Oru/Papel. Oru pinta al pisar, al caer, al tocar paredes y con la espada.
/// </summary>
[DefaultExecutionOrder(60)]
public class Pintura : MonoBehaviour
{
    public static Pintura Actual { get; private set; }

    [Tooltip("Esquina de abajo a la izquierda y tamaño, en metros")]
    public Rect zona = new Rect(-12f, -14f, 180f, 45f);
    public int ancho = 2048, alto = 512;

    private byte[] datos;
    private Texture2D textura;
    private bool sucia;
    private Transform oru;
    private Collider cuerpo;
    private SaltoJugador salto;
    private MovimientoJugador movimiento;
    private Rigidbody rb;
    private bool enSuelo;
    private float caida, tajo = -1f, siguienteTajo;
    private Vector3 ultimo;
    private static readonly int Mapa = Shader.PropertyToID("_OruPintura"), Marco = Shader.PropertyToID("_OruPinturaMarco");

    void Awake()
    {
        Actual = this;
        datos = new byte[ancho * alto];
        textura = new Texture2D(ancho, alto, TextureFormat.R8, false, true) { name = "Pintura", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        Subir();
        Shader.SetGlobalTexture(Mapa, textura);
        Shader.SetGlobalVector(Marco, new Vector4(zona.x, zona.y, 1f / zona.width, 1f / zona.height));
    }

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p == null) return;
        oru = p.transform;
        cuerpo = p.GetComponent<Collider>();
        salto = p.GetComponent<SaltoJugador>();
        movimiento = p.GetComponent<MovimientoJugador>();
        rb = p.GetComponent<Rigidbody>();
        ultimo = oru.position + Vector3.one * 9f;
    }

    void OnDestroy()
    {
        if (Actual == this) Actual = null;
        Shader.SetGlobalTexture(Mapa, Texture2D.blackTexture);
        Destroy(textura);
    }

    void Subir()
    {
        textura.SetPixelData(datos, 0);
        textura.Apply(false);
        sucia = false;
    }

    /// <summary>Pinta una mancha de tinta. Con fuerza negativa, borra.</summary>
    public void Manchar(Vector3 p, float radio, float fuerza = 1f)
    {
        float ex = ancho / zona.width, ey = alto / zona.height;
        int x0 = Mathf.Max(0, (int)((p.x - radio - zona.x) * ex)), x1 = Mathf.Min(ancho - 1, (int)((p.x + radio - zona.x) * ex) + 1);
        int y0 = Mathf.Max(0, (int)((p.y - radio - zona.y) * ey)), y1 = Mathf.Min(alto - 1, (int)((p.y + radio - zona.y) * ey) + 1);
        float s = p.x * 1.7f + p.y;
        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                float dx = (x + 0.5f) / ex + zona.x - p.x, dy = (y + 0.5f) / ey + zona.y - p.y;
                float a = Mathf.Atan2(dy, dx), r = radio * (0.84f + 0.10f * Mathf.Sin(a * 5f + s) + 0.06f * Mathf.Sin(a * 11f - s * 2f));
                float k = Mathf.Clamp01((r - Mathf.Sqrt(dx * dx + dy * dy)) / 0.35f) * Mathf.Abs(fuerza);
                if (k <= 0f) continue;
                int i = y * ancho + x;
                datos[i] = fuerza > 0f ? (byte)Mathf.Max(datos[i], k * 255f) : (byte)Mathf.Min(datos[i], (1f - k) * 255f);
            }
        }
        sucia = true;
    }

    public float Cuanta(Vector3 p)
    {
        int x = (int)((p.x - zona.x) / zona.width * ancho), y = (int)((p.y - zona.y) / zona.height * alto);
        return x < 0 || y < 0 || x >= ancho || y >= alto ? 0f : datos[y * ancho + x] / 255f;
    }

    void Update()
    {
        if (oru == null) return;
        if (!MenuPausa.BloqueaEntradaJugador && Entrada.Pulsada(Accion.Atacar) && Time.time > siguienteTajo)
        {
            siguienteTajo = Time.time + 0.4f;
            tajo = Time.time + 0.14f;
        }
        if (tajo > 0f && Time.time > tajo)
        {
            // El tajo lanza tinta por delante
            tajo = -1f;
            float s = movimiento.DireccionActual;
            Vector3 c = cuerpo.bounds.center;
            Manchar(c + new Vector3(1.8f * s, 0f, 0f), 1.9f);
            Manchar(c + new Vector3(3.9f * s, -0.5f, 0f), 1.5f);
            Manchar(c + new Vector3(5.5f * s, -1f, 0f), 0.9f);
            Efectos.Salpicar(c + new Vector3(2f * s, 0f, -0.3f), new Color(0.10f, 0.09f, 0.16f), 18, 7f, 0.24f);
        }
    }

    void FixedUpdate()
    {
        if (oru == null) return;
        Bounds b = cuerpo.bounds;
        bool pisa = salto.EstaEnSuelo;
        if (pisa && !enSuelo)
        {
            float f = Mathf.Clamp01(-caida / 12f);
            Manchar(new Vector3(b.center.x, b.min.y, 0f), 1.2f + 1.3f * f);
            if (f > 0.3f) Efectos.Salpicar(new Vector3(b.center.x, b.min.y, 0f), new Color(0.10f, 0.09f, 0.16f), 10 + (int)(14 * f), 4f + 3f * f, 0.2f);
        }
        enSuelo = pisa;
        caida = rb.linearVelocity.y;
        if ((oru.position - ultimo).sqrMagnitude > 0.09f)
        {
            ultimo = oru.position;
            if (pisa) Manchar(new Vector3(b.center.x, b.min.y - 0.1f, 0f), 1.05f);
            foreach (float s in new[] { -1f, 1f })
            {
                if (Physics.Raycast(new Vector3(b.center.x, b.center.y, oru.position.z), Vector3.right * s, out RaycastHit h, b.extents.x + 0.3f, ~(1 << oru.gameObject.layer), QueryTriggerInteraction.Ignore) && !h.collider.CompareTag("Enemigo")) Manchar(h.point, 1.1f);
            }
        }
    }

    void LateUpdate()
    {
        if (sucia) Subir();
    }
}
