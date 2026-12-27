using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// El Indigesto, jefe del estómago: baba con todo lo que se tragó el gusano. Pega con el puño del Golem, muerde con la
/// Planta y salta para aplastar. Con el golpe en picado se le arranca el trozo de encima; cada trozo queda en el suelo
/// y flota cuando sube el ácido. Sin trozos encoge y va botando con el núcleo al aire: entonces le hace daño todo.
/// </summary>
[DefaultExecutionOrder(60)]
public class Indigesto : JefeSala
{
    [System.Serializable]
    public class Trozo
    {
        public string nombre;
        public Transform pieza;
        [Tooltip("Cómo queda tumbado en el suelo")]
        public Vector3 tumbado;
        public bool arrancado;
        [HideInInspector] public Vector3 sitio;
        [HideInInspector] public Quaternion giro, mundo;
    }

    [Header("Partes")]
    public Transform giro;
    public Transform cuerpo;
    public BoxCollider zonaBaba;
    public Transform nucleo;
    public Trozo[] trozos;
    [Tooltip("Lo que va dentro sin poder arrancarse: cae al final")]
    public Transform[] sueltos;
    [Header("Puño del Golem")]
    public Transform puno;
    public Transform tentaculo;
    [Header("Planta")]
    public Transform cuello;
    public Transform eje;
    public Transform cabezaPlanta;
    public Animator planta;
    [Header("Otros")]
    public Acido acido;
    public GameObject gota;
    public Light luz;

    [Header("Pelea")]
    public float vidaPorTrozo = 5f;
    public float vidaNucleo = 10f;
    public float alturaMarea = 2.3f;
    public float duracionMarea = 6f;
    public float tamano = 0.82f;

    private const float ANCHO = 3.2f, ALTO = 4.5f;

    private float x, altura, lado = -1f, yaw = 180f, aplaste = 1f, aplasteQuiere = 1f, velAplaste, protegido, escala;
    private bool enNucleo, cayendo;
    private int arrancados;
    private Vector3 golpePuno;
    private float anguloPuno;
    private Vector3 sitioPuno, cabeza0, dirCuello;
    private Quaternion giroPuno;
    private float largoCuello, estiraCuello = 1f, nivelAcido;
    private readonly List<Quaternion> girosSueltos = new List<Quaternion>();
    private readonly List<Vector3> sitiosSueltos = new List<Vector3>();
    private Vector3 sitioNucleo;
    private AtaqueJugador ataqueOru;
    private Renderer dibujoAcido;
    private static readonly int Fundir = Shader.PropertyToID("_Fundir"), Oscurecer = Shader.PropertyToID("_Oscurecer");

    protected override void Awake()
    {
        vidaMaxima = trozos.Length * vidaPorTrozo + vidaNucleo;
        maximoPorDescuido = 1f;
        base.Awake();
        x = transform.position.x;
        escala = tamano;
        foreach (Trozo t in trozos)
        {
            t.sitio = t.pieza.localPosition;
            t.giro = t.pieza.localRotation;
            t.mundo = t.pieza.rotation;
        }
        foreach (Transform t in sueltos)
        {
            sitiosSueltos.Add(t.localPosition);
            girosSueltos.Add(t.localRotation);
        }
        sitioNucleo = nucleo.localPosition;
        sitioPuno = puno.localPosition;
        giroPuno = puno.localRotation;

        cabeza0 = giro.InverseTransformPoint(cabezaPlanta.position) - cuello.localPosition;
        cabeza0.z = 0f;
        largoCuello = cabeza0.magnitude;
        dirCuello = cabeza0 / largoCuello;
        // El eje se estira a lo largo del cuello; el modelo se queda como estaba
        Transform modelo = eje.GetChild(0);
        Quaternion q = modelo.rotation;
        Vector3 p = modelo.position;
        eje.localRotation = Quaternion.FromToRotation(Vector3.up, dirCuello);
        modelo.SetPositionAndRotation(p, q);
        tentaculo.gameObject.SetActive(false);
        gota.SetActive(false);
        dibujoAcido = acido.GetComponent<Renderer>();
        dibujoAcido.enabled = false;
    }

