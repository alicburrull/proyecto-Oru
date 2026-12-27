using System.Collections;
using UnityEngine;

/// <summary>
/// El Coágulo, jefe del capítulo 6. Está agarrado al corazón parado de la Gran Madre. Aquí el pulso lo da Oru: cada vez que
/// enciende la cáscara, el corazón da un golpe y al coágulo se le abre el ojo. Un latido justo cuando va a pegar le corta el ataque.
/// Al caer, el corazón arranca solo. Y ella despierta.
/// </summary>
public class Coagulo : JefePiezas
{
    [System.Serializable]
    public class Tentaculo
    {
        public Transform[] tramos;
        public Transform garra;
        [System.NonSerialized] public Vector3 punta, codo;
        [System.NonSerialized] public bool ocupado;
        [System.NonSerialized] public float grosor = 1f;
    }

    [Header("El Coágulo")]
    public Transform masa;
    public Transform ojo, parpadoAlto, parpadoBajo;
    public Renderer rMasa, rOjo;
    public Tentaculo[] tentaculos;
    public GameObject grumo;
    public Light luz;

    [Header("El corazón de la Gran Madre")]
    public Transform corazon;
    public Renderer rCorazon;
    public Light luzCorazon;

    private float x, z, abierto, late, aplasta, tiembla, siguienteApertura, encoge, brilloCor = 0.25f;
    private bool amenaza, cortado, cayendo, abriendo;
    private PulsoMadre pulso;
    private Vector3 escalaCorazon;

    public float Sitio => x;
    /// <summary>Está a punto de pegar: un latido ahora lo corta.</summary>
    public bool Amenaza => amenaza;
    public bool Listo => Time.time > siguienteApertura && !abriendo;
    private const float Alto = 2.35f;
    private float Izq => sala.minimo.x + 4f;
    private float Der => sala.maximo.x - 4f;

    protected override void Awake()
    {
        base.Awake();
        x = transform.position.x;
        z = profundidad;
        grumo.SetActive(false);
        escalaCorazon = corazon.localScale;
        for (int i = 0; i < tentaculos.Length; i++) tentaculos[i].punta = Reposo(i);
    }

    protected override void Start()
    {
        base.Start();
        pulso = PulsoMadre.Actual;
        if (pulso != null) pulso.AlLatir += AlLatir;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (pulso != null) pulso.AlLatir -= AlLatir;
    }

    Vector3 Reposo(int i)
    {
        float l = i == 0 ? -1f : i == 1 ? 1f : 0f, t = Time.time * 1.3f + i * 2.1f;
        return new Vector3(x + l * 3.9f + Mathf.Sin(t) * 0.5f, transform.position.y + (i == 2 ? 6.4f : 3.6f) + Mathf.Cos(t * 1.3f) * 0.5f, z - 0.2f + (i == 2 ? 0.6f : 0f));
    }

    void AlLatir()
    {
        late = 1f;
        if (sala == null || cayendo || Vencido) return;
        if (amenaza) { cortado = true; return; }
        if (!abriendo && Time.time > siguienteApertura) StartCoroutine(Abrir(1.15f));
    }

    /// <summary>El latido le abre el ojo. Luego se vuelve a coagular y tarda en ceder otra vez.</summary>
    IEnumerator Abrir(float segundos)
    {
        abriendo = true;
        AbrirGuardia();
        for (float t = 0f; t < segundos && !Harto; t += Time.deltaTime)
        {
            abierto = Mathf.Min(1f, abierto + Time.deltaTime * 9f);
            yield return null;
        }
        Vulnerable = false;
        yield return Durante(0.22f, t => abierto = 1f - t);
        abierto = 0f;
        siguienteApertura = Time.time + (MediaVida ? 1.9f : 1.5f);
        abriendo = false;
    }

    // ---------------------------------------------------------------- Pelea

