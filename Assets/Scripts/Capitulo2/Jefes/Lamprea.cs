using System.Collections;
using UnityEngine;

/// <summary>
/// La Lamprea, jefe de la garganta. Vive dentro de las paredes y sale por los agujeros:
/// - Morder: el agujero se hincha, sale disparada y se queda clavada en el suelo. Es cuando se le puede dar.
/// - Absorber: asoma por una pared y tira de Oru. Solo se aguanta colgado de la espada.
/// - Cruzar (a partir de media vida): pasa de un agujero a otro barriendo el suelo. En los rincones no llega.
/// El Animator mueve la boca, los dientes y la lengua; los huesos del cuerpo los coloca este script a lo largo de un recorrido.
/// </summary>
[DefaultExecutionOrder(100)]
public class Lamprea : JefeSala
{
    [Header("Partes")]
    public Animator animador;
    [Tooltip("cuerpo_00 (la cabeza) a cuerpo_14 (la cola)")]
    public Transform[] huesos;
    public SkinnedMeshRenderer dibujo;
    public BoxCollider branquias;
    public Light luz;
    public AgujeroCarne[] techo;
    public AgujeroCarne izquierda, derecha;

    [Header("Morder")]
    public float avisoMordisco = 1.15f;
    public float duracionCaida = 0.3f;
    public float atascada = 3.4f;

    [Header("Absorber")]
    public float duracionAbsorber = 2.9f;
    public float fuerzaMaxima = 10.5f;

    [Header("Cruzar")]
    public float velocidadCruce = 17f;

    public float profundidad = 2.1f;

    private const float LARGO = 15.5f, RADIO = 1.65f;

    private Recorrido camino;
    private float avance, serpenteo = 0.12f, ritmo = 2.4f, brillo = 0.5f, brilloQuiere = 0.5f, tiron;
    private Vector3 arriba = Vector3.up;
    private Quaternion[] reposo;
    private Vector3[] sitios;
    private bool escondida = true, suelta;
    private ClavarEspada clavar;
    private ParticleSystem aire;
    private AgujeroCarne ultimo;
    private bool orbeSoltado;
    private int materialBranquias = -1;
    private static readonly int Brillo = Shader.PropertyToID("_Brillo"), Oscurecer = Shader.PropertyToID("_Oscurecer");

    protected override void Awake()
    {
        base.Awake();
        // Cómo está girado cada hueso respecto a la dirección del cuerpo, con el modelo recto
        Vector3 hacia = (huesos[0].position - huesos[huesos.Length - 1].position).normalized;
        Quaternion q = Quaternion.Inverse(Quaternion.LookRotation(hacia, animador.transform.up));
        reposo = new Quaternion[huesos.Length];
        for (int i = 0; i < huesos.Length; i++) reposo[i] = q * huesos[i].rotation;
        sitios = new Vector3[huesos.Length + 1];
        dibujo.localBounds = new Bounds(Vector3.zero, Vector3.one * 90f);
        for (int i = 0; i < dibujo.sharedMaterials.Length; i++) if (dibujo.sharedMaterials[i].name.Contains("Branquias")) materialBranquias = i;
        branquias.enabled = false;
        dibujo.enabled = false;
        luz.enabled = false;
        CrearAire();
    }

    // ---------------------------------------------------------------- Pelea

    protected override IEnumerator Pelear()
    {
        clavar = oru.GetComponent<ClavarEspada>();
        Efectos.Sacudir(0.4f);
        yield return new WaitForSeconds(0.5f);

        int turno = 0;
        while (true)
        {
            if (!MediaVida)
            {
                if (turno % 3 == 2) yield return Absorber();
                else yield return Morder(false, turno == 0 ? 1.4f : 1f);
            }
            else
            {
                if (!orbeSoltado)
                {
                    orbeSoltado = true;
                    OrbeCuracion.CrearEn(new Vector3(sala.Centro, Suelo + 0.6f, 0.5f));
                }
                switch (turno % 4)
                {
                    case 0: yield return Cruzar(); break;
                    case 1: yield return Morder(true, 0.8f); yield return Morder(false, 0.62f); break;
                    case 2: yield return Absorber(); break;
                    default: yield return Morder(false, 0.75f); break;
                }
            }
            turno++;
            yield return new WaitForSeconds(MediaVida ? 0.55f : 0.8f);
        }
    }

