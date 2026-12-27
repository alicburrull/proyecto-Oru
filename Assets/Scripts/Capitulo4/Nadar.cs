using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Habilidad del capítulo 4: Oru nada en las masas de agua (Marea).
/// Espacio da una brazada hacia arriba, Abajo bucea y Retroceso lanza una estocada con la espada por delante.
/// En la superficie flota, y desde ahí Espacio salta fuera del agua. La añade NivelCapitulo.
/// </summary>
[DefaultExecutionOrder(-60)]
[RequireComponent(typeof(Rigidbody), typeof(SaltoJugador), typeof(MovimientoJugador))]
public class Nadar : MonoBehaviour
{
    public static Nadar Actual { get; private set; }

    public float velocidad = 5.6f;
    public float velocidadVertical = 4.6f;
    public float brazada = 5.4f;
    public float esperaBrazada = 0.28f;
    public float saltoFuera = 8.6f;
    [Header("Estocada")]
    public float estocada = 13f;
    public float duraEstocada = 0.26f;
    public float esperaEstocada = 0.55f;

    /// <summary>El cuerpo está cubierto de agua.</summary>
    public bool Dentro { get; private set; }
    /// <summary>Tiene la cabeza fuera.</summary>
    public bool EnSuperficie { get; private set; }
    public bool EnEstocada => Time.time < finEstocada;

    private Rigidbody rb;
    private Collider col;
    private SaltoJugador salto;
    private MovimientoJugador movimiento;
    private ColisionJugador vida;
    private GolpePicado picado;
    private ClavarEspada clavar;
    private AtaqueJugador ataque;
    private Animator anim;
    private Transform modelo;
    private Quaternion giroLimpio;
    private Vector3 sitioLimpio;
    private bool desviado, saltando;
    private float finEstocada, siguienteEstocada, siguienteBrazada, inclinacion, siguienteBurbuja;
    private Vector2 corriente;
    private readonly HashSet<Object> tocados = new HashSet<Object>();

    void Awake()
    {
        Actual = this;
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
        salto = GetComponent<SaltoJugador>();
        movimiento = GetComponent<MovimientoJugador>();
        vida = GetComponent<ColisionJugador>();
        ataque = GetComponent<AtaqueJugador>();
        salto.SaltoEspecial += Brazada;
    }

    void Start()
    {
        picado = GetComponent<GolpePicado>();
        clavar = GetComponent<ClavarEspada>();
        modelo = movimiento.modeloVisual;
        foreach (Animator a in GetComponentsInChildren<Animator>(true))
        {
            if (a.runtimeAnimatorController != null) { anim = a; break; }
        }
    }

    void OnDestroy()
    {
        if (Actual == this) Actual = null;
        if (salto != null) salto.SaltoEspecial -= Brazada;
    }

    void Update()
    {
        // El giro del cuerpo al nadar se quita antes de que MovimientoJugador calcule el suyo
        if (desviado && modelo != null)
        {
            modelo.localRotation = giroLimpio;
            modelo.localPosition = sitioLimpio;
            desviado = false;
        }

        if (!Dentro || MenuPausa.BloqueaEntradaJugador || vida.VidaActual <= 0) return;
        if (Entrada.Pulsada(Accion.Atacar) && !salto.EstaEnSuelo && Time.time > siguienteEstocada && !movimiento.EmpujeActivo)
        {
            finEstocada = Time.time + duraEstocada;
            siguienteEstocada = Time.time + esperaEstocada;
            tocados.Clear();
            SonidosCapitulo.Tocar("picado", 0.6f, 1.2f);
            Efectos.Salpicar(col.bounds.center, new Color(0.8f, 0.95f, 1f), 10, 3f, 0.16f, true);
        }
    }

    bool Brazada()
    {
        if (!Dentro) return false;
        if (Time.time < siguienteBrazada) return true;
        siguienteBrazada = Time.time + esperaBrazada;

        if (EnSuperficie || salto.EstaEnSuelo && !Hundido(1.6f))
        {
            // Desde la superficie sale de un salto, y le queda el salto del aire
            Salir();
            saltando = true;
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, saltoFuera, 0f);
            salto.PonerSaltosGastados(1);
            Chapoteo(0.7f);
            return true;
        }

