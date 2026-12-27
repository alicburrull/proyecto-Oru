using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// El Rey Hongo, jefe del tronco hueco. Salta, planta hileras de micelio y se hincha para soltar esporas.
/// Con la luz cerca se cierra dentro del sombrero y no le entra nada. Un destello mientras está hinchado se le atraganta:
/// se queda aturdido con las láminas al aire, que es donde duele.
/// </summary>
public class ReyHongo : JefeSala
{
    [Header("Partes")]
    public Transform cuerpo;
    public Transform sombrero, ojoIzq, ojoDer, dientes;
    public Renderer laminas;
    public Renderer[] ojos;
    public BoxCollider zona, zonaRebote;
    public Light luzLaminas;
    [Tooltip("Modelos que se copian (apagados)")]
    public GameObject espora, micelio;

    public float profundidad = 1.1f;

    private static readonly int Brillo = Shader.PropertyToID("_Brillo");

    private float x, alto, aplasta, hincha, cierra, cierraQuiere, inclina, inclinaQuiere, mira = -1f, brilloLam = 0.6f, brilloOjo = 0.1f, ojoQuiere = 0.1f, tiembla;
    private bool atragantado, puedeAtragantarse, orbeSoltado, cayendo;
    /// Tras un descuido deja un momento para apartarse: hasta entonces rozarlo no hace daño
    private float tregua;
    private LuzCascara oida;
    private readonly List<GameObject> sueltas = new List<GameObject>();

    private float Izq => sala.minimo.x + 3.2f;
    private float Der => sala.maximo.x - 3.2f;
    private float HaciaOru => oru.position.x < x ? -1f : 1f;
    public bool Hinchado => puedeAtragantarse;
    public float Sitio => x;

    protected override void Awake()
    {
        base.Awake();
        x = transform.position.x;
        zona.enabled = false;
        zonaRebote.enabled = false;
        espora.SetActive(false);
        micelio.SetActive(false);
        cierra = cierraQuiere = 1f;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (oida != null) oida.AlDestellar -= AlDestellar;
    }

    void AlDestellar(Vector3 desde, float radio)
    {
        // El destello quema las esporas que alcance
        for (int i = sueltas.Count - 1; i >= 0; i--)
        {
            GameObject e = sueltas[i];
            if (e == null) { sueltas.RemoveAt(i); continue; }
            if (Vector2.Distance(e.transform.position, desde) > radio) continue;
            Efectos.Salpicar(e.transform.position, new Color(1f, 0.6f, 0.8f), 7, 3f, 0.2f, true);
            Destroy(e);
            sueltas.RemoveAt(i);
        }
        if (puedeAtragantarse && Vector2.Distance(desde, new Vector2(x, Suelo + 2.6f)) < radio + 1.8f) atragantado = true;
    }

    // ---------------------------------------------------------------- Pelea

    protected override IEnumerator Pelear()
    {
        oida = LuzCascara.Actual;
        if (oida != null) oida.AlDestellar += AlDestellar;

        // Parecía una seta más: se le abren los ojos y se pone de pie
        Haciendo = "despierta";
        mira = HaciaOru;
        yield return Durante(0.8f, t => { tiembla = t; ojoQuiere = t; });
        tiembla = 0f;
        cierraQuiere = 0f;
        yield return Durante(0.7f, t => aplasta = Mathf.Sin(t * Mathf.PI * 3f) * 0.25f * (1f - t));
        Efectos.Sacudir(0.4f);
        zonaRebote.enabled = true;
        yield return new WaitForSeconds(0.5f);

        int turno = 0;
        while (true)
        {
            if (MediaVida && !orbeSoltado)
            {
                orbeSoltado = true;
                OrbeCuracion.CrearEn(new Vector3(sala.Centro, Suelo + 0.6f, 0.5f));
            }
            yield return Saltos(MediaVida ? 3 : 2);
            if (turno % 2 == 1) yield return Micelio(MediaVida ? 2 : 1);
            yield return Esporas(MediaVida ? 11 : 8);
            turno++;
        }
    }

