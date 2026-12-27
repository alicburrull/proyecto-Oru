using System.Collections;
using UnityEngine;

/// <summary>
/// El Farol, jefe de la fosa. No se le ve: solo se ve su señuelo, que imita la cáscara encendida de Oru.
/// Embiste al último sitio donde vio la luz de verdad. Si falla se estampa contra la roca y queda aturdido;
/// y un destello en la cara mientras apunta lo deja ciego.
/// </summary>
public class Farol : JefePiezas
{
    [Header("El Farol")]
    public Transform cuerpo;
    public Transform mandibula, cola, antena, senuelo;
    public Transform[] aletas;
    public Renderer[] piel;
    public Renderer rLuz;
    public Light luz, luzBoca;
    [Tooltip("Señuelos falsos que enciende con menos vida")]
    public Transform[] falsos;

    private Vector2 pos, vel, dir = Vector2.left, ultimaLuz;
    private float boca = 0.12f, oscuro = 0.82f, enciende = 1f, gira, colea = 1f, tiembla;
    private bool cegado, puedeCegarse, aspirando, cayendo;
    private LuzCascara oida;

    public Vector2 Sitio => pos;
    public Vector2 Direccion => dir;
    public bool Apuntando => puedeCegarse;
    private Vector2 Boca => pos + dir * 2.3f;
    private const float Margen = 2.3f;

    protected override void Awake()
    {
        base.Awake();
        pos = transform.position;
        foreach (Transform f in falsos) f.gameObject.SetActive(false);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (oida != null) oida.AlDestellar -= AlDestellar;
    }

    void AlDestellar(Vector3 desde, float radio)
    {
        ultimaLuz = desde;
        if (puedeCegarse && Vector2.Distance(desde, pos) < radio + 2.5f) cegado = true;
    }

    // ---------------------------------------------------------------- Pelea

    protected override IEnumerator Pelear()
    {
        oida = LuzCascara.Actual;
        if (oida != null) oida.AlDestellar += AlDestellar;
        ultimaLuz = CentroOru;
        Haciendo = "despierta";
        yield return Rondar(1.4f);

        int turno = 0;
        while (true)
        {
            int veces = MediaVida ? 2 : 1;
            for (int i = 0; i < veces; i++)
            {
                yield return Embestir(i > 0);
                if (cegado) break;
            }
            if (cegado) { cegado = false; yield return Cegado(); }
            yield return Rondar(MediaVida ? 1.5f : 2.1f);
            if (turno % 2 == 1)
            {
                if (MediaVida && turno % 4 == 3) yield return Falsos();
                else yield return Aspirar();
                if (cegado) { cegado = false; yield return Cegado(); }
                yield return Rondar(1.2f);
            }
            turno++;
            if (turno == 3) OrbeCuracion.CrearEn(new Vector3(sala.Centro, Suelo + 0.8f, 0.5f));
        }
    }

    Vector2 Dentro(Vector2 p, float m = Margen)
    {
        return new Vector2(Mathf.Clamp(p.x, sala.minimo.x + m + 0.6f, sala.maximo.x - m - 0.6f), Mathf.Clamp(p.y, sala.minimo.y + m, sala.maximo.y - m - 0.6f));
    }

    void Nada(Vector2 quiere, float rapidez)
    {
        vel = Vector2.Lerp(vel, quiere, 1f - Mathf.Exp(-rapidez * Time.deltaTime));
        pos = Dentro(pos + vel * Time.deltaTime);
        if (vel.sqrMagnitude > 0.3f) dir = Vector2.Lerp(dir, vel.normalized, 1f - Mathf.Exp(-5f * Time.deltaTime)).normalized;
    }

    /// <summary>Da vueltas a oscuras, lejos de Oru, con el señuelo encendido.</summary>
    IEnumerator Rondar(float segundos)
    {
        Haciendo = "ronda";
        float lado = pos.x > CentroOru.x ? 1f : -1f, fase = Random.value * 6f;
        for (float t = 0f; t < segundos; t += Time.deltaTime)
        {
            MiraLuz();
            Vector2 o = CentroOru, meta = Dentro(o + new Vector2(lado * 10.5f, Mathf.Sin(t * 1.3f + fase) * 5f));
            if (Mathf.Abs(meta.x - o.x) < 6f) { lado = -lado; }
            Nada(Vector2.ClampMagnitude((meta - pos) * 1.4f, 6.5f), 2.4f);
            oscuro = Mathf.MoveTowards(oscuro, 0.82f, Time.deltaTime);
            boca = Mathf.MoveTowards(boca, 0.12f, Time.deltaTime * 2f);
            enciende = Mathf.MoveTowards(enciende, 1f, Time.deltaTime * 2f);
            yield return null;
        }
    }

