using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Viste cada nivel al cargarlo, sin tocar las escenas: hierba, rocas, setas, cactus, huesos y cristales
/// repartidos por el suelo, partículas en el aire, luz de los cristales en la cueva y el fondo de los agujeros.
/// El reparto usa siempre la misma semilla, así que el nivel se ve igual en cada partida.
/// Nada de lo que coloca tiene colisión: es solo decorado.
/// Las piezas salen de Resources/PiezasDecorado.fbx y se dibujan con el shader Oru/Decorado.
/// Los niveles del capítulo 2 están en AmbienteCapitulo2.cs.
/// </summary>
public partial class AmbienteNivel : MonoBehaviour
{
    private const float PLANO_JUEGO = 0.5f;
    private const float ANCHO_TROZO = 14f;

    /// <summary>Un tipo de pieza: qué mallas usa, cuántas por metro y en qué franja de profundidad.</summary>
    private struct Siembra
    {
        public string[] mallas;
        public float porMetro, zMin, zMax, escalaMin, escalaMax, giroMax, corros;
        public bool sombra;

        public Siembra(string mallas, float porMetro, float zMin, float zMax, float escalaMin, float escalaMax,
            bool sombra = false, float giroMax = 180f, float corros = 0f)
        {
            this.mallas = mallas.Split(' ');
            this.porMetro = porMetro;
            this.zMin = zMin;
            this.zMax = zMax;
            this.escalaMin = escalaMin;
            this.escalaMax = escalaMax;
            this.sombra = sombra;
            this.giroMax = giroMax;
            this.corros = corros;
        }
    }

    private readonly Dictionary<string, Mesh> piezas = new Dictionary<string, Mesh>();
    private readonly Dictionary<long, List<CombineInstance>> trozos = new Dictionary<long, List<CombineInstance>>();
    private readonly List<Object> creados = new List<Object>();
    private readonly List<Bounds> ocupado = new List<Bounds>();
    private readonly List<Renderer> suelos = new List<Renderer>();

    private Transform jugador;
    private Transform camara;
    private Transform particulas;
    private Transform luzJugador;
    private Material materialDecorado;
    private static readonly int PasoOru = Shader.PropertyToID("_OruPaso");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InicializarAlArrancar()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
        AlCargarEscena(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        bool conFicha = NivelCapitulo.Actual != null && NivelCapitulo.Actual.ambiente != NivelCapitulo.Ambiente.Ninguno;
        if (!conFicha && escena.name != "Nivel1" && escena.name != "Nivel2" && escena.name != "Nivel3") return;
        if (FindAnyObjectByType<AmbienteNivel>() != null) return;
        new GameObject("AmbienteNivel").AddComponent<AmbienteNivel>();
    }

    void Start()
    {
        Camera cam = Camera.main;
        GameObject oru = GameObject.FindGameObjectWithTag("Player");
        Shader shader = Resources.Load<Shader>("Decorado");
        if (cam == null || oru == null || shader == null) return;

        camara = cam.transform;
        jugador = oru.transform;
        foreach (Mesh m in Resources.LoadAll<Mesh>("PiezasDecorado")) piezas[m.name] = m;

        materialDecorado = new Material(shader);
        creados.Add(materialDecorado);

        Random.State azarPrevio = Random.state;
        Random.InitState(20261226);
        BuscarSuelosYObstaculos();

        switch (gameObject.scene.name)
        {
            case "Nivel1": VestirPradera(cam); break;
            case "Nivel2": VestirDesierto(cam); break;
            case "Nivel3": VestirCueva(cam); break;
            default: if (NivelCapitulo.Actual != null) VestirCapitulo2(cam, NivelCapitulo.Actual.ambiente); break;
        }

        MontarTrozos();
        Random.state = azarPrevio;
    }

    void LateUpdate()
    {
        if (jugador == null || camara == null) return;
        LatirDeFondo();
        Shader.SetGlobalVector(PasoOru, jugador.position);
        if (particulas != null) particulas.position = new Vector3(camara.position.x, camara.position.y, 0f);
        if (luzJugador != null) luzJugador.position = jugador.position + new Vector3(0f, 1.9f, -2.6f);
    }