    /// <summary>Se agacha, salta encima de Oru y aplasta.</summary>
    IEnumerator Saltos(int veces)
    {
        for (int v = 0; v < veces; v++)
        {
            Haciendo = "aviso salto";
            mira = HaciaOru;
            yield return Durante(v == 0 ? 0.62f : 0.42f, t => { aplasta = 0.36f * Suave(t); mira = HaciaOru; });
            Haciendo = "salto";
            float x0 = x, x1 = Mathf.Clamp(oru.position.x + cuerpoOru.linearVelocity.x * (MediaVida ? 0.2f : 0.08f), Mathf.Max(Izq, x - 11f), Mathf.Min(Der, x + 11f)), dura = 0.88f, sube = 6.4f;
            Efectos.PolvoAterrizaje(new Vector3(x, Suelo, 0.4f), 12f);
            yield return Durante(dura, t =>
            {
                x = Mathf.Lerp(x0, x1, t);
                alto = 4f * sube * t * (1f - t);
                aplasta = Mathf.Lerp(-0.22f, 0.05f, t);
                if (t > 0.55f) TocarCaja(new Vector2(x, Suelo + alto + 1.6f), new Vector2(3.4f, 3.2f), 1, 9f, 6f);
            });
            alto = 0f;
            Efectos.GolpeSuelo(new Vector3(x, Suelo, 0.4f), 3.2f);
            Efectos.Sacudir(0.55f);
            SonidosCapitulo.Tocar("picado_suelo", 1f, 0.6f);
            TocarCaja(new Vector2(x, Suelo + 0.5f), new Vector2(6.2f, 1.0f), 1, 9f, 6f);
            yield return Durante(0.4f, t => aplasta = 0.40f * (1f - t) * Mathf.Cos(t * 9f));
            aplasta = 0f;
        }
        Haciendo = "respira";
        AbrirGuardia();
        inclinaQuiere = 16f;
        for (float t = 0f; t < 1.5f && !Harto; t += Time.deltaTime) yield return null;
        inclinaQuiere = 0f;
        Vulnerable = false;
        tregua = Time.time + 0.8f;
    }

    /// <summary>Clava los pies y van saliendo agujas de micelio en fila hacia Oru.</summary>
    IEnumerator Micelio(int veces)
    {
        for (int v = 0; v < veces; v++)
        {
            Haciendo = "aviso micelio";
            float s = HaciaOru;
            mira = s;
            yield return Durante(0.7f, t => { aplasta = 0.2f * Suave(t); tiembla = t * 0.7f; });
            tiembla = 0f;
            Haciendo = "micelio";
            aplasta = -0.12f;
            Efectos.Sacudir(0.3f);
            for (int i = 0; i < 10; i++)
            {
                float px = x + s * (2.8f + i * 1.75f);
                if (px < sala.minimo.x + 0.6f || px > sala.maximo.x - 0.6f) break;
                StartCoroutine(Aguja(px));
                yield return new WaitForSeconds(0.11f);
            }
            yield return Durante(0.35f, t => aplasta = Mathf.Lerp(-0.12f, 0f, t));
        }
        yield return new WaitForSeconds(0.45f);
    }

    IEnumerator Aguja(float px)
    {
        for (float t = 0f; t < 0.34f; t += Time.deltaTime)
        {
            if (Random.value < Time.deltaTime * 30f) Efectos.Salpicar(new Vector3(px + Random.Range(-0.4f, 0.4f), Suelo + 0.1f, 0f), new Color(1f, 0.75f, 0.55f), 1, 2f, 0.16f);
            yield return null;
        }
        GameObject g = Instantiate(micelio, transform);
        g.SetActive(true);
        g.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        for (float t = 0f; t < 0.75f; t += Time.deltaTime)
        {
            float k = t < 0.08f ? t / 0.08f : t > 0.48f ? 1f - (t - 0.48f) / 0.27f : 1f;
            g.transform.position = new Vector3(px, Suelo - 2.4f * (1f - k), 0.6f);
            if (t < 0.46f) TocarCaja(new Vector2(px, Suelo + 0.9f * k), new Vector2(0.9f, 1.8f * k), 1, 6f, 7f);
            yield return null;
        }
        Destroy(g);
    }

