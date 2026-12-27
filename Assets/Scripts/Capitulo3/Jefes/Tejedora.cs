using System.Collections;
using UnityEngine;

/// <summary>
/// La Tejedora, jefa del bosque enterrado: una araña hecha de raíces que caza a oscuras.
/// No se le puede hacer daño por arriba. Si la luz de la cáscara le da en los ojos el tiempo suficiente se ciega,
/// cae patas arriba y enseña la panza. Desde media vida, además, suelta una sombra cuando se sube al techo;
/// al cegarse se deshace.
/// Las patas se colocan solas (PataDoble): cada pie se queda clavado hasta que el cuerpo lo deja atrás.
/// </summary>
[DefaultExecutionOrder(60)]
public class Tejedora : JefeSala
{
    [Header("Partes")]
    public Transform cuerpo;
    public Transform mandibulaIzq, mandibulaDer;
    [Tooltip("Muslo y caña de cada pata, seguidos. Pares en el lado de la cámara; de delante a atrás")]
    public Transform[] patas;
    public Renderer ojos, panza;
    public BoxCollider zona;
    public Light luzOjos, luzPanza;
    public GameObject sombra;

    [Header("Movimiento")]
    public float altura = 2.25f;
    public float velocidad = 4.2f;
    [Tooltip("Segundos de luz en los ojos hasta que se ciega")]
    public float segundosCegarse = 1.35f;
    public float distanciaLuz = 7.4f;

    private const float Muslo = 2.35f, Cana = 2.75f, Fondo = 0.55f;
    private static readonly Vector3[] Caderas = { new Vector3(0.95f, 0f, 0.55f), new Vector3(0.45f, -0.02f, 0.68f), new Vector3(-0.02f, -0.02f, 0.66f), new Vector3(-0.35f, 0.05f, 0.52f) };
    private static readonly Vector2[] Pies = { new Vector2(3.5f, 1.5f), new Vector2(1.6f, 2.2f), new Vector2(-1.4f, 2.3f), new Vector2(-3.4f, 1.8f) };
    private static readonly int Brillo = Shader.PropertyToID("_Brillo"), Oscurecer = Shader.PropertyToID("_Oscurecer");

    private enum Apoyo { Suelo, Techo, Aire }

    private Vector2 p;
    private float mira = -1f, giro, vuelco, inclina, agacha, brilloOjos = 0.1f, brilloQuiere = 0.1f, brilloPanza, boca, tiembla;
    private float ceguera, inmune;
    private bool ciega, cazando, orbeSoltado, muerta;
    private Apoyo apoyo = Apoyo.Techo;
    private Vector3[] pies, piesDe;
    private float[] andando;
    private int pataAtaque = -1;
    private Vector3 sitioPata;
    private readonly System.Collections.Generic.List<GameObject> sombras = new System.Collections.Generic.List<GameObject>();

    private Penumbra penumbra;

    private float Izq => sala.minimo.x + 3.4f;
    private float Der => sala.maximo.x - 3.4f;
    private float Techo => sala.maximo.y - 0.2f;
    private float HaciaOru => oru.position.x < p.x ? -1f : 1f;
    private float LejosX => Mathf.Abs(oru.position.x - p.x);
    /// <summary>0-1: cuánto le falta para cegarse.</summary>
    public float Ceguera => ceguera;
    public Vector2 Sitio => p;

    protected override void Awake()
    {
        base.Awake();
        zona.enabled = false;
        int n = patas.Length / 2;
        pies = new Vector3[n];
        piesDe = new Vector3[n];
        andando = new float[n];
        for (int i = 0; i < n; i++) andando[i] = 1f;
        p = transform.position;
        vuelco = 180f;
        giro = 200f;
        for (int i = 0; i < n; i++) pies[i] = Reposo(i);
    }

    // ---------------------------------------------------------------- Pelea

