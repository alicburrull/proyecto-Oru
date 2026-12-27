using UnityEngine;

/// <summary>
/// Un recuerdo del capítulo 1: al acercarse Oru, el sitio se ve por un momento como era antes (vecinos, casas, huevos).
/// Usa el mismo shader que los recuerdos del capítulo 5: fuera del círculo solo queda un rastro de puntos.
/// Hay seis repartidos por los tres niveles; al verlos todos se consigue un logro.
/// </summary>
public class EcoRecuerdo : MonoBehaviour
{
    public const int Cuantos = 6;
    private const string Clave = "Oru_Recuerdos";

    [Tooltip("De 1 a 6")]
    [Range(1, Cuantos)] public int numero = 1;
    [Tooltip("A cuántos metros empieza a aparecer")]
    public float alcance = 6.5f;
    public float radio = 7f;
    public Light luz;
    [Tooltip("Cabezas y cuerpos que se mueven un poco")]
    public Transform[] vivos = new Transform[0];

    private static readonly int Global = Shader.PropertyToID("_OruRecuerdo");
    private static EcoRecuerdo activo;

    private Transform oru;
    private float abierto, dentro, fuerzaLuz;
    private bool apuntado;
    private Quaternion[] reposo;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() { activo = null; }

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) oru = p.transform;
        reposo = new Quaternion[vivos.Length];
        for (int i = 0; i < vivos.Length; i++) reposo[i] = vivos[i].localRotation;
        if (luz != null) { fuerzaLuz = luz.intensity; luz.intensity = 0f; }
    }

    void OnDestroy()
    {
        if (activo != this) return;
        activo = null;
        Shader.SetGlobalVector(Global, Vector4.zero);
    }

    void Update()
    {
        if (oru == null) return;
        Vector2 d = oru.position - transform.position;
        bool cerca = Mathf.Abs(d.x) < alcance && d.y > -3f && d.y < 7f;
        abierto = Mathf.MoveTowards(abierto, cerca ? 1f : 0f, Time.deltaTime * (cerca ? 0.85f : 1.1f));

        if (abierto > 0f && activo == null) activo = this;
        if (activo == this)
        {
            float r = radio * Mathf.SmoothStep(0f, 1f, abierto);
            Vector3 c = transform.position + Vector3.up * 1.8f;
            Shader.SetGlobalVector(Global, new Vector4(c.x, c.y, c.z, r));
            if (abierto <= 0f) activo = null;
            else if (cerca && Random.value < Time.deltaTime * 9f)
            {
                float a = Random.Range(0f, Mathf.PI);
                Efectos.Salpicar(c + new Vector3(Mathf.Cos(a) * r * 0.8f, Mathf.Sin(a) * r * 0.6f - 1f, 0.8f), new Color(1f, 0.8f, 0.42f), 1, 0.6f, 0.16f, true);
            }
        }

        if (luz != null) luz.intensity = fuerzaLuz * abierto * (0.92f + 0.08f * Mathf.Sin(Time.time * 2.3f));
        for (int i = 0; i < vivos.Length; i++)
        {
            float t = Time.time * 1.7f + i * 1.9f;
            vivos[i].localRotation = reposo[i] * Quaternion.Euler(0f, 5f * Mathf.Sin(t * 0.6f), 6f * Mathf.Sin(t));
        }

        if (!cerca || apuntado) return;
        dentro += Time.deltaTime;
        if (dentro < 1.3f) return;
        apuntado = true;
        PlayerPrefs.SetInt(Clave, PlayerPrefs.GetInt(Clave, 0) | 1 << (numero - 1));
        PlayerPrefs.Save();
        if (Vistos >= Cuantos) Logros.Desbloquear("recuerdos");
    }

    /// <summary>Cuántos de los seis se han visto en cualquier partida.</summary>
    public static int Vistos
    {
        get
        {
            int m = PlayerPrefs.GetInt(Clave, 0), n = 0;
            for (int i = 0; i < Cuantos; i++) if ((m >> i & 1) == 1) n++;
            return n;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.8f, 0.4f);
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 1.8f, radio);
    }
}