    void MiraLuz()
    {
        if (oida != null && oida.Encendida) ultimaLuz = CentroOru;
    }

    /// <summary>Apunta a la luz con la boca abierta y se lanza en línea recta hasta la pared.</summary>
    IEnumerator Embestir(bool seguida)
    {
        Haciendo = "aviso embestida";
        // Sin luz solo se acuerda de por dónde andaba
        if (!oida.Encendida && Time.time > 1f) ultimaLuz = Vector2.Lerp(ultimaLuz, CentroOru, 0.5f) + Random.insideUnitCircle * 1.6f;
        puedeCegarse = cegado = false;
        float avisa = seguida ? 0.6f : MediaVida ? 0.85f : 1.05f;
        for (float t = 0f; t < 1f && !cegado; t += Time.deltaTime / avisa)
        {
            // Hasta que no abre la boca del todo, el destello no le entra
            puedeCegarse = t > 0.42f;
            if (t < 0.8f) MiraLuz();
            Vector2 d = (ultimaLuz - pos).normalized;
            dir = Vector2.Lerp(dir, d, 1f - Mathf.Exp(-9f * Time.deltaTime)).normalized;
            vel = -dir * 2.2f * t;
            pos = Dentro(pos + vel * Time.deltaTime);
            boca = Suave(t * 1.2f);
            oscuro = 0.82f - 0.7f * Suave(t);
            tiembla = t;
            yield return null;
        }
        tiembla = 0f;
        puedeCegarse = false;
        if (cegado) yield break;

        Haciendo = "embestida";
        dir = (ultimaLuz - pos).normalized;
        if (dir.sqrMagnitude < 0.5f) dir = Vector2.left;
        float v = 9f;
        Efectos.Salpicar(new Vector3(pos.x, pos.y, 0f), new Color(0.75f, 0.95f, 1f), 24, 6f, 0.24f, true);
        bool mordido = false;
        for (float t = 0f; t < 2.6f; t += Time.deltaTime)
        {
            v = Mathf.MoveTowards(v, MediaVida ? 21f : 18.5f, 60f * Time.deltaTime);
            Vector2 p = pos + dir * v * Time.deltaTime, q = Dentro(p, 1.5f);
            colea = 3f;
            if (!mordido && Tocar(Boca, 1.35f, 1, 10f, 3f)) { mordido = true; boca = 0f; }
            pos = q;
            if ((p - q).sqrMagnitude > 0.0001f) break;
            yield return null;
        }
        colea = 1f;
        if (mordido)
        {
            // Ha mordido: se aleja sin estamparse
            Haciendo = "ha mordido";
            yield return Pausa(0.5f);
            yield break;
        }

        Haciendo = "aturdido";
        Efectos.Sacudir(0.65f);
        Efectos.Rotura(new Vector3(Boca.x, Boca.y, 0.3f), 2f);
        SonidosCapitulo.Tocar("picado_suelo", 1f, 0.55f);
        Vector2 choque = pos;
        yield return Descuido(seguida || !MediaVida ? 3.4f : 1.1f, t =>
        {
            pos = choque - dir * Mathf.Min(1.6f, t * 4f) + new Vector2(0f, Mathf.Sin(t * 3f) * 0.15f);
            boca = 0.5f + 0.2f * Mathf.Sin(t * 11f);
            oscuro = 0f;
            enciende = 0.35f + 0.35f * Mathf.Sin(t * 26f);
        });
        vel = -dir * 5f;
    }

    IEnumerator Cegado()
    {
        Haciendo = "cegado";
        Efectos.Sacudir(0.4f);
        Efectos.Salpicar(new Vector3(Boca.x, Boca.y, 0f), new Color(1f, 0.85f, 0.5f), 34, 8f, 0.3f, true);
        aspirando = false;
        Vector2 c = pos;
        yield return Descuido(4.3f, t =>
        {
            gira = 200f * Mathf.Exp(-t * 1.4f) * Mathf.Sin(t * 9f) * 0.25f;
            pos = Dentro(c + new Vector2(Mathf.Sin(t * 2.2f) * 0.8f, Mathf.Sin(t * 3.7f) * 0.5f));
            boca = 0.7f + 0.2f * Mathf.Sin(t * 14f);
            oscuro = 0f;
            enciende = 0.1f;
        });
        gira = 0f;
    }