    void OnDestroy()
    {
        if (lateSolo) Shader.SetGlobalFloat(Latido, 0f);
        foreach (Object o in creados)
        {
            if (o != null) Destroy(o);
        }
    }

    // ---------------------------------------------------------------- Niveles

    void VestirPradera(Camera cam)
    {
        Color fondo = new Color(0.03f, 0.06f, 0.045f);
        PrepararCamara(cam, fondo);
        PrepararMaterial(new Color(0.92f, 1f, 0.88f), 0.35f, 1.1f, fondo, 0.85f, 0.6f);

        Sembrar(
            new Siembra("hierba_1 hierba_2 hierba_3", 5.5f, 1.5f, 3.9f, 0.9f, 1.8f, corros: 0.33f),
            new Siembra("hierba_3 hierba_ancha", 1.6f, -0.9f, 1.4f, 0.45f, 0.75f, corros: 0.45f),
            new Siembra("hierba_1 hierba_2 hierba_ancha", 2.6f, -3.9f, -1.2f, 0.8f, 1.35f, corros: 0.4f),
            new Siembra("helecho_1 helecho_2", 0.65f, 2f, 3.8f, 1f, 2.1f, corros: 0.3f),
            new Siembra("helecho_2", 0.10f, -3.9f, -2.8f, 0.8f, 1.1f),
            new Siembra("flor_1 flor_2", 0.14f, 2.3f, 3.8f, 1f, 1.6f),
            new Siembra("seta_1", 0.16f, 1.9f, 3.6f, 0.6f, 1.3f, true, corros: 0.4f),
            new Siembra("roca_bosque_1 roca_bosque_2 roca_bosque_3", 0.17f, 2.1f, 3.8f, 0.5f, 1.2f, true),
            new Siembra("roca_bosque_1 roca_bosque_3", 0.05f, -3.6f, -2.4f, 0.4f, 0.75f, true));
        ColgarLianas();

        // Luciérnagas
        ParticleSystem p = CrearParticulas("Luciernagas", 46, 26, new Vector3(26f, 8f, 5f), new Vector3(0f, -1f, 1.5f),
            new Color(0.95f, 1f, 0.45f), 0.07f, 0.15f, 4f, 8f, true, 2.4f);
        ParticleSystem.NoiseModule ruido = p.noise;
        ruido.enabled = true;
        ruido.strength = 0.7f;
        ruido.frequency = 0.35f;
    }

    void VestirDesierto(Camera cam)
    {
        Color fondo = new Color(0.33f, 0.29f, 0.24f);
        PrepararCamara(cam, new Color(0.518f, 0.494f, 0.427f));
        PrepararMaterial(new Color(1f, 0.97f, 0.92f), 0.6f, 1f, fondo, 0.5f, 0.45f);

        Sembrar(
            new Siembra("hierba_seca_1 hierba_seca_2", 1.5f, 1.5f, 3.9f, 0.8f, 1.5f, corros: 0.5f),
            new Siembra("hierba_seca_1 hierba_seca_2", 0.8f, -3.9f, -1.3f, 0.7f, 1.3f, corros: 0.5f),
            new Siembra("roca_desierto_1 roca_desierto_2 roca_desierto_3", 0.24f, 2f, 3.8f, 0.4f, 1.15f, true),
            new Siembra("roca_desierto_1 roca_desierto_3", 0.12f, -3.8f, -1.8f, 0.35f, 0.7f, true),
            new Siembra("cactus_1 cactus_2", 0.10f, 2.4f, 3.7f, 0.9f, 1.4f, true, 30f),
            new Siembra("arbusto_seco", 0.14f, 1.9f, 3.7f, 0.8f, 1.4f, true),
            new Siembra("arbusto_seco", 0.04f, -3.8f, -2.8f, 0.6f, 0.9f, true),
            new Siembra("costillas", 0.035f, 2.3f, 3.1f, 0.9f, 1.3f, true, 25f),
            new Siembra("craneo", 0.03f, 2f, 3.2f, 0.8f, 1.2f, true, 60f),
            new Siembra("losa_desierto", 0.13f, 1.8f, 3.6f, 0.7f, 1.4f, true));
        CerrarAgujeros();
        CrearAcabado(1.05f, 0.22f, 0.18f, 0.12f);

        // Arena que arrastra el viento a ras de suelo y una neblina de polvo más arriba
        ParticleSystem arena = CrearParticulas("Arena", 170, 75, new Vector3(30f, 5f, 6f), new Vector3(3f, -2f, 0f),
            new Color(0.93f, 0.82f, 0.62f, 0.5f), 0.025f, 0.06f, 1.6f, 3f, false, 1f);
        Viento(arena, -7.5f, -4f);
        ParticleSystemRenderer dibujo = arena.GetComponent<ParticleSystemRenderer>();
        dibujo.renderMode = ParticleSystemRenderMode.Stretch;
        dibujo.velocityScale = 0.05f;
        dibujo.lengthScale = 1.5f;

        ParticleSystem polvo = CrearParticulas("NieblaDePolvo", 18, 3, new Vector3(34f, 2.5f, 3f), new Vector3(4f, -3f, 2f),
            new Color(0.86f, 0.76f, 0.6f, 0.13f), 3f, 6f, 5f, 8f, false, 1f);
        Viento(polvo, -2.6f, -1.4f);
    }

