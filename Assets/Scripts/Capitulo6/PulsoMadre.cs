using UnityEngine;

/// <summary>
/// El latido de la Gran Madre (capítulo 6). Todo lo que se mueve por dentro de ella pregunta aquí: Globulo, ValvulaLatido,
/// FlujoLatido, Alveolo... Puede ir solo, a su ritmo, o darlo Oru con la cáscara (cada vez que la enciende, un latido).
/// </summary>
[DefaultExecutionOrder(-41)]
public class PulsoMadre : MonoBehaviour
{
    public enum Modo { Solo, Cascara }

    public static PulsoMadre Actual { get; private set; }

    public Modo modo = Modo.Solo;
    public float segundosPorLatido = 2.1f;
    [Tooltip("Lo mínimo entre dos latidos dados con la cáscara")]
    public float espera = 0.55f;

    /// <summary>Cuántos latidos van.</summary>
    public int Numero { get; private set; }
    /// <summary>Segundos desde el último latido.</summary>
    public float Desde => Time.time - ultimo;
    /// <summary>0-1: sube de golpe con cada latido y se apaga.</summary>
    public float Fuerza { get; private set; }
    /// <summary>En los pulmones: true con el aire dentro.</summary>
    public bool Inspira => Numero % 2 == 1;

    public event System.Action AlLatir;

    private float ultimo = -10f, siguiente;
    private bool estaba;
    private static readonly int Global = Shader.PropertyToID("_OruLatido");

    void Awake()
    {
        Actual = this;
        siguiente = Time.time + 1.2f;
    }

    void OnDestroy()
    {
        if (Actual == this) Actual = null;
        Shader.SetGlobalFloat(Global, 0f);
    }

    void Update()
    {
        if (modo == Modo.Solo)
        {
            if (Time.time >= siguiente)
            {
                siguiente = Mathf.Max(siguiente + segundosPorLatido, Time.time + 0.2f);
                Latir();
            }
        }
        else
        {
            bool si = LuzCascara.Actual != null && LuzCascara.Actual.Encendida;
            if (si && !estaba && Desde > espera) Latir();
            estaba = si;
        }

        float a = Golpe(Desde), b = Golpe(Desde - 0.24f) * 0.7f;
        Fuerza = Mathf.Max(a, b);
        Shader.SetGlobalFloat(Global, Fuerza);
    }

    public void Latir()
    {
        if (modo == Modo.Cascara) Logros.LatidoDado();
        Numero++;
        ultimo = Time.time;
        SonidosCapitulo.Tocar("latido", 0.8f, modo == Modo.Cascara ? 1.1f : 0.8f);
        Efectos.Sacudir(0.10f);
        AlLatir?.Invoke();
    }

    static float Golpe(float t)
    {
        if (t < 0f) return 0f;
        return t < 0.06f ? t / 0.06f : Mathf.Exp(-(t - 0.06f) / 0.4f);
    }
}
