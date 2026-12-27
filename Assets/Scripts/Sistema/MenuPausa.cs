using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menú de pausa de los niveles (tecla Escape): continuar, reiniciar nivel, instrucciones, ajustes y volver al menú.
/// Se inicializa solo al arrancar el juego, sin necesidad de modificar las escenas (.unity).
/// La interfaz se construye la primera vez que se pausa en cada escena y se destruye con ella.
/// </summary>
public class MenuPausa : MonoBehaviour
{
    private const string ESCENA_MENU = "MenuPrincipal";
    // Por encima de los HUD (50-52) y del iris (100), por debajo del overlay de brillo (999)
    private const int ORDEN_CANVAS = 200;
    private const float VOLUMEN_HOVER = 0.55f;
    private const float VOLUMEN_CLICK = 0.78f;

    public static MenuPausa Instancia { get; private set; }
    public static bool EstaPausado { get; private set; }

    /// <summary>
    /// True mientras el juego está pausado y durante el frame en que se reanuda, para que la tecla
    /// con la que se pulsa un botón del menú no haga además saltar o atacar a Oru.
    /// </summary>
    public static bool BloqueaEntradaJugador => EstaPausado || Time.frameCount == frameReanudacion;

    private static int frameReanudacion = -1;

    private GameObject canvasPausa;
    private GameObject panelPrincipal;
    private GameObject panelInstrucciones;
    private GameObject botonVolverInstrucciones;
    private PanelAjustes panelAjustes;
    private GameObject botonInicialPrincipal;

    private ColisionJugador jugador;
    private IrisTransicion iris;
    private bool cambiandoEscena = false;

    private Font fuenteUI;
    private AudioSource fuenteAudio;
    private AudioClip clipClick;
    private AudioClip clipVolver;
    private Sprite spriteBoton;
    private Sprite spritePanel;
    private Sprite spriteBarraSlider;
    private Sprite spriteHandleSlider;

    // =========================================================================
    // CICLO DE VIDA
    // =========================================================================

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ReiniciarEstadoEstatico()
    {
        Instancia = null;
        EstaPausado = false;
        frameReanudacion = -1;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void InicializarAlArrancar()
    {
        if (Instancia == null)
        {
            new GameObject("MenuPausa").AddComponent<MenuPausa>();
        }
    }

    void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }

        Instancia = this;
        DontDestroyOnLoad(gameObject);

        fuenteUI = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        fuenteAudio = gameObject.AddComponent<AudioSource>();
        fuenteAudio.playOnAwake = false;
        fuenteAudio.spatialBlend = 0f;
        fuenteAudio.ignoreListenerPause = true; // Los clics del menú suenan aunque el resto del audio esté pausado

