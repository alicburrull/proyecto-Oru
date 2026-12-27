using System.Collections;
using UnityEngine;

/// <summary>
/// El Golem Roto, jefe de la pradera gris. Es el Golem del capítulo 1, pero alguien lo ha vuelto a montar sin acordarse de cómo era.
/// Cuando cae y se desparrama, la luz de la cáscara le hace recordar su forma: se monta bien, con el corazón al aire.
/// Si no, se vuelve a juntar de cualquier manera.
/// </summary>
public class GolemRoto : JefePiezas
{
    [Header("El Golem Roto")]
    public Transform torso;
    public Transform nucleo, cabeza, puno0, puno1, brazo0, brazo1, pierna0, pierna1;
    public Renderer rNucleo;
    public GameObject piedra;
    public Light luz;

    private struct Pose { public Vector3 p; public Quaternion r; public Pose(float x, float y, float z, float g) { p = new Vector3(x, y, z); r = Quaternion.Euler(0f, 0f, g); } }

    private Transform[] piezas;
    private Pose[] mal, bien, suelo;
    private Vector3[] extra;
    private float x, alto, monta = 1f, recuerda, gris = 1f, brillo, tiembla, inclina, orbita, giroOrbita;
    private bool cayendo;

    public float Sitio => x;
    public bool Desparramado => Haciendo == "desparramado";
    private const float Altura = 3.35f;
    private float Izq => sala.minimo.x + 3.2f;
    private float Der => sala.maximo.x - 3.2f;

    protected override void Awake()
    {
        base.Awake();
        x = transform.position.x;
        piedra.SetActive(false);
        piezas = new[] { torso, cabeza, puno0, puno1, brazo0, brazo1, pierna0, pierna1 };
        extra = new Vector3[piezas.Length];
        // Mal montado: un puño por cabeza, la cabeza colgando de un hombro, una pierna por brazo
        mal = new[] { new Pose(0f, 0f, 0f, -7f), new Pose(-2.25f, 0.15f, -0.35f, 82f), new Pose(0.15f, 2.15f, 0f, 24f), new Pose(2.75f, -1.55f, -0.2f, 0f), new Pose(-0.85f, -1.55f, 0f, 6f), new Pose(0.85f, -1.55f, 0.1f, -8f), new Pose(2.2f, 0.75f, 0f, 12f), new Pose(-2.7f, -1.1f, 0.2f, 190f) };
        bien = new[] { new Pose(0f, 0f, 0f, 0f), new Pose(0.1f, 1.75f, -0.1f, 0f), new Pose(-2.45f, -1.75f, -0.1f, 0f), new Pose(2.45f, -1.75f, -0.1f, 0f), new Pose(-2.2f, 0.95f, 0f, 0f), new Pose(2.2f, 0.95f, 0f, 0f), new Pose(-0.8f, -1.75f, 0f, 0f), new Pose(0.8f, -1.75f, 0f, 0f) };
        suelo = new Pose[piezas.Length];
        Desparramar();
    }

    void Desparramar()
    {
        float[] dx = { 0f, -3.4f, 2.6f, 4.9f, -1.9f, 3.7f, -4.8f, 1.7f }, y = { -2.0f, -2.95f, -2.75f, -2.75f, -2.6f, -2.65f, -2.6f, -2.7f }, g = { 38f, 118f, 60f, -35f, 95f, 78f, -84f, 100f };
        for (int i = 0; i < suelo.Length; i++) suelo[i] = new Pose(dx[i] + Random.Range(-0.3f, 0.3f), y[i], Random.Range(-0.4f, 0.4f), g[i] + Random.Range(-14f, 14f));
    }

    // ---------------------------------------------------------------- Pelea

    protected override IEnumerator Pelear()
    {
        Haciendo = "despierta";
        monta = 0f;
        yield return Durante(0.8f, t => tiembla = t);
        yield return Durante(0.9f, t => monta = Suave(t));
        tiembla = 0f;
        Efectos.Sacudir(0.45f);

        int turno = 0;
        while (true)
        {
            yield return Andar(1.4f);
            yield return Punetazo();
            if (MediaVida || turno % 2 == 1) yield return Punetazo();
            if (turno % 2 == 0) yield return Lluvia(MediaVida ? 7 : 5);
            else if (MediaVida) yield return Remolino();
            yield return Derrumbe();
            turno++;
            if (turno == 2) OrbeCuracion.CrearEn(new Vector3(sala.Centro, Suelo + 0.6f, 0.5f));
        }
    }

    void Rozar() { if (Time.time > tregua) TocarCaja(new Vector2(x, Suelo + alto + 2.4f), new Vector2(3f, 4.4f), 1, 9f, 5f); }

