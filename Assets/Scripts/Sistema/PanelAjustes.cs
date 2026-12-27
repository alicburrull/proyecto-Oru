using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Pantallas AJUSTES y CONTROLES. Las comparten el menú principal y el de pausa: cada uno pasa su estilo y qué hacer al volver.
/// Todo se maneja igual con ratón, teclado o mando: arriba y abajo cambian de fila, izquierda y derecha cambian el valor.
/// </summary>
public class PanelAjustes : MonoBehaviour
{
    public struct Estilo
    {
        public Font fuente;
        public Sprite boton, panel, barra, tirador;
        public System.Action sonidoPasar, sonidoPulsar, sonidoVolver;
    }

    /// <summary>Se está esperando una tecla nueva: los menús no tienen que hacer caso a lo que se pulse.</summary>
    public static bool Capturando { get; private set; }

    private Estilo e;
    private System.Action alVolver;
    private GameObject paginaAjustes, paginaControles;
    private Selectable primeroAjustes, primeroControles, botonControles;
    private Text[,] celdas;
    private int finCaptura = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        Capturando = false;
    }

    public static PanelAjustes Crear(Transform padre, Estilo estilo, System.Action alVolver)
    {
        GameObject g = MenuPrincipalController.CrearRect("Ajustes", padre, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        PanelAjustes p = g.AddComponent<PanelAjustes>();
        p.e = estilo;
        p.alVolver = alVolver;
        p.ConstruirAjustes();
        p.ConstruirControles();
        p.Pagina(false);
        return p;
    }

    void OnEnable()
    {
        if (paginaAjustes != null) Pagina(false);
        Entrada.AlCambiar += PintarControles;
        Textos.AlCambiarIdioma += PintarControles;
        if (celdas != null) PintarControles();
    }

    void OnDisable()
    {
        Entrada.AlCambiar -= PintarControles;
        Textos.AlCambiarIdioma -= PintarControles;
        Capturando = false;
        if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = true;
    }

    public GameObject PrimerControl => paginaControles.activeSelf ? primeroControles.gameObject : primeroAjustes.gameObject;

    /// <summary>Atrás: de CONTROLES a AJUSTES y de AJUSTES al menú de donde se vino.</summary>
    public void Volver()
    {
        if (Capturando || Time.frameCount == finCaptura) return;
        e.sonidoVolver?.Invoke();
        if (paginaControles.activeSelf) Pagina(false, botonControles);
        else alVolver?.Invoke();
    }

    void Pagina(bool controles, Selectable elegir = null)
    {
        paginaAjustes.SetActive(!controles);
        paginaControles.SetActive(controles);
        if (EventSystem.current == null) return;
        bool sinRaton = Entrada.AceptaSinRaton || Entrada.Volver;
        EventSystem.current.SetSelectedGameObject(sinRaton && (controles || elegir != null) ? (elegir != null ? elegir : primeroControles).gameObject : null);
    }

    // =========================================================================
    // AJUSTES
    // =========================================================================

    void ConstruirAjustes()
    {
        paginaAjustes = Tarjeta("AJUSTES", 900f, 852f);
        Transform t = paginaAjustes.transform;
        GestorAjustes g = GestorAjustes.AsegurarInstancia();
        float y = -138f;

        primeroAjustes = Opcion(t, "IDIOMA", ref y, new[] { "Español", "English" }, () => Textos.Ingles ? 1 : 0, v => Textos.Ingles = v == 1, true);
        Deslizador(t, "VOLUMEN GENERAL", ref y, g.Volumen, g.EstablecerVolumen);
        Deslizador(t, "MÚSICA", ref y, GestorAjustes.Musica, g.EstablecerMusica);
        Deslizador(t, "EFECTOS", ref y, GestorAjustes.Efectos, g.EstablecerEfectos);
        Deslizador(t, "BRILLO", ref y, g.Brillo, g.EstablecerBrillo);
        Opcion(t, "PANTALLA COMPLETA", ref y, new[] { "No", "Sí" }, () => Screen.fullScreen ? 1 : 0, v => g.EstablecerPantallaCompleta(v == 1));
        Opcion(t, "CALIDAD GRÁFICA", ref y, new[] { "Baja", "Media", "Alta" }, () => g.Calidad, g.EstablecerCalidad);
        Opcion(t, "VIBRACIÓN DEL MANDO", ref y, new[] { "No", "Sí" }, () => g.Vibracion ? 1 : 0, v => g.EstablecerVibracion(v == 1));

        botonControles = Boton(t, "CONTROLES", new Vector2(-150f, 34f), 280f, () => Pagina(true), e.sonidoPulsar);
        Selectable volver = Boton(t, "VOLVER", new Vector2(150f, 34f), 280f, Volver, null);
        Encadenar(botonControles, volver);
    }

    const float ALTO_FILA = 68f;
    private readonly System.Collections.Generic.List<Selectable> filas = new System.Collections.Generic.List<Selectable>();

    /// <summary>Arriba y abajo van de fila en fila, sin saltarse ninguna, y acaban en los dos botones.</summary>
    void Encadenar(Selectable izquierdo, Selectable derecho)
    {
        for (int i = 0; i < filas.Count; i++)
        {
            filas[i].navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = i > 0 ? filas[i - 1] : izquierdo, selectOnDown = i < filas.Count - 1 ? filas[i + 1] : izquierdo };
        }
        Selectable ultima = filas[filas.Count - 1];
        izquierdo.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = ultima, selectOnDown = filas[0], selectOnRight = derecho };
        derecho.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = ultima, selectOnDown = filas[0], selectOnLeft = izquierdo };
    }

    GameObject Fila(Transform padre, string etiqueta, ref float y)
    {
        Vector2 arriba = new Vector2(0.5f, 1f);
        GameObject f = MenuPrincipalController.CrearRect("Fila " + etiqueta, padre, arriba, arriba, new Vector2(0f, y - ALTO_FILA * 0.5f), new Vector2(804f, ALTO_FILA - 8f));
        y -= ALTO_FILA;
        Image fondo = f.AddComponent<Image>();
        fondo.sprite = e.boton;
        fondo.type = Image.Type.Sliced;
        fondo.color = Color.clear;

        GameObject et = MenuPrincipalController.CrearRect("Etiqueta", f.transform, Vector2.zero, new Vector2(0.46f, 1f), Vector2.zero, Vector2.zero);
        et.GetComponent<RectTransform>().offsetMin = new Vector2(20f, 0f);
        Rotulo(et, etiqueta, 22, TextAnchor.MiddleLeft, MenuPrincipalController.ColorMarfil);
        return f;
    }

    FilaAjuste Opcion(Transform padre, string etiqueta, ref float y, string[] valores, System.Func<int> leer, System.Action<int> poner, bool sinTraducir = false)
    {
        GameObject f = Fila(padre, etiqueta, ref y);
        FilaAjuste fila = f.AddComponent<FilaAjuste>();
        fila.Iniciar(f.GetComponent<Image>(), e.sonidoPasar);
        filas.Add(fila);

        GameObject v = MenuPrincipalController.CrearRect("Valor", f.transform, new Vector2(0.46f, 0f), Vector2.one, new Vector2(-10f, 0f), new Vector2(-120f, 0f));
        Text valor = Rotulo(v, "", 23, TextAnchor.MiddleCenter, MenuPrincipalController.ColorAmbar);

        System.Action pinta = () =>
        {
            string que = valores[Mathf.Clamp(leer(), 0, valores.Length - 1)];
            if (sinTraducir) valor.text = que; else Textos.Poner(valor, que);
        };
        fila.cambiar = d =>
        {
            int nuevo = (leer() + d + valores.Length) % valores.Length;
            e.sonidoPulsar?.Invoke();
            poner(nuevo);
            pinta();
            // La pantalla completa tarda un fotograma en cambiar de verdad
            StartCoroutine(Luego(pinta));
        };
        Flecha(f.transform, "‹", 0.46f, 26f, () => fila.cambiar(-1));
        Flecha(f.transform, "›", 1f, -46f, () => fila.cambiar(1));
        pinta();
        return fila;
    }

    IEnumerator Luego(System.Action que)
    {
        yield return null;
        yield return null;
        que();
    }

    void Flecha(Transform fila, string signo, float ancla, float x, UnityEngine.Events.UnityAction accion)
    {
        Vector2 a = new Vector2(ancla, 0.5f);
        GameObject g = MenuPrincipalController.CrearRect("Flecha", fila, a, a, new Vector2(x, 0f), new Vector2(52f, 52f));
        Image zona = g.AddComponent<Image>();
        zona.color = Color.clear;
        Button b = g.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        b.onClick.AddListener(accion);
        GameObject t = MenuPrincipalController.CrearRect("Signo", g.transform, Vector2.zero, Vector2.one, new Vector2(0f, 3f), Vector2.zero);
        Rotulo(t, signo, 40, TextAnchor.MiddleCenter, MenuPrincipalController.ColorMarfil, true);
    }

    void Deslizador(Transform padre, string etiqueta, ref float y, float valor, System.Action<float> alCambiar)
    {
        GameObject f = Fila(padre, etiqueta, ref y);

        GameObject pct = MenuPrincipalController.CrearRect("Porcentaje", f.transform, new Vector2(1f, 0f), Vector2.one, new Vector2(-46f, 0f), new Vector2(84f, 0f));
        Text porcentaje = Rotulo(pct, "", 21, TextAnchor.MiddleRight, MenuPrincipalController.ColorAmbar, true);
        porcentaje.text = Porcentaje(valor);

        GameObject s = MenuPrincipalController.CrearRect("Deslizador", f.transform, new Vector2(0.46f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, Vector2.zero);
        RectTransform rt = s.GetComponent<RectTransform>();
        rt.offsetMin = new Vector2(8f, -16f);
        rt.offsetMax = new Vector2(-104f, 16f);
        Slider slider = s.AddComponent<Slider>();
        filas.Add(slider);

        Vector2 izq = new Vector2(0f, 0.5f), der = new Vector2(1f, 0.5f);
        Trazo(MenuPrincipalController.CrearRect("Fondo", s.transform, izq, der, Vector2.zero, new Vector2(0f, 12f)), new Color(0.16f, 0.21f, 0.22f, 1f));
        GameObject area = MenuPrincipalController.CrearRect("AreaRelleno", s.transform, izq, der, Vector2.zero, new Vector2(0f, 12f));
        GameObject relleno = MenuPrincipalController.CrearRect("Relleno", area.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Trazo(relleno, MenuPrincipalController.ColorAmbar);
        GameObject areaTirador = MenuPrincipalController.CrearRect("AreaTirador", s.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-24f, 0f));
        GameObject tirador = MenuPrincipalController.CrearRect("Tirador", areaTirador.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(28f, -4f));
        Image imgTirador = tirador.AddComponent<Image>();
        imgTirador.sprite = e.tirador;
        imgTirador.color = MenuPrincipalController.ColorMarfil;

        slider.fillRect = relleno.GetComponent<RectTransform>();
        slider.handleRect = tirador.GetComponent<RectTransform>();
        slider.targetGraphic = imgTirador;
        slider.SetValueWithoutNotify(valor);
        slider.onValueChanged.AddListener(v =>
        {
            alCambiar(v);
            porcentaje.text = Porcentaje(v);
        });
        s.AddComponent<ResalteFila>().Iniciar(f.GetComponent<Image>(), e.sonidoPasar);
    }

    static string Porcentaje(float v) => Mathf.RoundToInt(v * 100f) + "%";

    void Trazo(GameObject g, Color color)
    {
        Image i = g.AddComponent<Image>();
        i.sprite = e.barra;
        i.type = Image.Type.Sliced;
        i.color = color;
    }

    // =========================================================================
    // CONTROLES
    // =========================================================================

    private static readonly string[] nombres =
    {
        "Izquierda", "Derecha", "Arriba", "Abajo", "Saltar y dar brazadas", "Atacar", "Ataque cargado", "Encender la cáscara", "Destello", "Pausa"
    };

    void ConstruirControles()
    {
        paginaControles = Tarjeta("CONTROLES", 1180f, 936f);
        Transform t = paginaControles.transform;
        float[] x = { -310f, 0f, 200f, 420f }, ancho = { 460f, 190f, 190f, 230f };
        string[] cabeceras = { "", "TECLA", "OTRA TECLA", "MANDO" };
        Vector2 arriba = new Vector2(0.5f, 1f);
        for (int c = 1; c < 4; c++) Rotulo(MenuPrincipalController.CrearRect("Cabecera", t, arriba, arriba, new Vector2(x[c], -132f), new Vector2(ancho[c], 30f)), cabeceras[c], 17, TextAnchor.MiddleCenter, MenuPrincipalController.ColorMarfilSuave);

        celdas = new Text[nombres.Length, Entrada.HUECOS];
        for (int a = 0; a < nombres.Length; a++)
        {
            float y = -176f - a * 61f;
            Rotulo(MenuPrincipalController.CrearRect("Accion", t, arriba, arriba, new Vector2(x[0], y), new Vector2(ancho[0], 50f)), nombres[a], 23, TextAnchor.MiddleLeft, MenuPrincipalController.ColorMarfil);
            for (int h = 0; h < Entrada.HUECOS; h++)
            {
                Accion accion = (Accion)a;
                int hueco = h;
                if (h == 2 && a <= (int)Accion.Abajo)
                {
                    // Las direcciones del mando no se cambian
                    if (a == 0) Rotulo(MenuPrincipalController.CrearRect("Palanca", t, arriba, arriba, new Vector2(x[3], y - 91f), new Vector2(ancho[3], 90f)), "Palanca izquierda\no cruceta", 20, TextAnchor.MiddleCenter, MenuPrincipalController.ColorMarfilSuave);
                    continue;
                }
                GameObject b = CrearBoton(t, "Celda", "", ancho[h + 1], 52f, () => StartCoroutine(Capturar(accion, hueco)), e.sonidoPulsar);
                RectTransform rt = b.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = arriba;
                rt.anchoredPosition = new Vector2(x[h + 1], y);
                celdas[a, h] = b.GetComponentInChildren<Text>();
                if (a == 0 && h == 0) primeroControles = b.GetComponent<Selectable>();
            }
        }

        Rotulo(MenuPrincipalController.CrearRect("Ayuda", t, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 122f), new Vector2(1100f, 30f)), "Elige una casilla y pulsa el control nuevo. Escape cancela y Suprimir la deja vacía.", 18, TextAnchor.MiddleCenter, MenuPrincipalController.ColorMarfilSuave);
        Boton(t, "RESTABLECER", new Vector2(-150f, 34f), 280f, Entrada.DeFabrica, e.sonidoPulsar);
        Boton(t, "VOLVER", new Vector2(150f, 34f), 280f, Volver, null);
        PintarControles();
    }

    void PintarControles()
    {
        if (celdas == null || Capturando) return;
        for (int a = 0; a < nombres.Length; a++)
        {
            for (int h = 0; h < Entrada.HUECOS; h++) if (celdas[a, h] != null) celdas[a, h].text = Entrada.NombreDe(Entrada.Control((Accion)a, h));
        }
    }

    IEnumerator Capturar(Accion a, int hueco)
    {
        if (Capturando || Time.frameCount == finCaptura) yield break;
        Capturando = true;
        EventSystem.current.sendNavigationEvents = false;
        celdas[(int)a, hueco].text = Textos.De("Pulsa…");
        yield return null; // El Intro o el clic con el que se ha abierto no cuenta
        yield return null;

        string nuevo = null;
        while (nuevo == null)
        {
            string tecla = Entrada.Escuchar(false);
            if (tecla == "k:Escape" && a != Accion.Pausa) break;
            if (tecla == "k:Delete") nuevo = "";
            else if (hueco == 2) nuevo = Entrada.Escuchar(true);
            else nuevo = tecla;
            yield return null;
        }

        Capturando = false;
        finCaptura = Time.frameCount;
        if (nuevo != null) Entrada.Asignar(a, hueco, nuevo);
        PintarControles();
        yield return null; // Que la tecla nueva no pulse además el botón
        if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = true;
    }

    // =========================================================================
    // PIEZAS
    // =========================================================================

    GameObject Tarjeta(string titulo, float ancho, float alto)
    {
        Vector2 centro = new Vector2(0.5f, 0.5f), arriba = new Vector2(0.5f, 1f);
        GameObject g = MenuPrincipalController.CrearRect("Tarjeta " + titulo, transform, centro, centro, Vector2.zero, new Vector2(ancho, alto));
        Image marco = g.AddComponent<Image>();
        marco.sprite = e.panel;
        marco.type = Image.Type.Sliced;
        marco.color = MenuPrincipalController.ColorPanelFondo;

        Rotulo(MenuPrincipalController.CrearRect("Titulo", g.transform, arriba, arriba, new Vector2(0f, -52f), new Vector2(ancho - 80f, 64f)), titulo, 38, TextAnchor.MiddleCenter, MenuPrincipalController.ColorAmbar);
        Image linea = MenuPrincipalController.CrearRect("Linea", g.transform, arriba, arriba, new Vector2(0f, -96f), new Vector2(ancho * 0.55f, 3f)).AddComponent<Image>();
        Color ambar = MenuPrincipalController.ColorAmbar;
        linea.color = new Color(ambar.r, ambar.g, ambar.b, 0.72f);
        linea.raycastTarget = false;
        return g;
    }

    Selectable Boton(Transform tarjeta, string etiqueta, Vector2 sitio, float ancho, UnityEngine.Events.UnityAction accion, System.Action sonido)
    {
        GameObject b = CrearBoton(tarjeta, "Boton " + etiqueta, etiqueta, ancho, 64f, accion, sonido);
        RectTransform rt = b.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = sitio;
        return b.GetComponent<Selectable>();
    }

    GameObject CrearBoton(Transform padre, string nombre, string etiqueta, float ancho, float alto, UnityEngine.Events.UnityAction accion, System.Action sonido)
    {
        Vector2 centro = new Vector2(0.5f, 0.5f), izquierda = new Vector2(0f, 0.5f);
        GameObject g = MenuPrincipalController.CrearRect(nombre, padre, centro, centro, Vector2.zero, new Vector2(ancho, alto));
        Image fondo = g.AddComponent<Image>();
        fondo.sprite = e.boton;
        fondo.type = Image.Type.Sliced;
        Button b = g.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(accion);
        Image acento = MenuPrincipalController.CrearRect("Acento", g.transform, izquierda, izquierda, new Vector2(12f, 0f), new Vector2(5f, alto - 24f)).AddComponent<Image>();
        acento.raycastTarget = false;
        Text t = Rotulo(MenuPrincipalController.CrearRect("Etiqueta", g.transform, Vector2.zero, Vector2.one, new Vector2(4f, 0f), Vector2.zero), etiqueta, etiqueta == "" ? 21 : 24, TextAnchor.MiddleCenter, MenuPrincipalController.ColorMarfil, etiqueta == "");
        g.AddComponent<BotonMenuEfectos>().Configurar(fondo, acento, t, e.sonidoPasar, sonido);
        return g;
    }

    Text Rotulo(GameObject g, string texto, int cuerpo, TextAnchor sitio, Color color, bool talCual = false)
    {
        Text t = PanelLogros.EscribirTexto(g, e.fuente, texto, cuerpo, FontStyle.Bold, sitio, color);
        if (!talCual && texto != "") Textos.Poner(t, texto);
        return t;
    }
}

