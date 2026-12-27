using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// El Gusano, final del capítulo 2: su corazón, con un ojo que no pierde de vista a Oru y tres arterias.
/// Cada una se corta con lo que se aprendió en un nivel: la roja clavándose en ella, la verde con el golpe en picado
/// y la violeta a oscuras, cuando el latido la enciende. Con cada una cambia la pelea.
/// Al cortar la última tose y hay que correr hasta la boca con la garganta cerrándose detrás.
/// </summary>
[DefaultExecutionOrder(60)]
public class CorazonGusano : JefeSala
{
    [System.Serializable]
    public class Arteria
    {
        public string nombre;
        public Transform tramo;
        public Transform marca;
        public Transform munon;
        [Tooltip("Zona que hay que alcanzar")]
        public Collider zona;
        public Color color;
        [HideInInspector] public int golpes;
        [HideInInspector] public bool cortada;
        [HideInInspector] public Vector3 sitio;
        [HideInInspector] public Quaternion giro;
        [HideInInspector] public Renderer dibujoMarca;
    }

    [Header("Partes")]
    public SkinnedMeshRenderer corazon;
    public Transform ojo, parpadoSup, parpadoInf;
    public Arteria[] arterias = new Arteria[3];
    public Light luz;
    public int golpesPorArteria = 3;

    [Header("Lo que lanza")]
    public GameObject onda;
    public GameObject pincho;
    public GameObject gota;
    public GameObject sanguijuela;
    public GameObject polilla;

    [Header("Fase verde y fase violeta")]
    public GameObject burbujas;
    public GameObject placas;
    public LatidoCorazon latido;

    [Header("Huida")]
    public MuroGarganta muro;

    private float cierre = 1f, cierreQuiere = 1f, pulso, tiembla, brilloMarca;
    private int fase = -1;
    private Quaternion giroOjo, giroSup, giroInf;
    private Vector3 sitioCorazon;
    private ClavarEspada clavar;
    private float agarrado;
    private readonly List<GameObject> bichos = new List<GameObject>();
    private Light sol;
    private Color ambiente;
    private float solAntes;
    private static readonly int Brillo = Shader.PropertyToID("_Brillo"), Oscurecer = Shader.PropertyToID("_Oscurecer");

    protected override void Awake()
    {
        vidaMaxima = arterias.Length * golpesPorArteria;
        base.Awake();
        giroOjo = ojo.rotation;
        giroSup = parpadoSup.rotation;
        giroInf = parpadoInf.rotation;
        sitioCorazon = corazon.transform.localPosition;
        foreach (Arteria a in arterias)
        {
            a.zona.enabled = false;
            a.sitio = a.tramo.position;
            a.giro = a.tramo.rotation;
            a.dibujoMarca = a.marca.GetComponentInChildren<Renderer>();
        }
        foreach (GameObject g in new[] { onda, pincho, gota, burbujas, placas }) g.SetActive(false);
        latido.gameObject.SetActive(false);
    }

    protected override void Start()
    {
        base.Start();
        sol = RenderSettings.sun;
        if (sol != null) solAntes = sol.intensity;
        ambiente = RenderSettings.ambientLight;
    }

    // ---------------------------------------------------------------- Pelea

    protected override IEnumerator Pelear()
    {
        clavar = oru.GetComponent<ClavarEspada>();
        Haciendo = "despierta";
        yield return new WaitForSeconds(0.6f);
        cierreQuiere = 0f;
        pulso = 1f;
        Efectos.Sacudir(0.6f);
        yield return new WaitForSeconds(1.3f);

        yield return FaseRoja();
        yield return Descanso(0);
        yield return FaseVerde();
        yield return Descanso(1);
        yield return FaseVioleta();
    }

    IEnumerator FaseRoja()
    {
        Empieza(0);
        int n = 0;
        while (!arterias[0].cortada)
        {
            if (n % 3 == 1) yield return Pinchos(2);
            else yield return Pulso(1);
            if (n % 3 == 2) Soltar(sanguijuela, new Vector3(Mathf.Clamp(oru.position.x + Random.Range(-5f, 5f), sala.minimo.x + 2f, sala.maximo.x - 2f), sala.maximo.y - 1.2f, 0.5f), 2);
            n++;
            yield return Pausa(1.5f);
        }
    }

