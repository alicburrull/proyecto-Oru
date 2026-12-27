using UnityEngine;

/// <summary>Cristal apagado de la cueva. Un golpe de espada lo enciende unos segundos y salen los puentes de su grupo.</summary>
[RequireComponent(typeof(Collider))]
public class CristalDormido : MonoBehaviour, IDaniable
{
    public string grupo = "a";
    public float segundos = 7f;
    public Renderer dibujo;
    public Light luz;

    /// <summary>De 1 (recién encendido) a 0 (apagado).</summary>
    public float Queda => Mathf.Clamp01((apagaEn - Time.time) / Mathf.Max(0.1f, segundos));
    public float SegundosQuedan => Mathf.Max(0f, apagaEn - Time.time);
    public bool Encendido => Time.time < apagaEn;

    private float apagaEn = -1f, golpe, fuerzaLuz, k;
    private MaterialPropertyBlock bloque;
    private Vector3 escala;
    private static readonly int Tinte = Shader.PropertyToID("_Tinte"), Brillo = Shader.PropertyToID("_Brillo");

    void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
        bloque = new MaterialPropertyBlock();
        escala = dibujo.transform.localScale;
        if (luz != null) fuerzaLuz = luz.intensity;
    }

    public void RecibirDanio(int cantidad)
    {
        apagaEn = Time.time + segundos;
        golpe = 1f;
        Efectos.Salpicar(transform.position + new Vector3(0f, 1.2f, -0.6f), new Color(0.6f, 0.95f, 1f), 26, 6f, 0.26f, true);
        SonidosCapitulo.Tocar("burbuja", 0.8f, 1.6f);
    }

    void Update()
    {
        golpe = Mathf.MoveTowards(golpe, 0f, Time.deltaTime * 2.4f);
        float quiere = Encendido ? 1f : 0f;
        // Los dos últimos segundos parpadea
        if (Encendido && SegundosQuedan < 2f) quiere = 0.55f + 0.45f * Mathf.Sin(Time.time * 18f);
        k = Mathf.MoveTowards(k, quiere, Time.deltaTime * 6f);
        float reposo = 0.10f + 0.05f * Mathf.Sin(Time.time * 1.6f);
        dibujo.GetPropertyBlock(bloque);
        bloque.SetColor(Tinte, Color.Lerp(new Color(0.42f, 0.46f, 0.6f), Color.white, k));
        bloque.SetFloat(Brillo, Mathf.Lerp(reposo, 1.5f, k) + golpe * 1.5f);
        dibujo.SetPropertyBlock(bloque);
        dibujo.transform.localScale = escala * (1f + 0.10f * golpe * Mathf.Cos(golpe * 14f));
        if (luz != null) luz.intensity = fuerzaLuz * (0.12f + 0.88f * k + golpe * 0.6f);
    }
}
