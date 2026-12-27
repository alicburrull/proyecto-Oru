using UnityEngine;

/// <summary>
/// Nudo de ámbar del Primer Árbol. Está cerrado con dos tapas de corteza: la luz las abre, y abierto se puede romper con la espada.
/// </summary>
public class NudoArbol : MonoBehaviour, IDaniable
{
    public PrimerArbol arbol;
    public Transform bulbo, tapaIzq, tapaDer;
    public Collider zona;
    public Light luz;
    [Tooltip("Lo abre un destello, y se queda abierto unos segundos. Si no, solo mientras le da la luz")]
    public bool conDestello;
    public float segundosAbierto = 3.6f;
    public int golpes = 4;

    public bool Roto { get; private set; }
    public bool Abierto => abierto > 0.55f && !Roto;
    public bool Activo { get; set; }

    private float abierto, hasta, golpe, caida;
    private Quaternion izq0, der0;
    private Vector3 tamano;
    private LuzCascara oida;
    private Renderer dibujo;
    private MaterialPropertyBlock bloque;
    private static readonly int Brillo = Shader.PropertyToID("_Brillo");

    void Awake()
    {
        izq0 = tapaIzq.localRotation;
        der0 = tapaDer.localRotation;
        tamano = bulbo.localScale;
        dibujo = bulbo.GetComponentInChildren<Renderer>();
        bloque = new MaterialPropertyBlock();
    }

    void OnDestroy()
    {
        if (oida != null) oida.AlDestellar -= AlDestellar;
    }

    void AlDestellar(Vector3 desde, float radio)
    {
        if (Activo && Vector2.Distance(desde, transform.position) < radio + 0.5f) hasta = Time.time + segundosAbierto;
    }

    void Update()
    {
        if (oida == null && LuzCascara.Actual != null)
        {
            oida = LuzCascara.Actual;
            oida.AlDestellar += AlDestellar;
        }

        if (Activo && !Roto && !conDestello && FocoLuz.En(transform.position, 0.2f)) hasta = Time.time + 0.9f;
        bool abre = Activo && !Roto && Time.time < hasta;
        abierto = Mathf.MoveTowards(abierto, abre || Roto ? 1f : 0f, Time.deltaTime * (abre ? 3.6f : 2.2f));
        golpe = Mathf.MoveTowards(golpe, 0f, Time.deltaTime * 5f);

        float k = Mathf.SmoothStep(0f, 1f, abierto), late = Activo && !Roto ? 1f + 0.05f * Mathf.Sin(Time.time * 5f) : 1f;
        tapaIzq.localRotation = izq0 * Quaternion.Euler(0f, 78f * k + golpe * 14f, 0f);
        tapaDer.localRotation = der0 * Quaternion.Euler(0f, 78f * k + golpe * 14f, 0f);
        if (Roto && caida < 1f)
        {
            // Las tapas se sueltan y el ámbar se vacía
            caida = Mathf.Min(1f, caida + Time.deltaTime / 0.8f);
            float q = 1f - caida * caida;
            tapaIzq.localScale = tapaDer.localScale = Vector3.one * Mathf.Max(0.001f, q);
            tapaIzq.position += Vector3.down * 9f * caida * Time.deltaTime;
            tapaDer.position += Vector3.down * 9f * caida * Time.deltaTime;
        }
        bulbo.localScale = tamano * (Roto ? 0.45f : late * (1f - 0.18f * golpe));
        float b = Roto ? 0.05f : (Activo ? 0.35f + 1.5f * k : 0.12f) + golpe * 3f;
        dibujo.GetPropertyBlock(bloque);
        bloque.SetFloat(Brillo, b);
        dibujo.SetPropertyBlock(bloque);
        luz.intensity = b * 10f;
        if (zona.enabled != Abierto) zona.enabled = Abierto;
    }

    public void RecibirDanio(int cantidad)
    {
        if (!Abierto || !Activo) return;
        golpe = 1f;
        golpes--;
        Efectos.Salpicar(transform.position + new Vector3(0f, 0f, -1f), new Color(1f, 0.7f, 0.2f), 14, 6f, 0.28f, true);
        if (golpes <= 0)
        {
            Roto = true;
            Efectos.Rotura(transform.position + new Vector3(0f, 0f, -0.8f), 2f);
            Efectos.Salpicar(transform.position + new Vector3(0f, 0f, -1f), new Color(0.45f, 0.25f, 0.9f), 30, 7f, 0.5f);
        }
        arbol.NudoGolpeado(this);
    }
}