    protected override IEnumerator Pelear()
    {
        p = new Vector2(sala.Centro + 3f, Techo - altura);
        for (int i = 0; i < pies.Length; i++) pies[i] = Reposo(i);
        penumbra = Penumbra.Tomar();
        // Se apaga el bosque y se abren ocho ojos en el techo
        Haciendo = "despierta";
        yield return Durante(1.3f, t => penumbra.Poner(Suave(t)));
        brilloQuiere = 1f;
        yield return new WaitForSeconds(1.1f);
        cazando = true;
        yield return Caida(0.35f);

        int turno = 0;
        while (true)
        {
            if (MediaVida && !orbeSoltado)
            {
                orbeSoltado = true;
                OrbeCuracion.CrearEn(new Vector3(sala.Centro, Suelo + 0.6f, 0.5f));
            }
            if (ciega) { yield return Cegada(); continue; }

            yield return Acechar(turno == 0 ? 1.6f : 1.1f);
            if (ciega) continue;
            switch (turno % 4)
            {
                case 0: yield return Zarpazos(MediaVida ? 3 : 2); break;
                case 1: yield return Embestida(); break;
                case 2: yield return Zarpazos(MediaVida ? 3 : 2); break;
                default: yield return AlTecho(); break;
            }
            turno++;
        }
    }

    IEnumerator Acechar(float segundos)
    {
        Haciendo = "acecha";
        for (float t = 0f; t < segundos && !ciega; t += Time.deltaTime)
        {
            mira = HaciaOru;
            float quiere = LejosX > 6.2f ? HaciaOru : LejosX < 4.4f ? -HaciaOru * 0.7f : 0f;
            p.x = Mathf.Clamp(p.x + quiere * velocidad * Time.deltaTime, Izq, Der);
            boca = 0.4f + 0.4f * Mathf.Sin(Time.time * 7f);
            yield return null;
        }
    }

    /// <summary>Levanta una pata delantera, la deja un instante en alto y la clava donde está Oru.</summary>
    IEnumerator Zarpazos(int veces)
    {
        for (int v = 0; v < veces && !ciega; v++)
        {
            Haciendo = "aviso zarpazo";
            pataAtaque = v % 2;
            mira = HaciaOru;
            Vector3 de = pies[pataAtaque];
            float x = oru.position.x;
            for (float t = 0f; t < 1f && !ciega; t += Time.deltaTime / (v == 0 ? 0.62f : 0.46f))
            {
                mira = HaciaOru;
                x = Mathf.Clamp(oru.position.x, p.x - 5.6f, p.x + 5.6f);
                Vector3 alto = new Vector3(p.x + mira * 2.6f, Suelo + altura + 2.9f + Mathf.Sin(Time.time * 45f) * 0.06f * t, 0.3f);
                sitioPata = Vector3.Lerp(de, alto, Suave(t * 1.5f));
                inclina = 12f * Suave(t);
                yield return null;
            }
            if (ciega) break;

            Haciendo = "zarpazo";
            Vector3 arriba = sitioPata, abajo = new Vector3(x, Suelo, 0.5f);
            yield return Durante(0.13f, t =>
            {
                sitioPata = Vector3.Lerp(arriba, abajo, t * t);
                if (t > 0.35f) TocarCaja(new Vector2(sitioPata.x, sitioPata.y + 0.8f), new Vector2(1.0f, 1.9f), 1, 8f, 6f);
            });
            Efectos.GolpeSuelo(abajo, 1.1f);
            Efectos.Sacudir(0.2f);
            SonidosCapitulo.Tocar("espinas", 0.7f, 0.7f);
            inclina = 0f;
            yield return Esperar(MediaVida ? 0.22f : 0.34f);
            pies[pataAtaque] = sitioPata;
            pataAtaque = -1;
        }
        pataAtaque = -1;
        inclina = 0f;
        Haciendo = "respira";
        yield return Esperar(0.75f);
    }

