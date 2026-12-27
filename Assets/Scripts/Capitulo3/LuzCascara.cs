using UnityEngine;

/// <summary>
/// Habilidad del capítulo 3: Oru enciende la cáscara cuando quiere.
/// Mantener la tecla la enciende; gasta luz, que vuelve sola al apagarla.
/// Otra tecla suelta un destello: un golpe de luz grande que despierta los capullos y ciega a las sombras.
/// La añade NivelCapitulo en los niveles donde está permitida.
/// </summary>
[DefaultExecutionOrder(-45)]
public class LuzCascara : MonoBehaviour
{
    public static LuzCascara Actual { get; private set; }

    public float radio = 6.2f;
    [Tooltip("Segundos que aguanta encendida con la luz llena")]
    public float segundosEncendida = 5.5f;
    public float segundosRecarga = 2.6f;
    public Color color = new Color(1f, 0.80f, 0.46f);

    [Header("Destello")]
    public bool puedeDestello = false;
    public float radioDestello = 9.5f;
    [Range(0f, 1f)] public float gastoDestello = 0.4f;
    public float esperaDestello = 0.9f;

    public bool Encendida { get; private set; }
    /// <summary>0-1, con el encendido suavizado.</summary>
    public float Fuerza { get; private set; }
    /// <summary>0-1, lo que queda de luz.</summary>
    public float Energia { get; private set; } = 1f;
    public Vector3 Centro => transform.position + Vector3.up * 1.3f;

    /// <summary>Alguien la ha apagado a la fuerza (El Penúltimo, las avispas).</summary>
    public bool Ahogada => Time.time < ahogadaHasta;

    /// <summary>Centro y radio del destello.</summary>
    public event System.Action<Vector3, float> AlDestellar;

    private FocoLuz foco;
    private Light luz;
    private ColisionJugador vida;
    private OndaLuz onda;
    private float golpe, siguienteDestello, ahogadaHasta, apagadaEn = -10f;
    private bool agotada;
    private static readonly int Faro = Shader.PropertyToID("_OruFaro");

    void Awake()
    {
        Actual = this;
        vida = GetComponent<ColisionJugador>();

        GameObject g = new GameObject("LuzCascara");
        g.transform.SetParent(transform, false);
        g.transform.localPosition = Vector3.up * 1.3f;
        foco = g.AddComponent<FocoLuz>();
        foco.radio = radio;
        foco.fuerza = 0f;

        luz = new GameObject("Luz").AddComponent<Light>();
        luz.transform.SetParent(g.transform, false);
        luz.transform.localPosition = new Vector3(0f, 0.7f, -1.7f);
        luz.type = LightType.Point;
        luz.color = color;
        luz.shadows = LightShadows.None;
        luz.intensity = 0f;

        onda = OndaLuz.Crear();
    }

    void OnDestroy()
    {
        if (Actual == this) Actual = null;
        if (onda != null) Destroy(onda.gameObject);
        Shader.SetGlobalVector(Faro, Vector4.zero);
    }

    /// <summary>La deja sin luz un rato.</summary>
    public void Ahogar(float segundos)
    {
        ahogadaHasta = Time.time + segundos;
        SonidosCapitulo.Tocar("apagar", 0.7f);
    }

    public void Llenar()
    {
        Energia = 1f;
        agotada = false;
    }

    void Update()
    {
        bool puede = !MenuPausa.BloqueaEntradaJugador && vida.VidaActual > 0 && !Ahogada;
        bool quiere = puede && Entrada.Mantenida(Accion.Cascara);

        if (agotada && Energia > 0.3f) agotada = false;
        bool antes = Encendida;
        Encendida = quiere && !agotada && Energia > 0f;
        if (Encendida && !antes) SonidosCapitulo.Tocar("latido", 0.5f, 1.35f);
        if (!Encendida && antes) apagadaEn = Time.time;

        if (Encendida)
        {
            Energia = Mathf.Max(0f, Energia - Time.deltaTime / segundosEncendida);
            if (Energia <= 0f)
            {
                agotada = true;
                Encendida = false;
                apagadaEn = Time.time;
                SonidosCapitulo.Tocar("apagar", 0.6f, 1.2f);
            }
        }
        else if (Time.time - apagadaEn > 0.35f && !Ahogada)
        {
            Energia = Mathf.Min(1f, Energia + Time.deltaTime / segundosRecarga);
        }

        if (puede && puedeDestello && Entrada.Pulsada(Accion.Destello) && Time.time > siguienteDestello && Energia >= gastoDestello * 0.6f) Destellar();

        Fuerza = Mathf.MoveTowards(Fuerza, Encendida ? 1f : 0f, Time.deltaTime * (Encendida ? 6f : 4.5f));
        golpe = Mathf.MoveTowards(golpe, 0f, Time.deltaTime * 2.2f);

        // Cuando queda poca luz, parpadea
        float tiembla = Encendida && Energia < 0.25f ? 0.72f + 0.28f * Mathf.Sin(Time.time * 26f) : 1f;
        float f = Mathf.SmoothStep(0f, 1f, Fuerza) * tiembla;
        foco.fuerza = Encendida ? Mathf.Max(Fuerza, 0.4f) : 0f;
        foco.radio = radio;
        luz.intensity = 5f + 40f * f + 150f * golpe * golpe;
        luz.range = 6f + 9f * f + 12f * golpe;
        luz.enabled = !Ahogada || golpe > 0f;

        Vector3 c = Centro;
        Shader.SetGlobalVector(Faro, new Vector4(c.x, c.y, c.z, Mathf.Max(radio * 1.15f * f, radioDestello * 1.3f * golpe)));
    }

    void Destellar()
    {
        Logros.Desbloquear("destello");
        siguienteDestello = Time.time + esperaDestello;
        Energia = Mathf.Max(0f, Energia - gastoDestello);
        apagadaEn = Time.time;
        golpe = 1f;
        onda.Lanzar(Centro, radioDestello, color);
        Efectos.Sacudir(0.12f);
        SonidosCapitulo.Tocar("latido", 1f, 1.6f);
        AlDestellar?.Invoke(Centro, radioDestello);
    }
}