    void VestirCueva(Camera cam)
    {
        Color fondo = new Color(0.03f, 0.04f, 0.075f);
        PrepararCamara(cam, new Color(0.005f, 0.006f, 0.012f));
        PrepararMaterial(new Color(1f, 1f, 1.05f), 0.06f, 1.5f, fondo, 0.85f, 0.5f);

        Sembrar(
            new Siembra("roca_cueva_1 roca_cueva_2 roca_cueva_3", 0.42f, 2f, 3.9f, 0.5f, 1.3f, true),
            new Siembra("roca_cueva_1 roca_cueva_3", 0.12f, -3.8f, -2f, 0.35f, 0.7f, true),
            new Siembra("losa_cueva", 0.18f, 1.9f, 3.7f, 0.7f, 1.5f, true),
            new Siembra("seta_2 seta_1", 0.34f, 1.8f, 3.8f, 0.5f, 1.15f, true, corros: 0.45f),
            new Siembra("seta_1", 0.06f, -3.8f, -2.8f, 0.4f, 0.65f, true),
            new Siembra("cristal_4 cristal_2", 0.22f, 1.8f, 3.8f, 0.5f, 1f),
            new Siembra("cristal_4", 0.07f, -3.8f, -2.6f, 0.6f, 1f));
        SembrarCristalesConLuz();
        CrearAcabado(0.95f, 0.65f, 0.28f, 0.3f);

        // Claridad suave alrededor de Oru para que siempre se le distinga
        luzJugador = CrearLuz(new Color(1f, 0.9f, 0.76f), 7f, 7.5f, Vector3.zero).transform;

        ParticleSystem polvo = CrearParticulas("PolvoEnElAire", 80, 14, new Vector3(26f, 9f, 5f), new Vector3(0f, -0.5f, 0.5f),
            new Color(0.62f, 0.78f, 1f, 0.75f), 0.025f, 0.075f, 5f, 9f, true, 1.3f);
        ParticleSystem.NoiseModule ruido = polvo.noise;
        ruido.enabled = true;
        ruido.strength = 0.22f;
        ruido.frequency = 0.25f;
    }

    // ---------------------------------------------------------------- Terreno

    void BuscarSuelosYObstaculos()
    {
        foreach (GameObject s in GameObject.FindGameObjectsWithTag("Suelo"))
        {
            Renderer r = s.GetComponent<Renderer>();
            if (r != null && r.bounds.size.z > 12f) suelos.Add(r);
        }
        suelos.Sort((a, b) => a.bounds.min.x.CompareTo(b.bounds.min.x));

        // Todo lo que se apoya en el suelo (bloques, cajas, bandera) deja su hueco libre de decorado
        foreach (Collider c in FindObjectsByType<Collider>())
        {
            Renderer r = c.GetComponent<Renderer>();
            if (r != null && suelos.Contains(r)) continue;
            if (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic) continue;
            if (c.bounds.size.x > 25f || c.bounds.min.y > 1.4f) continue;
            Bounds b = c.bounds;
            b.Expand(0.5f);
            ocupado.Add(b);
        }
    }

    bool Libre(float x, float z)
    {
        foreach (Bounds b in ocupado)
        {
            if (x > b.min.x && x < b.max.x && z > b.min.z && z < b.max.z) return false;
        }
        return true;
    }

