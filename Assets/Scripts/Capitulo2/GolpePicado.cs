using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Habilidad del capítulo 2: atacar en el aire hace caer a Oru en picado con la espada hacia abajo.
/// Rebota en enemigos y en todo lo que sea IRebotable (las burbujas del estómago) y le devuelve el salto del aire.
/// La añade NivelCapitulo en los niveles donde está permitida.
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(SaltoJugador), typeof(MovimientoJugador))]
public class GolpePicado : MonoBehaviour
{
    public float velocidadCaida = 19f;
    public float preparacion = 0.09f;
    public float reboteEnemigo = 10.5f;
    public float alturaMinima = 0.7f;

    /// <summary>Lo consultan los enemigos con caparazón: solo les hace daño este golpe.</summary>
    public static bool Golpeando { get; private set; }

    public bool EnPicado { get; private set; }

    private Rigidbody rb;
    private Collider col;
    private SaltoJugador salto;
    private MovimientoJugador movimiento;
    private ColisionJugador vida;
    private AtaqueJugador ataque;
    private ClavarEspada clavar;
    private Animator anim;
    private float inicio;
    private int rebotesSeguidos;
    private readonly HashSet<Object> yaGolpeados = new HashSet<Object>();

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
        salto = GetComponent<SaltoJugador>();
        movimiento = GetComponent<MovimientoJugador>();
        vida = GetComponent<ColisionJugador>();
        ataque = GetComponent<AtaqueJugador>();
        clavar = GetComponent<ClavarEspada>();
        foreach (Animator a in GetComponentsInChildren<Animator>(true))
        {
            if (a.runtimeAnimatorController != null) { anim = a; break; }
        }
    }

    void OnDestroy()
    {
        Golpeando = false;
    }

    void Update()
    {
        if (salto.EstaEnSuelo) rebotesSeguidos = 0;
        if (MenuPausa.BloqueaEntradaJugador || EnPicado) return;
        if (!Entrada.Pulsada(Accion.Atacar)) return;
        if (salto.EstaEnSuelo || movimiento.EmpujeActivo || vida.VidaActual <= 0) return;
        if (clavar != null && clavar.Colgado) return;
        if (Physics.Raycast(transform.position + Vector3.up * 0.2f, Vector3.down, alturaMinima + 0.2f, Physics.AllLayers, QueryTriggerInteraction.Ignore)) return;

        EnPicado = true;
        inicio = Time.time;
        yaGolpeados.Clear();
        salto.Suspendido = true;
        movimiento.Bloqueado = true;
        if (anim != null) anim.SetBool("Picado", true);
        SonidosCapitulo.Tocar("picado", 0.7f, Random.Range(0.96f, 1.05f));
    }

    void FixedUpdate()
    {
        if (!EnPicado) return;

        if (vida.VidaActual <= 0 || movimiento.EmpujeActivo)
        {
            Terminar();
            return;
        }

        if (salto.EstaEnSuelo)
        {
            Terminar();
            Efectos.PolvoAterrizaje(new Vector3(transform.position.x, col.bounds.min.y, transform.position.z), 15f);
            Efectos.Sacudir(0.22f);
            SonidosCapitulo.Tocar("picado_suelo", 0.6f, 1f);
            return;
        }

        if (Time.time - inicio < preparacion)
        {
            rb.linearVelocity = new Vector3(rb.linearVelocity.x * 0.8f, 1.2f, 0f);
            return;
        }

        rb.linearVelocity = new Vector3(movimiento.DireccionPulsada * movimiento.velocidadMovimiento * 0.55f, -velocidadCaida, 0f);
        vida.Proteger(0.12f); // La espada va por delante: lo que tiene debajo no le hace daño al tocarlo
        BuscarImpacto();
    }

    void BuscarImpacto()
    {
        Bounds b = col.bounds;
        Vector3 centro = new Vector3(b.center.x, b.min.y - 0.15f, transform.position.z);
        foreach (Collider c in Physics.OverlapBox(centro, new Vector3(0.75f, 0.6f, 0.8f), Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Collide))
        {
            if (c.transform.IsChildOf(transform)) continue;

            IRebotable rebotable = c.GetComponentInParent<IRebotable>();
            if (rebotable != null)
            {
                Rebotar(rebotable.AlRebotar());
                Efectos.PolvoSalto(new Vector3(b.center.x, b.min.y, transform.position.z), true);
                return;
            }

            IDaniable objetivo = c.GetComponentInParent<IDaniable>();
            if (objetivo == null || !yaGolpeados.Add(objetivo as Object)) continue;

            Vector3 punto = c.bounds.ClosestPoint(centro);
            GestorAudioJuego.AsegurarInstancia().NotificarImpactoEnemigo(c.gameObject);
            Golpeando = true;
            objetivo.RecibirDanio(ataque != null ? ataque.danioRapido + 1 : 2);
            Golpeando = false;
            Efectos.Impacto(punto, movimiento.DireccionActual, true);
            Rebotar(reboteEnemigo);
            return;
        }
    }

    void Rebotar(float impulso)
    {
        if (++rebotesSeguidos >= 5) Logros.Desbloquear("rebotes");
        Terminar();
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, impulso, 0f);
        salto.PonerSaltosGastados(1);
        vida.Proteger(0.35f);
        SonidosCapitulo.Tocar("rebote", 0.75f, Random.Range(0.95f, 1.08f));
        if (anim != null)
        {
            anim.ResetTrigger("Saltar");
            anim.SetTrigger("Saltar");
        }
    }

    /// <summary>Corta el picado, por ejemplo cuando el agua lo frena.</summary>
    public void Interrumpir()
    {
        if (EnPicado) Terminar();
    }

    void Terminar()
    {
        EnPicado = false;
        salto.Suspendido = false;
        movimiento.Bloqueado = false;
        if (anim != null) anim.SetBool("Picado", false);
    }
}