    IEnumerator Morder(bool amago, float ritmoAviso)
    {
        AgujeroCarne sale = Cercano();
        ultimo = sale;
        Haciendo = "aviso morder";
        Vector3 boca = sale.transform.position;
        float x = boca.x, aviso = avisoMordisco * ritmoAviso;

        yield return Durante(aviso, t =>
        {
            sale.hinchado = Mathf.Clamp01(t * 1.5f);
            if (Random.value < Time.deltaTime * 9f) Efectos.Salpicar(new Vector3(x + Random.Range(-0.9f, 0.9f), boca.y - 1.8f, 0.4f), new Color(1f, 0.55f, 0.42f), 1, 0.6f, 0.22f);
            Efectos.Sacudir(0.10f + 0.12f * t);
        });

        Vector3 suelo = new Vector3(x, Suelo, profundidad);
        camino = new Recorrido(new Vector3(x, boca.y + 6f, profundidad), new Vector3(x, boca.y, profundidad), suelo);
        arriba = x < sala.Centro ? Vector3.left : Vector3.right;
        serpenteo = 0.05f;
        Asomar(camino.Largo - (boca.y - Suelo) - 1f);
        animador.CrossFadeInFixedTime("Morder", 0.04f);
        yield return new WaitForSeconds(0.16f);
        sale.abierto = 1f;

        Haciendo = "morder";
        float desde = avance, hasta = camino.Largo + 0.25f;
        yield return Durante(duracionCaida, t =>
        {
            avance = Mathf.Lerp(desde, hasta, t * t);
            TocarCuerpo(1.75f);
        });
        TocarCaja(new Vector2(x, Suelo + 1.2f), new Vector2(4.6f, 2.4f));
        Efectos.GolpeSuelo(new Vector3(x, Suelo, 0.5f), 2.4f);
        SonidosCapitulo.TocarEn("dientes", suelo, 1f, 0.75f);

        if (!amago)
        {
            animador.CrossFadeInFixedTime("Atascada", 0.12f);
            brilloQuiere = 3.4f;
            serpenteo = 0.28f; ritmo = 13f;
            Haciendo = "atascada";
            AbrirGuardia();
            branquias.enabled = true;
            float fin = Time.time + atascada * (MediaVida ? 0.82f : 1f);
            while (Time.time < fin && !Harto) yield return null;
            CerrarGuardia();
        }
        else yield return new WaitForSeconds(0.14f);

        yield return Volver(sale, amago ? 0.38f : 0.6f);
    }

    IEnumerator Absorber()
    {
        // Sale por la pared que Oru tiene más lejos: le queda otra cerca para clavarse
        bool porDerecha = oru.position.x < sala.Centro;
        AgujeroCarne sale = porDerecha ? derecha : izquierda;
        Haciendo = "aviso absorber";
        float s = porDerecha ? 1f : -1f;
        Vector3 b = sale.transform.position;

        yield return Durante(1.2f, t => { sale.hinchado = Mathf.Clamp01(t * 1.4f); Efectos.Sacudir(0.12f + 0.1f * t); });

        camino = new Recorrido(new Vector3(b.x + s * 8f, b.y, profundidad), new Vector3(b.x, b.y, profundidad), new Vector3(b.x - s * 4.2f, b.y - 0.9f, profundidad), new Vector3(b.x - s * 7.6f, b.y - 3.6f, profundidad));
        arriba = Vector3.up;
        serpenteo = 0.16f; ritmo = 3f;
        Asomar(7f);
        sale.abierto = 1f;
        animador.CrossFadeInFixedTime("Morder", 0.04f);
        float desde = avance;
        yield return Durante(0.5f, t => { avance = Mathf.Lerp(desde, camino.Largo, 1f - (1f - t) * (1f - t)); TocarCuerpo(1.6f); });

        animador.CrossFadeInFixedTime("Absorber", 0.15f);
        Haciendo = "absorber";
        aire.Play();
        SonidosCapitulo.Tocar("baba", 0.9f, 0.5f);
        bool pillado = false;
        for (float t = 0f; t < duracionAbsorber && !pillado; t += Time.deltaTime)
        {
            tiron = Mathf.Lerp(2f, fuerzaMaxima, Mathf.Clamp01(t / 0.9f));
            avance = camino.Largo + Mathf.Sin(Time.time * 5f) * 0.25f;
            Efectos.Sacudir(0.22f);
            pillado = DistanciaAOru(Boca) < 1.5f && Tocar(Boca, 1.5f, 1, 13f, 6f);
            yield return null;
        }
        tiron = 0f;
        aire.Stop();
        if (pillado)
        {
            animador.CrossFadeInFixedTime("Morder", 0.05f);
            Efectos.Salpicar(Boca, new Color(0.9f, 0.4f, 0.35f), 16, 6f, 0.45f);
            yield return new WaitForSeconds(0.5f);
        }
        yield return Volver(sale, 0.7f);
    }

