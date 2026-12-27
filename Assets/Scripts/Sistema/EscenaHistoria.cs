using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Escenas mudas entre capítulos. Cada una es una escena de Unity (Historia_1, Historia_3...) con un EscenaHistoria dentro;
/// lo que pasa en ella está en EscenaHistoriaActos.cs, un método por capítulo.
/// TarjetaCapitulo pregunta aquí antes de enseñar el título: si el capítulo tiene escena, se cuenta primero.
/// Pausa la salta. Cualquier otra tecla enseña cómo saltarla.
/// </summary>
public partial class EscenaHistoria : MonoBehaviour
{
    public static bool EnCurso { get; private set; }

    [Tooltip("Capítulo al que da paso")]
    public int capitulo = 1;
    public AudioClip musica;
    public float volumen = 0.34f;

    private static string titulo = "", destino = "";
    private static GameObject telon;

    private Camera camara;
    private Vector3 camSitio, camMira;
    private float camFov = 40f, temblor;
    private AudioSource fuente;
    private Image negro, barraArriba, barraAbajo;
    private Text aviso;
    private float fundido = 1f, avisoHasta = -1f, volumenAhora;
    private bool terminando;
    private readonly Dictionary<string, Transform> cosas = new Dictionary<string, Transform>();
    private readonly List<Object> creados = new List<Object>();
    private MaterialPropertyBlock bloque;

    private static readonly int Recuerdo = Shader.PropertyToID("_OruRecuerdo"), Brillo = Shader.PropertyToID("_Brillo"), Tinte = Shader.PropertyToID("_Tinte"), Disuelve = Shader.PropertyToID("_Disuelve"), Gris = Shader.PropertyToID("_Gris");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() { EnCurso = false; titulo = destino = ""; telon = null; }

    /// <summary>Si ese capítulo tiene escena, la carga y devuelve true. Al acabar sigue con el título del capítulo.</summary>
    public static bool Contar(int capitulo, string nombre, string escena)
    {
        string historia = "Historia_" + capitulo;
        if (EnCurso) return true;
        if (!Application.CanStreamedLevelBeLoaded(historia)) return false;
        EnCurso = true;
        titulo = nombre;
        destino = escena;
        telon = new GameObject("TelonHistoria");
        DontDestroyOnLoad(telon);
        telon.AddComponent<TelonHistoria>().Bajar(historia);
        return true;
    }

    // ---------------------------------------------------------------- Vida

    void Start()
    {
        EnCurso = true;
        Time.timeScale = 1f;
        if (destino == "")
        {
            // Abierta suelta en el Editor
            titulo = Progreso.NombreDe(capitulo);
            destino = Progreso.EscenaDe(capitulo);
        }
        bloque = new MaterialPropertyBlock();
        foreach (Transform t in GetComponentsInChildren<Transform>(true)) if (!cosas.ContainsKey(t.name)) cosas[t.name] = t;
        camara = Camera.main;
        MontarImagen();
        MontarTelon();
        fuente = gameObject.AddComponent<AudioSource>();
        fuente.clip = musica;
        fuente.loop = true;
        fuente.volume = 0f;
        Sonidos.Aplicar(fuente);
        if (musica != null) fuente.Play();
        Shader.SetGlobalVector(Recuerdo, Vector4.zero);
        if (telon != null) Destroy(telon);
        StartCoroutine(Contarla());
    }

    void OnDestroy()
    {
        Shader.SetGlobalVector(Recuerdo, Vector4.zero);
        foreach (Object o in creados) if (o != null) Destroy(o);
    }

    IEnumerator Contarla()
    {
        yield return Acto(capitulo);
        if (!terminando) StartCoroutine(Terminar(1.1f));
    }