    /// <summary>Se agacha y cruza corriendo. Hay que pasarle por encima.</summary>
    IEnumerator Embestida()
    {
        Haciendo = "aviso embestida";
        mira = HaciaOru;
        float lleva = mira;
        for (float t = 0f; t < 1f && !ciega; t += Time.deltaTime / 0.85f)
        {
            agacha = Suave(t * 2f) * 0.85f;
            tiembla = t;
            p.x = Mathf.Clamp(p.x - lleva * 0.9f * Time.deltaTime, Izq, Der);
            yield return null;
        }
        tiembla = 0f;
        if (ciega) { agacha = 0f; yield break; }

        Haciendo = "embestida";
        float vel = 13.5f, meta = lleva > 0f ? Der : Izq;
        while (Mathf.Abs(meta - p.x) > 0.1f && !ciega)
        {
            p.x = Mathf.MoveTowards(p.x, meta, vel * Time.deltaTime);
            TocarCaja(new Vector2(p.x + lleva * 0.7f, Suelo + 1.2f), new Vector2(4.2f, 1.9f), 1, 9f, 7f);
            if (Random.value < Time.deltaTime * 24f) Efectos.PolvoCarrera(new Vector3(p.x - lleva * 2f, Suelo, 0.4f), lleva);
            yield return null;
        }
        if (!ciega)
        {
            Efectos.Sacudir(0.35f);
            Efectos.Rotura(new Vector3(p.x + lleva * 3f, Suelo + 1.5f, 0.4f), 1.4f);
        }
        agacha = 0f;
        Haciendo = "respira";
        yield return Esperar(1.15f);
    }

    /// <summary>Sube al techo, se pone encima de Oru y se deja caer.</summary>
    IEnumerator AlTecho()
    {
        Haciendo = "sube";
        float y0 = p.y, y1 = Techo - altura;
        agacha = 0.8f;
        yield return Esperar(0.35f);
        if (ciega) { agacha = 0f; yield break; }
        agacha = 0f;
        apoyo = Apoyo.Aire;
        yield return Durante(0.62f, t => { p.y = Mathf.Lerp(y0, y1, 1f - (1f - t) * (1f - t)); vuelco = 180f * Suave(t); });
        apoyo = Apoyo.Techo;
        for (int i = 0; i < pies.Length; i++) { piesDe[i] = pies[i]; andando[i] = 0f; }
        Efectos.Rotura(new Vector3(p.x, Techo, 0.4f), 1f);

        Haciendo = "techo";
        if (MediaVida) SoltarSombra();
        for (float t = 0f; t < 1.9f && !ciega; t += Time.deltaTime)
        {
            mira = HaciaOru;
            p.x = Mathf.Clamp(Mathf.MoveTowards(p.x, oru.position.x, 6.6f * Time.deltaTime), Izq, Der);
            if (Random.value < Time.deltaTime * 14f) Efectos.Salpicar(new Vector3(p.x + Random.Range(-2f, 2f), Techo - 0.4f, 0.4f), new Color(0.45f, 0.38f, 0.25f), 2, 1.2f, 0.2f);
            yield return null;
        }
        if (ciega) yield break;

        Haciendo = "aviso caer";
        brilloOjos = 3f;
        for (float t = 0f; t < 1f && !ciega; t += Time.deltaTime / 0.55f) { tiembla = t; yield return null; }
        tiembla = 0f;
        if (ciega) yield break;
        yield return Caida(0.42f);
        Haciendo = "respira";
        yield return Esperar(1.25f);
    }

    IEnumerator Caida(float dura)
    {
        Haciendo = "cae";
        float y0 = p.y, y1 = Suelo + altura;
        apoyo = Apoyo.Aire;
        yield return Durante(dura, t =>
        {
            p.y = Mathf.Lerp(y0, y1, t * t);
            vuelco = 180f * (1f - Suave(t * 1.1f));
            if (t > 0.4f) TocarCaja(new Vector2(p.x, p.y - 0.4f), new Vector2(4.4f, 2.6f), 1, 9f, 6f);
        });
        vuelco = 0f;
        Aterrizar();
        Efectos.GolpeSuelo(new Vector3(p.x, Suelo, 0.4f), 3f);
        Efectos.Sacudir(0.55f);
        SonidosCapitulo.Tocar("anillo", 0.9f, 0.6f);
        yield return Durante(0.3f, t => agacha = 1f - t);
        agacha = 0f;
    }

    void Aterrizar()
    {
        apoyo = Apoyo.Suelo;
        for (int i = 0; i < pies.Length; i++) { pies[i] = Reposo(i); andando[i] = 1f; }
    }

