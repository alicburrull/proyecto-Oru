using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Enseña el aviso (dibujo, nombre y sonido) cada vez que se consigue un logro.
/// Se inicializa solo al arrancar el juego, sin necesidad de modificar las escenas (.unity).
/// Los avisos hacen cola: esperan a que termine el anterior, la pausa, el cambio de nivel o el final de la demo.
/// </summary>
public class GestorLogros : MonoBehaviour
{
    // Por encima del menú de pausa (200), por debajo del overlay de brillo (999)
    private const int ORDEN_CANVAS = 300;
    private const float ESPERA = 0.7f;       // Deja sonar antes el golpe, el huevo o la bandera que lo ha provocado
    private const float ENTRADA = 0.38f;
    private const float SALIDA = 0.30f;
    private const float Y_NIVEL = -112f;     // Justo debajo de la barra de vida de los jefes
    private const float Y_MENU = -24f;       // En el menú, por encima del título
    private const float Y_ESCONDIDO = 180f;
    private const float ALTO = 132f;
    private const float LADO_ICONO = 148f;

    public static GestorLogros Instancia { get; private set; }

    private readonly Queue<Logro> cola = new Queue<Logro>();
    private float espera = ESPERA;

    private Font fuenteUI;
    private AudioSource fuenteAudio;
    private Sprite spriteFondo;
    private Sprite spriteBorde;
    private Sprite spriteBrillo;
    private Sprite spriteEstrella;

    // Aviso en pantalla
    private GameObject canvasAviso;
    private RectTransform panel;
    private CanvasGroup grupo;
    private RectTransform icono;
    private RectTransform reflejo;
    private RectTransform rayos;
    private float reloj;
    private float duracionVisible;
    private float anchoPanel;
    private float yVisible;

    private struct Chispa
    {
        public RectTransform rt;
        public Image img;
        public Vector2 velocidad;
        public float vida, giro, tamano;
    }

    private readonly List<Chispa> chispas = new List<Chispa>();