        SceneManager.sceneLoaded += AlCargarEscena;
    }

    void OnDestroy()
    {
        if (Instancia != this) return;

        SceneManager.sceneLoaded -= AlCargarEscena;
        RestaurarJuego();
        Instancia = null;
    }

    void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (modo != LoadSceneMode.Single) return;

        // Ninguna escena puede empezar congelada, venga de donde venga el cambio
        RestaurarJuego();
        cambiandoEscena = false;
        jugador = null;
        iris = null;
    }

    void Update()
    {
        if (cambiandoEscena || PanelAjustes.Capturando) return;

        if (!EstaPausado)
        {
            if (Entrada.Pulsada(Accion.Pausa) && PuedePausar()) Pausar();
            return;
        }

        if (panelAjustes != null && panelAjustes.gameObject.activeSelf)
        {
            if (Entrada.Volver) panelAjustes.Volver();
        }
        else if (panelInstrucciones != null && panelInstrucciones.activeSelf)
        {
            if (Entrada.Volver || Entrada.Pulsada(Accion.Pausa))
            {
                ReproducirVolver();
                MostrarPanel(panelPrincipal);
                return;
            }
        }
        else if (Entrada.Volver || Entrada.Pulsada(Accion.Pausa))
        {
            ReproducirVolver();
            Reanudar();
            return;
        }

        SeleccionarBotonAlUsarTeclado();
    }

    // =========================================================================
    // PAUSAR Y REANUDAR
    // =========================================================================

    bool PuedePausar()
    {
        if (SceneManager.GetActiveScene().name == ESCENA_MENU || FinalDemo.EnCurso || TarjetaCapitulo.EnCurso || EscenaHistoria.EnCurso) return false;

        // Ni con Oru muerto (el nivel ya se está reiniciando) ni durante el cierre hacia otra escena
        if (jugador == null) jugador = FindAnyObjectByType<ColisionJugador>();
        if (jugador == null || jugador.VidaActual <= 0) return false;

        if (iris == null) iris = FindAnyObjectByType<IrisTransicion>();
        return iris == null || !iris.EstaCerrando;
    }

    public void Pausar()
    {
        if (EstaPausado) return;

        AsegurarEventSystem();
        if (canvasPausa == null) ConstruirInterfaz();

        EstaPausado = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;

        canvasPausa.SetActive(true);
        MostrarPanel(panelPrincipal);
        ReproducirClick();
    }

    public void Reanudar()
    {
        if (!EstaPausado || cambiandoEscena) return;

        SeleccionarBoton(null);
        if (canvasPausa != null) canvasPausa.SetActive(false);
        frameReanudacion = Time.frameCount;
        RestaurarJuego();
    }

    void RestaurarJuego()
    {
        EstaPausado = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    void ReiniciarNivel()
    {
        CambiarEscena(SceneManager.GetActiveScene().name);
    }

    void VolverAlMenu()
    {
        CambiarEscena(ESCENA_MENU);
    }

    void CambiarEscena(string nombreEscena)
    {
        if (cambiandoEscena) return;
        cambiandoEscena = true;

        // El juego sigue congelado mientras se cierra el iris (usa tiempo no escalado); AlCargarEscena lo reactiva
        SeleccionarBoton(null);
        if (canvasPausa != null) canvasPausa.SetActive(false);

        if (iris == null) iris = FindAnyObjectByType<IrisTransicion>();
        if (iris != null)
        {
            iris.CambiarEscena(nombreEscena);
        }
        else
        {
            SceneManager.LoadScene(nombreEscena);
        }
    }

    // =========================================================================
    // NAVEGACIÓN
    // =========================================================================

    void MostrarPanel(GameObject objetivo)
    {
        panelPrincipal.SetActive(objetivo == panelPrincipal);
        panelInstrucciones.SetActive(objetivo == panelInstrucciones);
        panelAjustes.gameObject.SetActive(objetivo == panelAjustes.gameObject);

        // Si se llega con teclado o mando se sigue navegando igual; con el ratón no se resalta ningún botón
        SeleccionarBoton(Entrada.AceptaSinRaton || Entrada.Volver || Entrada.ConMando ? BotonInicialVisible() : null);
    }

    GameObject BotonInicialVisible()
    {
        if (panelInstrucciones.activeSelf) return botonVolverInstrucciones;
        return panelAjustes.gameObject.activeSelf ? panelAjustes.PrimerControl : botonInicialPrincipal;
    }

    static void SeleccionarBoton(GameObject boton)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(boton);
    }

    void SeleccionarBotonAlUsarTeclado()
    {
        if (EventSystem.current == null || EventSystem.current.currentSelectedGameObject != null) return;

        if (Entrada.NavegaPorMenu) SeleccionarBoton(BotonInicialVisible());
    }

    void AsegurarEventSystem()
    {
        // Nivel2 y Nivel3 no incluyen EventSystem en la escena y sin él los botones no reciben clics
        if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null) return;

        GameObject obj = new GameObject("EventSystem");
        obj.AddComponent<EventSystem>();
        obj.AddComponent<InputSystemUIInputModule>();
    }

    // =========================================================================
    // SONIDOS
    // =========================================================================

    void ReproducirHover()
    {
        CatalogoAudio catalogo = GestorAudioJuego.AsegurarInstancia().Catalogo;
        if (catalogo != null && catalogo.sonidoBotonMenu != null)
        {
            fuenteAudio.Sonar(catalogo.sonidoBotonMenu, VOLUMEN_HOVER);
        }
    }

    void ReproducirClick()
    {
        if (clipClick != null) fuenteAudio.Sonar(clipClick, VOLUMEN_CLICK);
    }

    void ReproducirVolver()
    {
        if (clipVolver != null) fuenteAudio.Sonar(clipVolver, VOLUMEN_CLICK * 0.9f);
    }

    // =========================================================================
    // CONSTRUCCIÓN DE LA INTERFAZ (mismo estilo que MenuPrincipalController)
    // =========================================================================

    void GenerarRecursos()
    {
        if (spriteBoton != null) return;

        spriteBoton = MenuPrincipalController.CrearSpriteMarcoRedondeado(64, 10, 2, Color.white, new Color(0.95f, 0.80f, 0.52f, 0.58f));
        spritePanel = MenuPrincipalController.CrearSpriteMarcoRedondeado(64, 14, 2, Color.white, new Color(0.96f, 0.74f, 0.32f, 0.65f));
        spriteBarraSlider = MenuPrincipalController.CrearSpriteMarcoRedondeado(32, 6, 0, Color.white, Color.white);
        spriteHandleSlider = MenuPrincipalController.CrearSpriteCirculoSuave(48, 0.86f, 0.98f);
        clipClick = MenuPrincipalController.CrearClipClickSuave("ClickPausa", 0.055f, 340f, 170f, 0.55f);
        clipVolver = MenuPrincipalController.CrearClipClickSuave("VolverPausa", 0.055f, 250f, 130f, 0.48f);
    }

    void ConstruirInterfaz()
    {
        GenerarRecursos();

        canvasPausa = new GameObject("CanvasPausa");
        Canvas canvas = canvasPausa.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = ORDEN_CANVAS;

        CanvasScaler scaler = canvasPausa.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasPausa.AddComponent<GraphicRaycaster>();

        GameObject fondo = MenuPrincipalController.CrearRect("FondoOscuro", canvasPausa.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        fondo.AddComponent<Image>().color = new Color(0.02f, 0.04f, 0.04f, 0.72f);

        ConstruirPanelPrincipal(canvasPausa.transform);
        ConstruirPanelInstrucciones(canvasPausa.transform);
        ConstruirPanelAjustes(canvasPausa.transform);
    }

    void ConstruirPanelPrincipal(Transform padre)
    {
        panelPrincipal = CrearTarjeta("PanelPausa", "PAUSA", padre, 620f, 674f, 36f, out Transform cuerpo);

        VerticalLayoutGroup vlg = cuerpo.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 20f;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = false;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = false;
        vlg.childForceExpandHeight = false;

        botonInicialPrincipal = CrearBoton("BotonContinuar", "CONTINUAR", null, cuerpo, 460f, 82f, true, Reanudar, ReproducirClick);
        CrearBoton("BotonReiniciarNivel", "REINICIAR NIVEL", "Vuelves al principio de este nivel", cuerpo, 460f, 84f, false, ReiniciarNivel, ReproducirClick);
        GameObject instrucciones = CrearBoton("BotonInstrucciones", "INSTRUCCIONES", null, cuerpo, 460f, 74f, false, () => MostrarPanel(panelInstrucciones), ReproducirClick);
        MarcaNueva.Poner(instrucciones, new Vector2(-54f, -37f), fuenteUI);
        CrearBoton("BotonAjustes", "AJUSTES", null, cuerpo, 460f, 74f, false, () => MostrarPanel(panelAjustes.gameObject), ReproducirClick);
        CrearBoton("BotonVolverMenu", "VOLVER AL MENÚ", "Pierdes el progreso de esta partida", cuerpo, 460f, 84f, false, VolverAlMenu, ReproducirVolver);
    }

    void ConstruirPanelInstrucciones(Transform padre)
    {
        panelInstrucciones = CrearTarjeta("PanelInstrucciones", "INSTRUCCIONES", padre, 1240f, 940f, 118f, out Transform cuerpo);
        // Se apaga antes de crear el texto: al cerrarlo da por leídas las habilidades nuevas
        panelInstrucciones.SetActive(false);
        TextoInstrucciones.Crear(cuerpo, fuenteUI);

        botonVolverInstrucciones = CrearBoton("BotonVolver", "VOLVER", null, panelInstrucciones.transform, 260f, 64f, false, () => MostrarPanel(panelPrincipal), ReproducirVolver);
        RectTransform rt = botonVolverInstrucciones.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 32f);
    }

    void ConstruirPanelAjustes(Transform padre)
    {
        panelAjustes = PanelAjustes.Crear(padre, new PanelAjustes.Estilo
        {
            fuente = fuenteUI,
            boton = spriteBoton,
            panel = spritePanel,
            barra = spriteBarraSlider,
            tirador = spriteHandleSlider,
            sonidoPasar = ReproducirHover,
            sonidoPulsar = ReproducirClick,
            sonidoVolver = ReproducirVolver
        }, () => MostrarPanel(panelPrincipal));
        panelAjustes.gameObject.SetActive(false);
    }

    GameObject CrearTarjeta(string nombre, string titulo, Transform padre, float ancho, float alto, float margenInferior, out Transform cuerpo)
    {
        Vector2 centro = new Vector2(0.5f, 0.5f);
        GameObject tarjeta = MenuPrincipalController.CrearRect(nombre, padre, centro, centro, Vector2.zero, new Vector2(ancho, alto));
        Image marco = tarjeta.AddComponent<Image>();
        marco.sprite = spritePanel;
        marco.type = Image.Type.Sliced;
        marco.color = MenuPrincipalController.ColorPanelFondo;

        Vector2 arriba = new Vector2(0.5f, 1f);
        GameObject tituloObj = MenuPrincipalController.CrearRect("Titulo", tarjeta.transform, arriba, arriba, new Vector2(0f, -52f), new Vector2(ancho - 80f, 64f));
        CrearTexto(tituloObj, titulo, 38, FontStyle.Bold, TextAnchor.MiddleCenter, MenuPrincipalController.ColorAmbar);

        GameObject linea = MenuPrincipalController.CrearRect("LineaDecorativa", tarjeta.transform, arriba, arriba, new Vector2(0f, -96f), new Vector2(ancho * 0.55f, 3f));
        Image imgLinea = linea.AddComponent<Image>();
        Color ambar = MenuPrincipalController.ColorAmbar;
        imgLinea.color = new Color(ambar.r, ambar.g, ambar.b, 0.72f);
        imgLinea.raycastTarget = false;

        GameObject cuerpoObj = MenuPrincipalController.CrearRect("Cuerpo", tarjeta.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RectTransform cuerpoRt = cuerpoObj.GetComponent<RectTransform>();
        cuerpoRt.offsetMin = new Vector2(18f, margenInferior);
        cuerpoRt.offsetMax = new Vector2(-18f, -112f);
        cuerpo = cuerpoObj.transform;

        return tarjeta;
    }

    GameObject CrearBoton(
        string nombre,
        string etiqueta,
        string subtitulo,
        Transform padre,
        float ancho,
        float alto,
        bool esPrincipal,
        UnityEngine.Events.UnityAction accion,
        System.Action sonidoClick)
    {
        Vector2 centro = new Vector2(0.5f, 0.5f);
        GameObject btnObj = MenuPrincipalController.CrearRect(nombre, padre, centro, centro, Vector2.zero, new Vector2(ancho, alto));

        Image fondo = btnObj.AddComponent<Image>();
        fondo.sprite = spriteBoton;
        fondo.type = Image.Type.Sliced;

        Button btn = btnObj.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(accion);

        Vector2 izquierda = new Vector2(0f, 0.5f);
        GameObject acentoObj = MenuPrincipalController.CrearRect("BarraAcento", btnObj.transform, izquierda, izquierda, new Vector2(14f, 0f), new Vector2(6f, alto - 24f));
        Image acento = acentoObj.AddComponent<Image>();
        acento.raycastTarget = false;

        bool conSubtitulo = !string.IsNullOrEmpty(subtitulo);
        GameObject txtObj = MenuPrincipalController.CrearRect("Etiqueta", btnObj.transform, Vector2.zero, Vector2.one, new Vector2(6f, conSubtitulo ? 11f : 0f), Vector2.zero);
        Text txt = CrearTexto(txtObj, etiqueta, esPrincipal ? 28 : 24, FontStyle.Bold, TextAnchor.MiddleCenter, MenuPrincipalController.ColorMarfil);

        if (conSubtitulo)
        {
            GameObject subObj = MenuPrincipalController.CrearRect("Subtitulo", btnObj.transform, Vector2.zero, new Vector2(1f, 0f), new Vector2(6f, 20f), new Vector2(0f, 26f));
            CrearTexto(subObj, subtitulo, 15, FontStyle.Italic, TextAnchor.MiddleCenter, MenuPrincipalController.ColorMarfilSuave);
        }

        btnObj.AddComponent<BotonMenuEfectos>().Configurar(fondo, acento, txt, ReproducirHover, sonidoClick, esPrincipal);
        return btnObj;
    }

    Text CrearTexto(GameObject obj, string contenido, int tamano, FontStyle estilo, TextAnchor alineacion, Color color)
    {
        Text txt = obj.AddComponent<Text>();
        txt.font = fuenteUI;
        txt.fontSize = tamano;
        txt.fontStyle = estilo;
        txt.alignment = alineacion;
        txt.color = color;
        txt.raycastTarget = false;

        Shadow sombra = obj.AddComponent<Shadow>();
        sombra.effectColor = new Color(0f, 0f, 0f, 0.65f);
        sombra.effectDistance = new Vector2(0f, -2f);
        Textos.Poner(txt, contenido);
        return txt;
    }

    static string FormatearPorcentaje(float valor)
    {
        return Mathf.RoundToInt(valor * 100f) + "%";
    }
}