    /// <summary>Se tapa los ojos, cae patas arriba y se queda así un rato.</summary>
    IEnumerator Cegada()
    {
        ciega = true;
        pataAtaque = -1;
        agacha = 0f;
        inclina = 0f;
        tiembla = 1f;
        Haciendo = "cegada";
        brilloOjos = 6f;
        brilloQuiere = 0.12f;
        QuitarSombras();
        Efectos.Sacudir(0.4f);
        SonidosCapitulo.Tocar("apagar", 1f, 0.6f);
        yield return new WaitForSeconds(0.28f);

        float y0 = p.y, y1 = Suelo + 1.15f, v0 = vuelco, sube = y0 > Suelo + 5f ? 0f : 1.5f;
        apoyo = Apoyo.Aire;
        float dura = sube > 0f ? 0.62f : 0.55f;
        yield return Durante(dura, t =>
        {
            p.y = Mathf.Lerp(y0, y1, sube > 0f ? t : t * t) + 4f * sube * t * (1f - t);
            vuelco = Mathf.Lerp(v0, 180f, Suave(t));
        });
        p.y = y1;
        tiembla = 0f;
        Efectos.GolpeSuelo(new Vector3(p.x, Suelo, 0.4f), 2.4f);
        Efectos.Sacudir(0.45f);

        Haciendo = "panza";
        AbrirGuardia();
        zona.enabled = true;
        for (float t = 0f; t < 4.4f && !Harto; t += Time.deltaTime)
        {
            p.y = y1 + Mathf.Abs(Mathf.Sin(t * 7f)) * 0.08f;
            yield return null;
        }

        // Se da la vuelta de golpe y aparta a Oru
        Vulnerable = false;
        zona.enabled = false;
        Haciendo = "se levanta";
        yield return Durante(0.25f, t => tiembla = t);
        tiembla = 0f;
        float b0 = p.y;
        yield return Durante(0.5f, t => { p.y = Mathf.Lerp(b0, Suelo + altura, t) + 5f * t * (1f - t); vuelco = 180f * (1f - Suave(t)); });
        vuelco = 0f;
        Aterrizar();
        Efectos.Sacudir(0.3f);
        if (LejosX < 5f) movOru.AplicarEmpuje(new Vector3((oru.position.x < p.x ? -1f : 1f) * 10f, 5f, 0f), 0.3f, false);
        brilloQuiere = 1f;
        ceguera = 0f;
        inmune = Time.time + 2.2f;
        ciega = false;
    }

    IEnumerator Esperar(float segundos)
    {
        for (float t = 0f; t < segundos && !ciega; t += Time.deltaTime) yield return null;
    }

    void SoltarSombra()
    {
        sombras.RemoveAll(s => s == null);
        if (sombra == null || sombras.Count >= 1) return;
        float x = Mathf.Clamp(p.x + (Random.value < 0.5f ? -7f : 7f), Izq, Der);
        GameObject g = Instantiate(sombra, new Vector3(x, Suelo + 0.1f, 0.5f), Quaternion.identity);
        Efectos.Salpicar(new Vector3(x, Suelo + 1f, 0.4f), new Color(0.2f, 0.16f, 0.45f), 18, 4f, 0.4f);
        sombras.Add(g);
    }

    // Sus sombras no aguantan sin ella mirando
    void QuitarSombras()
    {
        foreach (GameObject s in sombras)
        {
            if (s == null) continue;
            Efectos.EnemigoRoto(s);
            Destroy(s);
        }
        sombras.Clear();
    }

    protected override void AlHerir(int cantidad)
    {
        Efectos.Salpicar(new Vector3(p.x, p.y + 0.9f, 0f), new Color(1f, 0.45f, 0.55f), 11, 5f, 0.25f, true);
        tiembla = 0.6f;
    }

    protected override void AlParar()
    {
        Efectos.Salpicar(new Vector3(p.x + HaciaOru * 1.6f, p.y + 0.2f, 0f), new Color(0.6f, 0.5f, 0.35f), 5, 4f, 0.12f);
    }