    protected override IEnumerator Pelear()
    {
        Haciendo = "despierta";
        if (pulso != null) pulso.modo = PulsoMadre.Modo.Cascara; // el corazón se para
        Efectos.Sacudir(0.5f);
        yield return Durante(1.2f, t => { tiembla = 1f - t; abierto = Mathf.Sin(t * Mathf.PI) * 0.8f; });
        abierto = 0f;

        int turno = 0;
        while (true)
        {
            yield return Latigazo(turno % 2);
            if (MediaVida) yield return Latigazo((turno + 1) % 2);
            yield return Reptar(MediaVida ? 0.8f : 1.2f);
            if (turno % 3 == 1) yield return Grumos(MediaVida ? 7 : 5);
            else yield return Puas(MediaVida ? 5 : 3);
            if (turno % 2 == 1) yield return Mudarse();
            turno++;
            if (turno == 3 || turno == 7) OrbeCuracion.CrearEn(new Vector3(sala.Centro, Suelo + 0.6f, 0.5f));
        }
    }

    void Rozar() { if (Time.time > tregua && z < 2.6f) TocarCaja(new Vector2(x, Suelo + 1.9f), new Vector2(3.4f, 3.4f), 1, 10f, 5.5f); }

    IEnumerator Reptar(float segundos)
    {
        Haciendo = "repta";
        yield return Pausa(segundos, () =>
        {
            float d = oru.position.x - x;
            if (Mathf.Abs(d) > 5.5f) x = Mathf.Clamp(x + Mathf.Sign(d) * 2.6f * Time.deltaTime, Izq, Der);
            Rozar();
            return false;
        });
    }