    /// <summary>Se hincha y suelta un corro de esporas. Mientras se hincha, un destello lo deja aturdido.</summary>
    IEnumerator Esporas(int cuantas)
    {
        Haciendo = "aviso esporas";
        atragantado = false;
        puedeAtragantarse = true;
        mira = HaciaOru;
        for (float t = 0f; t < 1f && !atragantado; t += Time.deltaTime / 1.35f)
        {
            hincha = Suave(t);
            tiembla = t * 0.8f;
            ojoQuiere = 1f + 1.6f * t;
            brilloLam = 0.6f + 2.2f * t;
            yield return null;
        }
        puedeAtragantarse = false;
        ojoQuiere = 1f;
        if (atragantado)
        {
            yield return Atragantado();
            yield break;
        }

        Haciendo = "esporas";
        tiembla = 0f;
        Efectos.Sacudir(0.35f);
        SonidosCapitulo.Tocar("burbuja", 1f, 0.55f);
        for (int i = 0; i < cuantas; i++)
        {
            float a = Mathf.Lerp(12f, 168f, (i + 0.5f) / cuantas) * Mathf.Deg2Rad;
            GameObject e = Instantiate(espora, new Vector3(x + Mathf.Cos(a) * 2.6f, Suelo + 3.4f, 0.5f), Quaternion.identity);
            e.SetActive(true);
            e.GetComponent<Espora>().Soltar(new Vector2(Mathf.Cos(a) * 6.5f, Mathf.Sin(a) * 5.5f), Suelo, oru, vidaOru);
            sueltas.Add(e);
        }
        yield return Durante(0.4f, t => { hincha = Mathf.Lerp(1f, 0f, t); aplasta = 0.3f * Mathf.Sin(t * Mathf.PI); brilloLam = Mathf.Lerp(2.8f, 0.6f, t); });
        hincha = aplasta = 0f;
        yield return new WaitForSeconds(1.6f);
    }

    IEnumerator Atragantado()
    {
        Haciendo = "atragantado";
        tiembla = 1f;
        ojoQuiere = 3f;
        Efectos.Sacudir(0.45f);
        Efectos.Salpicar(new Vector3(x, Suelo + 3f, 0f), new Color(1f, 0.6f, 0.85f), 26, 7f, 0.35f, true);
        AbrirGuardia();
        cierraQuiere = 0f;
        inclinaQuiere = -26f;
        yield return Durante(0.4f, t => { hincha = 1f - Suave(t); tiembla = 1f - t; });
        hincha = 0f;
        ojoQuiere = 0.25f;
        for (float t = 0f; t < 4.2f && !Harto; t += Time.deltaTime)
        {
            brilloLam = 2.4f + Mathf.Sin(t * 9f) * 0.8f;
            aplasta = 0.10f + 0.04f * Mathf.Sin(t * 5f);
            yield return null;
        }
        Vulnerable = false;
        inclinaQuiere = 0f;
        ojoQuiere = 1f;
        Haciendo = "se recupera";
        tregua = Time.time + 1.2f;
        yield return Durante(0.5f, t => { aplasta = 0.1f * (1f - t) + 0.22f * Mathf.Sin(t * Mathf.PI * 2f) * (1f - t); brilloLam = Mathf.Lerp(2.4f, 0.6f, t); });
        if (Mathf.Abs(oru.position.x - x) < 4f) movOru.AplicarEmpuje(new Vector3((oru.position.x < x ? -1f : 1f) * 10f, 5f, 0f), 0.3f, false);
        Efectos.Sacudir(0.25f);
    }

    protected override void AlHerir(int cantidad)
    {
        Efectos.Salpicar(new Vector3(x + HaciaOru * 1.2f, Suelo + 2.9f, 0f), new Color(1f, 0.55f, 0.8f), 11, 5f, 0.25f, true);
        aplasta = Mathf.Max(aplasta, 0.22f);
    }

    protected override void AlParar()
    {
        Efectos.Salpicar(new Vector3(x + HaciaOru * 1.8f, Suelo + 2f, 0f), new Color(0.9f, 0.75f, 0.6f), 6, 4f, 0.14f);
    }

    /// <summary>Se desinfla, se le cae la corona y se queda en una seta corriente que da luz.</summary>
    protected override IEnumerator Caer()
    {
        cayendo = true;
        Haciendo = "cae";
        zona.enabled = zonaRebote.enabled = false;
        foreach (GameObject e in sueltas) if (e != null) Destroy(e);
        float a0 = alto;
        yield return Durante(0.25f, t => alto = Mathf.Lerp(a0, 0f, t * t));
        alto = 0f;
        cierraQuiere = 0f;
        yield return Durante(1.1f, t => { tiembla = 1f - t; hincha = Mathf.Sin(t * 20f) * 0.2f * (1f - t); ojoQuiere = 1.2f * (1f - t); });
        tiembla = 0f;
        Haciendo = "se desinfla";
        Efectos.Sacudir(0.4f);
        yield return Durante(1.7f, t =>
        {
            encogido = Suave(t);
            aplasta = 0.18f * Mathf.Sin(t * 16f) * (1f - t);
            brilloLam = Mathf.Lerp(0.6f, 2.4f, t);
            if (Random.value < Time.deltaTime * 40f) Efectos.Salpicar(new Vector3(x + Random.Range(-2f, 2f), Suelo + Random.Range(1.5f, 4.5f), 0f), new Color(1f, 0.7f, 0.88f), 2, 2.4f, 0.22f, true);
        });
        ojoQuiere = 0f;
        aplasta = 0f;
        yield return new WaitForSeconds(0.5f);
    }

