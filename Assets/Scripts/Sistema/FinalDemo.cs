using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Final de la demo. Al tocar la última bandera la pantalla se corta a negro, Oru camina sobre un agua
/// que solo se ve al pisarla y, al llegar al centro, una boca de dientes se abre tras él y se lo traga.
/// Después vuelve al menú principal. Escape lo salta.
/// Lo lanza CambioNivel; el escenario se construye por código y no necesita ninguna escena nueva.
/// </summary>
public class FinalDemo : MonoBehaviour
{
    private const string RECURSO_ORU = "OruFinal";        // Assets/Modelos 3D/Final/Resources
    private const string RECURSO_AGUA = "AguaFinal";      // Assets/Shaders/Resources
    private const int CAPA_SIN_REFLEJO = 4;               // Capa "Water": la cámara espejo no la dibuja

    // Guion en segundos. La animación de OruFinal.fbx está hecha con estos mismos tiempos.
    private const float T_PARADA = 7.62f;
    private const float T_ABRE = 8.37f;
    private const float T_ABIERTA = 9.52f;
    private const float T_CIERRA = 10.27f;
    private const float T_CERRADA = 10.47f;
    private const float T_NEGRO = 10.63f;
    private const float T_FIN = 13.2f;

    // Recorrido de la cadera en la animación, para orientar y escalar el modelo sea cual sea su importación
    private const float AVANCE_CADERA = 5.196f;
    private static readonly Vector3 CaderaAlParar = new Vector3(-0.044f, 0.539f, 0f);

    private static readonly Color ColorOjos = new Color(1f, 0.34f, 0.035f);

    // Cada pisada: instante, posición en X y en Z
    private static readonly Vector3[] Pisadas =
    {
        new Vector3(0.372f, -4.375f,  0.19f), new Vector3(0.972f, -3.935f, -0.19f),
        new Vector3(1.572f, -3.495f,  0.19f), new Vector3(2.172f, -3.055f, -0.19f),
        new Vector3(2.772f, -2.615f,  0.19f), new Vector3(3.372f, -2.175f, -0.19f),
        new Vector3(3.972f, -1.735f,  0.19f), new Vector3(4.572f, -1.295f, -0.19f),
        new Vector3(5.172f, -0.855f,  0.19f), new Vector3(5.772f, -0.415f, -0.19f),
        new Vector3(6.372f,  0.025f,  0.19f), new Vector3(6.972f,  0.375f, -0.19f),
        new Vector3(7.620f,  0.325f,  0.19f)
    };

    private struct FilaDientes
    {
        public int cantidad;
        public float radio, largo, profundidad, grosor, apertura;
    }

    // De los labios a la garganta
    private static readonly FilaDientes[] Filas =
    {
        new FilaDientes { cantidad = 36, radio = 4.30f, largo = 4.45f, profundidad = 0.0f, grosor = 0.044f, apertura = 54f },
        new FilaDientes { cantidad = 46, radio = 3.60f, largo = 2.60f, profundidad = 1.6f, grosor = 0.042f, apertura = 36f },
        new FilaDientes { cantidad = 38, radio = 2.60f, largo = 1.80f, profundidad = 2.6f, grosor = 0.046f, apertura = 32f },
        new FilaDientes { cantidad = 28, radio = 1.70f, largo = 1.22f, profundidad = 3.4f, grosor = 0.050f, apertura = 28f }
    };

    private struct Diente
    {
        public Transform transform;
        public Vector3 radial;
        public float radio, profundidad, apertura, retraso;
    }

    public static bool EnCurso { get; private set; }

    private float reloj = 0f;
    private int siguientePisada = 0;
    private bool bocaSono = false;
    private bool mordiscoSono = false;
    private bool enNegro = false;
    private bool terminado = false;

