using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class MovimientoJugador : MonoBehaviour
{
    [Header("Movimiento")]
    public float velocidadMovimiento = 7f;

    [Header("Rotación visual")]
    [Tooltip("Transform del modelo 3D hijo. Si se deja vacío, se busca automáticamente el hijo con Animator.")]
    public Transform modeloVisual;
    public float anguloDerecha = 90f;
    public float anguloIzquierda = -90f;
    public float velocidadRotacion = 18f;

    public float DireccionActual { get; private set; } = 1f;
    public bool EstaCorriendoEnSuelo { get; private set; } = false;
    public bool QuiereMoverse => Mathf.Abs(inputHorizontal) > 0.01f;
    public float DireccionPulsada => inputHorizontal;
    /// <summary>Otra habilidad (colgarse, golpe en picado) lleva el movimiento.</summary>
    public bool Bloqueado { get; set; }
    /// <summary>Oru está saliendo despedido por un golpe.</summary>
    public bool EmpujeActivo => empujeEsGolpe && Time.time < finBloqueoEmpuje;

    private Rigidbody rb;
    private SaltoJugador salto;
    private Animator anim;
    private float inputHorizontal = 0f;
    private float finBloqueoEmpuje = 0f;
    private bool empujeEsGolpe = true;
    private Collider colision;
    private float siguientePolvo = 0f;
    private float direccionPolvo = 0f;
    private float viento = 0f;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        salto = GetComponent<SaltoJugador>();
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;

        // Material sin fricción para que el jugador nunca se quede enganchado en suspensión
        // al rozar lateralmente los obstáculos de Nivel 1 o las hormigas al saltar/caer.
        Collider col = GetComponent<Collider>();
        colision = col;
        if (col != null)
        {
            PhysicsMaterial sinFriccion = new PhysicsMaterial("JugadorSinFriccion")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            col.material = sinFriccion;
        }

        if (modeloVisual == null)
        {
            Animator animHijo = GetComponentInChildren<Animator>();
            if (animHijo != null && animHijo.transform != transform)
            {
                modeloVisual = animHijo.transform;
            }
            else if (transform.childCount > 0)
            {
                modeloVisual = transform.GetChild(0);
            }
        }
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

    /// <summary>Metros por segundo que empujan a Oru de lado durante este paso de física (viento, corrientes, cuestas). Se llama en cada FixedUpdate.</summary>
    public void SumarViento(float metrosPorSegundo)
    {
        viento += metrosPorSegundo;
    }

    public void Mirar(float direccion)
    {
        if (direccion != 0f) DireccionActual = Mathf.Sign(direccion);
    }

    public void AplicarEmpuje(Vector3 velocidadEmpuje, float duracionBloqueo = 0.28f, bool esGolpe = true)
    {
        empujeEsGolpe = esGolpe;
        finBloqueoEmpuje = Mathf.Max(finBloqueoEmpuje, Time.time + duracionBloqueo);
        rb.linearVelocity = new Vector3(velocidadEmpuje.x, velocidadEmpuje.y, 0f);
    }

    void Update()
    {
        if (MenuPausa.BloqueaEntradaJugador) return;

        inputHorizontal = Entrada.Horizontal;
        if (inputHorizontal != 0f) DireccionActual = inputHorizontal;

        bool enSuelo = salto == null || salto.EstaEnSuelo;
        EstaCorriendoEnSuelo = Mathf.Abs(inputHorizontal) > 0.01f && enSuelo;

        if (anim != null)
        {
            anim.SetBool("Corriendo", EstaCorriendoEnSuelo);
            anim.SetBool("EnAire", !enSuelo);
        }

        LevantarPolvo();
        ActualizarRotacionVisual();
    }

    void LevantarPolvo()
    {
        if (!EstaCorriendoEnSuelo)
        {
            direccionPolvo = 0f;
            return;
        }

        // Al arrancar o dar la vuelta sale enseguida; después, a cada zancada
        if (Time.time < siguientePolvo && direccionPolvo == DireccionActual) return;

        siguientePolvo = Time.time + 0.17f;
        direccionPolvo = DireccionActual;
        float pies = colision != null ? colision.bounds.min.y : transform.position.y;
        Efectos.PolvoCarrera(new Vector3(transform.position.x, pies, transform.position.z), DireccionActual);
    }

    void OnDisable()
    {
        EstaCorriendoEnSuelo = false;
        inputHorizontal = 0f;
    }

    void FixedUpdate()
    {
        float empujon = viento;
        viento = 0f;
        if (Bloqueado || Time.time < finBloqueoEmpuje)
        {
            return;
        }

        Vector3 vel = rb.linearVelocity;
        vel.x = inputHorizontal * velocidadMovimiento + (salto != null ? salto.VelocidadSuelo.x : 0f) + empujon;
        vel.z = 0f;
        rb.linearVelocity = vel;
    }

    void ActualizarRotacionVisual()
    {
        if (modeloVisual == null) return;

        float anguloObjetivo = DireccionActual >= 0f ? anguloDerecha : anguloIzquierda;
        Quaternion rotObjetivo = Quaternion.Euler(0f, anguloObjetivo, 0f);
        modeloVisual.localRotation = Quaternion.Slerp(
            modeloVisual.localRotation,
            rotObjetivo,
            velocidadRotacion * Time.deltaTime
        );
    }
}
