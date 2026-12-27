using UnityEngine;

/// <summary>
/// Anillo de músculo que cierra el pozo de la garganta: dos labios que salen de las paredes y se juntan.
/// Cerrado se puede pisar; al abrirse, Oru cae. Si lo pilla en medio al cerrarse, le hace daño y lo escupe hacia arriba.
/// Con desfases seguidos, varios anillos forman la oleada con la que traga el gusano.
/// </summary>
public class AnilloGarganta : MonoBehaviour
{
    public Transform labioIzquierdo, labioDerecho;
    [Tooltip("Metros que se mete cada labio en la pared cuando el anillo está abierto")]
    public float apertura = 5.4f;
    public float cadaCuanto = 4.4f;
    public float desfase = 0f;
    public float abierto = 2f;
    public float aviso = 0.5f;
    public float cierre = 0.28f;
    public float cerrado = 1.3f;
    public int danio = 1;

    private Rigidbody cuerpoIzq, cuerpoDer;
    private Vector3 baseIzq, baseDer;
    private Collider[] colisiones;
    private Collider oru;
    private Rigidbody cuerpoOru;
    private bool cerrando;
    private Renderer[] dibujos;
    private MaterialPropertyBlock bloque;
    private static readonly int Brillo = Shader.PropertyToID("_Aviso");

    void Awake()
    {
        cuerpoIzq = Preparar(labioIzquierdo);
        cuerpoDer = Preparar(labioDerecho);
        baseIzq = labioIzquierdo.position;
        baseDer = labioDerecho.position;
        colisiones = GetComponentsInChildren<Collider>();
        dibujos = GetComponentsInChildren<Renderer>();
        bloque = new MaterialPropertyBlock();
    }

    static Rigidbody Preparar(Transform t)
    {
        Rigidbody r = t.GetComponent<Rigidbody>();
        if (r == null) r = t.gameObject.AddComponent<Rigidbody>();
        r.isKinematic = true;
        r.interpolation = RigidbodyInterpolation.Interpolate;
        return r;
    }

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p == null) return;
        oru = p.GetComponent<Collider>();
        cuerpoOru = p.GetComponent<Rigidbody>();
    }

    void FixedUpdate()
    {
        float t = Mathf.Repeat(Time.fixedTime + desfase, cadaCuanto);
        float fuera, brillo = 0f;
        bool ahoraCierra = false;

        if (t < abierto) fuera = 0f;
        else if ((t -= abierto) < aviso)
        {
            float k = t / aviso;
            fuera = 0.10f * k + 0.02f * Mathf.Sin(Time.fixedTime * 60f) * k;
            brillo = k;
        }
        else if ((t -= aviso) < cierre)
        {
            float k = t / cierre;
            fuera = Mathf.Lerp(0.10f, 1f, k * k);
            brillo = 1f;
            ahoraCierra = true;
        }
        else if ((t -= cierre) < cerrado) fuera = 1f;
        else
        {
            float k = Mathf.Clamp01((t - cerrado) / Mathf.Max(0.1f, cadaCuanto - abierto - aviso - cierre - cerrado));
            fuera = 1f - Mathf.SmoothStep(0f, 1f, k);
        }

        cuerpoIzq.MovePosition(baseIzq + Vector3.left * (apertura * (1f - fuera)));
        cuerpoDer.MovePosition(baseDer + Vector3.right * (apertura * (1f - fuera)));

        if (ahoraCierra) Atrapar();
        if (cerrando && !ahoraCierra) AlCerrarse();
        cerrando = ahoraCierra;

        bloque.SetFloat(Brillo, brillo);
        foreach (Renderer r in dibujos) r.SetPropertyBlock(bloque);
    }

    void AlCerrarse()
    {
        SonidosCapitulo.TocarEn("anillo", transform.position, 0.85f, Random.Range(0.9f, 1.05f));
        Camera cam = Camera.main;
        if (cam != null && Vector2.Distance(cam.transform.position, transform.position) < 11f) Efectos.Sacudir(0.2f);
    }

    void Atrapar()
    {
        if (oru == null) return;
        Bounds b = oru.bounds;
        foreach (Collider c in colisiones)
        {
            if (!c.bounds.Intersects(b)) continue;
            // Si tiene los pies por encima del centro del anillo, se queda encima; si no, se ha quedado atrapado
            if (b.min.y > c.bounds.center.y) continue;
            oru.GetComponentInParent<ColisionJugador>()?.RecibirDanio(danio, new Vector3(c.bounds.center.x, b.center.y, 0f), 0f, 0f);
            cuerpoOru.position = new Vector3(Mathf.Lerp(cuerpoOru.position.x, transform.position.x, 0.5f), c.bounds.max.y + 0.1f, cuerpoOru.position.z);
            cuerpoOru.linearVelocity = new Vector3(0f, 7f, 0f);
            return;
        }
    }
}