    private Camera camara;
    private Camera camaraEspejo;
    private RenderTexture texturaReflejo;
    private Light[] luces;
    private float[] intensidades;
    private readonly List<Light> lucesOjos = new List<Light>();
    private readonly List<Material> materialesOjos = new List<Material>();
    private Material materialAgua;
    private Material materialDientes;
    private GameObject boca;
    private readonly List<Diente> dientes = new List<Diente>();
    private readonly List<Object> creados = new List<Object>();

    private PlayableGraph grafo;
    private AnimationClipPlayable animacion;

    private CatalogoAudio catalogo;
    private AudioSource fuenteGotas;
    private AudioSource fuenteBoca;

    // =========================================================================
    // CICLO DE VIDA
    // =========================================================================

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ReiniciarEstadoEstatico()
    {
        EnCurso = false;
    }

    public static void Reproducir()
    {
        if (EnCurso) return;
        EnCurso = true;
        new GameObject("FinalDemo").AddComponent<FinalDemo>();
    }

    void Start()
    {
        ApagarNivel();
        MontarCamaras();
        MontarLuces();
        MontarSonido();

        if (!MontarOru() || !MontarAgua())
        {
            // Sin los recursos no hay animación, pero el juego nunca debe quedarse bloqueado aquí
            Debug.LogError("[FinalDemo] Faltan OruFinal.fbx o AguaFinal.shader en Resources. Se vuelve al menú.");
            Terminar();
            return;
        }

        MontarBoca();
        ActualizarEscena(0f);
    }

    void OnDestroy()
    {
        if (grafo.IsValid()) grafo.Destroy();
        if (texturaReflejo != null) texturaReflejo.Release();
        foreach (Object o in creados)
        {
            if (o != null) Destroy(o);
        }
        EnCurso = false;
    }

    void Update()
    {
        if (terminado) return;

        if (Entrada.Pulsada(Accion.Pausa))
        {
            Terminar();
            return;
        }

        // El límite evita que el tirón de carga del primer frame se coma el principio
        reloj += Mathf.Min(Time.deltaTime, 0.05f);

        ReproducirSonidos(reloj);

        if (reloj >= T_FIN)
        {
            Terminar();
        }
        else if (reloj >= T_NEGRO)
        {
            CortarANegro();
        }
        else
        {
            ActualizarEscena(reloj);
        }
    }

    void Terminar()
    {
        if (terminado) return;
        terminado = true;
        CortarANegro();
        TarjetaCapitulo.Mostrar(2, "ESCAPE", Progreso.ESCENA_CAPITULO_2);
    }

    void CortarANegro()
    {
        if (enNegro) return;
        enNegro = true;
        camara.cullingMask = 0;
        camaraEspejo.enabled = false;
    }

    // =========================================================================
    // MONTAJE
    // =========================================================================

    void ApagarNivel()
    {
        foreach (GameObject raiz in gameObject.scene.GetRootGameObjects())
        {
            if (raiz != gameObject) raiz.SetActive(false);
        }

        if (GestorHuevosMejora.Instancia != null) GestorHuevosMejora.Instancia.OcultarHUD();
        GestorAudioJuego.AsegurarInstancia().SilenciarTodo();

        // Negro absoluto: sin luz ambiente ni reflejos del cielo. El menú restaura los suyos al cargarse.
        RenderSettings.fog = false;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Color.black;
        RenderSettings.reflectionIntensity = 0f;
    }

