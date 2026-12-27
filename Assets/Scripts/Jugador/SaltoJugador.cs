using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class SaltoJugador : MonoBehaviour
{
    [Header("Configuración de salto")]
    public float fuerzaSalto = 7.5f;
    public int maxSaltos = 2;

    [Header("Tacto del salto (la altura máxima es siempre la misma)")]
    [Tooltip("Si se pulsa saltar un poco antes de tocar el suelo, el salto sale al aterrizar")]
    public float margenAntesDeCaer = 0.12f;
    [Tooltip("Tiempo que se sigue contando como en el suelo al salirse de un borde")]
    public float margenTrasElBorde = 0.1f;
    [Tooltip("Al soltar el botón mientras sube, parte de la velocidad que le queda. 1 = el salto siempre sale entero")]
    [Range(0.2f, 1f)] public float corteAlSoltar = 0.45f;
    [Tooltip("Gravedad extra al bajar: 1 = la misma que al subir")]
    public float gravedadAlCaer = 1.35f;
    public float velocidadMaximaCaida = 22f;

    public bool EstaEnSuelo { get; private set; } = true;

    /// <summary>Otra habilidad lleva la caída: ni gravedad extra ni salto normal.</summary>
    public bool Suspendido { get; set; }
    /// <summary>Si alguien devuelve true, el salto ya está hecho (por ejemplo, desde una pared).</summary>
    public event System.Func<bool> SaltoEspecial;
    /// <summary>Velocidad de la plataforma móvil sobre la que está Oru.</summary>
    public Vector3 VelocidadSuelo => EstaEnSuelo && plataforma != null ? plataforma.Velocidad : Vector3.zero;

    private Rigidbody rb;
    private Collider col;
    private Animator anim;
    private AudioJugador audioJugador;
    private int contadorSaltos = 0;
    private float ultimaPulsacion = -10f;
    private float salidaDelSuelo = -1f;
    private float velocidadCaida = 0f;
    private float saltoEn = -1f; // Cuándo salió el salto que todavía se puede acortar; -1 si no hay
    private PlataformaMovil plataforma;
    private Collider ultimoSuelo;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
        audioJugador = GetComponent<AudioJugador>();
    }

    void Start()
    {
        foreach (Animator a in GetComponentsInChildren<Animator>(true))
        {
            if (a != null && a.runtimeAnimatorController != null)
            {
                anim = a;
                break;
            }
        }
    }

    void Update()
    {
        // Deja de contar como suelo un instante después de perder el contacto: perdona las pulsaciones
        // tardías en los bordes y evita parpadeos al pasar de un bloque al siguiente
        if (EstaEnSuelo && salidaDelSuelo >= 0f && Time.time - salidaDelSuelo > margenTrasElBorde)
        {
            EstaEnSuelo = false;
        }

        if (MenuPausa.BloqueaEntradaJugador) return;

        if (Entrada.Pulsada(Accion.Saltar))
        {
            ultimaPulsacion = Time.time;
        }

        if (Time.time - ultimaPulsacion > margenAntesDeCaer) return;

        if (SaltoEspecial != null)
        {
            foreach (System.Func<bool> especial in SaltoEspecial.GetInvocationList())
            {
                if (!especial()) continue;
                ultimaPulsacion = -10f;
                return;
            }
        }

        if (contadorSaltos < maxSaltos && !Suspendido)
        {
            ultimaPulsacion = -10f;
            EjecutarSalto();
        }
    }

    void FixedUpdate()
    {
        float vy = rb.linearVelocity.y;
        velocidadCaida = Mathf.Max(0f, -vy);
        if (saltoEn >= 0f) vy = AcortarSalto(vy);

        // En una plataforma que baja, Oru baja con ella en vez de ir dando saltitos
        if (VelocidadSuelo.y < 0f && salidaDelSuelo < 0f && vy > VelocidadSuelo.y)
        {
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, VelocidadSuelo.y, 0f);
        }

        if (vy >= 0f || EstaEnSuelo || rb.isKinematic || Suspendido) return;

        if (vy > -velocidadMaximaCaida)
        {
            rb.AddForce(Physics.gravity * (gravedadAlCaer - 1f), ForceMode.Acceleration);
        }
    }

    /// <summary>
    /// Salto corto: si se suelta el botón mientras sube, frena. Solo toca los saltos normales: si a Oru lo empuja otra cosa
    /// (viento, un golpe, una seta, una pared), la velocidad ya no es la del salto y se deja como está.
    /// </summary>
    float AcortarSalto(float vy)
    {
        float lleva = Time.time - saltoEn, propia = fuerzaSalto + Physics.gravity.y * lleva;
        if (vy <= 0f || Suspendido || rb.isKinematic || Mathf.Abs(vy - propia) > 1.2f)
        {
            saltoEn = -1f;
            return vy;
        }
        // Un toque muy rápido también tiene que levantar a Oru del suelo
        if (lleva < 0.07f || MenuPausa.BloqueaEntradaJugador || Entrada.Mantenida(Accion.Saltar)) return vy;

        saltoEn = -1f;
        vy *= corteAlSoltar;
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, vy, 0f);
        return vy;
    }

    /// <summary>Para las habilidades que devuelven o gastan saltos del aire.</summary>
    public void PonerSaltosGastados(int cuantos)
    {
        contadorSaltos = cuantos;
        saltoEn = -1f;
        EstaEnSuelo = false;
        salidaDelSuelo = -1f;
        ultimaPulsacion = -10f;
    }

    void EjecutarSalto()
    {
        bool estabaEnSuelo = EstaEnSuelo;

        Vector3 vel = rb.linearVelocity;
        vel.y = fuerzaSalto;
        vel.z = 0f;
        rb.linearVelocity = vel;

        contadorSaltos++;
        saltoEn = Time.time;
        EstaEnSuelo = false;
        salidaDelSuelo = -1f;

        if (audioJugador == null) audioJugador = GetComponent<AudioJugador>();
        audioJugador?.ReproducirSalto(esDobleSalto: !estabaEnSuelo || contadorSaltos > 1);
        Efectos.PolvoSalto(PuntoPies(), !estabaEnSuelo);

        if (anim != null)
        {
            anim.SetBool("EnAire", true);
            if (!estabaEnSuelo)
            {
                anim.ResetTrigger("Saltar");
                anim.SetTrigger("Saltar");
            }
        }
    }

    Vector3 PuntoPies()
    {
        return col != null ? new Vector3(transform.position.x, col.bounds.min.y, transform.position.z) : transform.position;
    }

    void OnCollisionEnter(Collision collision)
    {
        ComprobarSuelo(collision);
    }

    void OnCollisionStay(Collision collision)
    {
        ComprobarSuelo(collision);
    }

    void OnCollisionExit(Collision collision)
    {
        if (collision.gameObject.CompareTag("Suelo") || collision.gameObject.name == "Suelo")
        {
            salidaDelSuelo = Time.time;
        }
    }

    void ComprobarSuelo(Collision collision)
    {
        if (!collision.gameObject.CompareTag("Suelo") && collision.gameObject.name != "Suelo")
        {
            return;
        }

        if (collision.collider != ultimoSuelo)
        {
            ultimoSuelo = collision.collider;
            plataforma = ultimoSuelo.GetComponentInParent<PlataformaMovil>();
        }
        float subeSuelo = plataforma != null ? plataforma.Velocidad.y + 0.5f : 0f;

        foreach (ContactPoint contacto in collision.contacts)
        {
            if (contacto.normal.y > 0.5f && rb.linearVelocity.y - Mathf.Max(0f, subeSuelo) <= 0.1f)
            {
                if (!EstaEnSuelo) Efectos.PolvoAterrizaje(PuntoPies(), velocidadCaida);
                contadorSaltos = 0;
                EstaEnSuelo = true;
                salidaDelSuelo = -1f;
                break;
            }
        }
    }
}
