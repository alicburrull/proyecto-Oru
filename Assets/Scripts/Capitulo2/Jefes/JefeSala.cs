using System.Collections;
using UnityEngine;

/// <summary>
/// Base de los jefes de los capítulos nuevos: vida, barra, destello al recibir golpes y comprobaciones contra Oru.
/// Cada jefe escribe su pelea en Pelear() y cómo cae en Caer(). Solo recibe daño mientras Vulnerable es true.
/// </summary>
public abstract class JefeSala : MonoBehaviour, IDaniable
{
    [Header("Jefe")]
    public string nombreJefe = "Jefe";
    public Color colorBarra = new Color(0.8f, 0.25f, 0.15f);
    public float vidaMaxima = 30f;
    [Tooltip("Logro que se consigue al vencerlo. Vacío si no tiene")]
    public string logro = "";
    [Tooltip("Parte de la vida que puede perder de una vez antes de soltarse")]
    [Range(0.1f, 1f)] public float maximoPorDescuido = 0.28f;

    public bool Vulnerable { get; protected set; }
    public bool Vencido { get; private set; }
    public float Vida => vida;
    /// <summary>Qué está haciendo. Solo para mirar y para las pruebas.</summary>
    public string Haciendo { get; protected set; } = "";
    protected bool MediaVida => vida <= vidaMaxima * 0.5f;
    protected float Suelo => sala.Suelo;

    protected SalaJefe sala;
    protected Transform oru;
    protected Collider colOru;
    protected Rigidbody cuerpoOru;
    protected ColisionJugador vidaOru;
    protected MovimientoJugador movOru;
    protected SaltoJugador saltoOru;
    protected Renderer[] dibujos;
    protected MaterialPropertyBlock bloque;
    /// <summary>Cuánto se enciende el cuerpo entero al recibir un golpe.</summary>
    protected float fuerzaDestello = 1f;

    private float vida, perdidaAhora, golpe;
    private BarraVidaBossHUD barra;
    private static readonly int Golpe = Shader.PropertyToID("_Golpe");

    protected virtual void Awake()
    {
        vida = vidaMaxima;
        dibujos = GetComponentsInChildren<Renderer>(true);
        bloque = new MaterialPropertyBlock();
    }