    // ---------------------------------------------------------------- Pelea

    protected override IEnumerator Pelear()
    {
        ataqueOru = oru.GetComponent<AtaqueJugador>();
        x = transform.position.x;
        yield return Rugir(0.9f);

        int ataques = 0, mareas = 0;
        while (arrancados < trozos.Length)
        {
            if (arrancados >= 2 + mareas * 2 && mareas < 2)
            {
                mareas++;
                yield return Marea();
                continue;
            }

            float d = Mathf.Abs(oru.position.x - x);
            bool hayPuno = !Falta(puno), hayPlanta = !Falta(cuello);
            if (d < 8.2f && hayPuno && (ataques % 2 == 0 || !hayPlanta)) yield return Punetazo();
            else if (d < 9f && hayPlanta && ataques % 2 == 1) yield return Mordisco();
            else if (!hayPuno && !hayPlanta && ataques % 2 == 0) yield return Escupir(3);
            else yield return Saltar(oru.position.x, 3.4f, 0.78f);

            ataques++;
            if (ataques % 3 == 0) yield return Cansado(2.3f);
            else yield return new WaitForSeconds(0.45f);
        }

        yield return Encoger();
        yield return Botar();
    }

    bool Falta(Transform pieza)
    {
        foreach (Trozo t in trozos) if (t.pieza == pieza) return t.arrancado;
        return true;
    }

    IEnumerator Rugir(float segundos)
    {
        Haciendo = "ruge";
        yield return Durante(segundos, t =>
        {
            aplasteQuiere = 1f + 0.2f * Mathf.Sin(t * 26f) * (1f - t);
            Efectos.Sacudir(0.3f);
        });
        aplasteQuiere = 1f;
    }

    IEnumerator Cansado(float segundos)
    {
        Haciendo = "cansado";
        aplasteQuiere = 0.62f;
        int antes = arrancados;
        for (float t = 0f; t < segundos && arrancados == antes; t += Time.deltaTime)
        {
            aplasteQuiere = 0.62f + 0.04f * Mathf.Sin(Time.time * 5f);
            yield return null;
        }
        aplasteQuiere = 1f;
        yield return new WaitForSeconds(0.35f);
    }

    void Girarse()
    {
        lado = oru.position.x < x ? -1f : 1f;
    }

    IEnumerator Punetazo()
    {
        Haciendo = "aviso puño";
        Girarse();
        yield return new WaitForSeconds(0.18f);
        yield return Durante(0.62f, t =>
        {
            float k = Suave(t);
            golpePuno = new Vector3(-0.7f * k, 2.4f * k, 0f);
            anguloPuno = -58f * k + Mathf.Sin(Time.time * 40f) * 2f * k;
            aplasteQuiere = 1f + 0.12f * k;
        });

        Haciendo = "puño";
        Vector3 desde = golpePuno;
        float alcance = Mathf.Clamp(Mathf.Abs(oru.position.x - x) - 4.4f, 0.4f, 3.6f), baja = -(sitioPuno.y * escala - 0.75f);
        yield return Durante(0.15f, t =>
        {
            float k = t * t;
            golpePuno = Vector3.Lerp(desde, new Vector3(alcance, baja, 0f), k);
            anguloPuno = Mathf.Lerp(-58f, 12f, k);
            aplasteQuiere = 0.86f;
            if (t > 0.3f) TocarCaja(Mano(), new Vector2(2.7f, 2.6f), 1, 11f, 6f);
        });
        TocarCaja(new Vector2(Mano().x, Suelo + 1f), new Vector2(3.8f, 2f), 1, 11f, 6f);
        Efectos.GolpeSuelo(new Vector3(Mano().x, Suelo, 0.4f), 1.8f);
        SonidosCapitulo.TocarEn("dientes", Mano(), 0.9f, 0.7f);
        yield return new WaitForSeconds(0.5f);
        desde = golpePuno;
        yield return Durante(0.5f, t => { golpePuno = Vector3.Lerp(desde, Vector3.zero, Suave(t)); anguloPuno = Mathf.Lerp(12f, 0f, Suave(t)); });
        aplasteQuiere = 1f;
    }