    /// <summary>Abre la boca y se traga el agua: hay que nadar en contra o encandilarlo.</summary>
    IEnumerator Aspirar()
    {
        Haciendo = "aviso aspirar";
        float lado = CentroOru.x < sala.Centro ? 1f : -1f;
        Vector2 meta = Dentro(new Vector2(sala.Centro + lado * 15f, CentroOru.y));
        for (float t = 0f; t < 2.2f && (meta - pos).sqrMagnitude > 1f; t += Time.deltaTime) { Nada(Vector2.ClampMagnitude((meta - pos) * 2.5f, 13f), 4f); yield return null; }
        puedeCegarse = true;
        cegado = false;
        for (float t = 0f; t < 0.7f && !cegado; t += Time.deltaTime) { dir = Vector2.Lerp(dir, (CentroOruP - pos).normalized, Time.deltaTime * 7f).normalized; boca = Suave(t / 0.7f); oscuro = 0.82f - 0.7f * t / 0.7f; yield return null; }
        Haciendo = "aspira";
        aspirando = true;
        for (float t = 0f; t < 3.6f && !cegado; t += Time.deltaTime)
        {
            boca = 1f + 0.06f * Mathf.Sin(t * 30f);
            tiembla = 0.5f;
            pos = Dentro(new Vector2(pos.x, Mathf.MoveTowards(pos.y, CentroOru.y, 1.6f * Time.deltaTime)));
            dir = Vector2.Lerp(dir, (CentroOruP - pos).normalized, Time.deltaTime * 2.5f).normalized;
            if (Random.value < Time.deltaTime * 30f)
            {
                Vector2 b = Boca + dir * Random.Range(3f, 9f) + new Vector2(-dir.y, dir.x) * Random.Range(-2.6f, 2.6f);
                Efectos.Salpicar(new Vector3(b.x, b.y, 0f), new Color(0.75f, 0.95f, 1f), 2, 1f, 0.14f, true);
            }
            if (Tocar(Boca, 1.2f, 1, 13f, 3f)) break;
            yield return null;
        }
        tiembla = 0f;
        aspirando = puedeCegarse = false;
    }

    private Vector2 CentroOruP => CentroOru;

    /// <summary>Se apaga y enciende tres señuelos. Uno es el suyo: el que se mece.</summary>
    IEnumerator Falsos()
    {
        Haciendo = "aviso falsos";
        yield return Durante(0.4f, t => { enciende = 1f - t; oscuro = Mathf.Lerp(oscuro, 0.97f, t); });
        Vector2 o = CentroOru;
        float a0 = Random.value * 360f;
        int real = Random.Range(0, 3);
        Vector2[] s = new Vector2[3];
        for (int i = 0; i < 3; i++)
        {
            float a = (a0 + i * 120f) * Mathf.Deg2Rad;
            s[i] = Dentro(o + new Vector2(Mathf.Cos(a) * 9.5f, Mathf.Sin(a) * 6f));
        }
        pos = s[real];
        dir = (o - pos).normalized;
        vel = Vector2.zero;
        int f = 0;
        for (int i = 0; i < 3; i++)
        {
            if (i == real) continue;
            falsos[f].position = new Vector3(s[i].x, s[i].y, 0.4f);
            falsos[f++].gameObject.SetActive(true);
        }
        Haciendo = "falsos";
        yield return Durante(1.5f, t =>
        {
            enciende = Mathf.Min(1f, t * 5f);
            pos = Dentro(s[real] + new Vector2(0f, Mathf.Sin(t * 9f) * 0.35f));
            dir = Vector2.Lerp(dir, ((Vector2)CentroOru - pos).normalized, Time.deltaTime * 4f).normalized;
        });
        foreach (Transform q in falsos) q.gameObject.SetActive(false);
        ultimaLuz = CentroOru;
        yield return Embestir(true);
    }

    void FixedUpdate()
    {
        if (!aspirando || Nadar.Actual == null || !Nadar.Actual.Dentro) return;
        Vector2 d = Boca - (Vector2)CentroOru;
        float l = d.magnitude;
        if (l < 17f) Nadar.Actual.Empujar(d / Mathf.Max(0.5f, l) * Mathf.Lerp(6.4f, 3.4f, l / 17f));
    }