    protected virtual void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p == null) return;
        oru = p.transform;
        colOru = p.GetComponent<Collider>();
        cuerpoOru = p.GetComponent<Rigidbody>();
        vidaOru = p.GetComponent<ColisionJugador>();
        movOru = p.GetComponent<MovimientoJugador>();
        saltoOru = p.GetComponent<SaltoJugador>();
    }

    public void Empezar(SalaJefe deSala)
    {
        sala = deSala;
        Logros.EmpiezaJefe(gameObject.scene.name);
        RegistroPruebas.EmpiezaJefe(nombreJefe);
        barra = BarraVidaBossHUD.Crear(nombreJefe, colorBarra);
        barra.ActualizarVida(vida, vidaMaxima);
        barra.Mostrar();
        // Si llega muy tocado, la sala le da un respiro antes de empezar
        if (vidaOru != null && vidaOru.VidaActual <= vidaOru.vidaMaxima / 2) SoltarOrbe();
        StartCoroutine(Pelear());
    }

    protected abstract IEnumerator Pelear();
    protected abstract IEnumerator Caer();

    /// <summary>Oru le da mientras no se le puede hacer daño.</summary>
    protected virtual void AlParar() { }
    protected virtual void AlHerir(int cantidad) { }

    protected void AbrirGuardia()
    {
        perdidaAhora = 0f;
        Vulnerable = true;
    }

    /// <summary>Ya ha perdido bastante de una vez: hay que ganarse el siguiente descuido.</summary>
    protected bool Harto => perdidaAhora >= vidaMaxima * maximoPorDescuido;

    public void RecibirDanio(int cantidad)
    {
        if (Vencido || sala == null) return;
        if (!Vulnerable || Harto)
        {
            AlParar();
            return;
        }

        float quita = Mathf.Min(cantidad, vidaMaxima * maximoPorDescuido - perdidaAhora);
        perdidaAhora += quita;
        Restar(quita);

        if (vida > 0f)
        {
            AlHerir(cantidad);
            return;
        }

        Vencer();
    }

    /// <summary>Se acabó: para lo que estuviera haciendo y empieza su final.</summary>
    protected void Vencer()
    {
        Vencido = true;
        Vulnerable = false;
        StopAllCoroutines();
        StartCoroutine(Morir());
    }

    /// <summary>Quita vida y enciende el destello, sin mirar si se le podía dar.</summary>
    protected void Restar(float cantidad)
    {
        bool entera = !MediaVida;
        vida = Mathf.Max(0f, vida - cantidad);
        if (vida < 0.01f) vida = 0f;
        // A mitad de pelea siempre cae una curación, justo cuando el jefe aprieta
        if (entera && MediaVida && vida > 0f) SoltarOrbe();
        golpe = 1f;
        barra.ActualizarVida(vida, vidaMaxima);
    }

    /// <summary>Una curación cerca de Oru, posada en el suelo que haya.</summary>
    void SoltarOrbe()
    {
        if (oru == null || sala == null) return;
        float lado = oru.position.x < sala.Centro ? 1f : -1f, px = Mathf.Clamp(oru.position.x + lado * 3.5f, sala.minimo.x + 1.5f, sala.maximo.x - 1.5f), py = oru.position.y;
        if (Nadar.Actual == null || !Nadar.Actual.Dentro)
        {
            foreach (RaycastHit h in Physics.RaycastAll(new Vector3(px, oru.position.y + 2.5f, 0.5f), Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore))
                if (h.collider.CompareTag("Suelo") && h.normal.y > 0.6f) { py = h.point.y + 0.3f; break; }
        }
        OrbeCuracion.CrearEn(new Vector3(px, Mathf.Clamp(py, sala.minimo.y + 0.3f, sala.maximo.y - 1f), 0.5f));
    }

    IEnumerator Morir()
    {
        Logros.JefeDerrotado(logro);
        RegistroPruebas.JefeVencido();
        Destroy(barra.gameObject, 0.8f);
        yield return Caer();
        sala.Vencida();
    }

    protected virtual void OnDestroy()
    {
        if (barra != null) Destroy(barra.gameObject);
    }

    protected virtual void Update()
    {
        if (golpe > 0f)
        {
            golpe = Mathf.Max(0f, golpe - Time.deltaTime / 0.16f);
            PonerEnTodos(Golpe, golpe * fuerzaDestello);
        }
    }

    protected void PonerEnTodos(int propiedad, float valor)
    {
        foreach (Renderer r in dibujos)
        {
            if (r == null) continue;
            r.GetPropertyBlock(bloque);
            bloque.SetFloat(propiedad, valor);
            r.SetPropertyBlock(bloque);
        }
    }

    // ---------------------------------------------------------------- Oru

    protected bool OruVivo => vidaOru != null && vidaOru.VidaActual > 0;
    protected Vector3 CentroOru => colOru.bounds.center;

    protected float DistanciaAOru(Vector2 punto)
    {
        Bounds b = colOru.bounds;
        float dx = Mathf.Max(b.min.x - punto.x, 0f, punto.x - b.max.x), dy = Mathf.Max(b.min.y - punto.y, 0f, punto.y - b.max.y);
        return Mathf.Sqrt(dx * dx + dy * dy);
    }

    /// <summary>Hace daño a Oru si está a menos de "radio" metros del punto (sin contar la profundidad).</summary>
    protected bool Tocar(Vector2 punto, float radio, int danio = 1, float empujeX = 9f, float empujeY = 5.5f)
    {
        if (!OruVivo || DistanciaAOru(punto) > radio) return false;
        vidaOru.RecibirDanio(danio, new Vector3(punto.x, punto.y, 0f), empujeX, empujeY, 0.3f);
        return true;
    }

    protected bool TocarCaja(Vector2 centro, Vector2 tamano, int danio = 1, float empujeX = 9f, float empujeY = 5.5f)
    {
        if (!OruVivo) return false;
        Bounds b = colOru.bounds;
        if (Mathf.Abs(b.center.x - centro.x) > b.extents.x + tamano.x * 0.5f || Mathf.Abs(b.center.y - centro.y) > b.extents.y + tamano.y * 0.5f) return false;
        vidaOru.RecibirDanio(danio, new Vector3(centro.x, centro.y, 0f), empujeX, empujeY, 0.3f);
        return true;
    }

    protected static float Suave(float t) { return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t)); }

    /// <summary>Repite "cada" con t de 0 a 1 durante los segundos que se pidan.</summary>
    protected IEnumerator Durante(float segundos, System.Action<float> cada)
    {
        for (float t = 0f; t < segundos; t += Time.deltaTime)
        {
            cada(t / segundos);
            yield return null;
        }
        cada(1f);
    }
}