    Vector2 Mano()
    {
        Vector3 p = puno.position;
        return new Vector2(p.x + lado * 3.4f * escala, p.y);
    }

    IEnumerator Mordisco()
    {
        Haciendo = "aviso mordisco";
        Girarse();
        yield return new WaitForSeconds(0.18f);
        planta.CrossFadeInFixedTime("Morder", 0.06f);
        Vector3 atras = new Vector3(-0.25f, 1f, 0f).normalized, d0 = dirCuello;
        float s0 = estiraCuello;
        yield return Durante(0.6f, t => { dirCuello = Vector3.Slerp(d0, Frente(atras), Suave(t)); estiraCuello = Mathf.Lerp(s0, 0.86f, Suave(t)); });

        Haciendo = "mordisco";
        Vector3 b = cuello.position, d = CentroOru - b;
        d.z = 0f;
        d.y = Mathf.Max(d.y, Suelo + 0.9f - b.y);
        float hasta = Mathf.Clamp(d.magnitude / (largoCuello * escala), 0.8f, 2.5f);
        Vector3 local = giro.InverseTransformDirection(d.normalized), d1 = dirCuello;
        local.z = 0f;
        yield return Durante(0.13f, t =>
        {
            dirCuello = Vector3.Slerp(d1, local.normalized, t);
            estiraCuello = Mathf.Lerp(0.86f, hasta, t * t);
            if (t > 0.45f) Tocar(cabezaPlanta.position, 1.15f, 1, 10f, 5f);
        });
        Tocar(cabezaPlanta.position, 1.25f, 1, 10f, 5f);
        Efectos.Sacudir(0.3f);
        SonidosCapitulo.TocarEn("dientes", cabezaPlanta.position, 0.8f, 1.2f);
        yield return new WaitForSeconds(0.3f);
        planta.CrossFadeInFixedTime("Reposo", 0.3f);
        d1 = dirCuello;
        yield return Durante(0.45f, t => { dirCuello = Vector3.Slerp(d1, d0, Suave(t)); estiraCuello = Mathf.Lerp(hasta, 1f, Suave(t)); });
    }

    // x positiva: hacia donde mira
    Vector3 Frente(Vector3 d) { return new Vector3(d.x * Mathf.Sign(cabeza0.x), d.y, 0f); }

    IEnumerator Saltar(float destino, float sube, float dura)
    {
        Haciendo = "aviso salto";
        float medio = ANCHO * escala + 1.4f;
        yield return Durante(0.42f, t => aplasteQuiere = Mathf.Lerp(1f, 0.55f, Suave(t)));

        Haciendo = "salto";
        Girarse();
        float x0 = x, x1 = Mathf.Clamp(x + Mathf.Clamp(destino - x, -8.5f, 8.5f), sala.minimo.x + medio, sala.maximo.x - medio);
        aplaste = 1.25f;
        velAplaste = 0f;
        aplasteQuiere = 1.18f;
        Efectos.PolvoAterrizaje(new Vector3(x, Suelo, 0f), 14f);
        yield return Durante(dura, t =>
        {
            x = Mathf.Lerp(x0, x1, t);
            altura = 4f * sube * t * (1f - t);
            if (t > 0.5f) TocarCaja(new Vector2(x, Suelo + altura + 1.3f), new Vector2(ANCHO * 1.75f * escala, 2.4f), 1, 11f, 7f);
        });
        altura = 0f;
        aplaste = 0.5f;
        aplasteQuiere = 1f;
        Efectos.GolpeSuelo(new Vector3(x, Suelo, 0.3f), 3.4f * escala);
        for (int i = -1; i <= 1; i += 2) Efectos.Salpicar(new Vector3(x + i * 2.6f * escala, Suelo + 0.5f, 0.2f), new Color(0.62f, 0.95f, 0.22f), 9, 5f, 0.4f);
        SonidosCapitulo.TocarEn("baba", transform.position, 1f, 0.6f);
        Haciendo = "aterriza";
    }

