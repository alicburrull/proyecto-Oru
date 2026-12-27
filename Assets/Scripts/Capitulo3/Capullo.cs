using UnityEngine;

/// <summary>
/// Capullo dormido: un destello lo abre y alumbra su sitio unos segundos, aunque Oru esté a oscuras.
/// Con "paraSiempre" ya no se vuelve a cerrar (los que abren una puerta).
/// </summary>
public class Capullo : MonoBehaviour
{
    public float segundos = 8f;
    public bool paraSiempre = false;
    public FocoLuz foco;
    public Light luz;
    public Transform bulbo;
    public Transform[] petalos;

    public bool Abierto { get; private set; }

    private Quaternion[] reposo;
    private Renderer dibujoBulbo;
    private MaterialPropertyBlock bloque;
    private float abierto, hasta;
    private LuzCascara oida;
    private static readonly int Tinte = Shader.PropertyToID("_Tinte");

    void Awake()
    {
        reposo = new Quaternion[petalos.Length];
        for (int i = 0; i < petalos.Length; i++) reposo[i] = petalos[i].localRotation;
        dibujoBulbo = bulbo.GetComponent<Renderer>();
        bloque = new MaterialPropertyBlock();
        foco.fuerza = 0f;
    }

    void OnDestroy()
    {
        if (oida != null) oida.AlDestellar -= AlDestellar;
    }

    void AlDestellar(Vector3 desde, float radio)
    {
        if (Vector2.Distance(desde, foco.transform.position) < radio) Abrir();
    }

    public void Abrir()
    {
        hasta = Time.time + segundos;
        if (Abierto) return;
        Abierto = true;
        Efectos.Salpicar(foco.transform.position, new Color(1f, 0.85f, 0.45f), 16, 4f, 0.3f, true);
        SonidosCapitulo.TocarEn("burbuja", transform.position, 0.6f, 1.6f);
    }

    public void Cerrar()
    {
        Abierto = false;
    }

    void Update()
    {
        if (oida == null && LuzCascara.Actual != null)
        {
            oida = LuzCascara.Actual;
            oida.AlDestellar += AlDestellar;
        }

        float queda = paraSiempre ? 9f : hasta - Time.time;
        if (Abierto && queda <= 0f) Abierto = false;
        abierto = Mathf.MoveTowards(abierto, Abierto ? 1f : 0f, Time.deltaTime * (Abierto ? 5f : 2.5f));

        float k = Mathf.SmoothStep(0f, 1f, abierto);
        // Los últimos segundos se cierra poco a poco y parpadea
        float fin = Mathf.Clamp01(queda / 1.8f);
        float brillo = k * (queda < 1.8f ? (0.55f + 0.45f * Mathf.Abs(Mathf.Cos(queda * 9f))) * Mathf.Lerp(0.6f, 1f, fin) : 1f);
        for (int i = 0; i < petalos.Length; i++)
        {
            float mece = Mathf.Sin(Time.time * 1.4f + i) * 2f;
            petalos[i].localRotation = reposo[i] * Quaternion.Euler(72f * k * Mathf.Lerp(0.55f, 1f, fin) + mece, 0f, 0f);
        }
        bulbo.localScale = Vector3.one * (Mathf.Lerp(0.5f, 1f, k) + 0.04f * Mathf.Sin(Time.time * 3f));
        foco.fuerza = Abierto ? Mathf.Max(0.4f, k) : 0f;
        luz.intensity = 1.2f + 34f * brillo;
        float q = Mathf.Lerp(0.22f, 1.3f, brillo);
        bloque.SetColor(Tinte, new Color(q, q, q, 1f));
        dibujoBulbo.SetPropertyBlock(bloque);
    }
}
