using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Controlador principal del Menú de "Oru, el último huevo".
/// Construye la estética temática, el fondo animado con partículas, los submenús
/// (Iniciar juego, Historia, Logros, Ajustes e Instrucciones) y el sistema de sonidos de interfaz.
/// </summary>
public class MenuPrincipalController : MonoBehaviour
{
    private const string TITULO_JUEGO = "Oru, el último huevo";

    // Los textos largos están en Idiomas/Resources/Textos.txt
    private const string TEXTO_HISTORIA = "@historia";

    [Header("Navegación")]
    public string escenaPrimerNivel = "Nivel1";

    [Header("Fondo del Menú")]
    [Tooltip("Opcional: si arrastras aquí un vídeo (.mp4 / .webm) convertido desde tu GIF, se reproducirá en bucle.")]
    public VideoClip videoFondo;
    [Tooltip("Nombre del recurso de imagen dentro de Resources si no se asigna vídeo.")]
    public string nombreRecursoFondo = "FondoMenuOru";

    [Header("Sonidos de Interfaz")]
    public AudioClip sonidoHover;
    public AudioClip sonidoClick;
    public AudioClip sonidoVolver;
    public AudioClip sonidoIniciar;
    [Range(0f, 1f)] public float volumenHover = 0.55f;
    [Range(0f, 1f)] public float volumenClick = 0.78f;

    // Referencias internas de UI
    private Canvas canvasPrincipal;
    private Font fuenteUI;
    private AudioSource fuenteAudio;
    private RectTransform fondoAnimadoRt;
    private RenderTexture renderTexVideo;

    private GameObject panelMenuPrincipal;
    private GameObject iconosEsquina;
    private GameObject panelModoJuego;
    private GameObject panelCapitulos;
    private GameObject panelHistoria;
    private GameObject panelLogros;
    private Transform cuerpoLogros;
    private GameObject panelAjustes;
    private PanelAjustes ajustes;
    private GameObject panelInstrucciones;
    private GameObject panelActivo;

    private Sprite spriteBotonMarco;
    private Sprite spritePanelMarco;
    private Sprite spriteParticula;
    private Sprite spriteDegradadoDerecho;
    private Sprite spriteBarraSlider;
    private Sprite spriteHandleSlider;

    private AudioClip clipClickNeutro;
    private AudioClip clipVolverNeutro;

    private bool cargandoNivel = false;

    private class ParticulaLuciernaga
    {
        public RectTransform rt;
        public Image img;
        public Vector2 velocidad;
        public float fase;
        public float freqPulso;
        public float alphaMax;
        public float amplitudX;
    }

    private readonly List<ParticulaLuciernaga> particulas = new List<ParticulaLuciernaga>();

    // Paleta inspirada en el arte de Oru (bosque sombrío + cáscara marfil + ámbar brillante)
    internal static readonly Color ColorMarfil = new Color(0.95f, 0.91f, 0.84f, 1f);
    internal static readonly Color ColorMarfilSuave = new Color(0.84f, 0.80f, 0.73f, 0.92f);
    internal static readonly Color ColorAmbar = new Color(0.98f, 0.72f, 0.25f, 1f);
    internal static readonly Color ColorPanelFondo = new Color(0.06f, 0.09f, 0.10f, 0.92f);

    void Awake()
    {
        GestorAjustes.AsegurarInstancia();

        fuenteAudio = GetComponent<AudioSource>();
        if (fuenteAudio == null)
        {
            fuenteAudio = gameObject.AddComponent<AudioSource>();
        }
        fuenteAudio.playOnAwake = false;
        fuenteAudio.loop = false;
        fuenteAudio.spatialBlend = 0f;

        fuenteUI = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        GenerarSpritesProcedurales();
        GenerarClipsClickNeutros();
    }

    void Start()
    {
        // Asegura que al volver al menú principal el progreso de huevos quede en 0
        if (GestorHuevosMejora.Instancia != null)
        {
            GestorHuevosMejora.Instancia.ReiniciarProgreso();
        }

        ConstruirMenuCompleto();
        MostrarPanel(panelMenuPrincipal);
    }

    void OnDestroy()
    {
        if (renderTexVideo != null)
        {
            renderTexVideo.Release();
            Destroy(renderTexVideo);
        }
    }

    void Update()
    {
        AnimarFondoYParticulas();

        // Permite volver al menú principal pulsando Escape desde cualquier submenú
        if (!cargandoNivel && panelActivo != null && panelActivo != panelMenuPrincipal)
        {
            if (Entrada.Volver && panelActivo == panelAjustes)
            {
                ajustes.Volver();
            }
            else if (Entrada.Volver)
            {
                ReproducirSonidoVolver();
                MostrarPanel(panelMenuPrincipal);
            }
        }

        // Con flechas, palanca o cruceta se elige el primer botón de la pantalla que se ve
        if (EventSystem.current != null && !cargandoNivel && !PanelAjustes.Capturando && Entrada.NavegaPorMenu)
        {
            GameObject elegido = EventSystem.current.currentSelectedGameObject;
            if (elegido == null || !elegido.activeInHierarchy) ElegirPrimero();
        }
    }

    // =========================================================================
    // CONSTRUCCIÓN DE LA INTERFAZ
    // =========================================================================