    IEnumerator Escupir(int cuantas)
    {
        Haciendo = "escupe";
        for (int i = 0; i < cuantas; i++)
        {
            yield return Durante(0.3f, t => aplasteQuiere = Mathf.Lerp(1f, 0.75f, t));
            aplaste = 1.2f;
            LanzarGota(oru.position.x + (i - (cuantas - 1) * 0.5f) * 3f);
            yield return new WaitForSeconds(0.28f);
        }
        aplasteQuiere = 1f;
    }

    void LanzarGota(float destino)
    {
        Vector3 p = new Vector3(x, Suelo + altura + ALTO * escala, 0.5f);
        GameObject g = Instantiate(gota, p, gota.transform.rotation);
        g.SetActive(true);
        g.GetComponent<GotaBaba>().Lanzar(new Vector3(destino, Suelo + 0.3f, 0.5f), 1.15f, Suelo, acido);
    }

    /// <summary>Hierve y el ácido inunda la sala. Hay que estar encima de lo que se le ha arrancado, o colgado de una puerta.</summary>
    IEnumerator Marea()
    {
        Haciendo = "aviso marea";
        yield return Durante(1.5f, t =>
        {
            aplasteQuiere = 1f + 0.14f * Mathf.Sin(t * 40f);
            Efectos.Sacudir(0.2f + 0.2f * t);
            if (Random.value < Time.deltaTime * 24f) Efectos.Salpicar(new Vector3(Random.Range(sala.minimo.x, sala.maximo.x), Suelo + 0.1f, 0f), new Color(0.75f, 1f, 0.25f), 2, 3f, 0.25f, true);
        });

        Haciendo = "marea";
        float sube = Suelo + alturaMarea - (Suelo - 0.6f);
        yield return Durante(1.7f, t => nivelAcido = sube * Suave(t));
        float fin = Time.time + duracionMarea, otra = Time.time + 1f;
        while (Time.time < fin)
        {
            aplasteQuiere = 1f + 0.05f * Mathf.Sin(Time.time * 4f);
            if (Time.time > otra)
            {
                otra = Time.time + 1.9f;
                aplaste = 1.18f;
                LanzarGota(oru.position.x);
            }
            yield return null;
        }
        yield return Durante(1.4f, t => nivelAcido = sube * (1f - Suave(t)));
        yield return Cansado(1.6f);
    }

    // ---------------------------------------------------------------- Trozos

    /// <summary>Oru le cae encima en picado. Devuelve lo que rebota.</summary>
    public float GolpeDesdeArriba()
    {
        aplaste = 0.72f;
        Efectos.Salpicar(new Vector3(CentroOru.x, colOru.bounds.min.y, 0f), new Color(0.65f, 1f, 0.25f), 12, 5f, 0.35f);
        if (Vencido || sala == null) return 11f;

        if (enNucleo)
        {
            RecibirDanio(ataqueOru != null ? ataqueOru.danioRapido + 1 : 2);
            return 11f;
        }
        if (Time.time < protegido) return 11f;

        Trozo cual = null;
        float mejor = 3.4f;
        foreach (Trozo t in trozos)
        {
            if (t.arrancado) continue;
            float d = Mathf.Abs(t.pieza.position.x - CentroOru.x);
            if (d < mejor) { mejor = d; cual = t; }
        }
        if (cual != null) Arrancar(cual);
        return 12.5f;
    }