    IEnumerator Andar(float segundos)
    {
        Haciendo = "anda";
        for (float t = 0f; t < segundos; t += Time.deltaTime)
        {
            float d = oru.position.x - x;
            if (Mathf.Abs(d) > 5f) x = Mathf.Clamp(x + Mathf.Sign(d) * 3.2f * Time.deltaTime, Izq, Der);
            alto = Mathf.Abs(Mathf.Sin(t * 6.5f)) * 0.22f;
            inclina = Mathf.Sin(t * 6.5f) * 5f;
            Rozar();
            yield return null;
        }
        alto = inclina = 0f;
    }

    /// <summary>Se le va el puño: sube, busca a Oru y cae.</summary>
    IEnumerator Punetazo()
    {
        Haciendo = "aviso puño";
        Vector3 casa = torso.position + mal[3].p;
        float px = casa.x, py = casa.y;
        yield return Durante(MediaVida ? 0.84f : 0.98f, t =>
        {
            float k = Suave(t * 1.6f);
            if (t < 0.7f) px = Mathf.Lerp(px, oru.position.x + cuerpoOru.linearVelocity.x * 0.06f, 1f - Mathf.Exp(-9f * Time.deltaTime));
            py = Mathf.Lerp(casa.y, Suelo + 7.4f + 0.5f * t, k);
            Vector3 p = Vector3.Lerp(casa, new Vector3(px, py, 0.6f), k);
            extra[3] = p - (torso.position + mal[3].p);
            if (Random.value < Time.deltaTime * 22f) Efectos.Salpicar(new Vector3(px + Random.Range(-1f, 1f), Suelo + 0.05f, 0f), Color.gray, 1, 1.6f, 0.2f);
            Rozar();
        });
        Haciendo = "puño";
        float y0 = py;
        px = Mathf.Clamp(px, sala.minimo.x + 1f, sala.maximo.x - 1f);
        yield return Durante(0.2f, t =>
        {
            py = Mathf.Lerp(y0, Suelo + 0.85f, t * t);
            extra[3] = new Vector3(px, py, 0.6f) - (torso.position + mal[3].p);
            if (t > 0.3f) TocarCaja(new Vector2(px, py), new Vector2(2f, 2f), 1, 9f, 5f);
        });
        Efectos.GolpeSuelo(new Vector3(px, Suelo, 0.3f), 3f);
        Efectos.Sacudir(0.55f);
        SonidosCapitulo.Tocar("picado_suelo", 1f, 0.7f);
        TocarCaja(new Vector2(px, Suelo + 0.45f), new Vector2(4.4f, 0.9f), 1, 8f, 6f);
        yield return new WaitForSeconds(0.45f);
        Vector3 de = extra[3];
        yield return Durante(0.45f, t => extra[3] = Vector3.Lerp(de, Vector3.zero, Suave(t)));
        extra[3] = Vector3.zero;
    }

    /// <summary>Da un pisotón y se suelta el techo.</summary>
    IEnumerator Lluvia(int cuantas)
    {
        Haciendo = "aviso lluvia";
        yield return Durante(0.6f, t => { alto = 0.7f * Suave(t); tiembla = t * 0.6f; Rozar(); });
        yield return Durante(0.12f, t => alto = 0.7f * (1f - t));
        alto = tiembla = 0f;
        Haciendo = "lluvia";
        Efectos.GolpeSuelo(new Vector3(x, Suelo, 0.3f), 3f);
        Efectos.Sacudir(0.6f);
        float hueco = (sala.maximo.x - sala.minimo.x - 2f) / cuantas, des = Random.Range(0f, hueco);
        float[] px = new float[cuantas];
        for (int i = 0; i < cuantas; i++) px[i] = i == 0 ? oru.position.x : sala.minimo.x + 1f + (des + i * hueco) % (hueco * cuantas);
        yield return Durante(0.75f, t =>
        {
            foreach (float p in px) if (Random.value < Time.deltaTime * 18f) Efectos.Salpicar(new Vector3(p + Random.Range(-0.6f, 0.6f), Suelo + 0.05f, 0f), Color.gray, 2, 1.8f, 0.2f);
            Rozar();
        });
        foreach (float p in px)
        {
            Lanzar(piedra, new Vector3(p, sala.maximo.y - 0.4f, 0.5f), new Vector2(Random.Range(-0.2f, 0.2f), -5f), 20f, 0.8f, 120f);
            yield return new WaitForSeconds(MediaVida ? 0.05f : 0.1f);
        }
        yield return new WaitForSeconds(0.7f);
    }