    /// <summary>Encoge las patas y se queda dormida; el musgo la cubre y vuelve la luz al bosque.</summary>
    protected override IEnumerator Caer()
    {
        muerta = true;
        cazando = false;
        zona.enabled = false;
        apoyo = Apoyo.Aire;
        Haciendo = "cae";
        QuitarSombras();
        vidaOru.Proteger(2f);
        float y0 = p.y, y1 = Suelo + 1.05f, v0 = vuelco;
        yield return Durante(0.4f, t => { p.y = Mathf.Lerp(y0, y1, t * t); vuelco = Mathf.Lerp(v0, 180f, Suave(t)); });
        Efectos.GolpeSuelo(new Vector3(p.x, Suelo, 0.4f), 2f);
        yield return Durante(1.6f, t => { encoge = Suave(t); tiembla = (1f - t) * 0.5f; brilloQuiere = 0.35f * (1f - t); });
        tiembla = 0f;
        yield return new WaitForSeconds(0.5f);
        brilloPanza = 0f;
        yield return Durante(2.2f, t =>
        {
            penumbra.Poner(1f - Suave(t));
            PonerEnTodos(Oscurecer, 0.45f * t);
            if (Random.value < Time.deltaTime * 26f) Efectos.Salpicar(new Vector3(p.x + Random.Range(-3f, 3f), p.y + Random.Range(-0.4f, 1.4f), 0f), new Color(0.5f, 1f, 0.75f), 1, 1f, 0.16f, true);
        });
    }

    private float encoge;

    // ---------------------------------------------------------------- Colocar

    protected override void Update()
    {
        base.Update();
        if (!cazando) return;

        // La luz le hace daño en los ojos si los tiene cerca y mirando hacia Oru
        LuzCascara l = LuzCascara.Actual;
        bool da = !ciega && !Vencido && Time.time > inmune && l != null && l.Encendida && Vector2.Distance(ojos.bounds.center, l.Centro) < distanciaLuz;
        ceguera = Mathf.Clamp01(ceguera + (da ? Time.deltaTime / segundosCegarse : -Time.deltaTime / 2.6f));
        if (da && ceguera >= 1f) ciega = true;
        // Recién levantada deja un momento para apartarse
        if (!ciega && !Vulnerable && Time.time > inmune - 1.5f && Haciendo != "sube" && apoyo == Apoyo.Suelo) TocarCaja(new Vector2(p.x + mira * 0.2f, p.y - 0.1f), new Vector2(3.0f, 1.3f), 1, 8f, 5.5f);
    }

    Vector3 Reposo(int i)
    {
        int par = i / 2;
        float lado = i % 2 == 0 ? -1f : 1f, y = apoyo == Apoyo.Techo ? Techo2 : Suelo2;
        return new Vector3(p.x + mira * Pies[par].x * (1f + 0.12f * agacha), y, Fondo + lado * Pies[par].y);
    }

    private float Suelo2 => sala != null ? Suelo : p.y - altura;
    private float Techo2 => sala != null ? Techo : p.y + altura;

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        giro = Mathf.MoveTowards(giro, mira > 0f ? 22f : 158f, dt * 420f);
        float respira = Mathf.Sin(Time.time * 2.2f) * 0.05f, tir = Mathf.Sin(Time.time * 52f) * 0.05f * tiembla;
        float baja = (0.95f * agacha - respira) * (vuelco > 90f ? -1f : 1f);
        transform.position = new Vector3(p.x, 0f, 0f);
        cuerpo.position = new Vector3(p.x + tir, p.y - baja, Fondo);
        float cabecea = (inclina - 7f * agacha) * (vuelco > 90f ? 0f : 1f);
        cuerpo.rotation = Quaternion.Euler(0f, giro, 0f) * Quaternion.Euler(vuelco, 0f, cabecea);
        boca = Mathf.Lerp(boca, ciega ? 1f : 0.3f + 0.2f * Mathf.Sin(Time.time * 3f), dt * 6f);
        mandibulaIzq.localRotation = Quaternion.Euler(0f, 24f * boca, -10f * boca);
        mandibulaDer.localRotation = Quaternion.Euler(0f, -24f * boca, -10f * boca);