    void Arrancar(Trozo t)
    {
        t.arrancado = true;
        arrancados++;
        protegido = Time.time + 0.9f;
        Restar(vidaPorTrozo);
        if (t.pieza == puno) { golpePuno = Vector3.zero; tentaculo.gameObject.SetActive(false); }
        if (t.pieza == cuello) planta.speed = 0f;

        // Cae hacia el lado con más sitio, sin amontonarse con los otros
        float d = x < sala.Centro ? 1f : -1f, destino = 0f, libre = -1f;
        for (int i = 0; i < 9; i++)
        {
            float q = Mathf.Lerp(sala.minimo.x + 2.6f, sala.maximo.x - 2.6f, i / 8f), cerca = Mathf.Abs(q - x) * 0.5f + (Mathf.Sign(q - x) == d ? 1f : 0f);
            foreach (TrozoSuelto s in TrozoSuelto.Todos) cerca = Mathf.Min(cerca, Mathf.Abs(s.Destino_x - q));
            if (Mathf.Abs(q - x) < 4.4f) cerca *= 0.4f;
            if (cerca > libre) { libre = cerca; destino = q; }
        }
        TrozoSuelto.Crear(t.pieza, Quaternion.Euler(t.tumbado) * t.mundo, new Vector3(destino, Suelo, 0.9f), acido);
        Efectos.Sacudir(0.5f);
        SonidosCapitulo.Tocar("baba", 0.9f, 1.3f);
        if (arrancados == 3) OrbeCuracion.CrearEn(new Vector3(Mathf.Clamp(x + d * 6f, sala.minimo.x + 2f, sala.maximo.x - 2f), Suelo + 0.6f, 0.5f));
    }

    protected override void AlParar()
    {
        if (cayendo) return;
        aplaste = 0.9f;
        Efectos.Salpicar(new Vector3(x + Mathf.Sign(oru.position.x - x) * ANCHO * escala, Suelo + 1.8f, 0f), new Color(0.65f, 1f, 0.25f), 4, 3f, 0.25f);
    }

    protected override void AlHerir(int cantidad)
    {
        aplaste = 0.8f;
        Efectos.Salpicar(nucleo.position, new Color(1f, 0.6f, 0.2f), 10, 5f, 0.25f, true);
    }

    // ---------------------------------------------------------------- El núcleo

    IEnumerator Encoger()
    {
        Haciendo = "encoge";
        yield return new WaitForSeconds(0.4f);
        for (int i = 0; i < sueltos.Length; i++) TrozoSuelto.Crear(sueltos[i], giro.rotation * girosSueltos[i], new Vector3(Mathf.Clamp(x + (i - 1.5f) * 2.4f, sala.minimo.x + 2f, sala.maximo.x - 2f), Suelo, 2.6f), null);
        sueltos = new Transform[0];
        yield return Durante(1.1f, t =>
        {
            escala = Mathf.Lerp(tamano, tamano * 0.5f, Suave(t));
            aplasteQuiere = 1f + 0.25f * Mathf.Sin(t * 30f) * (1f - t);
            if (Random.value < Time.deltaTime * 30f) Efectos.Salpicar(new Vector3(x + Random.Range(-2.5f, 2.5f), Suelo + Random.Range(0.4f, 3f), 0f), new Color(0.65f, 1f, 0.25f), 3, 4f, 0.4f);
        });
        enNucleo = true;
    }