    IEnumerator Cruzar()
    {
        bool haciaDerecha = oru.position.x < sala.Centro;
        AgujeroCarne entra = haciaDerecha ? izquierda : derecha, sale = haciaDerecha ? derecha : izquierda;
        float s = haciaDerecha ? 1f : -1f, y = Suelo + RADIO + 0.15f, x0 = entra.transform.position.x, x1 = sale.transform.position.x, y0 = entra.transform.position.y, y1 = sale.transform.position.y;

        Haciendo = "aviso cruzar";
        // Avisa levantando polvo por todo el suelo que va a barrer
        yield return Durante(1.35f, t =>
        {
            entra.hinchado = Mathf.Clamp01(t * 1.4f);
            sale.hinchado = 0.45f * entra.hinchado;
            Efectos.Sacudir(0.15f + 0.15f * t);
            if (Random.value < Time.deltaTime * 26f) Efectos.Rotura(new Vector3(Mathf.Lerp(x0 + s * 6.5f, x1 - s * 6.5f, Random.value), Suelo + 0.1f, 0f), 0.4f);
        });

        float z = 1.2f;
        camino = new Recorrido(new Vector3(x0 - s * 8f, y0, z), new Vector3(x0, y0, z), new Vector3(x0 + s * 3.4f, y0 - 1.1f, z), new Vector3(x0 + s * 6.8f, y0 - 4.8f, z), new Vector3(x0 + s * 10.5f, y, z),
            new Vector3((x0 + x1) * 0.5f, y, z), new Vector3(x1 - s * 10.5f, y, z), new Vector3(x1 - s * 6.8f, y1 - 4.8f, z), new Vector3(x1 - s * 3.4f, y1 - 1.1f, z), new Vector3(x1, y1, z), new Vector3(x1 + s * 8f, y1, z));
        arriba = Vector3.up;
        serpenteo = 0.2f; ritmo = 9f;
        Asomar(7f);
        entra.abierto = sale.abierto = 1f;
        animador.CrossFadeInFixedTime("Absorber", 0.05f);
        SonidosCapitulo.Tocar("dientes", 0.9f, 0.6f);

        Haciendo = "cruzar";
        float fin = camino.Largo - 8f + LARGO + 1f;
        while (avance < fin)
        {
            avance += velocidadCruce * Time.deltaTime;
            TocarCuerpo(RADIO);
            Efectos.Sacudir(0.34f);
            if (Boca.y < Suelo + 3f && Random.value < Time.deltaTime * 30f) Efectos.Rotura(new Vector3(Boca.x, Suelo + 0.2f, 0f), 0.9f);
            yield return null;
        }
        Esconder();
        entra.hinchado = sale.hinchado = entra.abierto = sale.abierto = 0f;
    }