    // =========================================================================
    // CICLO DE VIDA
    // =========================================================================

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ReiniciarEstadoEstatico()
    {
        Instancia = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void InicializarAlArrancar()
    {
        if (Instancia == null)
        {
            new GameObject("GestorLogros").AddComponent<GestorLogros>();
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
        fuenteAudio.ignoreListenerPause = true;

        Logros.AlDesbloquear += MostrarAviso;
        SceneManager.sceneLoaded += AlCargarEscena;
        Logros.EscenaCargada(SceneManager.GetActiveScene().name); // La primera escena ya estaba cargada
    }

    void OnDestroy()
    {
        if (Instancia != this) return;

        Logros.AlDesbloquear -= MostrarAviso;
        SceneManager.sceneLoaded -= AlCargarEscena;
        Instancia = null;
    }

    void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (modo != LoadSceneMode.Single) return;
        Logros.EscenaCargada(escena.name);
        espera = ESPERA;
    }

    public void MostrarAviso(Logro logro)
    {
        if (cola.Count == 0 && canvasAviso == null) espera = ESPERA;
        cola.Enqueue(logro);
    }

    void Update()
    {
        // El límite evita que el tirón de cargar una escena se coma la animación
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        if (canvasAviso != null)
        {
            Animar(dt);
            return;
        }

        if (cola.Count == 0 || HayQueEsperar()) return;

        espera -= dt;
        if (espera > 0f) return;

        espera = 0.25f; // Separación entre dos avisos seguidos
        Logro logro = cola.Dequeue();
        ConstruirAviso(logro);
        ReproducirSonido(logro.metal);
        Animar(0f);
    }

    static bool HayQueEsperar()
    {
        if (FinalDemo.EnCurso || TarjetaCapitulo.EnCurso || EscenaHistoria.EnCurso || MenuPausa.EstaPausado) return true;
        IrisTransicion iris = FindAnyObjectByType<IrisTransicion>();
        return iris != null && iris.EstaCerrando;
    }

    void ReproducirSonido(MetalLogro metal)
    {
        CatalogoAudio catalogo = GestorAudioJuego.AsegurarInstancia().Catalogo;
        if (catalogo == null) return;

        AudioClip clip = metal == MetalLogro.Platino ? catalogo.logroPlatino
            : metal == MetalLogro.Oro ? catalogo.logroOro
            : metal == MetalLogro.Plata ? catalogo.logroPlata
            : catalogo.logroBronce;
        if (clip != null) fuenteAudio.Sonar(clip, catalogo.volumenLogro);
    }

    // =========================================================================
    // ANIMACIÓN
    // =========================================================================

    void Animar(float dt)
    {
        reloj += dt;
        float tSalida = reloj - ENTRADA - duracionVisible;

        if (tSalida >= SALIDA)
        {
            chispas.Clear();
            Destroy(canvasAviso);
            canvasAviso = null;
            return;
        }

        float entrada = Mathf.Clamp01(reloj / ENTRADA);
        float salida = Mathf.Clamp01(tSalida / SALIDA);
        float y = Mathf.LerpUnclamped(Y_ESCONDIDO, yVisible, Rebote(entrada, 1.4f));
        panel.anchoredPosition = new Vector2(0f, Mathf.Lerp(y, Y_ESCONDIDO, salida * salida));
        grupo.alpha = Mathf.Min(Mathf.Clamp01(reloj / 0.12f), 1f - salida * salida);

        // El dibujo salta un poco después que el panel
        float pop = Rebote(Mathf.Clamp01((reloj - 0.16f) / 0.42f), 2.6f);
        icono.localScale = Vector3.one * Mathf.Max(0f, pop);
        icono.localRotation = Quaternion.Euler(0f, 0f, (1f - pop) * 40f + Mathf.Sin(reloj * 2.2f) * 2.5f);

        // Reflejo que cruza el panel una vez
        float barrido = Mathf.Clamp01((reloj - 0.5f) / 0.75f);
        reflejo.anchoredPosition = new Vector2(Mathf.Lerp(-120f, anchoPanel + 120f, barrido), 0f);

        if (rayos != null) rayos.localRotation = Quaternion.Euler(0f, 0f, reloj * -38f);

        AnimarChispas(dt);
    }

    static float Rebote(float t, float fuerza)
    {
        float u = t - 1f;
        return 1f + (fuerza + 1f) * u * u * u + fuerza * u * u;
    }

    void AnimarChispas(float dt)
    {
        float t = reloj - 0.22f;
        for (int i = 0; i < chispas.Count; i++)
        {
            Chispa c = chispas[i];
            float n = t / c.vida;
            bool visible = n > 0f && n < 1f;
            c.img.enabled = visible;
            if (!visible) continue;

            // Salen rápido, se frenan y caen un poco
            float recorrido = 1f - (1f - n) * (1f - n);
            c.rt.anchoredPosition = c.velocidad * recorrido + Vector2.down * (60f * n * n);
            c.rt.localRotation = Quaternion.Euler(0f, 0f, c.giro * t);
            float tam = c.tamano * Mathf.Sin(Mathf.PI * Mathf.Sqrt(n));
            c.rt.sizeDelta = new Vector2(tam, tam);
        }
    }

    // =========================================================================
    // CONSTRUCCIÓN DEL AVISO
    // =========================================================================

    void GenerarRecursos()
    {
        if (spriteFondo != null) return;
        spriteFondo = MenuPrincipalController.CrearSpriteMarcoRedondeado(64, 18, 0, Color.white, Color.white);
        spriteBorde = MenuPrincipalController.CrearSpriteMarcoRedondeado(64, 18, 3, Color.clear, Color.white);
        spriteBrillo = MenuPrincipalController.CrearSpriteCirculoSuave(64, 0f, 1f);
        spriteEstrella = CrearSpriteEstrella();
    }

    void ConstruirAviso(Logro logro)
    {
        GenerarRecursos();
        reloj = 0f;
        rayos = null;
        chispas.Clear();
        yVisible = SceneManager.GetActiveScene().name == "MenuPrincipal" ? Y_MENU : Y_NIVEL;

        bool platino = logro.metal == MetalLogro.Platino;
        duracionVisible = platino ? 5.6f : logro.metal == MetalLogro.Oro ? 4.2f : 3.6f;
        Color metal = PanelLogros.ColorMetal(logro.metal);

        canvasAviso = new GameObject("CanvasAvisoLogro");
        DontDestroyOnLoad(canvasAviso);
        Canvas canvas = canvasAviso.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = ORDEN_CANVAS;
        CanvasScaler scaler = canvasAviso.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Vector2 arriba = new Vector2(0.5f, 1f);
        GameObject panelObj = MenuPrincipalController.CrearRect("Aviso", canvasAviso.transform, arriba, arriba, Vector2.zero, new Vector2(560f, ALTO));
        panel = panelObj.GetComponent<RectTransform>();
        panel.pivot = arriba;
        grupo = panelObj.AddComponent<CanvasGroup>();
        grupo.blocksRaycasts = false;
        grupo.interactable = false;

        // Fondo con máscara para que el reflejo no se salga de las esquinas redondeadas
        GameObject fondo = MenuPrincipalController.CrearRect("Fondo", panel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        CrearImagen(fondo, spriteFondo, new Color(0.05f, 0.07f, 0.085f, 1f), true);
        fondo.AddComponent<Mask>().showMaskGraphic = true;

        GameObject tinte = MenuPrincipalController.CrearRect("Tinte", fondo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        CrearImagen(tinte, null, new Color(metal.r, metal.g, metal.b, platino ? 0.05f : 0.025f), false);

        Vector2 izquierda = new Vector2(0f, 0.5f);
        GameObject reflejoObj = MenuPrincipalController.CrearRect("Reflejo", fondo.transform, izquierda, izquierda, Vector2.zero, new Vector2(110f, ALTO * 3f));
        CrearImagen(reflejoObj, spriteBrillo, new Color(1f, 1f, 1f, platino ? 0.42f : 0.24f), false);
        reflejo = reflejoObj.GetComponent<RectTransform>();
        reflejo.localRotation = Quaternion.Euler(0f, 0f, -20f);

        GameObject borde = MenuPrincipalController.CrearRect("Borde", panel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        CrearImagen(borde, spriteBorde, metal, true);

        // Textos: el panel se ajusta al más largo
        const float margenTexto = LADO_ICONO + 12f;
        Text rotulo = CrearTexto("Rotulo", Textos.De("LOGRO DE " + logro.metal.ToString().ToUpperInvariant()), 18, FontStyle.Bold, metal, margenTexto, -30f, 24f);
        Text nombre = CrearTexto("Nombre", Textos.De(logro.nombre), 32, FontStyle.Bold, MenuPrincipalController.ColorMarfil, margenTexto, -63f, 42f);
        Text descripcion = CrearTexto("Descripcion", Textos.De(logro.descripcion), 19, FontStyle.Normal, MenuPrincipalController.ColorMarfilSuave, margenTexto, -98f, 28f);
        float anchoTexto = Mathf.Max(rotulo.preferredWidth, Mathf.Max(nombre.preferredWidth, descripcion.preferredWidth));
        anchoPanel = Mathf.Max(480f, margenTexto + anchoTexto + 38f);
        panel.sizeDelta = new Vector2(anchoPanel, ALTO);

        // Dibujo, con un resplandor detrás y rayos si es el de platino
        GameObject ancla = MenuPrincipalController.CrearRect("AnclaIcono", panel, izquierda, izquierda, new Vector2(LADO_ICONO * 0.5f, 0f), Vector2.zero);
        Vector2 centro = new Vector2(0.5f, 0.5f);

        GameObject brillo = MenuPrincipalController.CrearRect("Resplandor", ancla.transform, centro, centro, Vector2.zero, Vector2.one * (platino ? 330f : 230f));
        CrearImagen(brillo, spriteBrillo, new Color(metal.r, metal.g, metal.b, platino ? 0.55f : 0.30f), false);

        if (platino)
        {
            GameObject rayosObj = MenuPrincipalController.CrearRect("Rayos", ancla.transform, centro, centro, Vector2.zero, Vector2.zero);
            rayos = rayosObj.GetComponent<RectTransform>();
            for (int i = 0; i < 6; i++)
            {
                GameObject rayo = MenuPrincipalController.CrearRect("Rayo", rayos, centro, centro, Vector2.zero, new Vector2(14f, 250f));
                rayo.transform.localRotation = Quaternion.Euler(0f, 0f, i * 30f);
                CrearImagen(rayo, spriteBrillo, new Color(1f, 1f, 1f, 0.55f), false);
            }
        }

        CrearChispas(ancla.transform, logro.metal, metal);

        GameObject iconoObj = MenuPrincipalController.CrearRect("Icono", ancla.transform, centro, centro, Vector2.zero, Vector2.one * LADO_ICONO);
        CrearImagen(iconoObj, PanelLogros.CargarIcono(logro.id), Color.white, false);
        icono = iconoObj.GetComponent<RectTransform>();
    }

    void CrearChispas(Transform padre, MetalLogro tipo, Color metal)
    {
        int cantidad = tipo == MetalLogro.Platino ? 34 : tipo == MetalLogro.Oro ? 18 : tipo == MetalLogro.Plata ? 10 : 6;
        float alcance = tipo == MetalLogro.Platino ? 300f : 190f;
        Vector2 centro = new Vector2(0.5f, 0.5f);

        for (int i = 0; i < cantidad; i++)
        {
            GameObject obj = MenuPrincipalController.CrearRect("Chispa", padre, centro, centro, Vector2.zero, Vector2.zero);
            Image img = CrearImagen(obj, spriteEstrella, i % 3 == 0 ? Color.white : metal, false);
            img.enabled = false;

            float angulo = (i + Random.value) / cantidad * Mathf.PI * 2f;
            chispas.Add(new Chispa
            {
                rt = obj.GetComponent<RectTransform>(),
                img = img,
                velocidad = new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo)) * (alcance * Random.Range(0.55f, 1f)),
                vida = Random.Range(0.6f, tipo == MetalLogro.Platino ? 1.9f : 1.1f),
                giro = Random.Range(-160f, 160f),
                tamano = Random.Range(16f, 34f)
            });
        }
    }

    Text CrearTexto(string nombreObj, string contenido, int tamano, FontStyle estilo, Color color, float x, float y, float alto)
    {
        GameObject obj = MenuPrincipalController.CrearRect(nombreObj, panel, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(1000f, alto));
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        return PanelLogros.EscribirTexto(obj, fuenteUI, contenido, tamano, estilo, TextAnchor.MiddleLeft, color);
    }

    static Image CrearImagen(GameObject obj, Sprite sprite, Color color, bool escalar9)
    {
        Image img = obj.AddComponent<Image>();
        img.sprite = sprite;
        img.type = escalar9 ? Image.Type.Sliced : Image.Type.Simple;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static Sprite CrearSpriteEstrella()
    {
        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = Mathf.Abs((x + 0.5f) / size * 2f - 1f);
                float v = Mathf.Abs((y + 0.5f) / size * 2f - 1f);
                float d = Mathf.Sqrt(u) + Mathf.Sqrt(v); // Astroide: estrella de cuatro puntas
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((0.98f - d) / 0.08f)));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}