    IEnumerator Botar()
    {
        float d = oru.position.x < x ? -1f : 1f;
        int bote = 0;
        while (true)
        {
            AbrirGuardia();
            Haciendo = "bota";
            float paso = Random.Range(4.5f, 6.5f), medio = 2.2f;
            if (bote % 2 == 0) d = oru.position.x < x ? -1f : 1f;
            float x0 = x, x1 = x + d * paso;
            if (x1 < sala.minimo.x + medio || x1 > sala.maximo.x - medio) { d = -d; x1 = Mathf.Clamp(x + d * paso, sala.minimo.x + medio, sala.maximo.x - medio); }
            lado = d;
            aplaste = 1.3f; aplasteQuiere = 1.12f;
            float sube = Random.Range(3f, 5f);
            yield return Durante(0.62f + sube * 0.06f, t =>
            {
                x = Mathf.Lerp(x0, x1, t);
                altura = 4f * sube * t * (1f - t);
                TocarCaja(new Vector2(x, Suelo + altura + 1.1f), new Vector2(2.7f, 1.9f), 1, 9f, 6f);
            });
            altura = 0f;
            aplaste = 0.5f; aplasteQuiere = 1f;
            Efectos.PolvoAterrizaje(new Vector3(x, Suelo, 0f), 16f);
            Efectos.Sacudir(0.25f);
            bote++;
            if (bote % 3 == 0)
            {
                Haciendo = "mareado";
                aplasteQuiere = 0.72f;
                yield return new WaitForSeconds(1.7f);
                aplasteQuiere = 1f;
            }
            else yield return new WaitForSeconds(0.12f);
        }
    }

    protected override IEnumerator Caer()
    {
        Haciendo = "cae";
        cayendo = true;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
        float h0 = altura, e0 = escala;
        Efectos.Salpicar(nucleo.position, new Color(0.65f, 1f, 0.25f), 26, 7f, 0.5f);
        Efectos.Sacudir(0.5f);
        nucleo.SetParent(transform, true);
        Vector3 n0 = nucleo.position;
        float rueda = x < sala.Centro ? 1f : -1f;
        yield return Durante(1.9f, t =>
        {
            altura = Mathf.Lerp(h0, 0f, Mathf.Clamp01(t * 5f));
            float k = Suave(t * 1.4f);
            aplaste = aplasteQuiere = Mathf.Lerp(1f, 0.05f, k);
            velAplaste = 0f;
            escala = Mathf.Lerp(e0, e0 * 1.1f, k);
            float r = Mathf.Clamp01(t * 1.3f);
            nucleo.position = new Vector3(n0.x + rueda * 2.4f * Suave(r), Mathf.Max(Suelo + 0.62f, n0.y - 14f * t * t), n0.z);
            nucleo.rotation = Quaternion.Euler(0f, 0f, -rueda * 150f * Suave(r));
            PonerEnTodos(Oscurecer, 0.7f * t);
            luz.intensity = Mathf.Lerp(12f, 0f, t);
        });
        yield return Durante(0.8f, t => PonerEnTodos(Fundir, 0.75f * t));
    }

    // ---------------------------------------------------------------- Colocar