    protected override void AlHerir(int cantidad)
    {
        Efectos.Salpicar(new Vector3(pos.x, pos.y, -0.6f), new Color(0.45f, 0.95f, 1f), 14, 5.5f, 0.28f, true);
    }

    protected override void AlParar()
    {
        Efectos.Salpicar(new Vector3(pos.x, pos.y, -0.6f), new Color(0.5f, 0.7f, 0.8f), 7, 4f, 0.16f);
    }

    /// <summary>El señuelo se le escapa hacia arriba, como si fuera de verdad, y él se hunde a oscuras.</summary>
    protected override IEnumerator Caer()
    {
        cayendo = true;
        aspirando = puedeCegarse = false;
        zona.enabled = false;
        foreach (Transform q in falsos) q.gameObject.SetActive(false);
        Haciendo = "cae";
        Vector2 p0 = pos;
        yield return Durante(1f, t => { oscuro = 0f; tiembla = 1f - t; boca = 0.6f; enciende = 0.4f + 0.4f * Mathf.Sin(t * 60f); });
        senuelo.SetParent(transform.parent, true);
        Vector3 s0 = senuelo.position;
        yield return Durante(3.0f, t =>
        {
            pos = p0 + Vector2.down * (9f * t * t);
            gira = -70f * Suave(t);
            oscuro = Suave(t * 1.3f);
            boca = 0.6f * (1f - t);
            enciende = 1f + t;
            senuelo.position = s0 + new Vector3(Mathf.Sin(t * 7f) * 0.5f, 7f * Suave(t), -0.4f);
            if (t > 0.5f) PonerEnTodos(Disuelve, (t - 0.5f) * 2f);
            luz.transform.position = senuelo.position + Vector3.back;
        });
        Efectos.Salpicar(senuelo.position, new Color(1f, 0.86f, 0.5f), 40, 6f, 0.3f, true);
        foreach (Renderer r in dibujos) if (r != null) r.enabled = false;
        luz.intensity = 0f;
        yield return new WaitForSeconds(0.3f);
    }

    // ---------------------------------------------------------------- Colocar

    void LateUpdate()
    {
        float t = Time.time;
        Vector2 tir = tiembla > 0f ? new Vector2(Mathf.Sin(t * 53f), Mathf.Cos(t * 47f)) * 0.06f * tiembla : Vector2.zero;
        transform.position = new Vector3(pos.x + tir.x, pos.y + tir.y, profundidad);
        // Mira hacia "dir" sin quedarse nunca boca abajo
        float s = dir.x >= 0f ? 1f : -1f;
        if (Mathf.Abs(dir.x) > 0.15f) mira = s;
        float sube = Mathf.Atan2(dir.y, Mathf.Max(0.05f, Mathf.Abs(dir.x))) * Mathf.Rad2Deg;
        float vaiven = Mathf.Sin(t * (3f + 5f * colea)) * (4f + 3f * colea);
        cuerpo.localRotation = Quaternion.Slerp(cuerpo.localRotation, Quaternion.Euler(0f, mira > 0f ? 0f : 180f, 0f) * Quaternion.Euler(0f, vaiven, Mathf.Clamp(sube, -80f, 80f) + gira), 1f - Mathf.Exp(-14f * Time.deltaTime));
        mandibula.localRotation = Quaternion.Euler(0f, 0f, -44f * boca);
        cola.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * (3f + 5f * colea) - 0.9f) * (14f + 7f * colea), 0f);
        for (int i = 0; i < aletas.Length; i++) aletas[i].localRotation = Quaternion.Euler((i == 0 ? -1f : 1f) * (34f + 16f * Mathf.Sin(t * 4f + i)), (i == 0 ? 1f : -1f) * 38f, 0f);
        antena.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.9f) * 5f - 8f * boca);

        Pintar(piel, Oscurecer, oscuro);
        Pintar(rLuz, Brillo, 5.5f * enciende);
        Pintar(rLuz, Oscurecer, 0f);
        luz.intensity = 26f * enciende * (0.9f + 0.1f * Mathf.Sin(t * 5f));
        luzBoca.intensity = Hacia(luzBoca.intensity, (1f - oscuro) * 26f + (Vulnerable ? 22f : 0f), 6f);
        zona.enabled = sala != null && !cayendo;
    }
}