    IEnumerator Terminar(float segundos)
    {
        terminando = true;
        float f0 = fundido, v0 = volumenAhora;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / segundos)
        {
            fundido = Mathf.Lerp(f0, 1f, t);
            volumenAhora = Mathf.Lerp(v0, 0f, t);
            yield return null;
        }
        fundido = 1f;
        volumenAhora = 0f;
        yield return null;
        EnCurso = false;
        string a = titulo, b = destino;
        titulo = destino = "";
        TarjetaCapitulo.MostrarSinHistoria(capitulo, a, b);
    }

    void Update()
    {
        if (!terminando)
        {
            volumenAhora = Mathf.MoveTowards(volumenAhora, 1f, Time.unscaledDeltaTime / 2.5f);
            if (Entrada.Pulsada(Accion.Pausa)) StartCoroutine(Terminar(0.5f));
            else if (Entrada.Cualquiera()) avisoHasta = Time.unscaledTime + 2.6f;
        }
        fuente.volume = volumen * volumenAhora * GestorAjustes.Musica;
        negro.color = new Color(0f, 0f, 0f, fundido);
        Color c = aviso.color;
        c.a = Mathf.MoveTowards(c.a, !terminando && Time.unscaledTime < avisoHasta ? 0.85f : 0f, Time.unscaledDeltaTime * 3f);
        aviso.color = c;
        temblor = Mathf.MoveTowards(temblor, 0f, Time.deltaTime * 0.9f);
    }

    void LateUpdate()
    {
        float t = Time.time, r = temblor * temblor;
        // Un poco de vaivén para que la cámara no parezca clavada
        Vector3 aire = new Vector3(Mathf.Sin(t * 0.43f), Mathf.Sin(t * 0.37f + 1f), 0f) * 0.05f, golpe = new Vector3(Mathf.Sin(t * 47f), Mathf.Sin(t * 53f + 2f), 0f) * 0.35f * r;
        camara.transform.position = camSitio + aire + golpe;
        camara.transform.rotation = Quaternion.LookRotation(camMira + golpe * 0.5f - camSitio, Vector3.up);
        camara.fieldOfView = camFov;
    }

    // ---------------------------------------------------------------- Montaje

    void MontarImagen()
    {
        camara.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        VolumeProfile p = ScriptableObject.CreateInstance<VolumeProfile>();
        creados.Add(p);
        Bloom b = p.Add<Bloom>(true);
        b.threshold.value = 0.95f; b.intensity.value = 0.8f; b.scatter.value = 0.65f;
        Vignette v = p.Add<Vignette>(true);
        v.intensity.value = 0.38f; v.smoothness.value = 0.5f;
        ColorAdjustments a = p.Add<ColorAdjustments>(true);
        a.postExposure.value = 0.15f;
        Volume vol = gameObject.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = p;
    }

    void MontarTelon()
    {
        GameObject g = new GameObject("Telon");
        g.transform.SetParent(transform, false);
        Canvas c = g.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 390;
        CanvasScaler e = g.AddComponent<CanvasScaler>();
        e.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        e.referenceResolution = new Vector2(1920f, 1080f);
        e.matchWidthOrHeight = 0.5f;
        barraArriba = MenuPrincipalController.CrearRect("BarraArriba", g.transform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -55f), new Vector2(0f, 110f)).AddComponent<Image>();
        barraAbajo = MenuPrincipalController.CrearRect("BarraAbajo", g.transform, Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, 55f), new Vector2(0f, 110f)).AddComponent<Image>();
        barraArriba.color = barraAbajo.color = Color.black;
        aviso = MenuPrincipalController.CrearRect("Aviso", g.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-330f, 55f), new Vector2(580f, 60f)).AddComponent<Text>();
        aviso.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        aviso.fontSize = 26;
        aviso.alignment = TextAnchor.MiddleRight;
        aviso.raycastTarget = false;
        aviso.color = new Color(1f, 0.94f, 0.82f, 0f);
        Textos.Poner(aviso, "{Pausa}: saltar la escena");
        negro = MenuPrincipalController.CrearRect("Negro", g.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).AddComponent<Image>();
        negro.color = Color.black;
        negro.raycastTarget = false;
    }

    // ---------------------------------------------------------------- Lo que usan los actos

    Transform C(string nombre)
    {
        if (cosas.TryGetValue(nombre, out Transform t)) return t;
        Debug.LogWarning("[Historia] falta " + nombre);
        cosas[nombre] = t = new GameObject(nombre).transform;
        t.SetParent(transform, false);
        return t;
    }

    void Ver(string nombre, bool si) { C(nombre).gameObject.SetActive(si); }

    void Luz(string nombre, float fuerza)
    {
        Light l = C(nombre).GetComponentInChildren<Light>(true);
        if (l != null) l.intensity = fuerza;
    }

    void Pintar(Transform t, int que, float valor)
    {
        foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true))
        {
            r.GetPropertyBlock(bloque);
            bloque.SetFloat(que, valor);
            r.SetPropertyBlock(bloque);
        }
    }

    /// <summary>El círculo donde se ve cómo era antes.</summary>
    void Abrir(Vector3 centro, float radio) { Shader.SetGlobalVector(Recuerdo, new Vector4(centro.x, centro.y, centro.z, radio)); }

    void Encuadre(Vector3 sitio, Vector3 mira, float fov) { camSitio = sitio; camMira = mira; camFov = fov; }

    void Mover(Vector3 sitio, Vector3 mira, float fov, float segundos) { StartCoroutine(MoverCamara(sitio, mira, fov, segundos)); }

    private int turnoCamara;
    IEnumerator MoverCamara(Vector3 sitio, Vector3 mira, float fov, float segundos)
    {
        int turno = ++turnoCamara;
        Vector3 s0 = camSitio, m0 = camMira;
        float f0 = camFov;
        for (float t = 0f; t < 1f && turno == turnoCamara; t += Time.deltaTime / segundos)
        {
            float k = Mathf.SmoothStep(0f, 1f, t);
            camSitio = Vector3.Lerp(s0, sitio, k);
            camMira = Vector3.Lerp(m0, mira, k);
            camFov = Mathf.Lerp(f0, fov, k);
            yield return null;
        }
        if (turno == turnoCamara) Encuadre(sitio, mira, fov);
    }

    IEnumerator Aclarar(float segundos) { yield return Durante(segundos, t => { if (!terminando) fundido = 1f - t; }); }
    IEnumerator Oscurecer(float segundos) { yield return Durante(segundos, t => { if (!terminando) fundido = t; }); }

    static WaitForSeconds Espera(float s) { return new WaitForSeconds(s); }
    static float Suave(float t) { return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t)); }

    static IEnumerator Durante(float segundos, System.Action<float> cada)
    {
        for (float t = 0f; t < segundos; t += Time.deltaTime)
        {
            cada(t / segundos);
            yield return null;
        }
        cada(1f);
    }

    static void Chispas(Vector3 p, Color c, int n, float v = 5f, float tam = 0.2f) { Efectos.Salpicar(p, c, n, v, tam, true); }

    /// <summary>Oru o El Penúltimo: anda, se para y mira, con las animaciones de siempre.</summary>
    class Actor
    {
        private static readonly int Corriendo = Animator.StringToHash("Corriendo"), EnAire = Animator.StringToHash("EnAire"), Caida = Animator.StringToHash("FMorision"), Tajo = Animator.StringToHash("Standing Melee Combo Attack Ver_ 3");
        public readonly Transform t;
        private readonly Animator a;
        private readonly EscenaHistoria e;
        private float mira = 1f, gira = 90f;

        public Actor(EscenaHistoria escena, string nombre, float hacia)
        {
            e = escena;
            t = escena.C(nombre);
            a = t.GetComponentInChildren<Animator>(true);
            a.applyRootMotion = false;
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            mira = hacia;
            gira = 90f * hacia;
            Girar();
            e.StartCoroutine(Vivir());
        }

        void Girar() { a.transform.localRotation = Quaternion.Euler(0f, gira, 0f); }

        IEnumerator Vivir()
        {
            while (true)
            {
                gira = Mathf.MoveTowards(gira, 90f * mira, 460f * Time.deltaTime);
                Girar();
                yield return null;
            }
        }

        public Vector3 Pecho => t.position + Vector3.up * 1.1f * t.localScale.y;
        /// <summary>1 derecha, -1 izquierda, 0 a la cámara (con decimales, de medio lado).</summary>
        public void Mirar(float hacia) { mira = hacia == 0f ? 2f : hacia; }
        public void Quieto(bool si) { a.speed = si ? 0f : 1f; }
        public void Tajar() { a.CrossFadeInFixedTime(Tajo, 0.05f); }
        public void Aire(bool si) { a.SetBool(EnAire, si); }

        public IEnumerator Andar(float x, float v = 2.6f)
        {
            mira = Mathf.Sign(x - t.position.x);
            a.SetBool(Corriendo, true);
            a.speed = Mathf.Clamp(v / 5.4f, 0.45f, 1.2f);
            while (Mathf.Abs(x - t.position.x) > 0.02f)
            {
                t.position = new Vector3(Mathf.MoveTowards(t.position.x, x, v * Time.deltaTime), t.position.y, t.position.z);
                yield return null;
            }
            a.SetBool(Corriendo, false);
            a.speed = 1f;
        }

        /// <summary>k = 0 de pie, 1 en el suelo. Sirve para caerse y para levantarse.</summary>
        public IEnumerator Tumbarse(float de, float a1, float segundos)
        {
            a.speed = 0f;
            yield return Durante(segundos, u => a.Play(Caida, 0, Mathf.Clamp(Mathf.Lerp(de, a1, Suave(u)), 0f, 0.98f)));
            if (a1 > 0.01f) yield break;
            a.speed = 1f;
            a.CrossFadeInFixedTime("Idle", 0.25f);
        }

        public IEnumerator Saltar(Vector3 hasta, float alto, float segundos)
        {
            Vector3 p = t.position;
            mira = Mathf.Abs(hasta.x - p.x) > 0.1f ? Mathf.Sign(hasta.x - p.x) : mira;
            a.SetBool(EnAire, true);
            yield return Durante(segundos, u => t.position = Vector3.Lerp(p, hasta, u) + Vector3.up * (alto * 4f * u * (1f - u)));
            a.SetBool(EnAire, false);
            Efectos.PolvoAterrizaje(t.position, 5f);
        }
    }

    /// <summary>El gusano visto desde fuera: sigue una curva con todo el cuerpo detrás.</summary>
    class Gusano
    {
        private readonly Transform cabeza;
        private readonly Transform[] tramos, petalos;
        private readonly Cadena cuerpo;
        public Vector3 pc, dir = Vector3.up;
        public float boca = 0.2f;
        private readonly float talla;

        public Gusano(EscenaHistoria e)
        {
            Transform raiz = e.C("Gusano");
            cabeza = raiz.Find("Cabeza");
            talla = cabeza.localScale.x;
            List<Transform> l = new List<Transform>(), p = new List<Transform>();
            foreach (Transform t in raiz) if (t.name.StartsWith("Tramo")) l.Add(t);
            foreach (Transform t in cabeza.GetComponentsInChildren<Transform>()) if (t.name == "Petalo") p.Add(t);
            tramos = l.ToArray();
            petalos = p.ToArray();
            cuerpo = new Cadena(tramos.Length * 1.55f * talla + 6f);
        }

        public void Poner(Vector3 p, Vector3 haciaCola)
        {
            pc = p;
            cuerpo.Reiniciar(p, haciaCola);
            dir = -haciaCola.normalized;
            Colocar();
        }

        void Colocar()
        {
            cabeza.position = pc;
            if (dir.sqrMagnitude > 0.01f) Cadena.Orientar(cabeza, dir, Mathf.Abs(dir.y) > 0.92f ? new Vector3(-dir.y * 0.4f, 0.2f, 0.05f) : Vector3.up + Vector3.forward * 0.001f, 20f);
            for (int i = 0; i < petalos.Length; i++) petalos[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-34f, 50f, boca) + Mathf.Sin(Time.time * 3f + i * 1.6f) * 4f);
            cuerpo.Colocar(tramos, 2.2f * talla, 1.55f * talla, Vector3.up);
        }

        public IEnumerator Seguir(float velocidad, System.Action<float> cada, params Vector3[] p)
        {
            float u = 0f, fin = p.Length - 1.001f;
            while (u < fin)
            {
                float queda = velocidad * Time.deltaTime;
                for (int k = 0; k < 16 && queda > 0f && u < fin; k++)
                {
                    float du = 0.02f;
                    Vector3 q = Cadena.Curva(p, Mathf.Min(fin, u + du));
                    float l = (q - pc).magnitude;
                    if (l > queda) { q = Vector3.Lerp(pc, q, queda / l); du *= queda / l; l = queda; }
                    if (l > 0.0001f) dir = Vector3.Slerp(dir, (q - pc).normalized, 0.35f);
                    pc = q;
                    u += du;
                    queda -= Mathf.Max(l, 0.0001f);
                    cuerpo.Avanzar(pc);
                }
                Colocar();
                cada?.Invoke(u / fin);
                yield return null;
            }
        }
    }
}

/// <summary>Funde a negro sobre lo que haya y carga la escena de la historia, que lo quita al empezar.</summary>
public class TelonHistoria : MonoBehaviour
{
    public void Bajar(string escena)
    {
        Canvas c = gameObject.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 395;
        Image i = MenuPrincipalController.CrearRect("Negro", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).AddComponent<Image>();
        i.color = Color.clear;
        StartCoroutine(Fundir(i, escena));
    }

    IEnumerator Fundir(Image i, string escena)
    {
        for (float t = 0f; t < 1f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f) / 0.6f)
        {
            i.color = new Color(0f, 0f, 0f, t);
            yield return null;
        }
        i.color = Color.black;
        SceneManager.LoadScene(escena);
    }
}
