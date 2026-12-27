using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ColisionJugador : MonoBehaviour
{
    [Header("Vida del Jugador (5 marcas)")]
    public int vidaMaxima = 5;
    public float tiempoInvulnerabilidad = 0.9f;
    public bool reiniciarEscenaAlMorir = true;
    public float tiempoEsperaReinicioMuerte = 3.2f;

    [Header("Empuje al recibir daño")]
    public float empujeHorizontalDefecto = 8f;
    public float empujeVerticalDefecto = 4.5f;

    [Header("Feedback visual al recibir golpe")]
    public float intervaloParpadeo = 0.08f;

    [Header("Ajuste visual de muerte")]
    [Tooltip("Evita que el modelo 3D se hunda bajo el suelo durante la animación de muerte.")]
    public bool mantenerSobreSueloAlMorir = true;
    [Tooltip("Pequeño margen vertical sobre el suelo al quedar tumbado.")]
    public float margenSueloMuerte = 0.02f;

    public int VidaActual { get; private set; }
    public event Action<int, int> OnVidaCambiada;

    private float siguienteDanioPermitido = 0f;
    private MovimientoJugador movimiento;
    private SaltoJugador salto;
    private AtaqueJugador ataque;
    private AudioJugador audioJugador;
    private Rigidbody rb;
    private Collider colJugador;
    private Animator anim;
    private Transform modeloVisual;
    private Vector3 posicionLocalBaseModelo;
    private Renderer[] renderersModelo;
    private SkinnedMeshRenderer[] skinnedRenderersCuerpo;
    private Coroutine rutinaParpadeo;
    private bool muerto = false;

    void Awake()
    {
        vidaMaxima += Huevos.VidaExtra;
        VidaActual = vidaMaxima;
        movimiento = GetComponent<MovimientoJugador>();
        salto = GetComponent<SaltoJugador>();
        ataque = GetComponent<AtaqueJugador>();
        audioJugador = GetComponent<AudioJugador>();
        rb = GetComponent<Rigidbody>();
        colJugador = GetComponent<Collider>();
        renderersModelo = GetComponentsInChildren<Renderer>(true);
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

        AsegurarBarraVidaHUD();
        // Asegura que el HUD y bonus de huevos existan incluso al iniciar Nivel2 o Nivel3 directamente en el Editor
        GestorHuevosMejora.AsegurarInstancia();
        OnVidaCambiada?.Invoke(VidaActual, vidaMaxima);
    }

    void AsegurarBarraVidaHUD()
    {
        BarraVidaHUD hud = FindFirstObjectByType<BarraVidaHUD>();
        if (hud == null)
        {
            GameObject hudObj = new GameObject("HUD_VidaJugador");
            hud = hudObj.AddComponent<BarraVidaHUD>();
        }
        hud.VincularJugador(this);
        AvisoDanio.Crear(this);
    }

    public void Curar(int cantidad = 1)
    {
        if (cantidad <= 0 || VidaActual <= 0) return;

        if (VidaActual < vidaMaxima) Logros.Curado();
        VidaActual = Mathf.Min(vidaMaxima, VidaActual + cantidad);
        OnVidaCambiada?.Invoke(VidaActual, vidaMaxima);
        if (audioJugador == null) audioJugador = GetComponent<AudioJugador>();
        audioJugador?.ReproducirCuracion();
        Debug.Log("Jugador curado +" + cantidad + ". Vida actual: " + VidaActual + "/" + vidaMaxima);
    }

    /// <summary>Oru no recibe daño durante unos instantes (golpe en picado, rebotes).</summary>
    public void Proteger(float segundos)
    {
        siguienteDanioPermitido = Mathf.Max(siguienteDanioPermitido, Time.time + segundos);
    }

    public void RecibirDanio(int cantidad)
    {
        RecibirDanio(cantidad, transform.position + Vector3.right, 0f, 0f);
    }

    public void RecibirDanio(int cantidad, Vector3 origenAtaque, float fuerzaEmpujeX, float fuerzaEmpujeY, float duracionBloqueo = 0.28f)
    {
        if (Time.time < siguienteDanioPermitido || cantidad <= 0 || VidaActual <= 0)
        {
            return;
        }

        siguienteDanioPermitido = Time.time + tiempoInvulnerabilidad;
        VidaActual = Mathf.Max(0, VidaActual - cantidad);
        Logros.GolpeRecibido();
        RegistroPruebas.Golpe(this, cantidad, origenAtaque);
        OnVidaCambiada?.Invoke(VidaActual, vidaMaxima);

        if (audioJugador == null) audioJugador = GetComponent<AudioJugador>();
        audioJugador?.ReproducirDanioJugador();

        Debug.Log("Jugador recibe " + cantidad + " de daño. Vida restante: " + VidaActual + "/" + vidaMaxima);

        if (VidaActual <= 0)
        {
            EjecutarMuerte();
            return;
        }

        if (movimiento != null && (fuerzaEmpujeX > 0f || fuerzaEmpujeY > 0f))
        {
            float dirX = transform.position.x >= origenAtaque.x ? 1f : -1f;
            movimiento.AplicarEmpuje(new Vector3(dirX * fuerzaEmpujeX, fuerzaEmpujeY, 0f), duracionBloqueo);
        }

        if (rutinaParpadeo != null) StopCoroutine(rutinaParpadeo);
        rutinaParpadeo = StartCoroutine(ParpadearAlRecibirDanio());
    }

    void EjecutarMuerte()
    {
        if (muerto) return;
        muerto = true;
        Logros.Muerte();

        if (rutinaParpadeo != null)
        {
            StopCoroutine(rutinaParpadeo);
            rutinaParpadeo = null;
        }
        EstablecerVisibilidadModelo(true);

        if (movimiento != null) movimiento.enabled = false;
        if (salto != null) salto.enabled = false;
        if (ataque != null) ataque.enabled = false;

        if (rb != null)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        }

        if (anim == null)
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

        if (anim != null)
        {
            anim.SetBool("Corriendo", false);
            anim.SetBool("EnAire", false);
            anim.ResetTrigger("Saltar");
            anim.ResetTrigger("AtaqueRapido");
            anim.ResetTrigger("AtaqueCarga");
            anim.SetTrigger("Morir");
        }

        PrepararAjusteSueloMuerte();
        ElegirLadoDeCaida();

        if (reiniciarEscenaAlMorir)
        {
            StartCoroutine(ReiniciarTrasMuerte());
        }
    }

    // Dentro del gusano el suelo se acaba cerca de la cámara: Oru se gira para caer a lo largo de él y no contra una pared
    private bool giraAlMorir;
    private Quaternion giroMuerte;

    void ElegirLadoDeCaida()
    {
        giraAlMorir = NivelCapitulo.Actual != null && modeloVisual != null && colJugador != null;
        if (!giraAlMorir) return;

        bool derecha = movimiento == null || movimiento.DireccionActual > 0f;
        Vector3 hacia = derecha ? Vector3.right : Vector3.left;
        if (Physics.Raycast(colJugador.bounds.center, hacia, 2.6f, Physics.AllLayers, QueryTriggerInteraction.Ignore)) derecha = !derecha;
        giroMuerte = Quaternion.Euler(0f, derecha ? 38f : -90f, 0f);
    }

    void FixedUpdate()
    {
        // Ya caído, nada lo arrastra: ni los dientes ni la lengua
        if (muerto && rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = new Vector3(0f, Mathf.Min(rb.linearVelocity.y, 1.5f), 0f);
        }
    }

    void PrepararAjusteSueloMuerte()
    {
        if (movimiento != null && movimiento.modeloVisual != null)
        {
            modeloVisual = movimiento.modeloVisual;
        }
        else if (anim != null && anim.transform != transform)
        {
            modeloVisual = anim.transform;
        }
        else if (transform.childCount > 0)
        {
            modeloVisual = transform.GetChild(0);
        }

        if (modeloVisual != null)
        {
            posicionLocalBaseModelo = modeloVisual.localPosition;
        }

        SkinnedMeshRenderer[] todos = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        System.Collections.Generic.List<SkinnedMeshRenderer> cuerpo = new System.Collections.Generic.List<SkinnedMeshRenderer>();
        foreach (SkinnedMeshRenderer smr in todos)
        {
            if (smr == null || !smr.gameObject.activeInHierarchy) continue;
            if (smr.name.IndexOf("espada", StringComparison.OrdinalIgnoreCase) >= 0) continue;
            smr.updateWhenOffscreen = true;
            cuerpo.Add(smr);
        }
        skinnedRenderersCuerpo = cuerpo.ToArray();
    }

    void LateUpdate()
    {
        if (muerto && giraAlMorir)
        {
            modeloVisual.localRotation = Quaternion.Slerp(modeloVisual.localRotation, giroMuerte, Time.deltaTime * 7f);
        }

        if (!muerto || !mantenerSobreSueloAlMorir || modeloVisual == null) return;
        if (skinnedRenderersCuerpo == null || skinnedRenderersCuerpo.Length == 0) return;

        float minYActual = float.PositiveInfinity;
        bool encontrado = false;
        foreach (SkinnedMeshRenderer smr in skinnedRenderersCuerpo)
        {
            if (smr == null || !smr.enabled || !smr.gameObject.activeInHierarchy) continue;
            float bMinY = smr.bounds.min.y;
            if (bMinY < minYActual)
            {
                minYActual = bMinY;
                encontrado = true;
            }
        }

        if (!encontrado) return;

        float alturaSuelo = ObtenerAlturaSueloBajoJugador();
        float offsetActualY = modeloVisual.localPosition.y - posicionLocalBaseModelo.y;
        float minYSinOffset = minYActual - offsetActualY;
        float offsetNecesarioY = Mathf.Max(0f, (alturaSuelo + margenSueloMuerte) - minYSinOffset);

        modeloVisual.localPosition = new Vector3(
            posicionLocalBaseModelo.x,
            posicionLocalBaseModelo.y + offsetNecesarioY,
            posicionLocalBaseModelo.z
        );
    }

    float ObtenerAlturaSueloBajoJugador()
    {
        Vector3 origen = new Vector3(transform.position.x, transform.position.y + 2f, transform.position.z);
        RaycastHit[] hits = Physics.RaycastAll(origen, Vector3.down, 6f);
        float mejorY = float.NegativeInfinity;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null) continue;
            if (hit.collider.CompareTag("Suelo") || hit.collider.gameObject.name.StartsWith("Suelo"))
            {
                if (hit.point.y <= transform.position.y + 0.5f && hit.point.y > mejorY)
                {
                    mejorY = hit.point.y;
                }
            }
        }

        if (mejorY > float.NegativeInfinity)
        {
            return mejorY;
        }

        return colJugador != null ? colJugador.bounds.min.y : transform.position.y;
    }

    IEnumerator ParpadearAlRecibirDanio()
    {
        float tiempoTranscurrido = 0f;
        bool visible = true;

        while (tiempoTranscurrido < tiempoInvulnerabilidad)
        {
            visible = !visible;
            EstablecerVisibilidadModelo(visible);
            yield return new WaitForSeconds(intervaloParpadeo);
            tiempoTranscurrido += intervaloParpadeo;
        }

        EstablecerVisibilidadModelo(true);
        rutinaParpadeo = null;
    }

    void EstablecerVisibilidadModelo(bool visible)
    {
        if (renderersModelo == null) return;

        foreach (Renderer r in renderersModelo)
        {
            // No tocar el MeshRenderer del cubo raíz si ya estaba desactivado en el prefab
            if (r == null || r.gameObject == gameObject) continue;
            r.enabled = visible;
        }
    }

    IEnumerator ReiniciarTrasMuerte()
    {
        yield return new WaitForSeconds(tiempoEsperaReinicioMuerte);
        Debug.Log("Jugador derrotado. Reiniciando nivel...");
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Enemigo"))
        {
            // Retroceso muy ligero para evitar quedarse enganchado al enemigo sin lanzar lejos al jugador
            RecibirDanio(1, collision.transform.position, 3.2f, 1.6f, 0.14f);
        }
    }

    private void OnCollisionStay(Collision collision)
    {
        if (muerto || !collision.gameObject.CompareTag("Enemigo")) return;

        // Si el jugador aterriza o roza encima de una hormiga estando invulnerable,
        // aplica un leve deslizamiento horizontal para que nunca se quede en suspensión sobre ella.
        if (movimiento != null && Time.time < siguienteDanioPermitido)
        {
            float dirX = transform.position.x >= collision.transform.position.x ? 1f : -1f;
            movimiento.AplicarEmpuje(new Vector3(dirX * 2.8f, 1.0f, 0f), 0.10f, false);
        }
        else
        {
            RecibirDanio(1, collision.transform.position, 3.2f, 1.6f, 0.14f);
        }
    }
}
