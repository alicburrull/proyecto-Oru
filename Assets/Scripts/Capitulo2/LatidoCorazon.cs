using UnityEngine;

/// <summary>
/// El latido que manda en el nido: la cáscara de Oru se enciende con cada golpe, enseña las plataformas
/// (PlataformaLatido) y ciega a las polillas. Las polillas pueden apagarla un rato.
/// </summary>
[DefaultExecutionOrder(-40)]
public class LatidoCorazon : MonoBehaviour
{
    public static LatidoCorazon Actual { get; private set; }

    public float segundosPorLatido = 2.4f;
    [Header("Luz de la cáscara")]
    public Color colorLuz = new Color(1f, 0.78f, 0.42f);
    public float intensidadReposo = 9f;
    public float intensidadLatido = 60f;
    public float alcanceReposo = 7f;
    public float alcanceLatido = 17f;

    /// <summary>0-1: sube de golpe con cada latido y se apaga poco a poco.</summary>
    public float Fuerza { get; private set; }
    public int Numero { get; private set; } = -1;
    /// <summary>Segundos desde que empezó el nivel, con el primer latido en el 0.</summary>
    public float Reloj => Time.timeSinceLevelLoad - 1.2f;
    public bool Apagada => Time.time < apagadaHasta;

    public event System.Action AlLatir;

    private Transform oru;
    private Light luz;
    private float apagadaHasta = -1f, nivelLuz = 1f;
    private static readonly int Global = Shader.PropertyToID("_OruLatido");

    void Awake()
    {
        Actual = this;
    }

    void OnDestroy()
    {
        if (Actual == this) Actual = null;
        Shader.SetGlobalFloat(Global, 0f);
    }

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p == null) return;
        oru = p.transform;

        luz = new GameObject("LuzCascara").AddComponent<Light>();
        luz.transform.SetParent(transform, false);
        luz.type = LightType.Point;
        luz.color = colorLuz;
        luz.shadows = LightShadows.None;
    }

    public void Apagar(float segundos)
    {
        if (!Apagada) SonidosCapitulo.Tocar("apagar", 0.7f);
        apagadaHasta = Time.time + segundos;
    }

    void Update()
    {
        float t = Reloj;
        if (t >= 0f)
        {
            int n = Mathf.FloorToInt(t / segundosPorLatido);
            if (n != Numero)
            {
                Numero = n;
                SonidosCapitulo.Tocar("latido", Apagada ? 0.35f : 0.75f, Apagada ? 0.85f : 1f);
                AlLatir?.Invoke();
            }
            float f = t - n * segundosPorLatido;
            // Doble golpe, como un corazón
            float a = Golpe(f), b = Golpe(f - 0.27f) * 0.7f;
            Fuerza = Mathf.Max(a, b);
        }
        Shader.SetGlobalFloat(Global, Fuerza * (Apagada ? 0.25f : 1f));

        nivelLuz = Mathf.MoveTowards(nivelLuz, Apagada ? 0.22f : 1f, Time.deltaTime * (Apagada ? 4f : 1.2f));
        if (luz == null) return;
        luz.transform.position = oru.position + new Vector3(0f, 1.8f, -2.4f);
        luz.intensity = Mathf.Lerp(intensidadReposo, intensidadLatido, Fuerza) * nivelLuz;
        luz.range = Mathf.Lerp(alcanceReposo, alcanceLatido, Mathf.Sqrt(Fuerza)) * Mathf.Lerp(0.7f, 1f, nivelLuz);
    }

    static float Golpe(float t)
    {
        if (t < 0f) return 0f;
        return t < 0.06f ? t / 0.06f : Mathf.Exp(-(t - 0.06f) / 0.42f);
    }
}
