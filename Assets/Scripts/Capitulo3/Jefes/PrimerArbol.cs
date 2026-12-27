using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// El Primer Árbol, final del capítulo 3. No se le mata: una sombra lo tiene agarrado por tres nudos.
/// Cada nudo se abre con una parte de lo aprendido: el primero con la luz encendida, el segundo con un destello
/// y el tercero alternando raíces y setas para llegar. Rotos los tres, Oru le llena el corazón de luz y el árbol revive.
/// Los brazos son cadenas de piezas que siguen una curva del hombro a la mano.
/// </summary>
[DefaultExecutionOrder(60)]
public class PrimerArbol : JefeSala
{
    [System.Serializable]
    public class Brazo
    {
        public Transform mano;
        public Transform[] piezas;
        public Vector3 hombro;
        [HideInInspector] public Vector3 p, reposo;
        [HideInInspector] public float cae;
    }

    [Header("Partes")]
    public Brazo[] brazos;
    public NudoArbol[] nudos;
    public Renderer tronco, raices, corazon;
    public Renderer[] ojos;
    public Transform garras;
    public Light luzCorazon, luzOjos;
    [Tooltip("Ramilletes de la copa: brotan al final")]
    public Transform[] hojas;

    [Header("Ayudas de cada parte (se encienden por turnos)")]
    public GameObject[] ayudas;

    [Header("Ataques (copias apagadas)")]
    public GameObject bellota;
    public GameObject sombra;

    [Header("Final")]
    public Vector2 sitioCorazon = new Vector2(62f, 0f);
    public float segundosDeLuz = 5f;
    public Transform tapaSuelo;
    public string tituloSiguiente = "";

    private static readonly int Brillo = Shader.PropertyToID("_Brillo"), Vena = Shader.PropertyToID("_Vena"), Tinte = Shader.PropertyToID("_TinteBrillo"), Oscurecer = Shader.PropertyToID("_Oscurecer"), Faro = Shader.PropertyToID("_OruFaro");

    private int fase = -1;
    private float brilloOjos, ojosQuiere, vena, llena, sacude;
    private Color colorOjos = new Color(1f, 1f, 1f);
    private readonly List<GameObject> bichos = new List<GameObject>();
    private Penumbra penumbra;
    private Vector3[] tamanoHojas;
    private bool reviviendo;

    /// <summary>0-1: cuánta luz le ha entrado ya en el corazón.</summary>
    public float Llena => llena;
    public int Fase => fase;

    protected override void Awake()
    {
        vidaMaxima = 0f;
        foreach (NudoArbol n in nudos) vidaMaxima += n.golpes;
        base.Awake();
        fuerzaDestello = 0.12f;
        foreach (GameObject a in ayudas) a.SetActive(false);
        bellota.SetActive(false);
        tamanoHojas = new Vector3[hojas.Length];
        for (int i = 0; i < hojas.Length; i++)
        {
            tamanoHojas[i] = hojas[i].localScale;
            hojas[i].localScale = Vector3.one * 0.001f;
        }
        foreach (Brazo b in brazos) b.p = b.reposo = b.mano.position;
        ojosQuiere = 0f;
    }

    // ---------------------------------------------------------------- Pelea

    protected override IEnumerator Pelear()
    {
        penumbra = Penumbra.Tomar();

        Haciendo = "despierta";
        yield return Durante(1.6f, t => { penumbra.Poner(0.6f * t); sacude = t * 0.5f; ojosQuiere = t; });
        sacude = 0f;
        Efectos.Sacudir(0.6f);
        SonidosCapitulo.Tocar("anillo", 1f, 0.45f);
        yield return new WaitForSeconds(0.7f);

        for (fase = 0; fase < 3; fase++)
        {
            nudos[fase].Activo = true;
            ayudas[fase].SetActive(true);
            foreach (Transform t in ayudas[fase].transform) Efectos.Salpicar(t.position, new Color(1f, 0.85f, 0.5f), 10, 3f, 0.25f, true);
            int turno = 0;
            while (!nudos[fase].Roto)
            {
                yield return Turno(turno);
                turno++;
            }
            yield return Dolor();
            ayudas[fase].SetActive(false);
        }
        fase = 3;
        Vencer();
    }

    public void NudoGolpeado(NudoArbol n)
    {
        Restar(1f);
        sacude = 0.5f;
        brilloOjos = 3f;
    }

    bool Roto => nudos[Mathf.Clamp(fase, 0, 2)].Roto;