    /// <summary>Se arranca del techo y cae entera, como un árbol, hacia el lado donde cabe.</summary>
    protected override IEnumerator Caer()
    {
        CerrarGuardia();
        tiron = 0f;
        aire.Stop();
        suelta = true;
        animador.CrossFadeInFixedTime("Morir", 0.1f);
        foreach (AgujeroCarne a in techo) a.hinchado = 0f;

        float x = sitios[0].x, lado = x < sala.Centro ? 1f : -1f;
        Vector3 pie = new Vector3(x, Suelo + 1.2f, profundidad);
        Efectos.Sacudir(0.5f);
        Efectos.Rotura(new Vector3(x, sala.maximo.y - 0.5f, 0f), 2.2f);

        bool golpeado = false;
        const float cae = 1.25f;
        for (float t = 0f; t < 3.2f; t += Time.deltaTime)
        {
            float z = Mathf.Lerp(profundidad, 2.7f, Suave(t / cae));
            Vector3 p = new Vector3(pie.x, pie.y, z);
            sitios[0] = p + new Vector3(-lado * 0.4f, 0f, 0f);
            for (int i = 1; i < sitios.Length; i++)
            {
                float k = Mathf.Clamp01((t - i * 0.018f) / cae);
                float bote = t > cae ? Mathf.Exp(-(t - cae) * 3.4f) * Mathf.Abs(Mathf.Sin((t - cae) * 7f)) * 9f * Mathf.InverseLerp(2f, 14f, i) : 0f;
                float ang = (90f * (1f - Mathf.Pow(k, 2.3f)) + bote) * Mathf.Deg2Rad;
                float colea = t > cae ? Mathf.Sin(t * 11f - i * 0.8f) * 0.16f * Mathf.Exp(-(t - cae) * 1.6f) : 0f;
                p += new Vector3(Mathf.Cos(ang) * lado, Mathf.Sin(ang) + colea, 0f);
                p.y = Mathf.Max(p.y, Suelo + 1.35f + 0.1f * Mathf.Sin(i * 1.3f));
                sitios[i] = p;
            }
            arriba = Vector3.Slerp(x < sala.Centro ? Vector3.left : Vector3.right, Vector3.up, Suave(t / cae));
            ColocarHuesos();
            brillo = Mathf.Lerp(3f, 0f, t / 2.6f);

            if (!golpeado && t > cae * 0.96f)
            {
                golpeado = true;
                for (int i = 2; i < 14; i += 3) Efectos.GolpeSuelo(new Vector3(x + lado * i, Suelo, 0.3f), 1.6f);
                foreach (AgujeroCarne a in techo) a.abierto = 0f;
            }
            yield return null;
        }

        brillo = brilloQuiere = 0f;
        yield return Durante(1.2f, t => PonerEnTodos(Oscurecer, 0.45f * t));
        animador.speed = 0f;
    }

    protected override void AlHerir(int cantidad)
    {
        serpenteo = 0.5f;
        Vector3 p = branquias.bounds.center;
        Efectos.Salpicar(new Vector3(p.x, p.y, 0f), new Color(1f, 0.55f, 0.15f), 10, 5f, 0.3f, true);
        SonidosCapitulo.TocarEn("baba", p, 0.7f, 1.5f);
    }

    void CerrarGuardia()
    {
        Vulnerable = false;
        branquias.enabled = false;
        brilloQuiere = 0.5f;
    }

    // ---------------------------------------------------------------- Cuerpo

    Vector3 Boca => sitios[0];
    /// <summary>El agujero por el que va a salir o ha salido.</summary>
    public AgujeroCarne AgujeroActual => ultimo;

    AgujeroCarne Cercano()
    {
        float x = oru.position.x + cuerpoOru.linearVelocity.x * 0.25f;
        AgujeroCarne mejor = null;
        float d = float.MaxValue;
        foreach (AgujeroCarne a in techo)
        {
            float m = Mathf.Abs(a.transform.position.x - x) + (a == ultimo && MediaVida ? 2.5f : 0f);
            if (m < d) { d = m; mejor = a; }
        }
        return mejor;
    }

    void Asomar(float metros)
    {
        avance = metros;
        escondida = false;
        dibujo.enabled = true;
        luz.enabled = true;
        ColocarEnCamino();
    }

    void Esconder()
    {
        escondida = true;
        dibujo.enabled = false;
        luz.enabled = false;
        camino = null;
    }

    IEnumerator Volver(AgujeroCarne por, float segundos)
    {
        Haciendo = "vuelve";
        animador.CrossFadeInFixedTime("Reposo", 0.15f);
        serpenteo = 0.1f; ritmo = 3f;
        float desde = avance;
        yield return Durante(segundos, t => avance = Mathf.Lerp(desde, 2f, t * t));
        Esconder();
        por.abierto = 0f;
        por.hinchado = 0f;
    }

    void TocarCuerpo(float radio)
    {
        for (int i = 0; i < sitios.Length; i++)
        {
            if (Tocar(sitios[i], i == 0 ? radio + 0.15f : radio)) return;
        }
    }

    void ColocarEnCamino()
    {
        for (int i = 0; i < sitios.Length; i++)
        {
            Vector3 p = camino.Punto(avance - i), q = camino.Punto(avance - i - 0.5f), r = camino.Punto(avance - i + 0.5f);
            Vector3 lado = Vector3.Cross((r - q).normalized, Vector3.forward);
            float peso = Mathf.Clamp01(i / 3f);
            sitios[i] = p + lado * (Mathf.Sin(Time.time * ritmo - i * 0.75f) * serpenteo * peso);
        }
        ColocarHuesos();
    }