        for (int i = 0; i < pies.Length; i++)
        {
            int par = i / 2;
            float lado = i % 2 == 0 ? -1f : 1f;
            Vector3 cadera = cuerpo.TransformPoint(new Vector3(Caderas[par].x, Caderas[par].y, lado * Caderas[par].z));
            Vector3 rodilla = cuerpo.up * 1f + Vector3.forward * lado * 0.45f;

            if (i == pataAtaque) pies[i] = sitioPata;
            else if (apoyo == Apoyo.Aire)
            {
                // Patas al aire: patalea, y al final se encogen
                float f = Time.time * 9f + i * 1.7f, viva = 1f - encoge;
                Vector3 fuera = cuerpo.TransformDirection(new Vector3(Pies[par].x * 0.85f, 0f, lado * 1.9f)), alto = -cuerpo.up * (1.7f + 0.35f * Mathf.Sin(f) * viva);
                Vector3 meta = cuerpo.position + Vector3.Lerp(fuera + alto, fuera * 0.32f - cuerpo.up * 1.25f, encoge) + Vector3.right * Mathf.Cos(f * 0.8f) * 0.25f * viva;
                pies[i] = Vector3.Lerp(pies[i], meta, 1f - Mathf.Exp(-dt * 13f));
                rodilla = Vector3.Lerp(cuerpo.TransformDirection(new Vector3(Mathf.Sign(Pies[par].x) * 0.8f, -0.2f, lado)), rodilla, 0.15f);
            }
            else
            {
                Vector3 casa = Reposo(i);
                if (andando[i] < 1f)
                {
                    andando[i] = Mathf.Min(1f, andando[i] + dt / 0.17f);
                    float arco = Mathf.Sin(andando[i] * Mathf.PI) * 0.75f * (apoyo == Apoyo.Techo ? -1f : 1f);
                    pies[i] = Vector3.Lerp(piesDe[i], casa, Suave(andando[i])) + Vector3.up * arco;
                }
                else if (Vector3.Distance(pies[i], casa) > 0.95f && Turno(i))
                {
                    piesDe[i] = pies[i];
                    andando[i] = 0f;
                }
            }
            PataDoble.Poner(patas[i * 2], patas[i * 2 + 1], cadera, pies[i], Muslo, Cana, rodilla);
        }

        brilloOjos = Mathf.Lerp(brilloOjos, brilloQuiere * (1f + ceguera * (1.4f + Mathf.Sin(Time.time * 40f))), 1f - Mathf.Exp(-dt * 7f));
        brilloPanza = Mathf.MoveTowards(brilloPanza, Vulnerable ? 1.5f + 0.7f * Mathf.Sin(Time.time * 8f) : muerta ? 0f : 0.25f, dt * 6f);
        Pintar(ojos, brilloOjos * 2.2f);
        Pintar(panza, brilloPanza);
        luzOjos.transform.position = ojos.bounds.center + new Vector3(mira * 1.2f, 0.1f, -1.4f);
        luzOjos.intensity = brilloOjos * 7f;
        luzPanza.transform.position = cuerpo.position + new Vector3(0f, 1.6f, -1.2f);
        luzPanza.intensity = Vulnerable ? 13f : 0f;
        zona.transform.position = new Vector3(p.x, Suelo2 + 1.3f, 0.5f);
        tiembla = Mathf.MoveTowards(tiembla, 0f, Vulnerable ? dt * 3f : 0f);
    }

    // Dos patas vecinas no se levantan a la vez
    bool Turno(int i)
    {
        for (int k = 0; k < andando.Length; k++)
        {
            if (k == i || andando[k] >= 1f) continue;
            bool mismoLado = k % 2 == i % 2;
            if (mismoLado && Mathf.Abs(k - i) == 2 && andando[k] < 0.55f) return false;
            if (!mismoLado && k / 2 == i / 2 && andando[k] < 0.4f) return false;
        }
        return true;
    }

    void Pintar(Renderer r, float valor)
    {
        r.GetPropertyBlock(bloque);
        bloque.SetFloat(Brillo, valor);
        r.SetPropertyBlock(bloque);
    }
}