/// <summary>Ilumina la fila mientras está elegida.</summary>
public class ResalteFila : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
{
    private Image fondo;
    private System.Action sonido;

    public void Iniciar(Image fondoFila, System.Action sonidoPasar)
    {
        fondo = fondoFila;
        sonido = sonidoPasar;
    }

    public void OnSelect(BaseEventData d)
    {
        fondo.color = new Color(0.26f, 0.19f, 0.09f, 0.85f);
        sonido?.Invoke();
    }

    public void OnDeselect(BaseEventData d)
    {
        fondo.color = Color.clear;
    }

    public void OnPointerEnter(PointerEventData d) { }

    void OnDisable()
    {
        if (fondo != null) fondo.color = Color.clear;
    }
}

/// <summary>Fila con un valor a elegir: izquierda y derecha lo cambian; aceptar pasa al siguiente.</summary>
public class FilaAjuste : Selectable, ISubmitHandler
{
    public System.Action<int> cambiar;
    private Image fondo;
    private System.Action sonido;

    public void Iniciar(Image fondoFila, System.Action sonidoPasar)
    {
        fondo = fondoFila;
        sonido = sonidoPasar;
        transition = Transition.None;
    }

    public override void OnMove(AxisEventData d)
    {
        if (d.moveDir == MoveDirection.Left) cambiar(-1);
        else if (d.moveDir == MoveDirection.Right) cambiar(1);
        else base.OnMove(d);
    }

    public void OnSubmit(BaseEventData d)
    {
        cambiar(1);
    }

    public override void OnSelect(BaseEventData d)
    {
        base.OnSelect(d);
        fondo.color = new Color(0.26f, 0.19f, 0.09f, 0.85f);
        sonido?.Invoke();
    }

    public override void OnDeselect(BaseEventData d)
    {
        base.OnDeselect(d);
        fondo.color = Color.clear;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (fondo != null) fondo.color = Color.clear;
    }
}