    void Sembrar(params Siembra[] siembras)
    {
        for (int i = 0; i < siembras.Length; i++)
        {
            Siembra s = siembras[i];
            foreach (Renderer suelo in suelos)
            {
                Bounds b = suelo.bounds;
                float largo = b.size.x - 0.9f;
                int cuantas = Mathf.RoundToInt(largo * s.porMetro);
                for (int k = 0; k < cuantas; k++)
                {
                    float x = b.min.x + 0.45f + Random.value * largo;
                    float z = Random.Range(s.zMin, s.zMax);
                    string nombre = s.mallas[Random.Range(0, s.mallas.Length)];
                    float escala = Random.Range(s.escalaMin, s.escalaMax);
                    float giro = Random.Range(-s.giroMax, s.giroMax);

                    // Agrupadas en corros, con claros entre medias
                    if (s.corros > 0f && Mathf.PerlinNoise(x * 0.33f + i * 17.3f, z * 0.3f + 5f) < s.corros) continue;
                    if (!Libre(x, z)) continue;
                    Poner(nombre, new Vector3(x, b.max.y, z), giro, escala, s.sombra);
                }
            }
        }
    }

    void Poner(string nombre, Vector3 sitio, float giro, float escala, bool sombra)
    {
        if (!piezas.TryGetValue(nombre, out Mesh malla)) return;

        long clave = Mathf.FloorToInt(sitio.x / ANCHO_TROZO) * 2L + (sombra ? 1 : 0);
        if (!trozos.TryGetValue(clave, out List<CombineInstance> lista))
        {
            lista = new List<CombineInstance>();
            trozos[clave] = lista;
        }
        lista.Add(new CombineInstance
        {
            mesh = malla,
            transform = Matrix4x4.TRS(sitio, Quaternion.Euler(0f, giro, 0f), Vector3.one * escala)
        });
    }

    /// <summary>Junta las piezas por tramos: cientos de matas se dibujan de una vez.</summary>
    void MontarTrozos()
    {
        foreach (KeyValuePair<long, List<CombineInstance>> par in trozos)
        {
            Mesh malla = new Mesh { name = "Decorado_" + par.Key, indexFormat = IndexFormat.UInt32 };
            malla.CombineMeshes(par.Value.ToArray(), true, true);
            creados.Add(malla);

            GameObject obj = new GameObject(malla.name);
            obj.transform.SetParent(transform, false);
            obj.AddComponent<MeshFilter>().sharedMesh = malla;
            MeshRenderer r = obj.AddComponent<MeshRenderer>();
            r.sharedMaterial = materialDecorado;
            r.shadowCastingMode = (par.Key & 1) != 0 ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }
        trozos.Clear();
    }

    void ColgarLianas()
    {
        foreach (EsteticaObstaculoPradera bloque in FindObjectsByType<EsteticaObstaculoPradera>())
        {
            Renderer r = bloque.GetComponent<Renderer>();
            if (r == null || bloque.name == "CapaCesped" || r.bounds.min.y < 2.2f) continue;

            Bounds b = r.bounds;
            int cuantas = Mathf.Max(1, Mathf.RoundToInt(b.size.x * 0.6f));
            for (int i = 0; i < cuantas; i++)
            {
                float x = Random.Range(b.min.x + 0.2f, b.max.x - 0.2f);
                float z = Random.Range(b.center.z, b.max.z - 0.1f);
                Poner(Random.value < 0.5f ? "liana_1" : "liana_2", new Vector3(x, b.min.y + 0.04f, z), Random.Range(-60f, 60f), Random.Range(0.7f, 1.2f), false);
            }
        }
    }

