using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// Singleton persistente que gestiona los ajustes (volúmenes, brillo, pantalla completa, calidad y vibración)
/// en todas las escenas del juego sin necesidad de modificar los niveles. La pantalla la pinta PanelAjustes.
/// </summary>
public class GestorAjustes : MonoBehaviour
{
    public const string KEY_VOLUMEN = "Oru_Ajuste_Volumen";
    public const string KEY_BRILLO = "Oru_Ajuste_Brillo";
    private const string KEY_MUSICA = "Oru_Ajuste_Musica";
    private const string KEY_EFECTOS = "Oru_Ajuste_Efectos";
    private const string KEY_CALIDAD = "Oru_Ajuste_Calidad";
    private const string KEY_VIBRACION = "Oru_Ajuste_Vibracion";

    public static GestorAjustes Instancia { get; private set; }

    public float Volumen { get; private set; } = 1f;
    public float Brillo { get; private set; } = 0.5f;
    public bool Vibracion { get; private set; } = true;
    /// <summary>0 baja, 1 media, 2 alta (la del proyecto, sin tocar nada).</summary>
    public int Calidad { get; private set; } = 2;

    /// <summary>Multiplican al volumen de cada sonido. El general va aparte, en AudioListener.volume.</summary>
    public static float Musica { get; private set; } = 1f;
    public static float Efectos { get; private set; } = 1f;

    private RenderPipelineAsset tuberiaDelProyecto;
    private UniversalRenderPipelineAsset tuberiaAjustada;

    private Image overlayBrillo;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InicializarAlArrancar()
    {
        AsegurarInstancia();
    }

    public static GestorAjustes AsegurarInstancia()
    {
        if (Instancia != null) return Instancia;

        GestorAjustes existente = FindFirstObjectByType<GestorAjustes>();
        if (existente != null)
        {
            Instancia = existente;
            return Instancia;
        }

        GameObject go = new GameObject("GestorAjustes");
        Instancia = go.AddComponent<GestorAjustes>();
        return Instancia;
    }