    void ColocarHuesos()
    {
        for (int i = huesos.Length - 1; i >= 0; i--)
        {
            Vector3 hacia = sitios[i] - sitios[i + 1];
            if (hacia.sqrMagnitude < 1e-6f) hacia = Vector3.down;
            huesos[i].SetPositionAndRotation(sitios[i + 1], Quaternion.LookRotation(hacia, arriba) * reposo[i]);
        }
    }

    void LateUpdate()
    {
        if (escondida) return;
        if (suelta) ColocarHuesos();
        else if (camino != null) ColocarEnCamino();

        serpenteo = Mathf.Lerp(serpenteo, Vulnerable ? 0.28f : Mathf.Min(serpenteo, 0.2f), Time.deltaTime * 6f);
        brillo = Mathf.Lerp(brillo, brilloQuiere, 1f - Mathf.Exp(-Time.deltaTime * 9f));
        float late = Vulnerable ? 1f + 0.35f * Mathf.Sin(Time.time * 12f) : 1f;
        if (materialBranquias >= 0)
        {
            dibujo.GetPropertyBlock(bloque, materialBranquias);
            bloque.SetFloat(Brillo, brillo * late);
            dibujo.SetPropertyBlock(bloque, materialBranquias);
        }

        // Zona que se golpea: desde la boca hasta la última branquia
        Vector3 a = sitios[0], b = sitios[6];
        branquias.transform.SetPositionAndRotation(new Vector3((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f, 0.5f), Quaternion.FromToRotation(Vector3.up, new Vector3(b.x - a.x, b.y - a.y, 0f)));
        luz.transform.position = new Vector3(sitios[4].x, sitios[4].y, -1.6f);
        luz.intensity = 6f + brillo * late * 9f;
    }

    // ---------------------------------------------------------------- Absorber: tirar de Oru

    void FixedUpdate()
    {
        if (tiron <= 0f || !OruVivo) return;
        if (clavar == null) clavar = oru.GetComponent<ClavarEspada>();
        if ((clavar != null && clavar.Colgado) || movOru.EmpujeActivo) return;

        Vector3 v = cuerpoOru.linearVelocity, d = Boca - CentroOru;
        v.x += Mathf.Sign(d.x) * tiron * Mathf.Clamp01(Mathf.Abs(d.x) / 1.5f);
        // Debajo de la boca ya no hay suelo que valga: lo levanta
        float cerca = Mathf.InverseLerp(6.5f, 2.5f, Mathf.Abs(d.x)) * Mathf.InverseLerp(4f, 8f, tiron);
        if (cerca > 0f) v.y = Mathf.Lerp(v.y, Mathf.Clamp(d.y * 3f, -6f, 9f), cerca * 0.3f);
        cuerpoOru.linearVelocity = v;
    }

    void CrearAire()
    {
        GameObject g = new GameObject("Aire");
        g.transform.SetParent(transform, false);
        aire = g.AddComponent<ParticleSystem>();
        aire.Stop();
        ParticleSystem.MainModule m = aire.main;
        m.loop = true;
        m.playOnAwake = false;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.maxParticles = 220;
        ParticleSystem.EmissionModule e = aire.emission;
        e.enabled = false;
        ParticleSystemRenderer r = g.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = Efectos.CrearMaterialParticula(0.8f, 0.9f);
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = 0.09f;
        r.lengthScale = 1.2f;
    }

    protected override void Update()
    {
        base.Update();
        if (tiron <= 0f) return;
        for (int i = 0; i < 3; i++)
        {
            Vector3 p = new Vector3(Random.Range(sala.minimo.x, sala.maximo.x), Random.Range(Suelo + 0.2f, sala.maximo.y - 1f), Random.Range(-0.8f, 2.5f));
            Vector3 d = Boca - p;
            float vel = Random.Range(13f, 24f);
            ParticleSystem.EmitParams q = new ParticleSystem.EmitParams { position = p, velocity = d.normalized * vel, startLifetime = Mathf.Min(d.magnitude / vel, 1.1f), startSize = Random.Range(0.05f, 0.13f), startColor = new Color(1f, 0.72f, 0.58f, 0.55f) };
            aire.Emit(q, 1);
        }
    }
}