    IEnumerator FaseVerde()
    {
        burbujas.SetActive(true);
        Empieza(1);
        int n = 0;
        while (!arterias[1].cortada)
        {
            if (n % 3 == 2) yield return Pinchos(3);
            else if (n % 3 == 1) yield return Lluvia(4);
            else yield return Pulso(1);
            n++;
            yield return Pausa(1.3f);
        }
        burbujas.SetActive(false);
    }

    IEnumerator FaseVioleta()
    {
        // Se hace la oscuridad y el corazón de verdad marca el ritmo
        latido.gameObject.SetActive(true);
        yield return Durante(1.6f, t =>
        {
            Claridad(1f - 0.82f * t);
            if (sol != null) sol.intensity = Mathf.Lerp(solAntes, 0.10f, t);
            RenderSettings.ambientLight = Color.Lerp(ambiente, new Color(0.07f, 0.05f, 0.13f), t);
        });
        placas.SetActive(true);
        Empieza(2);
        int n = 0;
        while (!arterias[2].cortada)
        {
            if (n % 2 == 1) Soltar(polilla, new Vector3(oru.position.x > sala.Centro ? sala.minimo.x + 3f : sala.maximo.x - 3f, Suelo + 7f, 0.5f), 2);
            if (n % 3 == 2) yield return Pinchos(2);
            else yield return Pulso(n % 2 == 0 ? 2 : 1);
            n++;
            yield return Pausa(1.7f);
        }
    }

    private Light[] lucesSala;
    private float[] fuerzas;

    /// <summary>Baja o sube a la vez todas las luces de las paredes.</summary>
    void Claridad(float k)
    {
        if (lucesSala == null)
        {
            GameObject g = GameObject.Find("Luces");
            lucesSala = g != null ? g.GetComponentsInChildren<Light>() : new Light[0];
            fuerzas = new float[lucesSala.Length];
            for (int i = 0; i < fuerzas.Length; i++) fuerzas[i] = lucesSala[i].intensity;
        }
        for (int i = 0; i < lucesSala.Length; i++) lucesSala[i].intensity = fuerzas[i] * k;
    }

    void Empieza(int i)
    {
        fase = i;
        arterias[i].zona.enabled = true;
        agarrado = 0f;
    }

    IEnumerator Pausa(float segundos)
    {
        Haciendo = "mira";
        for (float t = 0f; t < segundos && !arterias[fase].cortada; t += Time.deltaTime) yield return null;
    }

    IEnumerator Descanso(int i)
    {
        Haciendo = "herido";
        foreach (GameObject b in bichos) if (b != null) Efectos.EnemigoRoto(b);
        foreach (GameObject b in bichos) if (b != null) Destroy(b);
        bichos.Clear();
        cierreQuiere = 1f;
        OrbeCuracion.CrearEn(new Vector3(sala.Centro + (i == 0 ? -7f : 7f), Suelo + 0.6f, 0.5f));
        yield return new WaitForSeconds(2.6f);
        cierreQuiere = 0f;
        pulso = 1f;
        Efectos.Sacudir(0.5f);
        yield return new WaitForSeconds(0.8f);
    }

    /// <summary>El corazón se encoge, da un golpe y manda una onda por el suelo hacia cada lado.</summary>
    IEnumerator Pulso(int veces)
    {
        for (int v = 0; v < veces; v++)
        {
            Haciendo = "aviso pulso";
            cierreQuiere = 0.55f;
            yield return Durante(v == 0 ? 0.85f : 0.5f, t => { pulso = -0.6f * Suave(t); tiembla = t; });
            Haciendo = "pulso";
            pulso = 1.25f;
            tiembla = 0f;
            cierreQuiere = 0f;
            Efectos.Sacudir(0.5f);
            SonidosCapitulo.Tocar("latido", 1f, 0.7f);
            for (int s = -1; s <= 1; s += 2) StartCoroutine(Onda(s));
            yield return new WaitForSeconds(0.55f);
        }
        yield return new WaitForSeconds(0.4f);
    }