    /// <summary>Pared al fondo y suelo negro en cada agujero: sin ellos se veía el fondo cortado por debajo.</summary>
    void CerrarAgujeros()
    {
        for (int i = 0; i + 1 < suelos.Count; i++)
        {
            Bounds a = suelos[i].bounds, b = suelos[i + 1].bounds;
            float ancho = b.min.x - a.max.x;
            if (ancho < 0.5f) continue;

            float centro = (a.max.x + b.min.x) * 0.5f, arriba = a.max.y, detras = a.max.z;
            Material tierra = suelos[i].sharedMaterial;
            CrearCubo("ParedAgujero", new Vector3(centro, arriba - 12f, detras - 0.55f), new Vector3(ancho + 0.02f, 24f, 1.1f), tierra);

            Material negro = new Material(tierra);
            negro.SetColor("_TopeColor", Color.black);
            negro.SetColor("_LadoColor", Color.black);
            negro.SetColor("_FondoColor", Color.black);
            creados.Add(negro);
            CrearCubo("FondoAgujero", new Vector3(centro, arriba - 11f, (a.min.z + detras) * 0.5f), new Vector3(ancho + 0.02f, 1f, a.size.z), negro);

            // Un par de piedras asomadas al borde
            Poner("roca_desierto_3", new Vector3(a.max.x - 0.35f, arriba - 0.03f, detras - 1.6f), Random.Range(0f, 180f), 0.8f, true);
            Poner("roca_desierto_1", new Vector3(b.min.x + 0.45f, arriba - 0.03f, detras - 1.2f), Random.Range(0f, 180f), 0.7f, true);
        }
    }

    void CrearCubo(string nombre, Vector3 sitio, Vector3 medida, Material material)
    {
        GameObject cubo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cubo.name = nombre;
        cubo.transform.SetParent(transform, false);
        cubo.transform.position = sitio;
        cubo.transform.localScale = medida;
        Collider c = cubo.GetComponent<Collider>();
        c.enabled = false;
        Destroy(c);
        cubo.GetComponent<Renderer>().sharedMaterial = material;
    }

    void SembrarCristalesConLuz()
    {
        Color[] colores = { new Color(0.32f, 0.72f, 1f), new Color(0.58f, 0.42f, 1f), new Color(0.24f, 0.8f, 1f) };
        string[] grandes = { "cristal_1", "cristal_2", "cristal_3" };
        float[] escalas = { 1.35f, 1.8f, 1.05f };
        Material halo = Efectos.CrearMaterialParticula(1f, 1f);
        creados.Add(halo);

        int turno = 0;
        foreach (Renderer suelo in suelos)
        {
            Bounds b = suelo.bounds;
            for (float x = b.min.x + 5f; x < b.max.x - 4f; x += Random.Range(7.5f, 10.5f))
            {
                float z = Random.Range(2.7f, 3.4f);
                if (!Libre(x, z)) continue;

                int tipo = turno++ % 3;
                Vector3 pie = new Vector3(x, b.max.y, z);
                Poner(grandes[tipo], pie, Random.Range(-180f, 180f), escalas[tipo] * Random.Range(0.85f, 1.2f), true);
                Poner("cristal_4", pie + new Vector3(Random.Range(0.6f, 1f), 0f, -0.4f), Random.Range(-180f, 180f), 1.3f, false);
                Poner("cristal_4", pie + new Vector3(-Random.Range(0.5f, 0.9f), 0f, 0.1f), Random.Range(-180f, 180f), 1f, false);

                CrearLuz(colores[tipo], 26f, 9f, pie + new Vector3(0f, 1.3f, -1.1f));

                // Resplandor sobre la pared del fondo
                GameObject resplandor = GameObject.CreatePrimitive(PrimitiveType.Quad);
                resplandor.name = "Resplandor";
                Collider c = resplandor.GetComponent<Collider>();
                c.enabled = false;
                Destroy(c);
                resplandor.transform.SetParent(transform, false);
                resplandor.transform.position = new Vector3(x, b.max.y + 1.6f, 4.05f);
                resplandor.transform.localScale = new Vector3(19f, 14f, 1f);
                MeshRenderer r = resplandor.GetComponent<MeshRenderer>();
                Material m = new Material(halo);
                m.SetColor("_Color", colores[tipo] * 0.26f);
                creados.Add(m);
                r.sharedMaterial = m;
                r.shadowCastingMode = ShadowCastingMode.Off;
                Mesh malla = Instantiate(resplandor.GetComponent<MeshFilter>().sharedMesh);
                malla.colors = new[] { Color.white, Color.white, Color.white, Color.white };
                creados.Add(malla);
                resplandor.GetComponent<MeshFilter>().sharedMesh = malla;
            }
        }
    }