    private float encogido;

    // ---------------------------------------------------------------- Colocar

    protected override void Update()
    {
        base.Update();
        if (sala == null || cayendo || Vencido) return;

        // Con la luz cerca se mete en el sombrero. Aturdido o hinchado no puede
        bool luz = FocoLuz.En(new Vector2(x, Suelo + 2f), -0.6f);
        bool libre = !Vulnerable || Haciendo == "respira";
        cierraQuiere = luz && libre && !puedeAtragantarse ? 1f : Haciendo == "despierta" ? cierraQuiere : 0f;
        if (cierra > 0.5f && Haciendo == "respira") Vulnerable = false;
        zona.enabled = true;
        if (Time.time > tregua && Haciendo != "salto" && Haciendo != "atragantado" && Haciendo != "respira" && Haciendo != "despierta") TocarCaja(new Vector2(x, Suelo + alto + 1.2f), new Vector2(2.2f, 2.2f), 1, 8f, 5.5f);
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        cierra = Mathf.MoveTowards(cierra, cierraQuiere, dt * 4.5f);
        inclina = Mathf.Lerp(inclina, inclinaQuiere, 1f - Mathf.Exp(-dt * 6f));
        brilloOjo = Mathf.Lerp(brilloOjo, ojoQuiere * (1f - 0.8f * cierra), 1f - Mathf.Exp(-dt * 7f));

        float c = Suave(cierra), respira = Mathf.Sin(Time.time * 2.4f) * 0.02f, e = Mathf.Lerp(1f, 0.52f, encogido);
        float tir = Mathf.Sin(Time.time * 50f) * 0.06f * tiembla;
        transform.position = new Vector3(x + tir, Suelo2 + alto, profundidad);
        float giro = mira > 0f ? -26f : 26f;
        cuerpo.localRotation = Quaternion.Slerp(cuerpo.localRotation, Quaternion.Euler(0f, giro, 0f), 1f - Mathf.Exp(-dt * 6f));
        float ancho = 1f + aplasta * 0.55f + hincha * 0.22f, largo = 1f - aplasta - 0.24f * c + hincha * 0.08f + respira;
        cuerpo.localScale = new Vector3(ancho, largo, ancho) * e;
        // El sombrero baja y tapa la cara cuando se cierra; si no, se ladea
        sombrero.localPosition = new Vector3(0f, 3.1f - 1.55f * c + 0.25f * hincha, 0f);
        sombrero.localScale = new Vector3(Mathf.Lerp(1f, 0.74f, c) + hincha * 0.10f, Mathf.Lerp(1f, 1.18f, c), Mathf.Lerp(1f, 0.74f, c) + hincha * 0.10f);
        sombrero.localRotation = Quaternion.Euler(-Mathf.Abs(inclina) * 0.6f, 0f, inclina * (mira > 0f ? -1f : 1f) * 0.6f + Mathf.Sin(Time.time * 1.7f) * 1.5f);

        float abre = Mathf.Clamp(brilloOjo, 0.08f, 1.3f);
        ojoIzq.localScale = ojoDer.localScale = new Vector3(1f, abre, 1f);
        dientes.localScale = new Vector3(1f, 1f - 0.12f * Mathf.Sin(Time.time * 9f) * tiembla, 1f);
        foreach (Renderer r in ojos) Pintar(r, 2f * brilloOjo);
        Pintar(laminas, brilloLam * (1f - 0.7f * c));
        luzLaminas.intensity = brilloLam * 9f * (1f - 0.8f * c);
    }

    private float Suelo2 => sala != null ? Suelo : transform.position.y;

    void Pintar(Renderer r, float valor)
    {
        r.GetPropertyBlock(bloque);
        bloque.SetFloat(Brillo, valor);
        r.SetPropertyBlock(bloque);
    }
}