    /// <summary>Las piezas giran alrededor del torso y avanza hacia Oru: hay que correr o saltarlo lejos.</summary>
    IEnumerator Remolino()
    {
        Haciendo = "aviso remolino";
        yield return Durante(0.8f, t => { orbita = Suave(t); giroOrbita += 200f * t * Time.deltaTime; });
        Haciendo = "remolino";
        float v = 0f;
        yield return Durante(2.6f, t =>
        {
            giroOrbita += 430f * Time.deltaTime;
            v = Mathf.Lerp(v, HaciaOru(x) * 6f, 1f - Mathf.Exp(-1.4f * Time.deltaTime));
            x = Mathf.Clamp(x + v * Time.deltaTime, Izq, Der);
            TocarCaja(new Vector2(x, Suelo + 1.9f), new Vector2(6f, 2.4f), 1, 10f, 7f);
            Efectos.Sacudir(0.08f);
        });
        yield return Durante(0.5f, t => { orbita = 1f - Suave(t); giroOrbita += 430f * (1f - t) * Time.deltaTime; });
        orbita = 0f;
    }

    /// <summary>Salta sobre Oru y al caer se desparrama. Es el momento de encender la cáscara.</summary>
    IEnumerator Derrumbe()
    {
        Haciendo = "aviso salto";
        yield return Durante(0.6f, t => { alto = -0.35f * Suave(t); tiembla = t * 0.5f; Rozar(); });
        tiembla = 0f;
        Haciendo = "salto";
        float x0 = x, x1 = Mathf.Clamp(oru.position.x, Izq + 1.5f, Der - 1.5f);
        yield return Durante(0.95f, t =>
        {
            x = Mathf.Lerp(x0, x1, Suave(t));
            alto = 4f * 6.4f * t * (1f - t);
            if (t > 0.6f) TocarCaja(new Vector2(x, Suelo + alto + 1.8f), new Vector2(3.6f, 3.4f), 1, 10f, 6f);
        });
        alto = 0f;
        Desparramar();
        Efectos.GolpeSuelo(new Vector3(x, Suelo, 0.3f), 4f);
        Efectos.Sacudir(0.8f);
        Efectos.Rotura(new Vector3(x, Suelo + 2f, 0.2f), 2.4f);
        SonidosCapitulo.Tocar("picado_suelo", 1f, 0.5f);
        yield return Durante(0.22f, t => monta = 1f - t);
        monta = 0f;
        TocarCaja(new Vector2(x, Suelo + 0.6f), new Vector2(7f, 1.2f), 1, 10f, 6f);

        Haciendo = "desparramado";
        tregua = Time.time + 9f;
        float luzDada = 0f;
        for (float t = 0f; t < (MediaVida ? 3.6f : 4.2f) && luzDada < 0.6f; t += Time.deltaTime)
        {
            Memoria m = Memoria.Actual;
            bool llega = m != null && m.Radio > 2.5f && Mathf.Abs(m.Centro.x - x) < m.Radio * 0.8f;
            luzDada = Mathf.Max(0f, luzDada + (llega ? Time.deltaTime : -Time.deltaTime * 0.5f));
            brillo = 0.25f + 1.2f * luzDada / 0.6f;
            tiembla = luzDada / 0.6f * 0.7f;
            yield return null;
        }
        tiembla = 0f;
        if (luzDada >= 0.6f) yield return Recordar();
        else
        {
            Haciendo = "se junta";
            brillo = 0f;
            yield return Durante(0.7f, t => { tiembla = t; });
            tregua = Time.time + 0.3f;
            yield return Durante(0.4f, t => monta = Suave(t));
            tiembla = 0f;
            Apartar(x, 4f);
        }
    }

    /// <summary>Recuerda quién era: se monta como debe y se queda mirándose las manos, con el corazón al aire.</summary>
    IEnumerator Recordar()
    {
        Haciendo = "recuerda";
        Efectos.Salpicar(new Vector3(x, Suelo + 1.5f, 0f), new Color(1f, 0.8f, 0.4f), 40, 8f, 0.3f, true);
        yield return Durante(0.75f, t => { recuerda = Suave(t * 1.4f); monta = Suave(t); gris = 1f - Suave(t); brillo = 1.4f + t; });
        ColorCerca(6.5f);
        yield return Descuido(4.8f, t =>
        {
            brillo = 2.4f + 0.7f * Mathf.Sin(t * 6f);
            inclina = Mathf.Sin(t * 1.6f) * 3f;
            alto = -0.18f + 0.05f * Mathf.Sin(t * 2f);
        });
        // Se le olvida otra vez
        ColorCerca();
        Haciendo = "olvida";
        Apartar(x, 4f);
        yield return Durante(0.7f, t => { gris = Suave(t); brillo = 2f * (1f - t); recuerda = 1f - Suave(t); alto = -0.18f * (1f - t); tiembla = Mathf.Sin(t * Mathf.PI); });
        tiembla = inclina = alto = 0f;
        Efectos.Sacudir(0.3f);
    }