    IEnumerator Turno(int t)
    {
        int cual = oru.position.x < sala.Centro ? 0 : 1;
        switch (fase)
        {
            case 0:
                if (t % 3 == 2) yield return Barrido(1 - cual);
                else yield return Manotazo(cual);
                break;
            case 1:
                if (t % 3 == 0) yield return Lluvia(5);
                else if (t % 3 == 1) yield return Manotazo(cual);
                else yield return Barrido(cual);
                break;
            default:
                if (t % 4 == 0) yield return Manotazo(cual);
                else if (t % 4 == 1) yield return Lluvia(6);
                else if (t % 4 == 2) { Soltar(sombra, new Vector3(sala.Centro + (cual == 0 ? 11f : -11f), Suelo + 0.1f, 0.5f), 1); yield return Barrido(1 - cual); }
                else yield return Manotazo(cual);
                break;
        }
        Haciendo = "respira";
        for (float s = 0f; s < (fase == 0 ? 1.5f : 1.15f) && !Roto; s += Time.deltaTime) yield return null;
    }

    /// <summary>Levanta la mano encima de Oru, la deja un momento y la descarga.</summary>
    IEnumerator Manotazo(int i)
    {
        Brazo b = brazos[i];
        Haciendo = "aviso manotazo";
        Vector3 de = b.p;
        float x = oru.position.x;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.05f)
        {
            if (t < 0.8f) x = Mathf.Clamp(oru.position.x + cuerpoOru.linearVelocity.x * 0.12f, sala.minimo.x + 1.6f, sala.maximo.x - 1.6f);
            Vector3 alto = new Vector3(x, Suelo + 9.4f + 0.7f * Mathf.Sin(t * Mathf.PI), 0.9f);
            b.p = Vector3.Lerp(b.p, alto, 1f - Mathf.Exp(-Time.deltaTime * 7f)) + Vector3.right * (t > 0.8f ? Mathf.Sin(Time.time * 60f) * 0.05f : 0f);
            yield return null;
        }

