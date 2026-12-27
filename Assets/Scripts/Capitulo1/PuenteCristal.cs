using UnityEngine;

/// <summary>Tramo de puente que crece mientras su CristalDormido está encendido. Apagado no se puede pisar.</summary>
[RequireComponent(typeof(BoxCollider))]
public class PuenteCristal : MonoBehaviour
{
    public string grupo = "a";
    [Tooltip("Segundos que tarda en salir desde que se enciende el cristal")]
    public float retraso = 0f;
    public Renderer dibujo;

    private CristalDormido cristal;
    private BoxCollider suelo;
    private float k, enciendeEn = -1f;
    private MaterialPropertyBlock bloque;
    private static readonly int Brillo = Shader.PropertyToID("_Brillo");

    void Start()
    {
        suelo = GetComponent<BoxCollider>();
        bloque = new MaterialPropertyBlock();
        foreach (CristalDormido c in FindObjectsByType<CristalDormido>(FindObjectsSortMode.None)) if (c.grupo == grupo) cristal = c;
        suelo.enabled = false;
        dibujo.enabled = false;
    }

    void Update()
    {
        bool on = cristal != null && cristal.Encendido;
        if (!on) enciendeEn = -1f;
        else if (enciendeEn < 0f) enciendeEn = Time.time + retraso;
        bool sale = on && Time.time >= enciendeEn;
        float antes = k;
        k = Mathf.MoveTowards(k, sale ? 1f : 0f, Time.deltaTime * (sale ? 3.4f : 4.5f));
        if (antes == 0f && k > 0f) Efectos.Salpicar(transform.position + new Vector3(0f, 0f, -0.4f), new Color(0.6f, 0.95f, 1f), 12, 4f, 0.2f, true);

        suelo.enabled = k > 0.55f;
        dibujo.enabled = k > 0.02f;
        if (k <= 0.02f) return;
        // Sale con un poco de rebote; antes de apagarse tiembla
        float e = Mathf.SmoothStep(0f, 1f, k) * (1f + 0.18f * Mathf.Sin(k * Mathf.PI));
        bool avisa = on && cristal.SegundosQuedan < 2f;
        dibujo.transform.localScale = new Vector3(e, e, e);
        dibujo.transform.localPosition = avisa ? new Vector3(Mathf.Sin(Time.time * 61f), Mathf.Sin(Time.time * 47f), 0f) * 0.035f : Vector3.zero;
        dibujo.GetPropertyBlock(bloque);
        bloque.SetFloat(Brillo, avisa ? 0.6f + 0.6f * Mathf.Sin(Time.time * 18f) : 1.1f + 0.15f * Mathf.Sin(Time.time * 3f + transform.position.x));
        dibujo.SetPropertyBlock(bloque);
    }
}