    IEnumerator Onda(int s)
    {
        GameObject g = Instantiate(onda, transform);
        g.SetActive(true);
        float x = sala.Centro + s * 1f;
        const float vel = 10.5f;
        float vida = 0f;
        while (x > sala.minimo.x - 1f && x < sala.maximo.x + 1f)
        {
            vida += Time.deltaTime;
            x += s * vel * Time.deltaTime;
            float e = Mathf.Clamp01(vida * 5f) * Mathf.Clamp01(Mathf.Min(x - sala.minimo.x, sala.maximo.x - x) * 0.7f + 0.15f);
            g.transform.position = new Vector3(x, Suelo, 1f);
            g.transform.localScale = new Vector3(1f, Mathf.Max(0.02f, e), 1f);
            TocarCaja(new Vector2(x, Suelo + 0.45f * e), new Vector2(1.1f, 0.9f * e), 1, 5f, 7f);
            if (Random.value < Time.deltaTime * 14f) Efectos.Rotura(new Vector3(x, Suelo + 0.4f, 0f), 0.35f);
            yield return null;
        }
        Destroy(g);
    }

    /// <summary>Venas que salen del suelo justo donde está Oru.</summary>
    IEnumerator Pinchos(int cuantos)
    {
        for (int i = 0; i < cuantos; i++)
        {
            Haciendo = "pinchos";
            StartCoroutine(Pincho(Mathf.Clamp(oru.position.x + cuerpoOru.linearVelocity.x * 0.22f, sala.minimo.x + 1f, sala.maximo.x - 1f)));
            yield return new WaitForSeconds(0.62f);
        }
        yield return new WaitForSeconds(0.5f);
    }

    IEnumerator Pincho(float x)
    {
        for (float t = 0f; t < 0.66f; t += Time.deltaTime)
        {
            if (Random.value < Time.deltaTime * 26f) Efectos.Salpicar(new Vector3(x + Random.Range(-0.5f, 0.5f), Suelo + 0.1f, 0f), new Color(0.9f, 0.3f, 0.25f), 1, 2.5f, 0.25f);
            yield return null;
        }
        GameObject g = Instantiate(pincho, transform);
        g.SetActive(true);
        g.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        Efectos.Rotura(new Vector3(x, Suelo + 0.3f, 0f), 0.9f);
        for (float t = 0f; t < 0.95f; t += Time.deltaTime)
        {
            float k = t < 0.1f ? t / 0.1f : t > 0.6f ? 1f - (t - 0.6f) / 0.35f : 1f;
            g.transform.position = new Vector3(x, Suelo - 3.4f * (1f - k), 0.7f);
            if (t < 0.62f) TocarCaja(new Vector2(x, Suelo + 1.4f * k), new Vector2(0.7f, 2.8f * k), 1, 6f, 7f);
            yield return null;
        }
        Destroy(g);
    }

    /// <summary>El muñón que quedó abierto suelta goterones.</summary>
    IEnumerator Lluvia(int cuantas)
    {
        Haciendo = "lluvia";
        Vector3 sale = arterias[0].munon.position + new Vector3(-1.2f, 2f, 0f);
        for (int i = 0; i < cuantas; i++)
        {
            pulso = 0.6f;
            GameObject g = Instantiate(gota, new Vector3(sale.x, sale.y, 0.5f), Quaternion.identity);
            g.SetActive(true);
            g.GetComponent<GotaBaba>().Lanzar(new Vector3(oru.position.x + (i % 2 == 0 ? 0f : Random.Range(-4f, 4f)), Suelo + 0.2f, 0.5f), 1.35f, Suelo, null);
            yield return new WaitForSeconds(0.42f);
        }
    }

    void Soltar(GameObject que, Vector3 donde, int maximo)
    {
        bichos.RemoveAll(b => b == null);
        if (que == null || bichos.Count >= maximo) return;
        bichos.Add(Instantiate(que, donde, Quaternion.identity));
    }

    // ---------------------------------------------------------------- Arterias