        Haciendo = "manotazo";
        Vector3 arriba = b.p, abajo = new Vector3(b.p.x, Suelo + 3.1f, 0.9f);
        yield return Durante(0.2f, t =>
        {
            b.p = Vector3.Lerp(arriba, abajo, t * t);
            TocarCaja(new Vector2(b.p.x, b.p.y - 1.7f), new Vector2(3.0f, 3.0f), 1, 10f, 6f);
        });
        Efectos.GolpeSuelo(new Vector3(b.p.x, Suelo, 0.4f), 3f);
        Efectos.Sacudir(0.55f);
        SonidosCapitulo.Tocar("picado_suelo", 1f, 0.5f);
        TocarCaja(new Vector2(b.p.x, Suelo + 0.4f), new Vector2(5.4f, 0.8f), 1, 9f, 6f);
        for (float t = 0f; t < 0.75f; t += Time.deltaTime) yield return null;
        yield return Recoger(b, 0.7f);
    }

    /// <summary>Pasa el brazo a ras de suelo de un lado a otro. Hay que saltarlo.</summary>
    IEnumerator Barrido(int i)
    {
        Brazo b = brazos[i];
        Haciendo = "aviso barrido";
        float s = i == 0 ? 1f : -1f;
        Vector3 inicio = new Vector3(i == 0 ? sala.minimo.x + 1.4f : sala.maximo.x - 1.4f, Suelo + 3.4f, 0.9f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.0f)
        {
            b.p = Vector3.Lerp(b.p, inicio + Vector3.right * Mathf.Sin(Time.time * 50f) * 0.06f * t, 1f - Mathf.Exp(-Time.deltaTime * 6f));
            yield return null;
        }
        Haciendo = "barrido";
        float largo = sala.maximo.x - sala.minimo.x - 2.8f, vel = 15f;
        for (float d = 0f; d < largo; d += vel * Time.deltaTime)
        {
            b.p = inicio + new Vector3(s * d, -0.55f, 0f);
            TocarCaja(new Vector2(b.p.x, Suelo + 0.85f), new Vector2(2.0f, 1.6f), 1, 9f, 7f);
            if (Random.value < Time.deltaTime * 40f) Efectos.PolvoCarrera(new Vector3(b.p.x - s, Suelo, 0.4f), s);
            yield return null;
        }
        Efectos.Sacudir(0.3f);
        yield return Recoger(b, 0.9f);
    }

    IEnumerator Recoger(Brazo b, float dura)
    {
        Vector3 de = b.p;
        yield return Durante(dura, t => b.p = Vector3.Lerp(de, b.reposo, Suave(t)) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 2.2f);
    }

    /// <summary>Sacude la copa y caen bellotas de piedra. Donde va a caer cada una baja antes un hilo de polvo.</summary>
    IEnumerator Lluvia(int cuantas)
    {
        Haciendo = "aviso lluvia";
        yield return Durante(0.8f, t => sacude = t);
        Haciendo = "lluvia";
        for (int i = 0; i < cuantas; i++)
        {
            float x = i % 2 == 0 ? oru.position.x + Random.Range(-1f, 1f) : Random.Range(sala.minimo.x + 1.5f, sala.maximo.x - 1.5f);
            StartCoroutine(Bellota(Mathf.Clamp(x, sala.minimo.x + 1f, sala.maximo.x - 1f)));
            yield return new WaitForSeconds(0.36f);
        }
        sacude = 0f;
        yield return new WaitForSeconds(0.9f);
    }

    IEnumerator Bellota(float x)
    {
        float arriba = sala.maximo.y - 0.5f;
        for (float t = 0f; t < 0.55f; t += Time.deltaTime)
        {
            if (Random.value < Time.deltaTime * 30f) Efectos.Salpicar(new Vector3(x + Random.Range(-0.3f, 0.3f), Suelo + Random.Range(4f, 11f), 0.4f), new Color(0.7f, 0.6f, 0.35f), 1, 0.8f, 0.12f);
            yield return null;
        }
        GameObject g = Instantiate(bellota, new Vector3(x, arriba, 0.5f), Quaternion.Euler(0f, 0f, Random.Range(-25f, 25f)), transform);
        g.SetActive(true);
        float y = arriba, v = 4f;
        while (y > Suelo + 0.5f)
        {
            v += 30f * Time.deltaTime;
            y -= v * Time.deltaTime;
            g.transform.position = new Vector3(x, y, 0.5f);
            g.transform.Rotate(0f, 0f, 160f * Time.deltaTime);
            if (Tocar(new Vector2(x, y), 0.55f, 1, 6f, 5f)) break;
            yield return null;
        }
        Efectos.Rotura(new Vector3(x, Mathf.Max(y, Suelo + 0.3f), 0.4f), 0.9f);
        Efectos.Sacudir(0.12f);
        Destroy(g);
    }

    void Soltar(GameObject que, Vector3 donde, int maximo)
    {
        bichos.RemoveAll(b => b == null);
        if (que == null || bichos.Count >= maximo + 1) return;
        Efectos.Salpicar(donde + Vector3.up * 0.8f, new Color(0.35f, 0.25f, 0.7f), 16, 4f, 0.4f);
        bichos.Add(Instantiate(que, donde, Quaternion.identity));
    }

    IEnumerator Dolor()
    {
        Haciendo = "herido";
        foreach (GameObject b in bichos) if (b != null) { Efectos.EnemigoRoto(b); Destroy(b); }
        bichos.Clear();
        brilloOjos = 4f;
        ojosQuiere = 0.3f;
        Efectos.Sacudir(0.6f);
        if (fase < 2) OrbeCuracion.CrearEn(new Vector3(sala.Centro + (fase == 0 ? 6f : -6f), Suelo + 0.6f, 0.5f));
        Brazo a = brazos[0], c = brazos[1];
        Vector3 pa = a.p, pc = c.p;
        yield return Durante(1.8f, t =>
        {
            sacude = 1f - t;
            a.p = Vector3.Lerp(pa, a.reposo + Vector3.up * 2f * Mathf.Sin(t * 9f) * (1f - t), Suave(t * 2f));
            c.p = Vector3.Lerp(pc, c.reposo + Vector3.up * 2f * Mathf.Sin(t * 8f + 1f) * (1f - t), Suave(t * 2f));
        });
        sacude = 0f;
        ojosQuiere = 1f;
        yield return new WaitForSeconds(0.4f);
    }

    // ---------------------------------------------------------------- Final

    /// <summary>La sombra lo suelta. Oru se pone delante del corazón y lo llena de luz.</summary>
    protected override IEnumerator Caer()
    {
        reviviendo = true;
        StopCoroutine(nameof(Lluvia));
        foreach (GameObject b in bichos) if (b != null) Destroy(b);
        Haciendo = "se suelta";
        ojosQuiere = 0f;
        Brazo a = brazos[0], c = brazos[1];
        Vector3 pa = a.p, pc = c.p, fa = new Vector3(sala.Centro - 7.4f, Suelo + 3.1f, 1.8f), fc = new Vector3(sala.Centro + 7.4f, Suelo + 3.1f, 1.8f);
        yield return Durante(1.6f, t =>
        {
            penumbra.Poner(Mathf.Lerp(0.6f, 0.95f, t));
            a.p = Vector3.Lerp(pa, fa, Suave(t));
            c.p = Vector3.Lerp(pc, fc, Suave(t));
            if (Random.value < Time.deltaTime * 60f) Efectos.Salpicar(new Vector3(sala.Centro + Random.Range(-5f, 5f), Suelo + Random.Range(2f, 14f), 0.6f), new Color(0.35f, 0.2f, 0.7f), 2, 3f, 0.4f);
        });

        // Las garras que tapaban el corazón se abren
        Vector3 g0 = garras.localScale;
        yield return Durante(1.2f, t => { garras.localScale = Vector3.Lerp(g0, new Vector3(g0.x * 1.7f, g0.y, g0.z * 1.7f), Suave(t)); luzCorazon.intensity = 14f * t; });
        garras.gameObject.SetActive(false);
        Haciendo = "corazon";

        float dicho = 0f;
        while (llena < 1f)
        {
            LuzCascara l = LuzCascara.Actual;
            bool cerca = Mathf.Abs(oru.position.x - sitioCorazon.x) < 4.2f;
            if (cerca && l != null)
            {
                l.Llenar();
                if (l.Encendida) llena = Mathf.Min(1f, llena + Time.deltaTime / segundosDeLuz);
            }
            if (!(cerca && l != null && l.Encendida)) llena = Mathf.Max(0f, llena - Time.deltaTime * 0.05f);
            dicho += Time.deltaTime;
            float late = Mathf.Max(0f, Mathf.Sin(Time.time * Mathf.Lerp(2.4f, 6f, llena)));
            luzCorazon.intensity = 12f + 60f * llena + 14f * late;
            vena = llena * 0.75f + 0.12f * late * (0.3f + llena);
            if (llena > 0f && Random.value < Time.deltaTime * (10f + 50f * llena)) Efectos.Salpicar(new Vector3(oru.position.x + Random.Range(-0.5f, 0.5f), oru.position.y + Random.Range(0.8f, 2.4f), 0.8f), new Color(1f, 0.85f, 0.5f), 1, 2f, 0.16f, true);
            yield return null;
        }

        Haciendo = "revive";
        vidaOru.Proteger(30f);
        Efectos.Sacudir(0.5f);
        SonidosCapitulo.Tocar("latido", 1f, 0.6f);
        colorOjos = new Color(2.6f, 2.4f, 0.22f);
        for (int i = 0; i < hojas.Length; i++) StartCoroutine(Brotar(i, 0.4f + 2.6f * i / hojas.Length));
        yield return Durante(4.2f, t =>
        {
            float k = Suave(t);
            vena = Mathf.Lerp(0.75f, 1.6f, k);
            ojosQuiere = 1.1f * Suave(t * 2f - 0.4f);
            penumbra.Poner(Mathf.Lerp(0.95f, -0.35f, k));
            luzCorazon.intensity = Mathf.Lerp(72f, 46f, k);
            a.p = Vector3.Lerp(fa, new Vector3(sala.Centro - 5.2f, Suelo + 7.4f, 2.4f), k);
            c.p = Vector3.Lerp(fc, new Vector3(sala.Centro + 5.2f, Suelo + 7.4f, 2.4f), k);
            Shader.SetGlobalVector(Faro, new Vector4(sala.Centro, Suelo + 2f, 0f, 60f * k));
            if (Random.value < Time.deltaTime * 60f) Efectos.Salpicar(new Vector3(sala.Centro + Random.Range(-14f, 14f), Suelo + Random.Range(0.3f, 15f), 0.6f), new Color(1f, 0.88f, 0.45f), 1, 1.2f, 0.2f, true);
        });
        yield return new WaitForSeconds(2.2f);

        // Bajo las raíces hay agua: el suelo se abre y Oru cae hacia el capítulo siguiente
        Haciendo = "se abre";
        for (float t = 0f; t < 1.4f; t += Time.deltaTime)
        {
            Efectos.Sacudir(0.12f);
            if (Random.value < Time.deltaTime * 50f) Efectos.Salpicar(new Vector3(oru.position.x + Random.Range(-2.5f, 2.5f), Suelo + 0.1f, 0f), new Color(0.35f, 0.8f, 1f), 2, 5f, 0.2f, true);
            Shader.SetGlobalVector(Faro, new Vector4(sala.Centro, Suelo + 2f, 0f, 60f));
            yield return null;
        }
        Efectos.GolpeSuelo(new Vector3(oru.position.x, Suelo, 0.4f), 3f);
        TarjetaCapitulo.Mostrar(4, "MAREA", Progreso.EscenaDe(4));
        yield return new WaitForSeconds(20f);
    }

    IEnumerator Brotar(int i, float espera)
    {
        yield return new WaitForSeconds(espera);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f)
        {
            float k = Suave(t);
            hojas[i].localScale = tamanoHojas[i] * (k + 0.22f * Mathf.Sin(t * Mathf.PI));
            yield return null;
        }
        hojas[i].localScale = tamanoHojas[i];
    }

    // ---------------------------------------------------------------- Colocar

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        foreach (Brazo b in brazos)
        {
            float s = Mathf.Sign(b.hombro.x - transform.position.x);
            Vector3 mece = Haciendo == "respira" || sala == null ? new Vector3(Mathf.Sin(Time.time * 0.9f + s) * 0.25f, Mathf.Sin(Time.time * 1.3f + s) * 0.3f, 0f) : Vector3.zero;
            Vector3 fin = b.p + mece, ini = b.hombro, codo = (ini + fin) * 0.5f + new Vector3(s * 3.2f, 3.4f, 0.4f);
            Vector3 c1 = Vector3.Lerp(ini, codo, 0.75f), c2 = Vector3.Lerp(fin, codo, 0.75f);
            Vector3 antes = ini;
            for (int i = 0; i < b.piezas.Length; i++)
            {
                float t = (i + 1f) / b.piezas.Length;
                Vector3 q = Curva(ini, c1, c2, fin, t), d = q - antes;
                b.piezas[i].position = antes;
                b.piezas[i].rotation = Quaternion.FromToRotation(Vector3.down, d);
                float g = Mathf.Lerp(1.35f, 0.8f, t);
                b.piezas[i].localScale = new Vector3(g, d.magnitude, g);
                antes = q;
            }
            Vector3 cuelga = Vector3.Slerp((fin - c2).normalized, Vector3.down, 0.72f);
            b.mano.position = fin;
            b.mano.rotation = Quaternion.Slerp(b.mano.rotation, Quaternion.FromToRotation(Vector3.down, cuelga), 1f - Mathf.Exp(-dt * 10f));
        }

        transform.position = new Vector3(transform.position.x, transform.position.y, transform.position.z);
        float tir = Mathf.Sin(Time.time * 47f) * 0.05f * sacude;
        tronco.transform.parent.localPosition = new Vector3(tir, 0f, 0f);
        if (sacude > 0.4f && !reviviendo && Haciendo != "aviso lluvia") sacude = Mathf.MoveTowards(sacude, 0f, dt);
        brilloOjos = Mathf.Lerp(brilloOjos, ojosQuiere * (1f + 0.12f * Mathf.Sin(Time.time * 3f)), 1f - Mathf.Exp(-dt * 4f));
        foreach (Renderer r in ojos)
        {
            r.GetPropertyBlock(bloque);
            bloque.SetFloat(Brillo, brilloOjos * 2f);
            bloque.SetVector(Tinte, colorOjos);
            r.SetPropertyBlock(bloque);
        }
        luzOjos.intensity = brilloOjos * 12f;
        luzOjos.color = Color.Lerp(new Color(0.6f, 0.35f, 1f), new Color(1f, 0.75f, 0.35f), reviviendo ? Mathf.Clamp01(llena) : 0f);

        Vector4 v = new Vector4(2.3f, 1.45f, 0.35f, 1f) * (0.05f + vena * 1.3f);
        foreach (Renderer r in new[] { tronco, raices })
        {
            r.GetPropertyBlock(bloque);
            bloque.SetVector(Vena, v);
            bloque.SetFloat(Oscurecer, Mathf.Clamp01(0.30f - vena * 0.4f));
            r.SetPropertyBlock(bloque);
        }
        corazon.GetPropertyBlock(bloque);
        bloque.SetFloat(Brillo, 0.25f + 1.8f * Mathf.Max(llena, vena * 0.6f));
        corazon.SetPropertyBlock(bloque);
    }

    static Vector3 Curva(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
    {
        float u = 1f - t;
        return u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
    }
}