    /// <summary>Un tentáculo se levanta sobre Oru y cae cuan largo es. Un latido a tiempo se lo corta.</summary>
    IEnumerator Latigazo(int cual)
    {
        Tentaculo q = tentaculos[cual];
        q.ocupado = true;
        Haciendo = "aviso latigazo";
        Vector3 p0 = q.punta;
        float px = oru.position.x;
        cortado = false;
        float avisa = MediaVida ? 0.85f : 1.05f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / avisa)
        {
            if (t < 0.75f) px = Mathf.Lerp(px, oru.position.x, 1f - Mathf.Exp(-7f * Time.deltaTime));
            px = Mathf.Clamp(px, x - 12f, x + 12f);
            q.punta = Vector3.Lerp(p0, new Vector3(px, Suelo + 7.4f, 0.8f), Suave(t * 1.5f)) + (Vector3)Random.insideUnitCircle * 0.05f * t;
            q.grosor = 1f + 0.35f * t;
            amenaza = t > 0.42f;
            tiembla = t * 0.4f;
            Rozar();
            if (cortado) break;
            yield return null;
        }
        amenaza = false;
        tiembla = 0f;
        if (cortado)
        {
            yield return Cortado(q);
            yield break;
        }
        Haciendo = "latigazo";
        Vector3 a = q.punta, b = new Vector3(px, Suelo + 0.55f, 0.6f);
        yield return Durante(0.16f, t => { q.punta = Vector3.Lerp(a, b, t * t); if (t > 0.3f) Tocar(q.punta, 1.1f, 1, 9f, 6f); });
        Efectos.GolpeSuelo(new Vector3(px, Suelo, 0.3f), 3f);
        Efectos.Sacudir(0.55f);
        SonidosCapitulo.Tocar("picado_suelo", 1f, 0.7f);
        // El brazo entero queda tendido en el suelo entre la masa y la punta
        TocarCaja(new Vector2(px, Suelo + 0.5f), new Vector2(3f, 1f), 1, 9f, 6f);
        yield return new WaitForSeconds(0.4f);
        yield return Durante(0.45f, t => { q.punta = Vector3.Lerp(b, Reposo(cual), Suave(t)); q.grosor = 1.35f - 0.35f * t; });
        q.ocupado = false;
    }

    /// <summary>Oru le ha dado un latido en plena amenaza: se le caen los brazos y se queda con el ojo de par en par.</summary>
    IEnumerator Cortado(Tentaculo q)
    {
        Haciendo = "cortado";
        Efectos.Sacudir(0.5f);
        Efectos.Salpicar(q.punta, new Color(1f, 0.6f, 0.3f), 26, 8f, 0.28f, true);
        abriendo = true;
        Vector3 a = q.punta;
        yield return Descuido(3.3f, t =>
        {
            abierto = Mathf.Min(1f, abierto + Time.deltaTime * 9f);
            aplasta = 0.16f * Mathf.Min(1f, t * 5f) + 0.03f * Mathf.Sin(t * 8f);
            q.punta = Vector3.Lerp(a, new Vector3(a.x, Suelo + 0.4f, a.z), Mathf.Clamp01(t * 3f) * Mathf.Clamp01(t * 3f));
            q.grosor = 1.2f - 0.5f * Mathf.Min(1f, t);
        });
        Haciendo = "se recupera";
        yield return Durante(0.4f, t => { abierto = 1f - t; aplasta = 0.16f * (1f - t); q.grosor = 0.7f + 0.3f * t; });
        aplasta = abierto = 0f;
        abriendo = false;
        siguienteApertura = Time.time + 1.4f;
        q.ocupado = false;
        Apartar(x, 4.4f);
    }

    /// <summary>Clava los tentáculos en el suelo y salen debajo de Oru.</summary>
    IEnumerator Puas(int veces)
    {
        Haciendo = "aviso púas";
        Tentaculo q = tentaculos[2];
        q.ocupado = true;
        Vector3 p0 = q.punta;
        yield return Durante(0.5f, t => { q.punta = Vector3.Lerp(p0, new Vector3(x + HaciaOru(x) * 3.6f, Suelo - 1.4f, 0.9f), Suave(t)); Rozar(); });
        Haciendo = "púas";
        for (int i = 0; i < veces; i++)
        {
            StartCoroutine(Pua(oru.position.x + cuerpoOru.linearVelocity.x * (i % 2 == 0 ? 0.15f : 0.45f)));
            yield return Pausa(MediaVida ? 0.42f : 0.55f, () => { Rozar(); return false; });
        }
        yield return new WaitForSeconds(0.7f);
        Vector3 p1 = q.punta;
        yield return Durante(0.45f, t => q.punta = Vector3.Lerp(p1, Reposo(2), Suave(t)));
        q.ocupado = false;
    }

    IEnumerator Pua(float px)
    {
        px = Mathf.Clamp(px, sala.minimo.x + 0.8f, sala.maximo.x - 0.8f);
        for (float t = 0f; t < 0.62f; t += Time.deltaTime)
        {
            if (Random.value < Time.deltaTime * 60f) Efectos.Salpicar(new Vector3(px + Random.Range(-0.5f, 0.5f), Suelo + 0.05f, 0f), new Color(1f, 0.35f, 0.22f), 2, 2.4f, 0.2f, true);
            yield return null;
        }
        GameObject g = Instantiate(grumo, transform.parent);
        Destroy(g.GetComponent<Proyectil>());
        g.SetActive(true);
        g.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 90f);
        g.transform.localScale = Vector3.one * 1.5f;
        for (float t = 0f; t < 0.8f; t += Time.deltaTime)
        {
            float k = t < 0.09f ? t / 0.09f : t > 0.5f ? 1f - (t - 0.5f) / 0.3f : 1f;
            g.transform.position = new Vector3(px, Suelo - 2.7f + 2.6f * k, 0.5f);
            if (t < 0.5f) TocarCaja(new Vector2(px, Suelo + 1.1f * k), new Vector2(0.9f, 2.2f * k), 1, 6f, 8f);
            yield return null;
        }
        Destroy(g);
    }

    /// <summary>Escupe grumos de sangre seca en arco.</summary>
    IEnumerator Grumos(int cuantos)
    {
        Haciendo = "aviso grumos";
        yield return Durante(0.7f, t => { aplasta = 0.2f * Suave(t); tiembla = t * 0.6f; Rozar(); });
        Haciendo = "grumos";
        tiembla = 0f;
        for (int i = 0; i < cuantos; i++)
        {
            float meta = oru.position.x + (i - (cuantos - 1) * 0.5f) * 3.1f, dura = 1.25f + 0.05f * i;
            Lanzar(grumo, new Vector3(x, Suelo + 4.6f, 0.5f), new Vector2((meta - x) / dura, 9f * dura - 4.6f / dura), 18f, 0.6f, 260f);
            aplasta = -0.12f;
            yield return new WaitForSeconds(0.08f);
        }
        yield return Durante(0.4f, t => aplasta = -0.12f * (1f - t));
        yield return new WaitForSeconds(0.9f);
    }

    /// <summary>Se cuela por detrás, pegado al corazón, y sale por otro sitio.</summary>
    IEnumerator Mudarse()
    {
        Haciendo = "se muda";
        float z0 = profundidad, zf = 5.4f, x0 = x, x1 = x < sala.Centro ? Mathf.Min(Der, x + 17f) : Mathf.Max(Izq, x - 17f);
        yield return Durante(0.6f, t => { z = Mathf.Lerp(z0, zf, Suave(t)); encoge = 0.25f * Suave(t); });
        yield return Durante(0.9f, t => x = Mathf.Lerp(x0, x1, Suave(t)));
        // No sale encima de Oru
        yield return Pausa(1.2f, () => Mathf.Abs(oru.position.x - x) > 4f);
        yield return Durante(0.6f, t => { z = Mathf.Lerp(zf, z0, Suave(t)); encoge = 0.25f * (1f - Suave(t)); });
        Efectos.Sacudir(0.3f);
    }

    protected override void AlHerir(int cantidad)
    {
        Efectos.Salpicar(ojo.position + Vector3.back, new Color(1f, 0.5f, 0.25f), 16, 6.5f, 0.3f, true);
        aplasta = 0.2f;
    }

    protected override void AlParar()
    {
        Efectos.Salpicar(new Vector3(x + HaciaOru(x) * 2f, CentroOru.y + 0.3f, 0f), new Color(0.6f, 0.1f, 0.1f), 8, 4f, 0.18f);
    }

    /// <summary>Se deshace, el corazón arranca y todo se pone a temblar: la Gran Madre abre los ojos.</summary>
    protected override IEnumerator Caer()
    {
        cayendo = true;
        amenaza = false;
        zona.enabled = false;
        Haciendo = "cae";
        yield return Durante(0.9f, t => { abierto = 1f; tiembla = 1.3f; aplasta = 0.1f * Mathf.Sin(t * 30f); });
        yield return Durante(1.7f, t =>
        {
            aplasta = 0.55f * Suave(t);
            abierto = 1f - t;
            tiembla = 1f - t;
            for (int i = 0; i < tentaculos.Length; i++)
            {
                tentaculos[i].ocupado = true;
                tentaculos[i].punta = Vector3.Lerp(tentaculos[i].punta, new Vector3(tentaculos[i].punta.x, Suelo + 0.3f, tentaculos[i].punta.z), Time.deltaTime * 4f);
                tentaculos[i].grosor = 1f - 0.7f * t;
            }
            PonerEnTodos(Disuelve, Mathf.Clamp01((t - 0.3f) / 0.7f));
            if (Random.value < Time.deltaTime * 40f) Efectos.Salpicar(new Vector3(x + Random.Range(-2.4f, 2.4f), Suelo + Random.Range(0.2f, 3f), 0f), new Color(0.8f, 0.12f, 0.1f), 4, 3.5f, 0.3f);
        });
        foreach (Renderer r in dibujos) r.enabled = false;

        // Un latido... otro... y ya no para
        Haciendo = "late solo";
        yield return new WaitForSeconds(0.9f);
        Light sol = RenderSettings.sun;
        float s0 = sol != null ? sol.intensity : 0f;
        float[] esperas = { 1.5f, 1.2f, 0.95f, 0.8f, 0.72f, 0.72f };
        for (int i = 0; i < esperas.Length; i++)
        {
            float b0 = brilloCor, b1 = 0.35f + 0.45f * (i + 1);
            if (pulso != null) pulso.Latir(); else late = 1f;
            Efectos.Sacudir(0.2f + 0.05f * i);
            yield return Durante(esperas[i], t => { brilloCor = Mathf.Lerp(b0, b1, t); if (sol != null) sol.intensity = s0 * (1f + 0.12f * (i + t)); });
        }
        if (pulso != null) { pulso.modo = PulsoMadre.Modo.Solo; pulso.segundosPorLatido = 0.95f; }

        Haciendo = "despierta la madre";
        EfectoPantalla e = EfectoPantalla.Asegurar();
        yield return Durante(3.4f, t =>
        {
            Efectos.Sacudir(0.25f + 0.55f * t);
            if (Random.value < Time.deltaTime * 14f) Efectos.Rotura(new Vector3(oru.position.x + Random.Range(-11f, 11f), Suelo + Random.Range(5f, 9f), 0.6f), 0.8f);
            e.velo = new Color(1.7f, 1.55f, 1.3f, Suave((t - 0.62f) / 0.38f));
        });
        yield return new WaitForSeconds(0.5f);
        Capitulo(7);
        yield return new WaitForSeconds(20f);
    }

    // ---------------------------------------------------------------- Colocar

    void LateUpdate()
    {
        float t = Time.time, dt = Time.deltaTime, y0 = sala != null ? Suelo : transform.position.y;
        late = Mathf.MoveTowards(late, 0f, dt * 1.6f);
        float golpe = late * late;
        transform.position = new Vector3(x, y0, z);

        float a = aplasta + Mathf.Sin(t * 1.9f) * 0.02f - golpe * 0.07f, e = 1f - encoge;
        masa.localPosition = new Vector3(Mathf.Sin(t * 50f) * 0.05f * tiembla, Alto * (1f - a) * e, 0f);
        masa.localScale = new Vector3(1f + a * 0.6f, 1f - a, 1f + a * 0.3f) * e;
        masa.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 0.8f) * 6f, Mathf.Sin(t * 1.3f) * 3f);

        // El ojo sigue a Oru por delante de la masa
        Vector3 d = oru != null ? CentroOru - (masa.position + Vector3.back * 2f) : Vector3.zero;
        ojo.localPosition = new Vector3(Mathf.Clamp(d.x * 0.1f, -0.55f, 0.55f), 0.5f + Mathf.Clamp(d.y * 0.1f, -0.3f, 0.4f), -1.66f);
        ojo.localScale = Vector3.one * (1f + 0.12f * abierto);
        float cierra = 1f - Suave(abierto);
        Vector3 c = new Vector3(0f, 0.42f, -1.74f);
        parpadoAlto.localScale = new Vector3(1.16f, 1.12f, 1.14f);
        parpadoBajo.localScale = new Vector3(1.16f, 1.08f, 1.14f);
        parpadoAlto.localPosition = c;
        parpadoBajo.localPosition = c;
        parpadoAlto.localRotation = Quaternion.Euler(Mathf.Lerp(82f, 2f, cierra), 0f, 0f);
        parpadoBajo.localRotation = Quaternion.Euler(Mathf.Lerp(-82f, -2f, cierra), 0f, 180f);

        for (int i = 0; i < tentaculos.Length; i++)
        {
            Tentaculo q = tentaculos[i];
            if (!q.ocupado) q.punta = Vector3.Lerp(q.punta, Reposo(i), 1f - Mathf.Exp(-5f * dt));
            float l = i == 0 ? -1f : i == 1 ? 1f : 0f;
            Vector3 h = masa.position + new Vector3(l * 1.5f, i == 2 ? 1.5f : 0.6f, 0.1f) * e, m = Vector3.Lerp(h, q.punta, 0.45f) + new Vector3(l * 0.6f, 2.2f - 0.25f * (q.punta.y - y0), 0.2f);
            int n = q.tramos.Length;
            Vector3 antes = h;
            for (int k = 0; k < n; k++)
            {
                float u = (k + 1f) / (n + 0.4f), v = 1f - u;
                Vector3 p = v * v * h + 2f * v * u * m + u * u * q.punta + new Vector3(0f, Mathf.Sin(t * 3f - k * 0.7f + i) * 0.08f, 0f);
                Hueso(q.tramos[k], antes, p, Mathf.Lerp(1.25f, 0.62f, u) * q.grosor * e);
                antes = p;
            }
            q.garra.position = antes;
            Vector3 w = q.punta - antes;
            if (w.sqrMagnitude > 0.001f) Cadena.Orientar(q.garra, w, Vector3.up + Vector3.forward * 0.01f, 20f);
            q.garra.localScale = Vector3.one * 0.95f * q.grosor * e;
        }

        // El corazón de detrás
        if (!cayendo) brilloCor = Hacia(brilloCor, 0.22f, 1.5f);
        corazon.localScale = escalaCorazon * (1f + 0.055f * golpe);
        Pintar(rCorazon, Brillo, brilloCor + 1.6f * golpe);
        Pintar(rCorazon, Oscurecer, Mathf.Clamp01(0.55f - brilloCor * 0.7f - golpe * 0.4f));
        luzCorazon.intensity = 14f * brilloCor + 60f * golpe;

        Pintar(rOjo, Brillo, 0.5f + 1.1f * abierto + golpe * 0.4f);
        Pintar(rMasa, Brillo, 0.35f + 1.3f * golpe + (amenaza ? 0.9f : 0f));
        luz.intensity = 22f * abierto + 8f * golpe;
        zona.enabled = sala != null && !cayendo && z < 3f;
        zona.center = new Vector3(0f, 2.2f, 0.5f - z);
    }
}
