using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Pasada de pantalla completa (shader Oru/Pantalla) que se cuela en la cámara principal sin tocar el Renderer del proyecto.
/// Se crea en los niveles que la necesitan: agua (capítulo 4), mundo sin color (capítulo 5) y velos de color.
/// </summary>
[DefaultExecutionOrder(200)]
public class EfectoPantalla : MonoBehaviour
{
    public static EfectoPantalla Actual { get; private set; }

    [Header("Agua")]
    public bool agua;
    public Color tinteAgua = new Color(0.70f, 0.95f, 1.0f);

    [Header("Sin color")]
    [Range(0f, 1f)] public float gris = 0f;
    public float contraste = 1.12f;
    public float claridad = 0.02f;
    public float grano = 0.012f;
    /// <summary>Metros alrededor de Oru que conservan el color.</summary>
    public float radioColor = 2f;
    public float bordeColor = 0.05f;

    [Header("Velo")]
    public Color velo = new Color(1f, 1f, 1f, 0f);

    private Material material;
    private Pasada pasada;
    private Camera camara;
    private Transform oru;

    private static readonly int Linea = Shader.PropertyToID("_OruAguaLinea"), Tinte = Shader.PropertyToID("_OruAguaTinte"),
        Gris = Shader.PropertyToID("_OruGris"), Faro = Shader.PropertyToID("_OruGrisFaro"), Velo = Shader.PropertyToID("_OruVelo");

    public static EfectoPantalla Asegurar()
    {
        if (Actual == null) new GameObject("EfectoPantalla").AddComponent<EfectoPantalla>();
        return Actual;
    }

    void Awake()
    {
        Actual = this;
        Shader s = Resources.Load<Shader>("Pantalla");
        if (s == null) { enabled = false; return; }
        material = CoreUtils.CreateEngineMaterial(s);
        pasada = new Pasada(material) { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing };
    }

    void OnEnable() { RenderPipelineManager.beginCameraRendering += Encolar; }
    void OnDisable() { RenderPipelineManager.beginCameraRendering -= Encolar; }

    void OnDestroy()
    {
        if (Actual == this) Actual = null;
        CoreUtils.Destroy(material);
    }

    /// <summary>En las escenas sin jugador: alrededor de quién se conserva el color.</summary>
    public void Seguir(Transform quien) { oru = quien; }

    void LateUpdate()
    {
        if (camara == null) camara = Camera.main;
        if (camara == null || material == null) return;
        if (oru == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) oru = p.transform;
        }

        Vector3 c = camara.transform.position;
        float linea = -10f;
        if (agua)
        {
            Marea m = Marea.En(c.x, c.y - 2f);
            if (m != null) linea = camara.WorldToViewportPoint(new Vector3(c.x, m.Altura, MallaAgua.Frente)).y;
        }
        material.SetVector(Linea, new Vector4(linea, agua ? 1f : 0f, 0f, 0f));
        material.SetVector(Tinte, tinteAgua);
        material.SetVector(Gris, new Vector4(gris, contraste, claridad, grano));
        if (oru != null)
        {
            Vector3 p = oru.position + Vector3.up * 1.1f, v = camara.WorldToViewportPoint(p);
            float alto = Mathf.Abs(camara.WorldToViewportPoint(p + Vector3.up).y - v.y);
            material.SetVector(Faro, new Vector4(v.x, v.y, Mathf.Max(0f, radioColor) * alto, bordeColor));
        }
        material.SetVector(Velo, velo);
    }

    void Encolar(ScriptableRenderContext contexto, Camera c)
    {
        if (c != camara || pasada == null) return;
        if (!agua && gris <= 0.001f && velo.a <= 0.001f) return;
        c.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(pasada);
    }

    private class Pasada : ScriptableRenderPass
    {
        private readonly Material material;

        public Pasada(Material m)
        {
            material = m;
            requiresIntermediateTexture = true;
        }

        public override void RecordRenderGraph(RenderGraph grafo, ContextContainer datos)
        {
            UniversalResourceData r = datos.Get<UniversalResourceData>();
            if (r.isActiveTargetBackBuffer) return;
            TextureHandle origen = r.activeColorTexture;
            TextureDesc d = grafo.GetTextureDesc(origen);
            d.name = "PantallaOru";
            d.clearBuffer = false;
            d.depthBufferBits = DepthBits.None;
            d.msaaSamples = MSAASamples.None;
            TextureHandle destino = grafo.CreateTexture(d);
            grafo.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(origen, destino, material, 0), "Pantalla Oru");
            r.cameraColor = destino;
        }
    }
}