    protected override void Update()
    {
        base.Update();
        if (Vencido || sala == null || fase < 0) return;

        // La roja se corta colgándose de ella hasta que cede
        Arteria a = arterias[0];
        if (fase == 0 && !a.cortada && clavar != null)
        {
            bool encima = clavar.Colgado && a.zona.bounds.SqrDistance(new Vector3(CentroOru.x, CentroOru.y, a.zona.bounds.center.z)) < 1.4f;
            agarrado = encima ? agarrado + Time.deltaTime : 0f;
            if (encima)
            {
                tiembla = agarrado * 1.5f;
                Efectos.Sacudir(0.18f);
                if (agarrado > 0.5f)
                {
                    agarrado = 0f;
                    tiembla = 0f;
                    float s = CentroOru.x < a.zona.bounds.center.x ? -1f : 1f;
                    Golpear(0);
                    movOru.AplicarEmpuje(new Vector3(s * 6f, 6.5f, 0f), 0.22f);
                    saltoOru.PonerSaltosGastados(1);
                }
            }
        }

        brilloMarca = fase == 2 ? Mathf.Lerp(0.12f, 2.6f, Mathf.Clamp01(LatidoCorazon.Actual != null ? LatidoCorazon.Actual.Fuerza * 1.5f : 0f)) : 1f + 0.6f * Mathf.Sin(Time.time * 7f);
        for (int i = 0; i < arterias.Length; i++)
        {
            Renderer r = arterias[i].dibujoMarca;
            r.GetPropertyBlock(bloque);
            bloque.SetFloat(Brillo, i == fase ? brilloMarca : 0.05f);
            r.SetPropertyBlock(bloque);
        }
    }

    /// <summary>La verde: Oru le cae encima en picado.</summary>
    public float GolpeEnPicado()
    {
        if (fase == 1 && !arterias[1].cortada) Golpear(1);
        return 11f;
    }

    /// <summary>La violeta: la espada solo entra mientras el latido la tiene encendida.</summary>
    public void GolpeDeEspada()
    {
        if (fase != 2 || arterias[2].cortada) return;
        LatidoCorazon c = LatidoCorazon.Actual;
        if (c != null && !c.Apagada && Mathf.Repeat(c.Reloj, c.segundosPorLatido) < 1.75f) Golpear(2);
        else Efectos.Salpicar(arterias[2].zona.bounds.center, new Color(0.5f, 0.45f, 0.8f), 5, 3f, 0.12f, true);
    }

    void Golpear(int i)
    {
        Arteria a = arterias[i];
        a.golpes++;
        Restar(1f);
        pulso = -0.5f;
        cierre = 0.8f;
        Efectos.Impacto(a.zona.bounds.center, CentroOru.x < a.zona.bounds.center.x ? 1f : -1f, true);
        Efectos.Salpicar(a.marca.position, a.color, 22, 7f, 0.4f);
        SonidosCapitulo.Tocar("clavar", 1f, 0.7f);
        if (a.golpes < golpesPorArteria) return;

        a.cortada = true;
        a.zona.enabled = false;
        a.marca.gameObject.SetActive(false);
        StartCoroutine(CaerTramo(a));
        if (Vida <= 0f && !Vencido) Vencer();
    }

    /// <summary>El tramo cortado se encoge hacia el techo, colgando.</summary>
    IEnumerator CaerTramo(Arteria a)
    {
        Efectos.Sacudir(0.7f);
        float lado = Mathf.Sign(a.sitio.x - sala.Centro + 0.01f);
        for (float t = 0f; t < 2.4f; t += Time.deltaTime)
        {
            float k = Suave(t / 0.9f);
            a.tramo.position = a.sitio + new Vector3(lado * 1.4f * k, 2.4f * k + 0.25f * Mathf.Sin(t * 9f) * Mathf.Exp(-t * 1.6f), 0f);
            a.tramo.rotation = Quaternion.AngleAxis(-lado * 16f * k + 6f * Mathf.Sin(t * 7f) * Mathf.Exp(-t * 1.4f), Vector3.forward) * a.giro;
            if (Random.value < Time.deltaTime * 22f) Efectos.Salpicar(a.tramo.position, a.color, 2, 3f, 0.3f);
            yield return null;
        }
    }