    protected override void Update()
    {
        base.Update();
        acido.extra = nivelAcido;
        // Bajo el suelo no se dibuja: asomaría por el borde
        dibujoAcido.enabled = nivelAcido > 0.3f;
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        // Muelle: la baba se pasa de largo y vuelve
        velAplaste += ((aplasteQuiere - aplaste) * 130f - velAplaste * 9f) * dt;
        aplaste = Mathf.Clamp(aplaste + velAplaste * dt, 0.04f, 1.6f);
        float ancho = 1f / Mathf.Sqrt(Mathf.Max(aplaste, 0.22f));

        float suelo = sala != null ? sala.Suelo : transform.position.y;
        float flota = nivelAcido > 0f ? Mathf.Min(1.1f, nivelAcido * 0.4f) : 0f;
        transform.position = new Vector3(x, (sala != null ? suelo + altura + flota : transform.position.y), transform.position.z);
        yaw = Mathf.MoveTowardsAngle(yaw, lado < 0f ? 180f : 0f, dt * 460f);
        giro.localRotation = Quaternion.Euler(0f, yaw, 0f);
        giro.localScale = Vector3.one * escala;
        cuerpo.localScale = new Vector3(ancho, aplaste, ancho);

        float t = Time.time;
        for (int i = 0; i < trozos.Length; i++)
        {
            Trozo p = trozos[i];
            if (p.arrancado || p.pieza == puno || p.pieza == cuello) continue;
            Colocar(p.pieza, p.sitio, p.giro, ancho, i);
        }
        for (int i = 0; i < sueltos.Length; i++) Colocar(sueltos[i], sitiosSueltos[i], girosSueltos[i], ancho, i + 7);
        if (!cayendo)
        {
            nucleo.localPosition = Vector3.Scale(sitioNucleo, new Vector3(ancho, aplaste, 1f)) + new Vector3(Mathf.Sin(t * 1.3f) * 0.12f, Mathf.Sin(t * 1.9f) * 0.1f, 0f);
            luz.transform.position = new Vector3(nucleo.position.x, nucleo.position.y, -2.4f);
        }

        if (!Falta(cuello))
        {
            cuello.localPosition = Vector3.Scale(cuelloSitio, new Vector3(ancho, aplaste, 1f));
            cuello.localRotation = Quaternion.FromToRotation(cabeza0.normalized, dirCuello);
            eje.localScale = new Vector3(1f, estiraCuello, 1f);
        }
        if (!Falta(puno))
        {
            // golpePuno va en metros hacia Oru y hacia arriba
            Vector3 w = giro.TransformPoint(Vector3.Scale(sitioPuno, new Vector3(ancho, aplaste, 1f)));
            Vector3 raiz = w;
            w += new Vector3(golpePuno.x * lado, golpePuno.y, 0f);
            puno.position = w;
            puno.rotation = Quaternion.AngleAxis(anguloPuno * -lado, Vector3.forward) * (giro.rotation * giroPuno);
            Vector3 hacia = w - (raiz - new Vector3(lado * 0.9f, 0.2f, 0f));
            bool fuera = golpePuno.sqrMagnitude > 0.05f;
            if (tentaculo.gameObject.activeSelf != fuera) tentaculo.gameObject.SetActive(fuera);
            if (fuera)
            {
                tentaculo.position = raiz - new Vector3(lado * 0.9f, 0.2f, 0f);
                tentaculo.rotation = Quaternion.LookRotation(hacia);
                tentaculo.localScale = new Vector3(1.25f, 1.25f, hacia.magnitude / giro.lossyScale.x);
            }
        }

        zonaBaba.center = new Vector3(0f, ALTO * escala * aplaste * 0.47f, 0.5f - transform.position.z);
        zonaBaba.size = new Vector3(ANCHO * 1.8f * escala * ancho, ALTO * escala * aplaste * 0.94f, 3f);
    }

    private Vector3 cuelloSitio;
    void OnEnable() { cuelloSitio = cuello.localPosition; }

    void Colocar(Transform p, Vector3 sitio, Quaternion q, float ancho, int i)
    {
        float t = Time.time;
        p.localPosition = Vector3.Scale(sitio, new Vector3(ancho, aplaste, 1f)) + new Vector3(0f, Mathf.Sin(t * 1.7f + i) * 0.05f, 0f);
        p.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.4f + i * 1.7f) * 2.5f + (aplaste - 1f) * 16f * Mathf.Sign(sitio.x)) * q;
    }

    /// <summary>No se puede estar dentro de la baba: escupe a Oru hacia el lado por el que ha entrado.</summary>
    void FixedUpdate()
    {
        if (sala == null || cayendo || !OruVivo || enNucleo) return;
        Bounds b = colOru.bounds;
        float medio = ANCHO * 0.82f * escala, alto = ALTO * escala * aplaste * 0.8f, d = b.center.x - x;
        if (Mathf.Abs(d) > medio + b.extents.x * 0.4f || b.min.y > transform.position.y + alto) return;
        Vector3 v = cuerpoOru.linearVelocity;
        float s = Mathf.Abs(d) < 0.05f ? 1f : Mathf.Sign(d);
        if (x + s * (medio + 1f) > sala.maximo.x || x + s * (medio + 1f) < sala.minimo.x) s = -s;
        v.x = s * 8f;
        cuerpoOru.linearVelocity = v;
    }

    void OnDisable()
    {
        if (acido != null) acido.extra = 0f;
    }
}
