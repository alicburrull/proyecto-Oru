using UnityEngine;

/// <summary>
/// Trozo de cáscara que solo existe mientras dura la luz del latido. Apagado se ve encogido, para saber dónde va a salir.
/// Grupo 0: sale en todos los latidos. Grupos 1 y 2: se turnan, uno sí y otro no.
/// </summary>
[RequireComponent(typeof(Collider))]
public class PlataformaLatido : MonoBehaviour
{
    [Range(0, 2)] public int grupo = 0;
    [Tooltip("Segundos que aguanta desde su latido")]
    public float duracion = 1.95f;
    [Tooltip("Segundos de parpadeo antes de irse")]
    public float aviso = 0.5f;
    [Tooltip("Se puede subir a ella saltando desde abajo")]
    public bool atravesable = false;
    public Transform dibujo;

    private Collider colision;
    private Renderer render;
    private MaterialPropertyBlock bloque;
    private float visible;
    private float arriba;
    private Collider jugador;
    private static readonly int Brillo = Shader.PropertyToID("_Brillo");

    void Awake()
    {
        colision = GetComponent<Collider>();
        arriba = colision.bounds.max.y;
        colision.enabled = false;
        if (dibujo == null) dibujo = transform.GetChild(0);
        render = dibujo.GetComponent<Renderer>();
        bloque = new MaterialPropertyBlock();
        Pintar(0f, 0f);
    }

    void Update()
    {
        LatidoCorazon corazon = LatidoCorazon.Actual;
        if (corazon == null || corazon.Reloj < 0f) return;

        float periodo = corazon.segundosPorLatido * (grupo == 0 ? 1f : 2f);
        float t = Mathf.Repeat(corazon.Reloj - (grupo == 2 ? corazon.segundosPorLatido : 0f), periodo);
        if (corazon.Reloj < (grupo == 2 ? corazon.segundosPorLatido : 0f)) t = periodo;

        bool dentro = t < duracion;
        bool pisable = dentro && (!atravesable || JugadorEncima());
        if (colision.enabled != pisable) colision.enabled = pisable;
        visible = Mathf.MoveTowards(visible, dentro ? 1f : 0f, Time.deltaTime * (dentro ? 9f : 7f));

        float brillo = Mathf.Lerp(2.4f, 0.75f, Mathf.Clamp01(t / 0.7f));
        float queda = duracion - t;
        if (dentro && queda < aviso) brillo *= 0.45f + 0.55f * Mathf.Abs(Mathf.Cos(queda * 22f));
        Pintar(visible, dentro ? brillo : 0.5f);
    }

    bool JugadorEncima()
    {
        if (jugador == null)
        {
            GameObject g = GameObject.FindGameObjectWithTag("Player");
            if (g == null) return true;
            jugador = g.GetComponent<Collider>();
        }
        return jugador.bounds.min.y > arriba - 0.12f;
    }

    void Pintar(float k, float brillo)
    {
        float e = Mathf.Lerp(0.16f, 1f, k * k * (3f - 2f * k)) * (1f + 0.12f * Mathf.Sin(k * Mathf.PI));
        dibujo.localScale = Vector3.one * e;
        bloque.SetFloat(Brillo, brillo);
        render.SetPropertyBlock(bloque);
    }
}