    // ---------------------------------------------------------------- Final

    protected override IEnumerator Caer()
    {
        Haciendo = "tose";
        foreach (Arteria a in arterias) if (a.cortada && a == arterias[2]) StartCoroutine(CaerTramo(a));
        foreach (GameObject b in bichos) if (b != null) Destroy(b);
        placas.SetActive(false);
        vidaOru.Proteger(3f);
        float s0 = sol != null ? sol.intensity : 0f;
        Color a0 = RenderSettings.ambientLight;
        cierreQuiere = 0f;

        // Tres toses, cada una más fuerte
        for (int i = 0; i < 3; i++)
        {
            yield return Durante(0.35f, t => pulso = -0.9f * t);
            pulso = 1.6f;
            Efectos.Sacudir(0.55f + 0.2f * i);
            for (int k = 0; k < 6; k++) Efectos.Rotura(new Vector3(Random.Range(sala.minimo.x, sala.maximo.x), sala.maximo.y - 0.4f, 0f), 1.3f);
            yield return Durante(0.45f, t =>
            {
                float q = (i + t) / 3f;
                Claridad(Mathf.Lerp(0.18f, 1f, q));
                if (sol != null) sol.intensity = Mathf.Lerp(s0, solAntes, q);
                RenderSettings.ambientLight = Color.Lerp(a0, ambiente, q);
            });
        }
        latido.gameObject.SetActive(false);
        cierreQuiere = 1f;
        muro.Perseguir();
        StartCoroutine(Morirse());
    }

    IEnumerator Morirse()
    {
        yield return Durante(3f, t => PonerEnTodos(Oscurecer, 0.55f * t));
    }

    // ---------------------------------------------------------------- Colocar

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        cierre = Mathf.Lerp(cierre, cierreQuiere, 1f - Mathf.Exp(-dt * 9f));
        pulso = Mathf.Lerp(pulso, 0f, 1f - Mathf.Exp(-dt * 3.6f));
        tiembla = Mathf.Lerp(tiembla, 0f, dt * 2f);

        // Late solo, despacio, cuando no está haciendo nada
        float t = Mathf.Repeat(Time.time, 1.7f), solo = Mathf.Exp(-t / 0.22f) * 0.45f + (t > 0.28f ? Mathf.Exp(-(t - 0.28f) / 0.22f) * 0.3f : 0f);
        float p = pulso + (sala == null || Vencido ? solo * 0.6f : solo);
        corazon.SetBlendShapeWeight(0, Mathf.Clamp(p * 100f, 0f, 150f));
        corazon.transform.localScale = escalaCorazon * (1f + Mathf.Min(0f, p) * 0.09f);
        corazon.transform.localPosition = sitioCorazon + (Vector3)(Random.insideUnitCircle * 0.05f * tiembla);

        float parpadea = Mathf.Repeat(Time.time + 1.3f, 4.7f) < 0.16f ? 1f : 0f, c = Mathf.Clamp01(Mathf.Max(cierre, parpadea));
        parpadoSup.rotation = Quaternion.AngleAxis(-25f * c + 5f * (1f - c), Vector3.right) * giroSup;
        parpadoInf.rotation = Quaternion.AngleAxis(20f * c - 4f * (1f - c), Vector3.right) * giroInf;

        if (oru != null)
        {
            Vector3 d = CentroOru - ojo.position;
            d.z = -9f;
            Quaternion mira = Quaternion.LookRotation(d.normalized) * Quaternion.Inverse(Quaternion.LookRotation(Vector3.back));
            ojo.rotation = Quaternion.Slerp(ojo.rotation, Quaternion.Slerp(Quaternion.identity, mira, 0.62f) * giroOjo, 1f - Mathf.Exp(-dt * 7f));
        }
        luz.intensity = 16f + 26f * Mathf.Clamp01(p);
    }

    private Vector3 escalaCorazon = Vector3.one;
    void OnEnable() { escalaCorazon = corazon.transform.localScale; }
}
