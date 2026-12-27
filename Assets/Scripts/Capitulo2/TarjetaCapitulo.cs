using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Título de capítulo sobre negro ("CAPÍTULO 2 / ESCAPE") que da paso al nivel siguiente.
/// Se llama con TarjetaCapitulo.Mostrar(2, "ESCAPE", "Cap2_Garganta") y se ocupa de cargar la escena.
/// Cualquier tecla lo acelera.
/// </summary>
public class TarjetaCapitulo : MonoBehaviour
{
    public static bool EnCurso { get; private set; }

    private Image negro;
    private Text rotulo, titulo;
    private Image linea;
    private AudioSource latido;
    private bool prisa;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        EnCurso = false;
    }

    public static void Mostrar(int capitulo, string nombre, string escena)
    {
        // Si no se viene del menú, es que se acaba de terminar el capítulo anterior
        bool delMenu = SceneManager.GetActiveScene().name == "MenuPrincipal";
        if (!EscenaHistoria.EnCurso && !delMenu) { Logros.CapituloTerminado(capitulo - 1); RegistroPruebas.NivelAcabado(); }
        // La escena que abre el capítulo se cuenta al llegar jugando; al elegir capítulo en el menú, solo la del principio
        if ((!delMenu || capitulo == 1) && EscenaHistoria.Contar(capitulo, nombre, escena)) return;
        MostrarSinHistoria(capitulo, nombre, escena);
    }

    /// <summary>Solo el título, sin la escena muda que lo precede.</summary>
    public static void MostrarSinHistoria(int capitulo, string nombre, string escena)
    {
        Crear(Textos.Con("CAPÍTULO {0}", capitulo), Textos.De(nombre), escena);
    }

    /// <summary>Cierre provisional mientras no existe el capítulo siguiente.</summary>
    public static void Continuara(int capituloTerminado = 2)
    {
        Crear(Textos.Con("FIN DEL CAPÍTULO {0}", capituloTerminado), Textos.De("CONTINUARÁ"), "MenuPrincipal");
    }

    /// <summary>Final del juego: se despide y vuelve al menú.</summary>
    public static void Fin()
    {
        Crear(Textos.De("ORU, EL ÚLTIMO HUEVO"), Textos.De("FIN"), "MenuPrincipal");
    }

    private static void Crear(string arriba, string abajo, string escena)
    {
        if (EnCurso) return;
        EnCurso = true;
        GameObject obj = new GameObject("TarjetaCapitulo");
        DontDestroyOnLoad(obj);
        TarjetaCapitulo t = obj.AddComponent<TarjetaCapitulo>();
        t.Construir(Espaciar(arriba, 1), Espaciar(abajo, 2));
        t.StartCoroutine(t.Secuencia(escena));
    }

    private static string Espaciar(string texto, int hueco)
    {
        return string.Join(new string('\u200A', hueco * 2), texto.ToCharArray());
    }

    void Construir(string arriba, string abajo)
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 400;
        CanvasScaler escala = gameObject.AddComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.matchWidthOrHeight = 0.5f;

        Vector2 centro = new Vector2(0.5f, 0.5f);
        negro = MenuPrincipalController.CrearRect("Negro", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).AddComponent<Image>();
        negro.color = Color.clear;

        rotulo = CrearTexto("Capitulo", arriba, 30, new Vector2(0f, 74f), MenuPrincipalController.ColorAmbar);
        titulo = CrearTexto("Nombre", abajo, 92, new Vector2(0f, -22f), MenuPrincipalController.ColorMarfil);

        linea = MenuPrincipalController.CrearRect("Linea", transform, centro, centro, new Vector2(0f, -104f), new Vector2(0f, 3f)).AddComponent<Image>();
        linea.color = MenuPrincipalController.ColorAmbar;

        latido = gameObject.AddComponent<AudioSource>();
        latido.playOnAwake = false;
        latido.ignoreListenerPause = true;
        latido.clip = Resources.Load<AudioClip>("Cap2/latido_titulo");
    }

    Text CrearTexto(string nombre, string texto, int cuerpo, Vector2 sitio, Color color)
    {
        Vector2 centro = new Vector2(0.5f, 0.5f);
        Text t = MenuPrincipalController.CrearRect(nombre, transform, centro, centro, sitio, new Vector2(1700f, 140f)).AddComponent<Text>();
        t.text = texto;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = cuerpo;
        t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.raycastTarget = false;
        color.a = 0f;
        t.color = color;
        return t;
    }

    IEnumerator Secuencia(string escena)
    {
        for (float t = 0f; t < 0.5f; t += Paso())
        {
            negro.color = new Color(0f, 0f, 0f, t / 0.5f);
            yield return null;
        }
        negro.color = Color.black;
        yield return Esperar(0.35f);

        Sonidos.Aplicar(latido);
        if (latido.clip != null) latido.Play();
        yield return Animar(0.9f, k =>
        {
            Opacidad(rotulo, k);
            linea.rectTransform.sizeDelta = new Vector2(Mathf.SmoothStep(0f, 340f, k), 3f);
        });
        yield return Animar(1f, k =>
        {
            Opacidad(titulo, k);
            titulo.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.05f, 1f, Mathf.SmoothStep(0f, 1f, k));
        });
        yield return Esperar(1.5f);
        yield return Animar(0.7f, k =>
        {
            Opacidad(rotulo, 1f - k);
            Opacidad(titulo, 1f - k);
            Opacidad(linea, 1f - k);
        });

        AsyncOperation carga = SceneManager.LoadSceneAsync(escena);
        while (carga != null && !carga.isDone) yield return null;
        yield return null; // El iris del nivel nuevo ya está cerrado y abre desde el negro

        EnCurso = false;
        Destroy(gameObject);
    }

    float Paso()
    {
        if (!prisa && Time.unscaledTime > 0f && Entrada.Cualquiera()) prisa = true;
        // El límite evita que el tirón de cargar una escena se coma la animación
        return Mathf.Min(Time.unscaledDeltaTime, 0.05f) * (prisa ? 5f : 1f);
    }

    IEnumerator Esperar(float segundos)
    {
        for (float t = 0f; t < segundos; t += Paso()) yield return null;
    }

    IEnumerator Animar(float segundos, System.Action<float> pinta)
    {
        for (float t = 0f; t < segundos; t += Paso())
        {
            pinta(t / segundos);
            yield return null;
        }
        pinta(1f);
    }

    static void Opacidad(Graphic g, float a)
    {
        Color c = g.color;
        c.a = Mathf.Clamp01(a);
        g.color = c;
    }
}