        rb.linearVelocity = new Vector3(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, 0f) * 0.3f + brazada, 0f);
        SonidosCapitulo.Tocar("rebote", 0.3f, 0.7f);
        Efectos.Salpicar(new Vector3(transform.position.x, col.bounds.min.y, 0.2f), new Color(0.75f, 0.93f, 1f), 7, 2.2f, 0.14f, true);
        return true;
    }

    bool Hundido(float metros)
    {
        Marea m = Marea.En(transform.position.x, transform.position.y);
        return m != null && col.bounds.max.y < m.Altura - metros + 1.6f - 0.2f;
    }

    void FixedUpdate()
    {
        Bounds b = col.bounds;
        Marea agua = Marea.En(b.center.x, b.center.y);
        float cubre = agua != null ? agua.Altura - b.center.y : -1f; // metros de agua sobre el centro del cuerpo
        if (saltando && (rb.linearVelocity.y < 1f || cubre < -0.6f)) saltando = false;
        bool dentro = agua != null && !saltando && cubre > (Dentro ? -0.35f : 0.05f);
        if (dentro != Dentro)
        {
            if (dentro) Entrar(); else Salir();
        }
        if (!Dentro) return;

        EnSuperficie = cubre < 0.55f;
        bool enPicado = picado != null && picado.EnPicado;
        if (enPicado && cubre < 2.2f) return; // El picado entra en el agua con toda su fuerza
        if (enPicado) picado.Interrumpir();

        salto.Suspendido = true;
        movimiento.Bloqueado = true;
        if (vida.VidaActual <= 0)
        {
            rb.linearVelocity = new Vector3(0f, Mathf.Max(rb.linearVelocity.y, -0.8f), 0f);
            return;
        }
        if (movimiento.EmpujeActivo) return;

        float dt = Time.fixedDeltaTime;
        Vector3 v = rb.linearVelocity;
        v.y -= Physics.gravity.y * dt; // el agua sostiene a Oru

        if (EnEstocada)
        {
            v = new Vector3(movimiento.DireccionActual * estocada, v.y * 0.6f, 0f);
            Pinchar();
        }
        else
        {
            bool pausa = MenuPausa.BloqueaEntradaJugador;
            bool abajo = !pausa && Entrada.Mantenida(Accion.Abajo);
            bool arriba = !pausa && Entrada.Mantenida(Accion.Arriba);

            float quiereX = movimiento.DireccionPulsada * velocidad;
            v.x = Mathf.MoveTowards(v.x, quiereX + corriente.x, (quiereX != 0f ? 26f : 12f) * dt);

            float quiereY;
            if (abajo) quiereY = -velocidadVertical;
            else if (arriba && !EnSuperficie) quiereY = velocidadVertical;
            else if (EnSuperficie) quiereY = Mathf.Clamp((cubre - 0.12f + Mathf.Sin(Time.time * 2.1f) * 0.06f) * 5f, -2f, 3f) + agua.Velocidad;
            else quiereY = -0.35f; // se hunde muy despacio
            v.y = Mathf.MoveTowards(v.y, quiereY + corriente.y, (abajo || arriba ? 20f : EnSuperficie ? 24f : 7f) * dt);
        }
        rb.linearVelocity = new Vector3(v.x, v.y, 0f);
        corriente = Vector2.zero;

        if (!EnSuperficie && Time.time > siguienteBurbuja)
        {
            siguienteBurbuja = Time.time + Random.Range(0.5f, 1.3f);
            Efectos.Salpicar(new Vector3(b.center.x + movimiento.DireccionActual * 0.4f, b.max.y, 0.2f), new Color(0.8f, 0.95f, 1f), 2, 0.8f, 0.12f, true);
        }
    }

    /// <summary>La llaman las corrientes en cada FixedUpdate mientras Oru está dentro.</summary>
    public void Empujar(Vector2 v)
    {
        corriente += v;
    }

    void Entrar()
    {
        Dentro = true;
        float caida = -rb.linearVelocity.y;
        if (picado == null || !picado.EnPicado) rb.linearVelocity = new Vector3(rb.linearVelocity.x * 0.8f, rb.linearVelocity.y * 0.42f, 0f);
        if (clavar != null) clavar.enabled = false;
        if (picado != null && !picado.EnPicado) picado.enabled = false;
        if (anim != null) anim.SetBool("Nado", true);
        Chapoteo(Mathf.Clamp01(caida / 14f));
    }

    void Salir()
    {
        Dentro = EnSuperficie = false;
        finEstocada = 0f;
        salto.Suspendido = false;
        movimiento.Bloqueado = false;
        if (clavar != null) clavar.enabled = true;
        if (picado != null) picado.enabled = true;
        if (anim != null) anim.SetBool("Nado", false);
    }

    void Chapoteo(float fuerza)
    {
        Marea m = Marea.En(transform.position.x, transform.position.y);
        if (m == null) return;
        Efectos.Salpicar(new Vector3(transform.position.x, m.Altura, 0f), new Color(0.78f, 0.95f, 1f), 8 + (int)(26 * fuerza), 3f + 5f * fuerza, 0.26f, true);
        SonidosCapitulo.Tocar("acido", 0.25f + 0.35f * fuerza, 1.35f - 0.3f * fuerza);
    }

    void Pinchar()
    {
        Bounds b = col.bounds;
        Vector3 centro = b.center + Vector3.right * (movimiento.DireccionActual * 1.1f);
        foreach (Collider c in Physics.OverlapBox(centro, new Vector3(1.1f, 0.7f, 0.8f), Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Collide))
        {
            if (c.transform.IsChildOf(transform)) continue;
            IDaniable objetivo = c.GetComponentInParent<IDaniable>();
            if (objetivo == null || !tocados.Add(objetivo as Object)) continue;
            GestorAudioJuego.AsegurarInstancia().NotificarImpactoEnemigo(c.gameObject);
            objetivo.RecibirDanio(ataque != null ? ataque.danioRapido : 1);
            Efectos.Impacto(c.bounds.ClosestPoint(centro), movimiento.DireccionActual, false);
            vida.Proteger(0.35f);
        }
    }

    void LateUpdate()
    {
        if (modelo == null) return;
        float quiere = 0f;
        if (Dentro && !salto.EstaEnSuelo)
        {
            Vector3 v = rb.linearVelocity;
            float adelante = Mathf.Clamp01(Mathf.Abs(v.x) / velocidad);
            quiere = EnSuperficie ? 30f * adelante - 24f : Mathf.Atan2(-v.y, Mathf.Max(1.2f, Mathf.Abs(v.x))) * Mathf.Rad2Deg * 0.8f;
            if (EnEstocada) quiere = 8f;
        }
        inclinacion = Mathf.Lerp(inclinacion, quiere, 1f - Mathf.Exp(-8f * Time.deltaTime));
        if (Mathf.Abs(inclinacion) < 0.2f && !Dentro) return;

        giroLimpio = modelo.localRotation;
        sitioLimpio = modelo.localPosition;
        desviado = true;
        modelo.RotateAround(col.bounds.center, Vector3.forward, -inclinacion * movimiento.DireccionActual);
    }
}