    void MontarCamaras()
    {
        camara = CrearCamara("CamaraFinal");
        camara.gameObject.AddComponent<AudioListener>();
        UniversalAdditionalCameraData datos = camara.GetUniversalAdditionalCameraData();
        datos.renderPostProcessing = true;
        datos.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; // Los dientes son muy finos
        datos.antialiasingQuality = AntialiasingQuality.High;

        texturaReflejo = new RenderTexture(Mathf.Max(640, Screen.width / 2), Mathf.Max(360, Screen.height / 2), 24);
        texturaReflejo.name = "ReflejoFinal";
        creados.Add(texturaReflejo);

        camaraEspejo = CrearCamara("CamaraEspejo");
        camaraEspejo.depth = camara.depth - 1f;
        camaraEspejo.targetTexture = texturaReflejo;
        camaraEspejo.cullingMask = ~(1 << CAPA_SIN_REFLEJO);

        // Resplandor de los ojos y de la hoja
        VolumeProfile perfil = ScriptableObject.CreateInstance<VolumeProfile>();
        creados.Add(perfil);
        Bloom bloom = perfil.Add<Bloom>(true);
        bloom.threshold.value = 0.9f;
        bloom.intensity.value = 0.9f;
        bloom.scatter.value = 0.65f;

        Volume volumen = gameObject.AddComponent<Volume>();
        volumen.isGlobal = true;
        volumen.priority = 100f;
        volumen.sharedProfile = perfil;
    }

    Camera CrearCamara(string nombre)
    {
        GameObject obj = new GameObject(nombre);
        obj.transform.SetParent(transform, false);
        Camera cam = obj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.fieldOfView = 28f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 60f;
        return cam;
    }

    void MontarLuces()
    {
        luces = new[]
        {
            CrearLuz(new Vector3(0.55f, -0.55f, -0.62f), new Color(0.62f, 0.78f, 1.00f)),  // Contraluz frío
            CrearLuz(new Vector3(-0.75f, -0.35f, -0.45f), new Color(1.00f, 0.80f, 0.58f)), // Perfil cálido
            CrearLuz(new Vector3(0.30f, -0.65f, 0.70f), new Color(0.80f, 0.88f, 1.00f)),   // Relleno frontal
            CrearLuz(new Vector3(0.15f, 0.75f, 0.50f), new Color(0.55f, 0.72f, 0.95f))     // Rebote del agua
        };
        intensidades = new[] { 2.6f, 1.5f, 0.42f, 0.30f };
    }

    Light CrearLuz(Vector3 direccion, Color colorLineal)
    {
        GameObject obj = new GameObject("LuzFinal");
        obj.transform.SetParent(transform, false);
        obj.transform.rotation = Quaternion.LookRotation(direccion);
        Light luz = obj.AddComponent<Light>();
        luz.type = LightType.Directional;
        luz.color = colorLineal.gamma;
        luz.intensity = 0f;
        luz.shadows = LightShadows.None;
        return luz;
    }

    void MontarSonido()
    {
        catalogo = GestorAudioJuego.AsegurarInstancia().Catalogo;
        fuenteGotas = CrearFuente();
        fuenteBoca = CrearFuente();
    }

    AudioSource CrearFuente()
    {
        AudioSource fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.spatialBlend = 0f;
        return fuente;
    }

    bool MontarOru()
    {
        GameObject modelo = Resources.Load<GameObject>(RECURSO_ORU);
        AnimationClip clip = null;
        foreach (AnimationClip c in Resources.LoadAll<AnimationClip>(RECURSO_ORU))
        {
            if (!c.name.StartsWith("__preview__")) clip = c;
        }
        if (modelo == null || clip == null) return false;

        Transform soporte = new GameObject("OruFinal").transform;
        soporte.SetParent(transform, false);
        GameObject oru = Instantiate(modelo, soporte);

        Animator animator = oru.GetComponent<Animator>();
        if (animator == null) animator = oru.AddComponent<Animator>();
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        // La animación se coloca a mano en cada frame para que pisadas, ondas y sonido vayan siempre juntos
        grafo = PlayableGraph.Create("OruFinal");
        grafo.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        animacion = AnimationClipPlayable.Create(grafo, clip);
        AnimationPlayableOutput.Create(grafo, "Oru", animator).SetSourcePlayable(animacion);
        grafo.Play();

        foreach (SkinnedMeshRenderer malla in oru.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            malla.updateWhenOffscreen = true;
        }
        foreach (Renderer r in oru.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materiales = r.sharedMaterials;
            for (int i = 0; i < materiales.Length; i++)
            {
                materiales[i] = CrearMaterialOru(materiales[i] != null ? materiales[i].name : "");
            }
            r.sharedMaterials = materiales;
        }

        // Cada ojo lleva una luz pequeña que tiñe de ámbar su cuenca
        foreach (string nombre in new[] { "OjoI", "OjoD" })
        {
            Transform ojo = BuscarHijo(oru.transform, nombre);
            if (ojo == null) continue;
            GameObject obj = new GameObject("LuzOjo");
            obj.transform.SetParent(ojo, false);
            Light luz = obj.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = ColorOjos.gamma;
            luz.range = 0.55f;
            luz.intensity = 0f;
            luz.shadows = LightShadows.None;
            lucesOjos.Add(luz);
        }

        return OrientarOru(soporte, oru.transform);
    }

