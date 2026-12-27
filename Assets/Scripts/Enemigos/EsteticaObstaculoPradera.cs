using UnityEngine;

/// <summary>
/// Da a los bloques y obstáculos estilo Mario Bros del Nivel 1 el aspecto de piedra con césped colgando.
/// El shader Oru/SueloMundo coloca la textura según la posición en el mundo, así que no se estira
/// sea cual sea el tamaño del bloque. Con cualquier otro shader ajusta el tiling como antes.
/// </summary>
public class EsteticaObstaculoPradera : MonoBehaviour
{
    public float densidadTextura = 0.55f;
    public Color tinteOpcional = Color.white;
    public bool aplicarTinte = false;

    void Start()
    {
        Renderer r = GetComponent<Renderer>();
        if (r == null) return;

        Transform cesped = transform.Find("CapaCesped");
        Material piedra = cesped != null ? Resources.Load<Material>("PlataformaPiedra") : null;
        if (piedra != null)
        {
            r.material = piedra;
            // La hierba empieza a colgar justo donde termina la tapa de césped
            float bordeTapa = cesped.localPosition.y - cesped.localScale.y * 0.5f;
            r.material.SetFloat("_Tapa", Mathf.Clamp(0.5f - bordeTapa, 0f, 0.5f));
            return;
        }

        if (r.sharedMaterial != null && r.sharedMaterial.shader.name == "Oru/SueloMundo") return;

        Material mat = r.material;
        if (mat == null) return;

        Vector3 s = transform.lossyScale;
        Vector2 tiling = new Vector2(
            Mathf.Max(0.5f, s.x * densidadTextura),
            Mathf.Max(0.5f, s.y * densidadTextura)
        );

        if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", tiling);
        if (mat.HasProperty("_MainTex")) mat.SetTextureScale("_MainTex", tiling);

        if (aplicarTinte)
        {
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tinteOpcional);
            mat.color = tinteOpcional;
        }
    }
}