    void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }

        Instancia = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        ConstruirOverlayBrillo();
        CargarPreferencias();
    }

    void OnDestroy()
    {
        if (Instancia == this)
        {
            DevolverCalidad();
            Instancia = null;
        }
    }

    void ConstruirOverlayBrillo()
    {
        GameObject canvasObj = new GameObject("CanvasBrilloGlobal");
        canvasObj.transform.SetParent(transform, false);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        GameObject panelObj = new GameObject("OverlayBrillo");
        panelObj.transform.SetParent(canvasObj.transform, false);

        RectTransform rt = panelObj.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        overlayBrillo = panelObj.AddComponent<Image>();
        overlayBrillo.color = new Color(0f, 0f, 0f, 0f);
        overlayBrillo.raycastTarget = false;
    }

    void CargarPreferencias()
    {
        Volumen = Mathf.Clamp01(PlayerPrefs.GetFloat(KEY_VOLUMEN, 1f));
        Brillo = Mathf.Clamp01(PlayerPrefs.GetFloat(KEY_BRILLO, 0.5f));
        AplicarVolumen();
        AplicarBrillo();
        Musica = Mathf.Clamp01(PlayerPrefs.GetFloat(KEY_MUSICA, 1f));
        Efectos = Mathf.Clamp01(PlayerPrefs.GetFloat(KEY_EFECTOS, 1f));
        Vibracion = PlayerPrefs.GetInt(KEY_VIBRACION, 1) == 1;
        Calidad = Mathf.Clamp(PlayerPrefs.GetInt(KEY_CALIDAD, 2), 0, 2);
        AplicarCalidad();
    }

    public void EstablecerVolumen(float nuevoVolumen)
    {
        Volumen = Mathf.Clamp01(nuevoVolumen);
        AplicarVolumen();
        PlayerPrefs.SetFloat(KEY_VOLUMEN, Volumen);
        PlayerPrefs.Save();
    }

    public void EstablecerMusica(float v)
    {
        Musica = Mathf.Clamp01(v);
        PlayerPrefs.SetFloat(KEY_MUSICA, Musica);
        PlayerPrefs.Save();
    }

    public void EstablecerEfectos(float v)
    {
        Efectos = Mathf.Clamp01(v);
        PlayerPrefs.SetFloat(KEY_EFECTOS, Efectos);
        PlayerPrefs.Save();
    }

    public void EstablecerVibracion(bool si)
    {
        Vibracion = si;
        PlayerPrefs.SetInt(KEY_VIBRACION, si ? 1 : 0);
        PlayerPrefs.Save();
        if (si) Entrada.Vibrar(0.6f, 0.2f);
    }

    /// <summary>Unity ya recuerda la pantalla completa entre partidas.</summary>
    public void EstablecerPantallaCompleta(bool si)
    {
        if (si) Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
        else Screen.SetResolution(Mathf.Min(1600, Display.main.systemWidth * 3 / 4), Mathf.Min(900, Display.main.systemHeight * 3 / 4), FullScreenMode.Windowed);
    }

    public void EstablecerCalidad(int nivel)
    {
        Calidad = Mathf.Clamp(nivel, 0, 2);
        PlayerPrefs.SetInt(KEY_CALIDAD, Calidad);
        PlayerPrefs.Save();
        AplicarCalidad();
    }

    void AplicarCalidad()
    {
        DevolverCalidad();
        if (Calidad == 2 || !(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset base_)) return;

        // Se ajusta una copia: el asset del proyecto no se toca
        tuberiaDelProyecto = QualitySettings.renderPipeline;
        tuberiaAjustada = Instantiate(base_);
        tuberiaAjustada.name = base_.name + " (ajustada)";
        bool baja = Calidad == 0;
        tuberiaAjustada.renderScale = baja ? 0.67f : 0.85f;
        tuberiaAjustada.msaaSampleCount = baja ? 1 : 2;
        tuberiaAjustada.shadowDistance = baja ? 24f : 36f;
        tuberiaAjustada.mainLightShadowmapResolution = baja ? 1024 : 2048;
        tuberiaAjustada.supportsHDR = !baja && base_.supportsHDR;
        QualitySettings.renderPipeline = tuberiaAjustada;
        QualitySettings.lodBias = baja ? 1f : 1.5f;
    }

    void DevolverCalidad()
    {
        if (tuberiaAjustada == null) return;
        QualitySettings.renderPipeline = tuberiaDelProyecto;
        QualitySettings.lodBias = 2f;
        Destroy(tuberiaAjustada);
        tuberiaAjustada = null;
    }

    public void EstablecerBrillo(float nuevoBrillo)
    {
        Brillo = Mathf.Clamp01(nuevoBrillo);
        AplicarBrillo();
        PlayerPrefs.SetFloat(KEY_BRILLO, Brillo);
        PlayerPrefs.Save();
    }

    void AplicarVolumen()
    {
        AudioListener.volume = Volumen;
    }

    void AplicarBrillo()
    {
        if (overlayBrillo == null) return;

        // 0.5 = brillo neutro; < 0.5 oscurece (máx 0.72 alpha negro); > 0.5 aclara suavemente (máx 0.28 alpha cálido)
        if (Brillo < 0.5f)
        {
            float factor = (0.5f - Brillo) / 0.5f;
            overlayBrillo.color = new Color(0f, 0f, 0f, factor * 0.72f);
        }
        else if (Brillo > 0.5f)
        {
            float factor = (Brillo - 0.5f) / 0.5f;
            overlayBrillo.color = new Color(1f, 0.98f, 0.94f, factor * 0.28f);
        }
        else
        {
            overlayBrillo.color = new Color(0f, 0f, 0f, 0f);
        }
    }
}