    void ConstruirMenuCompleto()
    {
        // Buscar SOLO un Canvas que pertenezca a esta escena (evita coger CanvasBrilloGlobal de GestorAjustes u otros DontDestroyOnLoad sin GraphicRaycaster)
        canvasPrincipal = null;
        foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (c != null && c.gameObject.scene == gameObject.scene)
            {
                canvasPrincipal = c;
                if (c.name == "Canvas") break;
            }
        }

        if (canvasPrincipal == null)
        {
            GameObject cObj = new GameObject("Canvas");
            canvasPrincipal = cObj.AddComponent<Canvas>();
            canvasPrincipal.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler sc = cObj.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920f, 1080f);
            sc.matchWidthOrHeight = 0.5f;
            cObj.AddComponent<GraphicRaycaster>();
        }
        else
        {
            if (canvasPrincipal.GetComponent<GraphicRaycaster>() == null)
            {
                canvasPrincipal.gameObject.AddComponent<GraphicRaycaster>();
            }

            // Limpiamos los hijos antiguos (excepto IrisTransicion si existiera) para evitar solapamientos
            List<Transform> hijos = new List<Transform>();
            for (int i = 0; i < canvasPrincipal.transform.childCount; i++)
            {
                Transform hijo = canvasPrincipal.transform.GetChild(i);
                if (hijo.GetComponent<IrisTransicion>() == null)
                {
                    hijos.Add(hijo);
                }
            }
            foreach (Transform h in hijos)
            {
                Destroy(h.gameObject);
            }
        }

        ConstruirFondo(canvasPrincipal.transform);
        ConstruirParticulasLuciernagas(canvasPrincipal.transform);
        ConstruirVignetteDerecha(canvasPrincipal.transform);
        ConstruirColumnaPrincipal(canvasPrincipal.transform);
        ConstruirPanelModoJuego(canvasPrincipal.transform);
        ConstruirPanelCapitulos(canvasPrincipal.transform);
        ConstruirPanelHistoria(canvasPrincipal.transform);
        ConstruirPanelLogros(canvasPrincipal.transform);
        ConstruirPanelAjustes(canvasPrincipal.transform);
        ConstruirPanelInstrucciones(canvasPrincipal.transform);

        // Si hubiera un IrisTransicion en el Canvas, lo dejamos siempre por encima pero sin bloquear clics
        IrisTransicion iris = canvasPrincipal.GetComponentInChildren<IrisTransicion>(true);
        if (iris != null)
        {
            iris.transform.SetAsLastSibling();
            Image imgIris = iris.GetComponent<Image>();
            if (imgIris != null) imgIris.raycastTarget = false;
        }
    }

    void ConstruirFondo(Transform padre)
    {
        GameObject contenedor = CrearRect("FondoContenedor", padre, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image baseOscura = contenedor.AddComponent<Image>();
        baseOscura.color = new Color(0.04f, 0.06f, 0.07f, 1f);
        baseOscura.raycastTarget = false;

        GameObject capaMedia = CrearRect("FondoArte", contenedor.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        fondoAnimadoRt = capaMedia.GetComponent<RectTransform>();
        RawImage raw = capaMedia.AddComponent<RawImage>();
        raw.raycastTarget = false;
        raw.color = Color.white;

        AspectRatioFitter fitter = capaMedia.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = 16f / 9f;

        if (videoFondo != null)
        {
            int w = videoFondo.width > 0 ? (int)videoFondo.width : 1280;
            int h = videoFondo.height > 0 ? (int)videoFondo.height : 720;
            renderTexVideo = new RenderTexture(w, h, 0);
            raw.texture = renderTexVideo;
            fitter.aspectRatio = (float)w / Mathf.Max(1, h);

            VideoPlayer vp = capaMedia.AddComponent<VideoPlayer>();
            vp.clip = videoFondo;
            vp.isLooping = true;
            vp.audioOutputMode = VideoAudioOutputMode.None;
            vp.renderMode = VideoRenderMode.RenderTexture;
            vp.targetTexture = renderTexVideo;
            vp.Play();
        }
        else
        {
            Texture2D tex = Resources.Load<Texture2D>(nombreRecursoFondo);
            if (tex != null)
            {
                raw.texture = tex;
                fitter.aspectRatio = (float)tex.width / Mathf.Max(1, tex.height);
            }
            else
            {
                raw.color = new Color(0.06f, 0.10f, 0.11f, 1f);
            }
        }
    }

    void ConstruirParticulasLuciernagas(Transform padre)
    {
        GameObject capa = CrearRect("LuciernagasAmbiente", padre, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        particulas.Clear();

        for (int i = 0; i < 20; i++)
        {
            GameObject pObj = new GameObject("Luciernaga_" + i);
            pObj.transform.SetParent(capa.transform, false);
            RectTransform rt = pObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);

            float tam = Random.Range(7f, 18f);
            rt.sizeDelta = new Vector2(tam, tam);
            rt.anchoredPosition = new Vector2(Random.Range(-960f, 960f), Random.Range(-540f, 540f));

            Image img = pObj.AddComponent<Image>();
            img.sprite = spriteParticula;
            img.raycastTarget = false;
            img.color = new Color(1f, 0.88f, 0.56f, 0f);

            particulas.Add(new ParticulaLuciernaga
            {
                rt = rt,
                img = img,
                velocidad = new Vector2(Random.Range(-8f, 8f), Random.Range(10f, 26f)),
                fase = Random.Range(0f, Mathf.PI * 2f),
                freqPulso = Random.Range(0.9f, 2.2f),
                alphaMax = Random.Range(0.28f, 0.72f),
                amplitudX = Random.Range(8f, 24f)
            });
        }
    }

    void ConstruirVignetteDerecha(Transform padre)
    {
        GameObject vig = CrearRect("DegradadoLegibilidad", padre, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image img = vig.AddComponent<Image>();
        img.sprite = spriteDegradadoDerecho;
        img.color = Color.white;
        img.raycastTarget = false;
    }

    void ConstruirColumnaPrincipal(Transform padre)
    {
        // Columna alineada a la derecha para dejar a Oru completamente visible a la izquierda
        panelMenuPrincipal = CrearRect(
            "PanelMenuPrincipal",
            padre,
            new Vector2(1f, 0.5f),
            new Vector2(1f, 0.5f),
            new Vector2(-410f, 0f),
            new Vector2(640f, 860f)
        );

        // Título principal
        GameObject tituloObj = CrearRect(
            "TituloJuego",
            panelMenuPrincipal.transform,
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -240f),
            new Vector2(620f, 150f)
        );

        Text txtTitulo = tituloObj.AddComponent<Text>();
        Textos.Poner(txtTitulo, TITULO_JUEGO);
        txtTitulo.font = fuenteUI;
        txtTitulo.fontSize = 54;
        txtTitulo.fontStyle = FontStyle.Bold;
        txtTitulo.alignment = TextAnchor.MiddleCenter;
        txtTitulo.horizontalOverflow = HorizontalWrapMode.Wrap;
        txtTitulo.verticalOverflow = VerticalWrapMode.Overflow;
        txtTitulo.color = ColorMarfil;
        txtTitulo.raycastTarget = false;

        Outline bordeTitulo = tituloObj.AddComponent<Outline>();
        bordeTitulo.effectColor = new Color(0.03f, 0.05f, 0.06f, 0.92f);
        bordeTitulo.effectDistance = new Vector2(2f, -2f);

        Shadow sombraTitulo = tituloObj.AddComponent<Shadow>();
        sombraTitulo.effectColor = new Color(0f, 0f, 0f, 0.75f);
        sombraTitulo.effectDistance = new Vector2(0f, -6f);

        // Línea decorativa ámbar bajo el título
        CrearLineaDecorativa(panelMenuPrincipal.transform, new Vector2(0f, -330f), 380f);

        // Contenedor de botones del menú principal
        GameObject contBotones = CrearRect(
            "ContenedorBotones",
            panelMenuPrincipal.transform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, -66f),
            new Vector2(460f, 192f)
        );

        VerticalLayoutGroup vlg = contBotones.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 22f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = false;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = false;
        vlg.childForceExpandHeight = false;

        CrearBotonTematico("BotonIniciarJuego", "INICIAR JUEGO", null, contBotones.transform, 440f, 82f, true, () =>
        {
            MostrarPanel(panelModoJuego);
        }, ReproducirSonidoClick);

        CrearBotonTematico("BotonHistoria", "HISTORIA", null, contBotones.transform, 440f, 74f, false, () =>
        {
            MostrarPanel(panelHistoria);
        }, ReproducirSonidoClick);

        ConstruirIconosEsquina(padre);
    }

    /// <summary>Lo que no es jugar va en iconos, en la esquina inferior derecha. Los dibujos están en Texturas/Resources/Menu.</summary>
    void ConstruirIconosEsquina(Transform padre)
    {
        iconosEsquina = CrearRect("IconosEsquina", padre, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-276f, 100f), new Vector2(456f, 96f));

        CrearBotonIcono("BotonLogros", "LOGROS", "logros", 0, () =>
        {
            PanelLogros.Rellenar(cuerpoLogros, fuenteUI, spriteBotonMarco, spriteHandleSlider);
            MostrarPanel(panelLogros);
        });

        CrearBotonIcono("BotonAjustes", "AJUSTES", "ajustes", 1, () => MostrarPanel(panelAjustes));
        BotonMenuEfectos instrucciones = CrearBotonIcono("BotonInstrucciones", "INSTRUCCIONES", "instrucciones", 2, () => MostrarPanel(panelInstrucciones));
        MarcaNueva.Poner(instrucciones.gameObject, new Vector2(-14f, -4f), fuenteUI);

        // Verde, como la señal de salida de emergencia
        BotonMenuEfectos salir = CrearBotonIcono("BotonSalir", "SALIR", "salir", 3, SalirJuego);
        salir.colorFondoNormal = new Color(0.07f, 0.27f, 0.18f, 0.92f);
        salir.colorFondoHover = new Color(0.09f, 0.40f, 0.26f, 0.98f);
        salir.colorFondoPresionado = new Color(0.06f, 0.32f, 0.20f, 1f);
    }

    BotonMenuEfectos CrearBotonIcono(string nombre, string etiqueta, string dibujo, int puesto, UnityEngine.Events.UnityAction accionClick)
    {
        const float LADO = 96f, HUECO = 24f;
        GameObject btnObj = CrearRect(
            nombre,
            iconosEsquina.transform,
            new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f),
            new Vector2(LADO * 0.5f + puesto * (LADO + HUECO), 0f),
            new Vector2(LADO, LADO)
        );

        Image fondo = btnObj.AddComponent<Image>();
        fondo.sprite = Resources.Load<Sprite>("Menu/" + dibujo + "_fondo");

        Button btn = btnObj.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(accionClick);

        Image borde = CrearRect("Borde", btnObj.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).AddComponent<Image>();
        borde.sprite = Resources.Load<Sprite>("Menu/" + dibujo + "_borde");
        borde.raycastTarget = false;

        Image icono = CrearRect("Dibujo", btnObj.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).AddComponent<Image>();
        icono.sprite = Resources.Load<Sprite>("Menu/" + dibujo + "_dibujo");
        icono.raycastTarget = false;

        // El nombre solo aparece al pasar el ratón o al llegar con el teclado
        Text txt = CrearRect("Etiqueta", btnObj.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 24f), new Vector2(260f, 30f)).AddComponent<Text>();
        Textos.Poner(txt, etiqueta);
        txt.font = fuenteUI;
        txt.fontSize = 20;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.raycastTarget = false;
        Shadow sombra = txt.gameObject.AddComponent<Shadow>();
        sombra.effectColor = new Color(0f, 0f, 0f, 0.8f);
        sombra.effectDistance = new Vector2(0f, -2f);

        BotonMenuEfectos efectos = btnObj.AddComponent<BotonMenuEfectos>();
        efectos.escalaHover = 1.09f;
        efectos.colorTextoNormal = new Color(1f, 0.86f, 0.56f, 0f);
        efectos.Configurar(fondo, borde, txt, ReproducirSonidoHover, ReproducirSonidoClick);
        return efectos;
    }

    void ConstruirPanelModoJuego(Transform padre)
    {
        panelModoJuego = CrearMarcoSubmenu("PanelModoJuego", "INICIAR JUEGO", padre, 620f, 520f, out Transform cuerpo);

        VerticalLayoutGroup vlg = cuerpo.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 24f;
        vlg.padding = new RectOffset(20, 20, 24, 10);
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = false;
        vlg.childControlHeight = false;

        CrearBotonTematico("BotonJugarSolo", "JUGAR SOLO", "Aventura para un jugador", cuerpo, 460f, 92f, true, () =>
        {
            // La primera vez se empieza directamente; después se puede continuar o elegir capítulo
            if (Progreso.HayPartida || CapitulosAbiertos > 1) MostrarPanel(panelCapitulos);
            else IniciarJuegoSolo();
        }, ReproducirSonidoIniciar);

        CrearBotonTematico("BotonJugarEquipo", "JUGAR EN EQUIPO", "Modo cooperativo (próximamente)", cuerpo, 460f, 92f, false, () =>
        {
            // Reservado para el modo cooperativo futuro
            Debug.Log("[MenuPrincipal] Jugar en equipo estará disponible próximamente.");
        }, ReproducirSonidoClick);

        CrearBotonVolver(panelModoJuego.transform);
    }

    /// <summary>Hasta qué capítulo se puede elegir. Con el registro de pruebas encendido, todos.</summary>
    static int CapitulosAbiertos => RegistroPruebas.Encendido ? Progreso.Capitulos : Mathf.Clamp(Progreso.CapituloMaximo, 1, Progreso.Capitulos);

    void ConstruirPanelCapitulos(Transform padre)
    {
        bool hayPartida = Progreso.HayPartida;
        int capitulos = CapitulosAbiertos;
        // Hasta tres capítulos van en columna; con más, en dos columnas para que quepan todos
        int columnas = capitulos > 3 ? 2 : 1;
        int filas = Mathf.CeilToInt(capitulos / (float)columnas);
        float alto = 180f + filas * 116f + (hayPartida ? 116f : 0f);
        panelCapitulos = CrearMarcoSubmenu("PanelCapitulos", "JUGAR", padre, columnas > 1 ? 1040f : 620f, alto + 70f, out Transform cuerpo);

        VerticalLayoutGroup vlg = cuerpo.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 24f;
        vlg.padding = new RectOffset(20, 20, 24, 10);
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = false;
        vlg.childControlHeight = false;

        if (hayPartida)
        {
            CrearBotonTematico("BotonContinuar", "CONTINUAR", Progreso.NombreGuardado, cuerpo, 460f, 92f, true, ContinuarPartida, ReproducirSonidoIniciar);
        }

        Transform destino = cuerpo;
        if (columnas > 1)
        {
            GameObject rejilla = new GameObject("Capitulos", typeof(RectTransform), typeof(GridLayoutGroup));
            rejilla.transform.SetParent(cuerpo, false);
            rejilla.GetComponent<RectTransform>().sizeDelta = new Vector2(944f, filas * 116f - 24f);
            GridLayoutGroup g = rejilla.GetComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(460f, 92f);
            g.spacing = new Vector2(24f, 24f);
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = columnas;
            g.childAlignment = TextAnchor.UpperCenter;
            destino = rejilla.transform;
        }

        for (int i = 1; i <= capitulos; i++)
        {
            int capitulo = i;
            string nombre = Progreso.NombreDe(i);
            string subtitulo = nombre.Substring(0, 1) + nombre.Substring(1).ToLower();
            CrearBotonTematico("BotonCapitulo" + i, "CAPÍTULO {0}|" + i, subtitulo, destino, 460f, 92f, i == 1 && !hayPartida,
                () => { if (capitulo == 1) IniciarJuegoSolo(); else IniciarCapitulo(capitulo, nombre, Progreso.EscenaDe(capitulo)); }, ReproducirSonidoIniciar);
        }

        CrearBotonVolver(panelCapitulos.transform);
    }

    void ConstruirPanelHistoria(Transform padre)
    {
        panelHistoria = CrearMarcoSubmenu("PanelHistoria", "HISTORIA", padre, 920f, 640f, out Transform cuerpo);

        GameObject textoObj = CrearRect(
            "TextoHistoria",
            cuerpo,
            Vector2.zero,
            Vector2.one,
            Vector2.zero,
            Vector2.zero
        );
        RectTransform rt = textoObj.GetComponent<RectTransform>();
        rt.offsetMin = new Vector2(36f, 20f);
        rt.offsetMax = new Vector2(-36f, -12f);

        Text txt = textoObj.AddComponent<Text>();
        Textos.Poner(txt, TEXTO_HISTORIA);
        txt.font = fuenteUI;
        txt.fontSize = 27;
        txt.fontStyle = FontStyle.Normal;
        txt.alignment = TextAnchor.MiddleLeft;
        txt.lineSpacing = 1.38f;
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        txt.verticalOverflow = VerticalWrapMode.Overflow;
        txt.color = ColorMarfil;
        txt.raycastTarget = false;

        Shadow s = textoObj.AddComponent<Shadow>();
        s.effectColor = new Color(0f, 0f, 0f, 0.55f);
        s.effectDistance = new Vector2(1f, -2f);

        CrearBotonVolver(panelHistoria.transform);
    }

    void ConstruirPanelLogros(Transform padre)
    {
        // Las tarjetas se crean cada vez que se abre, para que siempre salgan los logros al día
        panelLogros = CrearMarcoSubmenu("PanelLogros", "LOGROS", padre, 1560f, 950f, out cuerpoLogros);
        CrearBotonVolver(panelLogros.transform);
    }

    void ConstruirPanelAjustes(Transform padre)
    {
        panelAjustes = CrearRect("PanelAjustes", padre, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        panelAjustes.AddComponent<Image>().color = new Color(0.02f, 0.04f, 0.04f, 0.68f);
        ajustes = PanelAjustes.Crear(panelAjustes.transform, new PanelAjustes.Estilo
        {
            fuente = fuenteUI,
            boton = spriteBotonMarco,
            panel = spritePanelMarco,
            barra = spriteBarraSlider,
            tirador = spriteHandleSlider,
            sonidoPasar = ReproducirSonidoHover,
            sonidoPulsar = ReproducirSonidoClick,
            sonidoVolver = ReproducirSonidoVolver
        }, () => MostrarPanel(panelMenuPrincipal));
        panelAjustes.SetActive(false);
    }

    void ConstruirPanelInstrucciones(Transform padre)
    {
        panelInstrucciones = CrearMarcoSubmenu("PanelInstrucciones", "INSTRUCCIONES", padre, 1240f, 940f, out Transform cuerpo);

        // Solo cuenta lo que Oru ya ha aprendido
        TextoInstrucciones.Crear(cuerpo, fuenteUI);

        CrearBotonVolver(panelInstrucciones.transform);
    }

    // =========================================================================
    // COMPONENTES REUTILIZABLES DE UI
    // =========================================================================

    GameObject CrearMarcoSubmenu(string nombre, string titulo, Transform padre, float ancho, float alto, out Transform cuerpo)
    {
        // Capa modal oscura translúcida detrás de la tarjeta
        GameObject overlay = CrearRect(nombre, padre, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image fondoOscuro = overlay.AddComponent<Image>();
        fondoOscuro.color = new Color(0.02f, 0.04f, 0.04f, 0.68f);

        // Tarjeta centrada con marco temático
        GameObject tarjeta = CrearRect(
            "Tarjeta_" + nombre,
            overlay.transform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(ancho, alto)
        );

        Image imgTarjeta = tarjeta.AddComponent<Image>();
        imgTarjeta.sprite = spritePanelMarco;
        imgTarjeta.type = Image.Type.Sliced;
        imgTarjeta.color = ColorPanelFondo;

        // Cabecera
        GameObject tituloObj = CrearRect(
            "Titulo_" + nombre,
            tarjeta.transform,
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -52f),
            new Vector2(ancho - 80f, 64f)
        );

        Text txtTitulo = tituloObj.AddComponent<Text>();
        Textos.Poner(txtTitulo, titulo);
        txtTitulo.font = fuenteUI;
        txtTitulo.fontSize = 38;
        txtTitulo.fontStyle = FontStyle.Bold;
        txtTitulo.alignment = TextAnchor.MiddleCenter;
        txtTitulo.color = ColorAmbar;
        txtTitulo.raycastTarget = false;

        Shadow s = tituloObj.AddComponent<Shadow>();
        s.effectColor = new Color(0f, 0f, 0f, 0.7f);
        s.effectDistance = new Vector2(0f, -3f);

        CrearLineaDecorativa(tarjeta.transform, new Vector2(0f, -96f), ancho * 0.55f);

        // Cuerpo de contenido (deja espacio arriba para el título y abajo para el botón Volver)
        GameObject cuerpoObj = CrearRect("Cuerpo_" + nombre, tarjeta.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RectTransform cuerpoRt = cuerpoObj.GetComponent<RectTransform>();
        cuerpoRt.offsetMin = new Vector2(18f, 118f);
        cuerpoRt.offsetMax = new Vector2(-18f, -112f);
        cuerpo = cuerpoObj.transform;

        overlay.SetActive(false);
        return overlay;
    }

    void CrearBotonVolver(Transform panelOverlay)
    {
        Transform tarjeta = panelOverlay.GetChild(0);
        GameObject btn = CrearBotonTematico(
            "BotonVolver",
            "VOLVER",
            null,
            tarjeta,
            260f,
            64f,
            false,
            () => MostrarPanel(panelMenuPrincipal),
            ReproducirSonidoVolver
        );

        RectTransform rt = btn.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 32f);
    }

    GameObject CrearBotonTematico(
        string nombre,
        string etiqueta,
        string subtitulo,
        Transform padre,
        float ancho,
        float alto,
        bool esPrincipal,
        UnityEngine.Events.UnityAction accionClick,
        System.Action sonidoClickCallback)
    {
        GameObject btnObj = CrearRect(
            nombre,
            padre,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(ancho, alto)
        );

        Image fondo = btnObj.AddComponent<Image>();
        fondo.sprite = spriteBotonMarco;
        fondo.type = Image.Type.Sliced;

        Button btn = btnObj.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        if (accionClick != null)
        {
            btn.onClick.AddListener(accionClick);
        }

        // Barra vertical de acento luminoso a la izquierda (estilo espada/ojos de Oru)
        GameObject acentoObj = CrearRect(
            "BarraAcento",
            btnObj.transform,
            new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f),
            new Vector2(14f, 0f),
            new Vector2(6f, alto - 24f)
        );
        Image imgAcento = acentoObj.AddComponent<Image>();
        imgAcento.raycastTarget = false;

        // Etiqueta principal
        GameObject txtObj = CrearRect(
            "Etiqueta",
            btnObj.transform,
            Vector2.zero,
            Vector2.one,
            new Vector2(6f, string.IsNullOrEmpty(subtitulo) ? 0f : 11f),
            Vector2.zero
        );
        Text txt = txtObj.AddComponent<Text>();
        Textos.Poner(txt, etiqueta);
        txt.font = fuenteUI;
        txt.fontSize = esPrincipal ? 28 : 24;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = ColorMarfil;
        txt.raycastTarget = false;

        Shadow s = txtObj.AddComponent<Shadow>();
        s.effectColor = new Color(0f, 0f, 0f, 0.65f);
        s.effectDistance = new Vector2(0f, -2f);

        // Subtítulo opcional (usado en Jugar solo / Jugar en equipo)
        if (!string.IsNullOrEmpty(subtitulo))
        {
            GameObject subObj = CrearRect(
                "Subtitulo",
                btnObj.transform,
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(6f, 20f),
                new Vector2(0f, 26f)
            );
            Text txtSub = subObj.AddComponent<Text>();
            Textos.Poner(txtSub, subtitulo);
            txtSub.font = fuenteUI;
            txtSub.fontSize = 15;
            txtSub.fontStyle = FontStyle.Italic;
            txtSub.alignment = TextAnchor.MiddleCenter;
            txtSub.color = ColorMarfilSuave;
            txtSub.raycastTarget = false;
        }

        BotonMenuEfectos efectos = btnObj.AddComponent<BotonMenuEfectos>();
        efectos.Configurar(fondo, imgAcento, txt, ReproducirSonidoHover, sonidoClickCallback, esPrincipal);

        return btnObj;
    }

    void CrearLineaDecorativa(Transform padre, Vector2 posicion, float ancho)
    {
        GameObject linea = CrearRect(
            "LineaDecorativa",
            padre,
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            posicion,
            new Vector2(ancho, 3f)
        );
        Image img = linea.AddComponent<Image>();
        img.color = new Color(ColorAmbar.r, ColorAmbar.g, ColorAmbar.b, 0.72f);
        img.raycastTarget = false;
    }

    internal static GameObject CrearRect(string nombre, Transform padre, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
        return go;
    }

    // =========================================================================
    // NAVEGACIÓN Y ACCIONES
    // =========================================================================

    void MostrarPanel(GameObject objetivo)
    {
        bool sinRaton = Entrada.AceptaSinRaton || Entrada.Volver || Entrada.ConMando;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        panelActivo = objetivo;
        if (panelMenuPrincipal != null) panelMenuPrincipal.SetActive(objetivo == panelMenuPrincipal);
        if (iconosEsquina != null) iconosEsquina.SetActive(objetivo == panelMenuPrincipal);
        if (panelModoJuego != null) panelModoJuego.SetActive(objetivo == panelModoJuego);
        if (panelCapitulos != null) panelCapitulos.SetActive(objetivo == panelCapitulos);
        if (panelHistoria != null) panelHistoria.SetActive(objetivo == panelHistoria);
        if (panelLogros != null) panelLogros.SetActive(objetivo == panelLogros);
        if (panelAjustes != null) panelAjustes.SetActive(objetivo == panelAjustes);
        if (panelInstrucciones != null) panelInstrucciones.SetActive(objetivo == panelInstrucciones);
        if (sinRaton) ElegirPrimero();
    }

    void ElegirPrimero()
    {
        if (EventSystem.current == null || panelActivo == null) return;
        GameObject primero = null;
        if (panelActivo == panelAjustes) primero = ajustes.PrimerControl;
        else
        {
            foreach (Button b in panelActivo.GetComponentsInChildren<Button>())
            {
                if (b.navigation.mode == Navigation.Mode.None) continue;
                primero = b.gameObject;
                break;
            }
        }
        EventSystem.current.SetSelectedGameObject(primero);
    }

    public void AbrirPanelIniciarJuego()
    {
        MostrarPanel(panelModoJuego);
    }

    public void IniciarJuego()
    {
        IniciarJuegoSolo();
    }

    public void IniciarJuegoSolo()
    {
        if (cargandoNivel) return;
        cargandoNivel = true;

        if (GestorHuevosMejora.Instancia != null)
        {
            GestorHuevosMejora.Instancia.ReiniciarProgreso();
        }

        TarjetaCapitulo.Mostrar(1, "RECORDAR", escenaPrimerNivel);
    }

    void IniciarCapitulo(int capitulo, string nombre, string escena)
    {
        if (cargandoNivel) return;
        cargandoNivel = true;
        Logros.PartidaIncompleta();
        Progreso.RestaurarHuevos(capitulo);
        TarjetaCapitulo.Mostrar(capitulo, nombre, escena);
    }

    void ContinuarPartida()
    {
        if (cargandoNivel) return;
        cargandoNivel = true;
        Progreso.RestaurarHuevos();

        IrisTransicion iris = FindAnyObjectByType<IrisTransicion>();
        if (iris != null) iris.CambiarEscena(Progreso.EscenaGuardada);
        else SceneManager.LoadScene(Progreso.EscenaGuardada);
    }

    public void SalirJuego()
    {
        if (cargandoNivel) return;
        cargandoNivel = true;
        StartCoroutine(SalirConRetardoSonido());
    }

    IEnumerator SalirConRetardoSonido()
    {
        // La misma pausa que al iniciar, para que se escuche el clic antes de cerrar
        yield return new WaitForSecondsRealtime(0.22f);
        Debug.Log("Saliendo del juego...");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false; // En el editor no hay ventana que cerrar: detiene el Play
#else
        Application.Quit();
#endif
    }

    // =========================================================================
    // AUDIO DE INTERFAZ
    // =========================================================================

    void ReproducirSonidoHover()
    {
        if (fuenteAudio == null || sonidoHover == null) return;
        fuenteAudio.pitch = Random.Range(0.97f, 1.03f);
        fuenteAudio.Sonar(sonidoHover, volumenHover);
    }

    void ReproducirSonidoClick()
    {
        if (fuenteAudio == null) return;
        AudioClip clip = sonidoClick != null ? sonidoClick : clipClickNeutro;
        if (clip == null) return;
        fuenteAudio.pitch = 1f;
        fuenteAudio.Sonar(clip, volumenClick);
    }

    void ReproducirSonidoVolver()
    {
        if (fuenteAudio == null) return;
        AudioClip clip = sonidoVolver != null ? sonidoVolver : clipVolverNeutro;
        if (clip == null) return;
        fuenteAudio.pitch = 1f;
        fuenteAudio.Sonar(clip, volumenClick * 0.9f);
    }

    void ReproducirSonidoIniciar()
    {
        if (fuenteAudio == null) return;
        AudioClip clip = sonidoIniciar != null ? sonidoIniciar : clipClickNeutro;
        if (clip == null) return;
        fuenteAudio.pitch = 1.06f;
        fuenteAudio.Sonar(clip, volumenClick);
    }

    void GenerarClipsClickNeutros()
    {
        clipClickNeutro = CrearClipClickSuave("ClickNeutroUI", 0.055f, 340f, 170f, 0.55f);
        clipVolverNeutro = CrearClipClickSuave("VolverNeutroUI", 0.055f, 250f, 130f, 0.48f);
    }

    internal static AudioClip CrearClipClickSuave(string nombre, float duracion, float freqInicio, float freqFin, float amplitud)
    {
        const int sampleRate = 44100;
        int totalSamples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duracion));
        float[] datos = new float[totalSamples];
        float fase = 0f;

        for (int i = 0; i < totalSamples; i++)
        {
            float t = i / (float)totalSamples;
            // Envolvente corta con ataque muy suave (evita chasquidos) y decaimiento exponencial limpio
            float ataque = Mathf.Clamp01(t / 0.06f);
            float decaimiento = Mathf.Exp(-t * 7.5f);
            float env = ataque * decaimiento;

            float freq = Mathf.Lerp(freqInicio, freqFin, t);
            fase += 2f * Mathf.PI * freq / sampleRate;

            // Tono fundamental cálido + armónico muy tenue para un clic táctil neutro
            float onda = Mathf.Sin(fase) * 0.82f + Mathf.Sin(fase * 2.15f) * 0.18f;
            datos[i] = onda * env * amplitud;
        }

        AudioClip clip = AudioClip.Create(nombre, totalSamples, 1, sampleRate, false);
        clip.SetData(datos, 0);
        return clip;
    }

    // =========================================================================
    // ANIMACIÓN AMBIENTAL (FONDO + LUCIÉRNAGAS)
    // =========================================================================

    void AnimarFondoYParticulas()
    {
        float t = Time.unscaledTime;

        if (fondoAnimadoRt != null)
        {
            // Respiración muy sutil para dar vida al fondo
            float escala = 1.03f + Mathf.Sin(t * 0.35f) * 0.018f;
            fondoAnimadoRt.localScale = new Vector3(escala, escala, 1f);
            fondoAnimadoRt.anchoredPosition = new Vector2(
                Mathf.Sin(t * 0.22f) * 10f,
                Mathf.Cos(t * 0.18f) * 6f
            );
        }

        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < particulas.Count; i++)
        {
            ParticulaLuciernaga p = particulas[i];
            if (p.rt == null || p.img == null) continue;

            Vector2 pos = p.rt.anchoredPosition;
            pos.y += p.velocidad.y * dt;
            pos.x += (p.velocidad.x + Mathf.Sin(t * 0.8f + p.fase) * p.amplitudX) * dt;

            if (pos.y > 580f)
            {
                pos.y = -580f;
                pos.x = Random.Range(-960f, 960f);
            }
            if (pos.x < -1000f) pos.x = 1000f;
            if (pos.x > 1000f) pos.x = -1000f;

            p.rt.anchoredPosition = pos;

            float pulso = 0.5f + 0.5f * Mathf.Sin(t * p.freqPulso + p.fase);
            Color c = p.img.color;
            c.a = pulso * p.alphaMax;
            p.img.color = c;
        }
    }

    // =========================================================================
    // GENERACIÓN DE SPRITES PROCEDURALES (9-SLICE Y EFECTOS)
    // =========================================================================

    void GenerarSpritesProcedurales()
    {
        spriteBotonMarco = CrearSpriteMarcoRedondeado(64, 10, 2, new Color(1f, 1f, 1f, 1f), new Color(0.95f, 0.80f, 0.52f, 0.58f));
        spritePanelMarco = CrearSpriteMarcoRedondeado(64, 14, 2, new Color(1f, 1f, 1f, 1f), new Color(0.96f, 0.74f, 0.32f, 0.65f));
        spriteBarraSlider = CrearSpriteMarcoRedondeado(32, 6, 0, Color.white, Color.white);
        spriteHandleSlider = CrearSpriteCirculoSuave(48, 0.86f, 0.98f);
        spriteParticula = CrearSpriteCirculoSuave(32, 0.0f, 1.0f);
        spriteDegradadoDerecho = CrearSpriteDegradadoDerecho();
    }

    internal static Sprite CrearSpriteMarcoRedondeado(int size, int radio, int grosorBorde, Color colorRelleno, Color colorBorde)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        float r = radio;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Max(r - x, x - (size - 1 - r)));
                float dy = Mathf.Max(0f, Mathf.Max(r - y, y - (size - 1 - r)));
                float dist = Mathf.Sqrt(dx * dx + dy * dy);

                if (dist > r + 0.5f)
                {
                    tex.SetPixel(x, y, Color.clear);
                }
                else
                {
                    float aa = Mathf.Clamp01(r + 0.5f - dist);
                    bool esBorde = grosorBorde > 0 && (
                        dist >= r - grosorBorde ||
                        x < grosorBorde || x >= size - grosorBorde ||
                        y < grosorBorde || y >= size - grosorBorde
                    );

                    Color col = esBorde ? colorBorde : colorRelleno;
                    col.a *= aa;
                    tex.SetPixel(x, y, col);
                }
            }
        }

        tex.Apply();
        Vector4 border = new Vector4(radio + 2, radio + 2, radio + 2, radio + 2);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }

    internal static Sprite CrearSpriteCirculoSuave(int size, float radioInterior, float radioExterior)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x / (float)(size - 1)) * 2f - 1f;
                float v = (y / (float)(size - 1)) * 2f - 1f;
                float d = Mathf.Sqrt(u * u + v * v);
                float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(radioInterior, radioExterior, d));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    Sprite CrearSpriteDegradadoDerecho()
    {
        const int width = 256;
        const int height = 4;
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        for (int x = 0; x < width; x++)
        {
            float t = x / (float)(width - 1);
            // Izquierda transparente (para ver a Oru), derecha oscura suave (para legibilidad de los botones)
            float factor = Mathf.SmoothStep(0.36f, 0.92f, t);
            Color col = new Color(0.03f, 0.05f, 0.06f, factor * 0.84f);
            for (int y = 0; y < height; y++)
            {
                tex.SetPixel(x, y, col);
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
    }
}
