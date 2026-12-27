using UnityEngine;

/// <summary>
/// Habilidad del capítulo 2: en el aire, al ir contra una pared de carne, Oru clava la espada y se queda colgado.
/// Espacio salta hacia el otro lado (o vuelve a la misma pared para ir subiendo) y Abajo lo suelta.
/// La añade NivelCapitulo en los niveles donde está permitida.
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(SaltoJugador), typeof(MovimientoJugador))]
public class ClavarEspada : MonoBehaviour
{
    public float alcancePared = 0.22f;
    [Tooltip("Segundos quieto antes de empezar a resbalar")]
    public float agarreFirme = 0.6f;
    public float velocidadResbalon = 0.9f;
    [Tooltip("Impulso al saltar desde la pared: hacia fuera y hacia arriba")]
    public Vector2 impulsoSalto = new Vector2(6.4f, 8.6f);
    public float bloqueoSalto = 0.17f;

    public bool Colgado { get; private set; }

    private Rigidbody rb;
    private Collider col;
    private SaltoJugador salto;
    private MovimientoJugador movimiento;
    private ColisionJugador vida;
    private Animator anim;
    private readonly RaycastHit[] golpes = new RaycastHit[8];
    private float lado, desde, permitido;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
        salto = GetComponent<SaltoJugador>();
        movimiento = GetComponent<MovimientoJugador>();
        vida = GetComponent<ColisionJugador>();
        foreach (Animator a in GetComponentsInChildren<Animator>(true))
        {
            if (a.runtimeAnimatorController != null) { anim = a; break; }
        }
        salto.SaltoEspecial += SaltarDesdePared;
    }

    void OnDestroy()
    {
        if (salto != null) salto.SaltoEspecial -= SaltarDesdePared;
    }

    void Update()
    {
        if (!Colgado) return;

        bool abajo = !MenuPausa.BloqueaEntradaJugador && Entrada.Mantenida(Accion.Abajo);
        if (abajo || vida.VidaActual <= 0 || salto.EstaEnSuelo || movimiento.EmpujeActivo || !HayPared(lado))
        {
            Soltar(0.25f);
        }
    }

    void FixedUpdate()
    {
        if (Colgado)
        {
            float baja = Time.time - desde > agarreFirme ? velocidadResbalon : 0f;
            rb.linearVelocity = new Vector3(0f, -baja, 0f);
            return;
        }

        float quiere = movimiento.DireccionPulsada;
        if (quiere == 0f || Time.time < permitido || salto.EstaEnSuelo || movimiento.EmpujeActivo || salto.Suspendido) return;
        if (rb.linearVelocity.y > 4.5f || !HayPared(quiere)) return;

        Colgado = true;
        Logros.Desbloquear("clavar");
        lado = quiere;
        desde = Time.time;
        salto.Suspendido = true;
        movimiento.Bloqueado = true;
        rb.useGravity = false;
        rb.linearVelocity = Vector3.zero;
        if (anim != null) anim.SetBool("Clavado", true);

        Bounds b = col.bounds;
        Efectos.Clavada(new Vector3(quiere > 0f ? b.max.x : b.min.x, b.min.y + 1.75f, transform.position.z), -quiere);
        SonidosCapitulo.Tocar("clavar", 0.8f, Random.Range(0.94f, 1.06f));
    }

    bool HayPared(float hacia)
    {
        Bounds b = col.bounds;
        // Tiene que haber pared a la altura del pecho y de las rodillas: no se cuelga de una esquina suelta
        return EsCarne(b, 0.62f, hacia) && EsCarne(b, 0.25f, hacia);
    }

    bool EsCarne(Bounds b, float altura, float hacia)
    {
        Vector3 origen = new Vector3(b.center.x, b.min.y + b.size.y * altura, transform.position.z);
        int n = Physics.RaycastNonAlloc(origen, Vector3.right * hacia, golpes, b.extents.x + alcancePared, Physics.AllLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            if (Mathf.Abs(golpes[i].normal.x) < 0.7f) continue;
            Superficie s = golpes[i].collider.GetComponentInParent<Superficie>();
            if (s != null && s.esCarne) return true;
        }
        return false;
    }

    bool SaltarDesdePared()
    {
        if (!Colgado) return false;

        Soltar(0.16f);
        movimiento.AplicarEmpuje(new Vector3(-lado * impulsoSalto.x, impulsoSalto.y, 0f), bloqueoSalto, false);
        movimiento.Mirar(-lado);
        salto.PonerSaltosGastados(1); // Todavía le queda el salto del aire
        GetComponent<AudioJugador>()?.ReproducirSalto(esDobleSalto: false);
        Efectos.Clavada(new Vector3(lado > 0f ? col.bounds.max.x : col.bounds.min.x, col.bounds.min.y + 1f, transform.position.z), -lado);
        return true;
    }

    void Soltar(float espera)
    {
        Colgado = false;
        permitido = Time.time + espera;
        salto.Suspendido = false;
        movimiento.Bloqueado = false;
        rb.useGravity = true;
        if (anim != null) anim.SetBool("Clavado", false);
    }
}