    protected override void AlHerir(int cantidad)
    {
        Efectos.Salpicar(nucleo.position + Vector3.back, new Color(1f, 0.72f, 0.3f), 14, 6f, 0.28f, true);
    }

    protected override void AlParar()
    {
        Efectos.Salpicar(new Vector3(x + HaciaOru(x) * 1.7f, CentroOru.y + 0.3f, 0f), new Color(0.75f, 0.75f, 0.75f), 7, 4f, 0.15f);
    }

    /// <summary>Se acuerda del todo: con sus colores, se sienta y se queda en paz, hecho una roca con musgo.</summary>
    protected override IEnumerator Caer()
    {
        cayendo = true;
        zona.enabled = false;
        Haciendo = "cae";
        float g0 = gris, r0 = recuerda, a0 = alto, i0 = inclina;
        for (int i = 0; i < extra.Length; i++) extra[i] = Vector3.zero;
        orbita = 0f;
        yield return Durante(0.8f, t => { gris = Mathf.Lerp(g0, 0f, t); recuerda = Mathf.Lerp(r0, 1f, t); monta = Mathf.Lerp(monta, 1f, t); alto = Mathf.Lerp(a0, 0f, t); inclina = Mathf.Lerp(i0, 0f, t); brillo = 2.5f; tiembla = 1f - t; });
        Haciendo = "en paz";
        ColorCerca(6.5f);
        yield return Durante(1.6f, t => { alto = -1.15f * Suave(t); brillo = Mathf.Lerp(2.5f, 0.7f, t); });
        Efectos.Sacudir(0.35f);
        Efectos.Salpicar(new Vector3(x, Suelo + 3f, 0f), new Color(0.6f, 1f, 0.45f), 34, 5f, 0.26f, true);
        yield return new WaitForSeconds(0.6f);
    }

    // ---------------------------------------------------------------- Colocar

    void LateUpdate()
    {
        float t = Time.time, y0 = sala != null ? Suelo : transform.position.y;
        transform.position = new Vector3(x, y0, profundidad);
        Quaternion entero = Quaternion.Euler(0f, 0f, inclina);
        Vector3 centro = new Vector3(x, y0 + Altura + alto + Mathf.Sin(t * 1.8f) * 0.06f * monta, profundidad);
        for (int i = 0; i < piezas.Length; i++)
        {
            // Mal montado, cada pieza baila un poco por su cuenta
            float f = i * 1.9f, baila = (1f - recuerda) * monta;
            Vector3 p = Vector3.Lerp(mal[i].p, bien[i].p, recuerda) + new Vector3(Mathf.Sin(t * 1.7f + f), Mathf.Cos(t * 2.1f + f), 0f) * 0.09f * baila;
            Quaternion r = Quaternion.Slerp(mal[i].r * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.4f + f) * 6f * baila), bien[i].r, recuerda);
            if (i > 0 && orbita > 0f)
            {
                float a = (giroOrbita + i * 360f / 7f) * Mathf.Deg2Rad;
                p = Vector3.Lerp(p, new Vector3(Mathf.Cos(a) * 3.3f, -1.5f + Mathf.Sin(a * 2f + i) * 0.35f, Mathf.Sin(a) * 1.9f), orbita);
                r *= Quaternion.Euler(0f, giroOrbita * orbita, 0f);
            }
            p = Vector3.Lerp(suelo[i].p, entero * p, monta) + new Vector3(0f, Mathf.Sin(monta * Mathf.PI) * 0.5f, 0f);
            r = Quaternion.Slerp(suelo[i].r, entero * r, monta);
            Vector3 tir = new Vector3(Mathf.Sin(t * 51f + f), Mathf.Cos(t * 45f + f), 0f) * 0.06f * tiembla;
            piezas[i].position = centro + p + extra[i] + tir;
            piezas[i].rotation = r;
        }
        nucleo.position = torso.position + torso.rotation * new Vector3(0.05f, 0.1f, -0.92f);
        nucleo.rotation = torso.rotation;
        nucleo.localScale = Vector3.one * (Mathf.Lerp(0.62f, 1.15f, recuerda) * (1f + 0.06f * Mathf.Sin(t * 6f)));
        PonerEnTodos(Gris, gris);
        Pintar(rNucleo, Brillo, 0.15f + brillo);
        luz.intensity = 16f * brillo;
        luz.transform.position = nucleo.position + Vector3.back * 1.2f;
        zona.enabled = sala != null && !cayendo && monta > 0.5f;
        zona.center = new Vector3(0f, Altura + alto - 0.6f, 0.5f - profundidad);
    }
}