    Light CrearLuz(Color color, float intensidad, float alcance, Vector3 sitio)
    {
        GameObject obj = new GameObject("Luz");
        obj.transform.SetParent(transform, false);
        obj.transform.position = sitio;
        Light luz = obj.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = color;
        luz.intensity = intensidad;
        luz.range = alcance;
        luz.shadows = LightShadows.None;
        return luz;
    }

    // ---------------------------------------------------------------- Imagen

    void PrepararCamara(Camera cam, Color fondo)
    {
        // Un color liso a juego con el fondo en lugar del cielo azul de Unity
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = fondo;
    }

    void PrepararMaterial(Color tinte, float viento, float brillo, Color fondo, float frente, float lejos)
    {
        materialDecorado.SetColor("_Tinte", tinte);
        materialDecorado.SetFloat("_Viento", viento);
        materialDecorado.SetFloat("_Brillo", brillo);
        materialDecorado.SetColor("_FondoColor", fondo);
        materialDecorado.SetFloat("_FrenteFuerza", frente);
        materialDecorado.SetFloat("_FondoFuerza", lejos);
    }

    /// <summary>Resplandor y esquinas oscurecidas. El Nivel 1 ya trae los suyos en la escena.</summary>
    void CrearAcabado(float umbral, float resplandor, float esquinas, float exposicion)
    {
        if (FindAnyObjectByType<Volume>() != null) return;
        Camera.main.GetUniversalAdditionalCameraData().renderPostProcessing = true;

        VolumeProfile perfil = ScriptableObject.CreateInstance<VolumeProfile>();
        creados.Add(perfil);
        Bloom bloom = perfil.Add<Bloom>(true);
        bloom.threshold.value = umbral;
        bloom.intensity.value = resplandor;
        bloom.scatter.value = 0.65f;
        Vignette vineta = perfil.Add<Vignette>(true);
        vineta.intensity.value = esquinas;
        vineta.smoothness.value = 0.45f;
        ColorAdjustments ajuste = perfil.Add<ColorAdjustments>(true);
        ajuste.postExposure.value = exposicion;

        Volume volumen = gameObject.AddComponent<Volume>();
        volumen.isGlobal = true;
        volumen.sharedProfile = perfil;
    }

    ParticleSystem CrearParticulas(string nombre, int maximo, float porSegundo, Vector3 caja, Vector3 centro, Color color,
        float tamMin, float tamMax, float vidaMin, float vidaMax, bool sumaLuz, float intensidad)
    {
        if (particulas == null)
        {
            particulas = new GameObject("Aire").transform;
            particulas.SetParent(transform, false);
            particulas.position = new Vector3(camara.position.x, camara.position.y, 0f);
        }

        GameObject obj = new GameObject(nombre);
        obj.SetActive(false);
        obj.transform.SetParent(particulas, false);
        ParticleSystem p = obj.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule main = p.main;
        main.loop = true;
        main.prewarm = true;
        main.duration = 6f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = maximo;
        main.startLifetime = new ParticleSystem.MinMaxCurve(vidaMin, vidaMax);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(tamMin, tamMax);
        main.startColor = color;

        ParticleSystem.EmissionModule emision = p.emission;
        emision.rateOverTime = porSegundo;

        ParticleSystem.ShapeModule forma = p.shape;
        forma.shapeType = ParticleSystemShapeType.Box;
        forma.scale = caja;
        forma.position = centro;

        // Aparecen y se apagan poco a poco
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0.7f, 0.7f), new GradientAlphaKey(0f, 1f) });
        ParticleSystem.ColorOverLifetimeModule apagado = p.colorOverLifetime;
        apagado.enabled = true;
        apagado.color = g;

        Material m = Efectos.CrearMaterialParticula(sumaLuz ? 1f : 0f, intensidad);
        creados.Add(m);
        ParticleSystemRenderer r = obj.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.maxParticleSize = 1f;

        obj.SetActive(true);
        return p;
    }

    static void Viento(ParticleSystem p, float min, float max)
    {
        ParticleSystem.VelocityOverLifetimeModule v = p.velocityOverLifetime;
        v.enabled = true;
        v.space = ParticleSystemSimulationSpace.World;
        v.x = new ParticleSystem.MinMaxCurve(min, max);
        v.y = new ParticleSystem.MinMaxCurve(-0.15f, 0.35f);
        v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
    }
}
