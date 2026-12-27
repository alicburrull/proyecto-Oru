using UnityEngine;

/// <summary>
/// Seta que solo está abierta a oscuras: con la luz cerca se cierra y deja de aguantar a Oru.
/// Se pisa a la altura del objeto.
/// </summary>
[RequireComponent(typeof(Collider))]
public class SetaNoche : MonoBehaviour
{
    [Tooltip("Metros de luz que aguanta antes de cerrarse")]
    public float margen = 1.6f;
    public Transform dibujo;
    public Light luz;

    private Collider suelo;
    private Renderer[] dibujos;
    private MaterialPropertyBlock bloque;
    private float abierta = 1f, luzReposo, pisada;
    private float oscuraDesde = -10f;
    private static readonly int Tinte = Shader.PropertyToID("_Tinte");

    void Awake()
    {
        suelo = GetComponent<Collider>();
        dibujos = dibujo.GetComponentsInChildren<Renderer>();
        bloque = new MaterialPropertyBlock();
        if (luz != null) luzReposo = luz.intensity;
    }

    void Update()
    {
        Vector2 p = transform.position;
        bool ilumina = FocoLuz.EnTramo(p - Vector2.right * 1.2f, p + Vector2.right * 1.2f, margen);
        if (ilumina) oscuraDesde = Time.time;
        bool abre = Time.time - oscuraDesde > 0.25f;

        float antes = abierta;
        abierta = Mathf.MoveTowards(abierta, abre ? 1f : 0f, Time.deltaTime * (abre ? 4.5f : 5.5f));
        if (antes == 1f && abierta < 1f) SonidosCapitulo.TocarEn("burbuja", transform.position, 0.3f, 1.4f);
        bool pisa = abierta > 0.45f;
        if (suelo.enabled != pisa) suelo.enabled = pisa;

        pisada = Mathf.MoveTowards(pisada, 0f, Time.deltaTime * 3f);
        float k = Mathf.SmoothStep(0f, 1f, abierta);
        float respira = Mathf.Sin(Time.time * 1.7f + p.x) * 0.02f, hunde = Mathf.Sin(pisada * 12f) * pisada * 0.08f;
        dibujo.localScale = new Vector3(Mathf.Lerp(0.34f, 1f, k) + respira + hunde, Mathf.Lerp(1.12f, 1f, k) - hunde, Mathf.Lerp(0.34f, 1f, k) + respira + hunde);
        dibujo.localPosition = new Vector3(0f, Mathf.Lerp(-0.7f, 0f, k), 0f);

        float q = Mathf.Lerp(0.45f, 1f, k);
        bloque.SetColor(Tinte, new Color(q, q, q, 1f));
        foreach (Renderer r in dibujos) r.SetPropertyBlock(bloque);
        if (luz != null) luz.intensity = luzReposo * k;
    }

    void OnCollisionEnter(Collision c)
    {
        if (c.gameObject.CompareTag("Player") && c.relativeVelocity.y < -2f) pisada = 1f;
    }
}