    /// <summary>
    /// Gira, escala y coloca a Oru midiendo su propio recorrido: avanza hacia la derecha y se para en el centro.
    /// </summary>
    bool OrientarOru(Transform soporte, Transform oru)
    {
        Transform cadera = BuscarHijo(oru, "Cadera");
        if (cadera == null) return false;

        PonerPose(0f);
        Vector3 inicio = cadera.position;
        PonerPose(T_PARADA);
        Vector3 avance = cadera.position - inicio;
        avance.y = 0f;
        if (avance.magnitude < 0.001f) return false;

        soporte.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(avance, Vector3.right, Vector3.up), Vector3.up);
        soporte.localScale = Vector3.one * (AVANCE_CADERA / avance.magnitude);
        soporte.position += CaderaAlParar - cadera.position;
        return true;
    }

    static Transform BuscarHijo(Transform raiz, string nombre)
    {
        foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == nombre) return t;
        }
        return null;
    }

    void PonerPose(float t)
    {
        animacion.SetTime(t);
        grafo.Evaluate();
    }

    Material CrearMaterialLit(Color colorLineal, float suavidad, float metalico = 0f)
    {
        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.SetColor("_BaseColor", colorLineal.gamma);
        mat.SetFloat("_Smoothness", suavidad);
        mat.SetFloat("_Metallic", metalico);
        creados.Add(mat);
        return mat;
    }

    Material CrearMaterialOru(string nombre)
    {
        if (nombre.Contains("Escamas")) return CrearMaterialLit(new Color(0.045f, 0.042f, 0.038f), 0.45f);
        if (nombre.Contains("Garras")) return CrearMaterialLit(new Color(0.55f, 0.50f, 0.42f), 0.60f);
        if (nombre.Contains("Mascara")) return CrearMaterialLit(new Color(0.78f, 0.70f, 0.56f), 0.40f);
        if (nombre.Contains("Cordon")) return CrearMaterialLit(new Color(0.050f, 0.023f, 0.015f), 0.18f);
        if (nombre.Contains("Oscuro")) return CrearMaterialLit(new Color(0.012f, 0.011f, 0.015f), 0.50f, 0.85f);
        if (nombre.Contains("Espada_Hueso")) return CrearMaterialLit(new Color(0.694f, 0.645f, 0.527f), 0.48f);

        Material brillante = CrearMaterialLit(new Color(0.58f, 0.20f, 0.02f), 0.50f);
        brillante.EnableKeyword("_EMISSION");
        brillante.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        if (nombre.Contains("Latido") || nombre.Contains("Ambar"))
        {
            brillante.SetColor("_EmissionColor", new Color(1f, 0.30f, 0.03f) * 1.5f);
        }
        else
        {
            materialesOjos.Add(brillante); // "Material.001": los ojos, que se encienden al empezar
        }
        return brillante;
    }

    bool MontarAgua()
    {
        Shader shader = Resources.Load<Shader>(RECURSO_AGUA);
        if (shader == null) return false;

        materialAgua = new Material(shader);
        creados.Add(materialAgua);

        Vector4[] ondas = new Vector4[16];
        for (int i = 0; i < Pisadas.Length; i++)
        {
            ondas[i] = new Vector4(Pisadas[i].y, Pisadas[i].z, Pisadas[i].x, 1f);
        }
        ondas[Pisadas.Length] = new Vector4(0f, 0f, T_ABRE - 0.05f, 1.7f); // La boca sacude el agua al abrirse

        materialAgua.SetVectorArray("_Ondas", ondas);
        materialAgua.SetFloat("_NumOndas", Pisadas.Length + 1);
        materialAgua.SetTexture("_Reflejo", texturaReflejo);

        GameObject plano = GameObject.CreatePrimitive(PrimitiveType.Plane);
        plano.name = "AguaFinal";
        Destroy(plano.GetComponent<Collider>());
        plano.layer = CAPA_SIN_REFLEJO;
        plano.transform.SetParent(transform, false);
        plano.transform.localPosition = new Vector3(0f, 0f, -4f);
        plano.transform.localScale = new Vector3(4f, 1f, 3.5f);

        Renderer rend = plano.GetComponent<Renderer>();
        rend.sharedMaterial = materialAgua;
        rend.shadowCastingMode = ShadowCastingMode.Off;
        rend.receiveShadows = false;
        return true;
    }

    // =========================================================================
    // BOCA
    // =========================================================================

    void MontarBoca()
    {
        boca = new GameObject("Boca");
        boca.transform.SetParent(transform, false);

        materialDientes = CrearMaterialLit(Color.black, 0f);
        materialDientes.SetTexture("_BaseMap", CrearDegradadoDiente());
        materialDientes.SetFloat("_SpecularHighlights", 0f);
        materialDientes.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");

        int numero = 0;
        for (int f = 0; f < Filas.Length; f++)
        {
            FilaDientes fila = Filas[f];
            Mesh malla = CrearMallaDiente(fila.largo, fila.grosor * fila.largo);

            for (int k = 0; k < fila.cantidad; k++)
            {
                numero++;
                float angulo = 2f * Mathf.PI * (k + 0.5f * (f % 2) + 0.35f * (Azar(numero, 1) - 0.5f)) / fila.cantidad;

                GameObject obj = new GameObject("Diente");
                obj.layer = CAPA_SIN_REFLEJO;
                obj.transform.SetParent(boca.transform, false);
                obj.transform.localScale = Vector3.one * (1f + 0.16f * (Azar(numero, 2) - 0.5f));
                obj.AddComponent<MeshFilter>().sharedMesh = malla;
                MeshRenderer rend = obj.AddComponent<MeshRenderer>();
                rend.sharedMaterial = materialDientes;
                rend.shadowCastingMode = ShadowCastingMode.Off;
                rend.receiveShadows = false;

                dientes.Add(new Diente
                {
                    transform = obj.transform,
                    radial = new Vector3(Mathf.Cos(angulo), Mathf.Sin(angulo), 0f),
                    radio = fila.radio,
                    profundidad = fila.profundidad,
                    apertura = fila.apertura + 10f * (Azar(numero, 4) - 0.5f),
                    retraso = 0.10f * Azar(numero, 3)
                });
            }
        }

        boca.SetActive(false);
    }

    /// <summary>Número fijo entre 0 y 1 para cada diente: la boca es irregular, pero siempre la misma.</summary>
    static float Azar(int i, int k)
    {
        double x = System.Math.Sin(i * 12.9898 + k * 78.233) * 43758.5453;
        return (float)(x - System.Math.Floor(x));
    }

    Mesh CrearMallaDiente(float largo, float grosor)
    {
        const int tramos = 12;
        const int lados = 8;
        Vector3[] vertices = new Vector3[(tramos + 1) * lados];
        Vector2[] uvs = new Vector2[vertices.Length];
        int[] triangulos = new int[tramos * lados * 6];

        int v = 0;
        for (int i = 0; i <= tramos; i++)
        {
            float u = i / (float)tramos;
            float r = i < tramos ? Mathf.Pow(1f - u, 0.8f) * (1f - 0.25f * Mathf.Sin(Mathf.PI * u)) * grosor : 0f;
            float curva = 0.13f * (u * u - 0.35f * u) * largo; // Se arquea hacia el interior de la boca
            for (int j = 0; j < lados; j++)
            {
                float a = 2f * Mathf.PI * j / lados;
                vertices[v] = new Vector3(Mathf.Sin(a) * r, Mathf.Cos(a) * r + curva, u * largo);
                uvs[v] = new Vector2(0.5f, u);
                v++;
            }
        }

        int t = 0;
        for (int i = 0; i < tramos; i++)
        {
            for (int j = 0; j < lados; j++)
            {
                int a = i * lados + j;
                int b = i * lados + (j + 1) % lados;
                int c = a + lados;
                int d = b + lados;
                triangulos[t++] = a; triangulos[t++] = c; triangulos[t++] = b;
                triangulos[t++] = b; triangulos[t++] = c; triangulos[t++] = d;
            }
        }

        Mesh malla = new Mesh { name = "MallaDienteFinal" };
        malla.vertices = vertices;
        malla.uv = uvs;
        malla.triangles = triangulos;
        malla.RecalculateNormals();
        malla.RecalculateBounds();
        creados.Add(malla);
        return malla;
    }

    /// <summary>De negro en la raíz a marfil en la punta: así solo se ven los dientes, sin encías.</summary>
    Texture2D CrearDegradadoDiente()
    {
        const int alto = 64;
        Texture2D tex = new Texture2D(1, alto, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < alto; y++)
        {
            float g = Mathf.Pow(Mathf.Clamp01((y / (alto - 1f) - 0.10f) / 0.62f), 1.7f);
            tex.SetPixel(0, y, new Color(0.80f * g, 0.73f * g, 0.60f * g, 1f).gamma);
        }
        tex.Apply();
        creados.Add(tex);
        return tex;
    }

    // =========================================================================
    // ANIMACIÓN
    // =========================================================================

    void ActualizarEscena(float t)
    {
        PonerPose(t);
        ActualizarCamaras(t);

        float entrada = Suave(0.35f, 2.0f, t);
        for (int i = 0; i < luces.Length; i++)
        {
            luces[i].intensity = intensidades[i] * entrada;
        }

        // Los ojos se encienden antes que el resto del cuerpo
        float brilloOjos = Suave(0.05f, 0.9f, t);
        Color ojos = ColorOjos * (1.9f * brilloOjos);
        foreach (Light luz in lucesOjos)
        {
            luz.intensity = 0.05f * brilloOjos;
        }
        foreach (Material m in materialesOjos)
        {
            m.SetColor("_EmissionColor", ojos);
        }

        materialAgua.SetFloat("_Reloj", t);
        materialAgua.SetFloat("_Presencia", 1f - Suave(T_ABRE + 0.05f, T_ABRE + 0.55f, t));
        materialAgua.SetMatrix("_MatrizReflejo", camaraEspejo.projectionMatrix * camaraEspejo.worldToCameraMatrix);

        if (t >= T_ABRE) ActualizarBoca(t);
    }

    void ActualizarCamaras(float t)
    {
        float k = Suave(0f, T_ABRE, t);
        float altura = Mathf.Lerp(3.0f, 2.35f, k);
        float distancia = Mathf.Lerp(15.0f, 11.9f, k) - 0.9f * Suave(T_ABRE, T_CIERRA, t);

        // Los pies de Oru quedan un poco por debajo de la mitad de la pantalla
        float inclinacion = Mathf.Atan2(altura, distancia) * Mathf.Rad2Deg - camara.fieldOfView * 0.11f;

        camara.transform.SetPositionAndRotation(new Vector3(0f, altura, -distancia), Quaternion.Euler(inclinacion, 0f, 0f));
        camaraEspejo.transform.SetPositionAndRotation(new Vector3(0f, -altura, -distancia), Quaternion.Euler(-inclinacion, 0f, 0f));
        camaraEspejo.aspect = camara.aspect;
    }

    void ActualizarBoca(float t)
    {
        if (!boca.activeSelf) boca.SetActive(true);

        float abrir = Mathf.Clamp01((t - T_ABRE) / (T_ABIERTA - T_ABRE));
        float cerrar = Mathf.Clamp01((t - T_CIERRA) / (T_CERRADA - T_CIERRA));
        cerrar *= cerrar;

        // La boca nace al fondo, avanza hasta rodear a Oru y, al cerrarse, se abalanza sobre la cámara
        float fondo = Mathf.Lerp(4.6f, 1.2f, Salida(abrir)) - 4.6f * cerrar;
        float apertura = Salida(Mathf.Min(1f, abrir * 1.12f)) * (1f - cerrar)
                       + 0.02f * Mathf.Sin(t * 31f) * abrir * (1f - cerrar);

        float luz = Suave(0f, 0.35f, abrir);
        materialDientes.SetColor("_BaseColor", new Color(luz, luz, luz).gamma);

        foreach (Diente d in dientes)
        {
            float a = apertura < 0.98f
                ? Mathf.Clamp(apertura * (1f + d.retraso) - d.retraso, 0f, 1.05f)
                : apertura;
            float angulo = Mathf.LerpUnclamped(-2f, d.apertura, a) * Mathf.Deg2Rad;
            float seno = Mathf.Sin(angulo);
            float coseno = Mathf.Cos(angulo);

            // Cerrado apunta al centro; abierto, hacia la cámara
            Vector3 posicion = new Vector3(0f, 1.18f, fondo + d.profundidad * Mathf.LerpUnclamped(0.55f, 1f, a)) + d.radial * d.radio;
            Vector3 punta = -d.radial * coseno + Vector3.back * seno;
            Vector3 interior = -d.radial * seno - Vector3.back * coseno;
            d.transform.SetPositionAndRotation(posicion, Quaternion.LookRotation(punta, interior));
        }
    }

    void ReproducirSonidos(float t)
    {
        if (catalogo == null) return;

        while (siguientePisada < Pisadas.Length && t >= Pisadas[siguientePisada].x)
        {
            AudioClip gota = siguientePisada % 2 == 0 ? catalogo.finalGota1 : catalogo.finalGota2;
            if (gota != null)
            {
                fuenteGotas.pitch = Random.Range(0.94f, 1.07f);
                fuenteGotas.Sonar(gota, catalogo.volumenFinalGota);
            }
            siguientePisada++;
        }

        if (!bocaSono && t >= T_ABRE - 0.05f)
        {
            bocaSono = true;
            if (catalogo.finalBocaAbre != null) fuenteBoca.Sonar(catalogo.finalBocaAbre, catalogo.volumenFinalBoca);
        }

        // El clip empieza con 0,2 s de aire: el golpe suena justo cuando los dientes se juntan
        if (!mordiscoSono && t >= T_CIERRA)
        {
            mordiscoSono = true;
            fuenteBoca.Stop();
            if (catalogo.finalBocaCierra != null) fuenteBoca.Sonar(catalogo.finalBocaCierra, catalogo.volumenFinalBoca);
        }
    }

    static float Suave(float desde, float hasta, float x)
    {
        float t = Mathf.Clamp01((x - desde) / (hasta - desde));
        return t * t * (3f - 2f * t);
    }

    static float Salida(float u)
    {
        return 1f - (1f - u) * (1f - u) * (1f - u);
    }
}
