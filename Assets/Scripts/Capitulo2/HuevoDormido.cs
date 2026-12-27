using UnityEngine;

/// <summary>Uno de los huevos que se tragó el gusano. Se enciende cuando Oru pasa cerca y ya no se apaga: sirve de farol.</summary>
public class HuevoDormido : MonoBehaviour
{
    public float distancia = 4.5f;
    public float intensidad = 14f;
    public float alcance = 6.5f;
    public Color color = new Color(1f, 0.72f, 0.36f);
    [Tooltip("Los del fondo no llevan luz propia, solo brillan")]
    public bool conLuz = true;

    public bool Despierto { get; private set; }

    private Transform oru;
    private Renderer render;
    private Light luz;
    private MaterialPropertyBlock bloque;
    private float nivel, fase;
    private Quaternion reposo;
    private static readonly int Brillo = Shader.PropertyToID("_Brillo");

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) oru = p.transform;
        render = GetComponentInChildren<Renderer>();
        bloque = new MaterialPropertyBlock();
        reposo = transform.localRotation;
        fase = transform.position.x * 1.7f;
        if (conLuz)
        {
            luz = new GameObject("Luz").AddComponent<Light>();
            luz.transform.SetParent(transform, false);
            luz.transform.position = transform.position + new Vector3(0f, 0.9f, -0.9f - 0.45f * transform.localScale.x);
            luz.type = LightType.Point;
            luz.color = color;
            luz.range = alcance;
            luz.intensity = 0f;
        }
        Pintar();
    }

    void Update()
    {
        if (!Despierto)
        {
            if (oru == null || Vector2.Distance(oru.position + Vector3.up, transform.position) > distancia) return;
            Despierto = true;
            SonidosCapitulo.TocarEn("huevo", transform.position, 0.45f, Random.Range(0.85f, 1.2f));
        }
        nivel = Mathf.MoveTowards(nivel, 1f, Time.deltaTime * 0.9f);
        Pintar();

        // Se mueve un poco con cada latido: hay algo vivo dentro
        float f = LatidoCorazon.Actual != null ? LatidoCorazon.Actual.Fuerza : 0f;
        transform.localRotation = reposo * Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 19f + fase) * 5f * f * nivel);
    }

    void Pintar()
    {
        float f = LatidoCorazon.Actual != null ? LatidoCorazon.Actual.Fuerza : 0f;
        float k = Mathf.SmoothStep(0f, 1f, nivel);
        bloque.SetFloat(Brillo, 0.03f + k * (0.55f + 0.5f * f));
        render.SetPropertyBlock(bloque);
        if (luz != null) luz.intensity = k * intensidad * (0.65f + 0.35f * f);
    }
}
