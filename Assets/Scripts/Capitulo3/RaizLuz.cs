using UnityEngine;

/// <summary>
/// Raíz que crece mientras le da la luz y se recoge al quedarse a oscuras. El objeto va en la pared de la que sale;
/// "largo" metros hacia "sentido". Está hecha de tramos iguales (hijos) que brotan uno detrás de otro.
/// </summary>
public class RaizLuz : MonoBehaviour
{
    public float largo = 5.2f;
    [Tooltip("1 crece hacia la derecha, -1 hacia la izquierda")]
    public int sentido = 1;
    public float metrosPorSegundo = 13f;
    [Tooltip("Segundos que aguanta sin luz")]
    public float aguanta = 1.15f;
    public float recogida = 6f;
    public Transform[] tramos;
    public Light luz;

    /// <summary>0-1.</summary>
    public float Crecida => crecida / largo;

    private const float Tramo = 1.3f;
    private BoxCollider suelo;
    private CapsuleCollider junta;
    private Renderer[] dibujos;
    private MaterialPropertyBlock bloque;
    private float crecida, ultimaLuz = -10f, encendida;
    private static readonly int Tinte = Shader.PropertyToID("_Tinte");

    void Awake()
    {
        suelo = GetComponent<BoxCollider>();
        if (suelo == null) suelo = gameObject.AddComponent<BoxCollider>();
        suelo.enabled = false;
        // Un lomo de centímetro y medio donde se junta con la tierra: sin él, Oru tropieza con el canto
        junta = gameObject.AddComponent<CapsuleCollider>();
        junta.direction = 2;
        junta.radius = 0.3f;
        junta.height = 3.6f;
        junta.center = new Vector3(0f, -0.285f, 0.6f);
        junta.enabled = false;
        dibujos = GetComponentsInChildren<Renderer>(true);
        bloque = new MaterialPropertyBlock();
        Colocar(true);
    }

    void Update()
    {
        Vector2 a = transform.position, b = a + Vector2.right * sentido * largo;
        bool ilumina = FocoLuz.EnTramo(a, b, 0.3f);
        if (ilumina) ultimaLuz = Time.time;
        bool viva = Time.time - ultimaLuz < aguanta;

        float antes = crecida;
        crecida = Mathf.MoveTowards(crecida, viva ? largo : 0f, Time.deltaTime * (viva ? metrosPorSegundo : recogida));
        encendida = Mathf.MoveTowards(encendida, ilumina ? 1f : viva ? 0.55f : 0f, Time.deltaTime * 4f);
        if (antes <= 0f && crecida > 0f) SonidosCapitulo.TocarEn("anillo", transform.position, 0.5f, Random.Range(1.3f, 1.5f));
        if (antes != crecida && viva && Random.value < Time.deltaTime * 30f) Efectos.Salpicar(transform.position + new Vector3(sentido * crecida, -0.2f, 0.3f), new Color(0.6f, 0.45f, 0.2f), 2, 2f, 0.12f);
        Colocar(false);
    }

    void Colocar(bool primera)
    {
        bool avisa = crecida > 0f && Time.time - ultimaLuz > aguanta * 0.45f;
        float tiembla = avisa ? Mathf.Sin(Time.time * 42f) * 0.03f : 0f;
        for (int i = 0; i < tramos.Length; i++)
        {
            float k = Mathf.Clamp01((crecida - i * Tramo) / Tramo);
            float grueso = i == 0 ? Mathf.Lerp(0.42f, 1f, Mathf.Clamp01(k * 1.5f)) : Mathf.SmoothStep(0f, 1f, k);
            float estira = i == 0 ? Mathf.Lerp(0.3f, 1f, k) : k;
            bool se = i == 0 || k > 0.01f;
            if (tramos[i].gameObject.activeSelf != se) tramos[i].gameObject.SetActive(se);
            tramos[i].localPosition = new Vector3(sentido * i * Tramo, tiembla * (i + 1), 0f);
            tramos[i].localScale = new Vector3(Mathf.Max(0.05f, estira), Mathf.Max(0.05f, grueso), Mathf.Max(0.05f, grueso));
        }

        bool pisa = crecida > 0.6f;
        if (suelo.enabled != pisa) suelo.enabled = junta.enabled = pisa;
        if (pisa)
        {
            suelo.center = new Vector3(sentido * crecida * 0.5f, -0.3f, 0.6f);
            suelo.size = new Vector3(crecida, 0.6f, 3f);
        }

        float q = 0.5f + 0.32f * encendida;
        bloque.SetColor(Tinte, new Color(q, q, q, 1f));
        foreach (Renderer r in dibujos) r.SetPropertyBlock(bloque);
        if (luz != null) luz.intensity = 2.2f + 3f * encendida;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.4f);
        Gizmos.DrawLine(transform.position, transform.position + Vector3.right * sentido * largo);
    }
}
