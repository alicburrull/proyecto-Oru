using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// La Serpiente, jefa del capítulo 4. Barre el fondo de lado a lado (hay que subir el agua y pasarle por encima, o trepar)
/// y muerde desde arriba. Si muerde con el agua baja se le quedan los colmillos clavados en la arena.
/// Al caer se lleva el mar, y con el mar se va el color.
/// </summary>
public class SerpienteMar : JefePiezas
{
    [Header("La Serpiente")]
    public Marea agua;
    public Transform cabeza, mandibula, cola;
    public Transform[] tramos;
    public Light ojos;

    private const float Paso = 1.45f;
    private Cadena cuerpo;
    private Vector3 pc, dir = Vector3.left, ancla;
    private float boca, tiembla, siguePared;
    private bool arco, cayendo, muerde;
    private readonly List<Vector3> curva = new List<Vector3>();

    public Vector3 Cabeza => pc;
    private bool AguaBaja => agua.Altura < Suelo + 1.6f;
    private Vector3 Arriba => Vector3.up;

    protected override void Awake()
    {
        base.Awake();
        cuerpo = new Cadena(tramos.Length * Paso + 4f);
        pc = transform.position;
        cuerpo.Reiniciar(pc, Vector3.down);
    }

    // ---------------------------------------------------------------- Pelea

    protected override IEnumerator Pelear()
    {
        Haciendo = "despierta";
        Efectos.Sacudir(0.5f);
        // Pasa por detrás, para que se vea lo larga que es
        yield return Seguir(18f, null,
            new Vector3(sala.minimo.x + 2f, Suelo - 5f, 5.4f), new Vector3(sala.minimo.x + 7f, Suelo + 6f, 5.4f), new Vector3(sala.Centro - 8f, Suelo + 10f, 5f),
            new Vector3(sala.Centro + 6f, Suelo + 5f, 5f), new Vector3(sala.maximo.x - 12f, Suelo + 9f, 5.2f), new Vector3(sala.maximo.x - 5f, Suelo + 2f, 5.4f), new Vector3(sala.maximo.x - 4f, Suelo - 9f, 5.4f));
        yield return Cola();

        int turno = 0;
        while (true)
        {
            yield return Barrido();
            for (int i = 0; i < (MediaVida ? 3 : 2); i++) yield return Mordisco();
            yield return Esconder();
            if (MediaVida) { yield return Bucles(); }
            turno++;
            if (turno == 2 || turno == 4) OrbeCuracion.CrearEn(new Vector3(sala.Centro, Suelo + 0.7f, 0.5f));
        }
    }

    /// <summary>La cabeza recorre una curva que pasa por los puntos y el cuerpo la sigue.</summary>
    IEnumerator Seguir(float velocidad, System.Action cada, params Vector3[] p)
    {
        arco = false;
        cuerpo.Reiniciar(p[0], Vector3.down + Vector3.forward * 0.1f);
        pc = p[0];
        float u = 0f, fin = p.Length - 1.001f;
        while (u < fin)
        {
            float queda = velocidad * Time.deltaTime;
            // Avanza por la curva a velocidad constante
            for (int k = 0; k < 12 && queda > 0f && u < fin; k++)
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
            cada?.Invoke();
            yield return null;
        }
    }

    /// <summary>La cabeza ya ha pasado: deja que el resto del cuerpo desaparezca por el mismo agujero.</summary>
    IEnumerator Cola(System.Action cada = null, float velocidad = 22f)
    {
        float falta = tramos.Length * Paso + 3f;
        while (falta > 0f)
        {
            float l = velocidad * Time.deltaTime;
            pc += Vector3.down * l;
            falta -= l;
            cuerpo.Avanzar(pc);
            cada?.Invoke();
            yield return null;
        }
    }

    void Golpear()
    {
        if (Time.time < tregua || !OruVivo) return;
        Bounds b = colOru.bounds;
        foreach (Transform t in tramos)
        {
            Vector3 p = t.position;
            if (Mathf.Abs(p.z - 0.5f) > 1.5f || Mathf.Abs(p.x - b.center.x) > 3f) continue;
            if (Tocar(p, 0.95f * t.localScale.y, 1, 11f, 6f)) return;
        }
        if (Mathf.Abs(pc.z - 0.5f) < 1.8f) Tocar(pc + dir * 1.2f, 1.25f, 1, 12f, 6f);
    }

    /// <summary>Asoma por un lado, avisa y cruza el fondo entero pegada a la arena.</summary>
    IEnumerator Barrido()
    {
        Haciendo = "aviso barrido";
        float s = oru.position.x < sala.Centro ? 1f : -1f; // sale por el lado contrario a Oru
        float x0 = Mathf.Clamp(oru.position.x + s * 14f, sala.minimo.x + 1.5f, sala.maximo.x - 1.5f), x1 = Mathf.Clamp(oru.position.x - s * 24f, sala.minimo.x + 1f, sala.maximo.x - 1f);
        yield return Asomar(new Vector3(x0 + s * 1.5f, Suelo - 3f, 5.2f), new Vector3(x0 - s * 0.5f, Suelo + 3.6f, 3.4f), 0.55f);
        yield return Pausa(0.75f, () =>
        {
            Mirar(new Vector3(x0 - s * 10f, Suelo + 1f, 0.5f));
            tiembla = 0.6f;
            if (Random.value < Time.deltaTime * 40f) Efectos.Salpicar(new Vector3(x0 - s * Random.Range(0f, 26f), Suelo + 0.1f, 0f), new Color(0.72f, 0.66f, 0.95f), 2, 2.6f, 0.22f);
            return false;
        });
        tiembla = 0f;
        Haciendo = "barrido";
        Vector3 a = pc;
        float y = Suelo + 1.05f;
        SonidosCapitulo.Tocar("anillo", 0.8f, 0.6f);
        yield return Seguir(MediaVida ? 21f : 18f, () => { Golpear(); Rastro(); }, new Vector3(a.x + s * 1.5f, Suelo - 6f, 5.6f), new Vector3(a.x + s, Suelo - 1f, 4.6f), a, new Vector3(x0 - s * 4f, y, 0.9f), new Vector3(x0 - s * 9f, y, 0.6f), new Vector3((x0 + x1) * 0.5f, y, 0.6f), new Vector3(x1 + s * 9f, y, 0.6f), new Vector3(x1 + s * 3.4f, y + 1f, 1.4f), new Vector3(x1 + s * 0.6f, Suelo + 3f, 4.4f), new Vector3(x1 - s * 0.4f, Suelo - 1f, 5.4f), new Vector3(x1 - s * 0.4f, Suelo - 5f, 5.6f));
        yield return Cola(() => { Golpear(); Rastro(); });
        Haciendo = "escondida";
        yield return new WaitForSeconds(MediaVida ? 0.5f : 0.9f);
    }

    void Rastro()
    {
        Efectos.Sacudir(0.12f);
        if (Mathf.Abs(pc.z - 0.5f) < 1.5f && pc.y < Suelo + 2f) Efectos.PolvoCarrera(new Vector3(pc.x, Suelo, 0f), Mathf.Sign(dir.x));
    }

    /// <summary>Saca la cabeza por un agujero de atrás; el cuerpo hace un arco desde ahí.</summary>
    IEnumerator Asomar(Vector3 agujero, Vector3 hasta, float segundos)
    {
        arco = true;
        ancla = agujero;
        Efectos.Sacudir(0.3f);
        Vector3 a = agujero + Vector3.down * 2f;
        yield return Durante(segundos, t => { pc = Vector3.Lerp(a, hasta, Suave(t)); dir = Vector3.Slerp(Vector3.up, (hasta - a).normalized, t); });
    }

    void Mirar(Vector3 a)
    {
        dir = Vector3.Slerp(dir, (a - pc).normalized, 1f - Mathf.Exp(-9f * Time.deltaTime));
    }

    /// <summary>Se levanta detrás de Oru, apunta y muerde. Con poca agua se queda clavada.</summary>
    IEnumerator Mordisco()
    {
        Haciendo = "aviso mordisco";
        float s = oru.position.x > sala.Centro ? -1f : 1f, xa = Mathf.Clamp(oru.position.x + s * 7.5f, sala.minimo.x + 4f, sala.maximo.x - 4f);
        Vector3 alto = new Vector3(Mathf.Lerp(xa, oru.position.x, 0.35f), Suelo + 8.6f, 2.6f);
        if (!arco || pc.y < Suelo + 2f) yield return Asomar(new Vector3(xa, Suelo - 3f, 5.4f), alto, 0.7f);
        else
        {
            Vector3 p0 = pc, an0 = ancla;
            yield return Durante(0.6f, t => { ancla = Vector3.Lerp(an0, new Vector3(xa, Suelo - 3f, 5.4f), Suave(t)); pc = Vector3.Lerp(p0, alto, Suave(t)); Mirar(CentroOru); });
        }
        Vector3 blanco = CentroOru;
        yield return Durante(MediaVida ? 0.62f : 0.8f, t =>
        {
            if (t < 0.82f) blanco = CentroOru;
            Mirar(blanco);
            boca = Suave(t * 1.4f);
            tiembla = t;
            pc = alto + new Vector3(Mathf.Sin(Time.time * 2f) * 0.3f, 0.7f * Suave(t), 0.5f * t);
        });
        tiembla = 0f;
        Haciendo = "mordisco";
        // Las rocas altas también valen: muerde a la altura de lo que haya debajo de Oru
        float piso = Physics.Raycast(new Vector3(blanco.x, blanco.y, 0.5f), Vector3.down, out RaycastHit h, 14f, ~(1 << ConfiguracionCapas.LAYER_JUGADOR), QueryTriggerInteraction.Ignore) ? h.point.y : Suelo;
        bool seClava = AguaBaja;
        Vector3 de = pc, fin = new Vector3(Mathf.Clamp(blanco.x, sala.minimo.x + 2f, sala.maximo.x - 2f), seClava ? piso + 0.95f : Mathf.Max(piso + 1.1f, blanco.y), 0.7f), d = (fin - de).normalized;
        bool dado = false;
        yield return Durante(0.24f, t =>
        {
            pc = Vector3.Lerp(de, fin - d * 1.2f, t * t);
            dir = d;
            if (!dado && t > 0.35f) dado = Tocar(pc + d * 1.4f, 1.5f, 1, 11f, 6f);
        });
        boca = 0f;
        Efectos.Sacudir(0.6f);
        SonidosCapitulo.Tocar("picado_suelo", 1f, 0.6f);
        if (seClava)
        {
            Haciendo = "clavada";
            Efectos.GolpeSuelo(new Vector3(fin.x, piso, 0.3f), 3f);
            Vector3 c = pc;
            boca = 0.25f;
            yield return Descuido(3.5f, t =>
            {
                pc = c + new Vector3(Mathf.Sin(t * 23f), Mathf.Abs(Mathf.Sin(t * 5f)) * 0.8f, 0f) * 0.11f;
                muerde = true;
            });
            muerde = false;
            Haciendo = "se suelta";
            Apartar(pc.x, 3.4f);
        }
        else
        {
            Haciendo = "falla";
            Efectos.Salpicar(new Vector3(fin.x, fin.y, 0f), new Color(0.8f, 0.92f, 1f), 26, 7f, 0.26f, true);
            yield return Pausa(0.35f);
        }
        Vector3 q0 = pc;
        yield return Durante(0.45f, t => { pc = Vector3.Lerp(q0, new Vector3(Mathf.Lerp(q0.x, ancla.x, 0.4f), Suelo + 7.5f, 2.8f), Suave(t)); Mirar(CentroOru); boca = 0f; });
    }

    IEnumerator Esconder()
    {
        Haciendo = "se esconde";
        if (!arco) yield break;
        Vector3 q = pc;
        yield return Durante(0.6f, t => { pc = Vector3.Lerp(q, ancla + Vector3.down * 3f, Suave(t)); dir = Vector3.Slerp(dir, Vector3.down, t * 0.3f); });
        Haciendo = "escondida";
        yield return new WaitForSeconds(0.6f);
    }

    /// <summary>Cruza saltando dentro y fuera de la arena: hay que colocarse bajo los arcos.</summary>
    IEnumerator Bucles()
    {
        Haciendo = "aviso bucles";
        float s = oru.position.x < sala.Centro ? -1f : 1f, x0 = Mathf.Clamp(oru.position.x - s * 19f, sala.minimo.x + 1f, sala.maximo.x - 1f);
        const float ancho = 13f;
        int n = Mathf.Clamp(Mathf.FloorToInt((s > 0f ? sala.maximo.x - 1f - x0 : x0 - sala.minimo.x - 1f) / ancho), 1, 3);
        yield return Pausa(1.0f, () =>
        {
            // La arena se abre por donde va a salir y a entrar
            if (Random.value < Time.deltaTime * 70f) Efectos.Salpicar(new Vector3(x0 + s * ancho * Random.Range(0, n + 1) + Random.Range(-0.8f, 0.8f), Suelo + 0.1f, 0f), new Color(0.78f, 0.7f, 1f), 3, 4f, 0.26f, true);
            Efectos.Sacudir(0.08f);
            return false;
        });
        Haciendo = "bucles";
        List<Vector3> p = new List<Vector3> { new Vector3(x0 - s * 1f, Suelo - 9f, 0.8f), new Vector3(x0, Suelo - 3f, 0.7f) };
        for (int i = 0; i < n; i++)
        {
            float a = x0 + s * ancho * i;
            p.Add(new Vector3(a + s * ancho * 0.18f, Suelo + 4.6f, 0.6f));
            p.Add(new Vector3(a + s * ancho * 0.5f, Suelo + 7.6f, 0.6f));
            p.Add(new Vector3(a + s * ancho * 0.82f, Suelo + 4.6f, 0.6f));
            p.Add(new Vector3(a + s * ancho, Suelo - 3f, 0.7f));
        }
        p.Add(new Vector3(x0 + s * (ancho * n + 1f), Suelo - 9f, 0.8f));
        yield return Seguir(20f, Golpear, p.ToArray());
        yield return Cola(Golpear);
        Haciendo = "escondida";
        yield return new WaitForSeconds(0.8f);
    }

    protected override void AlHerir(int cantidad)
    {
        Efectos.Salpicar(pc + new Vector3(0f, 0.8f, -1f), new Color(0.72f, 0.62f, 1f), 15, 6f, 0.3f, true);
        tiembla = 0.8f;
    }

    protected override void AlParar()
    {
        Efectos.Salpicar(pc + new Vector3(0f, 0.8f, -1f), new Color(0.85f, 0.85f, 1f), 7, 4f, 0.16f);
    }

    /// <summary>Se levanta entera una última vez, cae, y el mar se va por el mismo agujero. Detrás se va el color.</summary>
    protected override IEnumerator Caer()
    {
        cayendo = true;
        zona.enabled = false;
        Haciendo = "cae";
        arco = true;
        Vector3 p0 = pc, arriba = new Vector3(Mathf.Clamp(pc.x, sala.minimo.x + 8f, sala.maximo.x - 8f), Suelo + 9.5f, 2.4f);
        ancla = new Vector3(Mathf.Clamp(ancla.x, sala.minimo.x + 6f, sala.maximo.x - 6f), Suelo - 3f, 5f);
        yield return Durante(0.9f, t => { pc = Vector3.Lerp(p0, arriba, Suave(t)); dir = Vector3.Slerp(dir, new Vector3(mira * 0.3f, 1f, -0.2f).normalized, t * 0.4f); boca = Suave(t); tiembla = 1f; });
        yield return Durante(0.9f, t => tiembla = 1.4f);
        tiembla = 0f;
        Vector3 suelo = new Vector3(arriba.x + (arriba.x < sala.Centro ? 6f : -6f), Suelo + 1.1f, 1.3f);
        yield return Durante(0.8f, t => { pc = Vector3.Lerp(arriba, suelo, t * t); dir = Vector3.Slerp(dir, (suelo - arriba).normalized + Vector3.up * 0.4f, t * 0.2f); });
        boca = 0.15f;
        Efectos.GolpeSuelo(new Vector3(suelo.x, Suelo, 0.3f), 3.4f);
        Efectos.Sacudir(0.9f);
        yield return new WaitForSeconds(0.9f);

        // El mar se vacía
        Haciendo = "se va el mar";
        foreach (Marea m in Marea.Todas) { m.modo = Marea.Modo.Mandada; m.Orden = 0f; m.velocidadBaja = 6f; }
        if (LuzCascara.Actual != null) LuzCascara.Actual.Ahogar(12f);
        EfectoPantalla e = EfectoPantalla.Asegurar();
        e.radioColor = 60f;
        Light sol = RenderSettings.sun;
        float s0 = sol != null ? sol.intensity : 0f;
        yield return Durante(4.2f, t =>
        {
            Efectos.Sacudir(0.10f * (1f - t));
            PonerEnTodos(Gris, Suave(t * 1.5f));
            PonerEnTodos(Oscurecer, 0.5f * t);
            e.gris = Suave((t - 0.15f) / 0.75f);
            e.radioColor = Mathf.Lerp(14f, 0f, Suave((t - 0.2f) / 0.75f));
            if (sol != null) sol.intensity = s0 * (1f + 0.5f * t);
            if (Random.value < Time.deltaTime * 40f) Efectos.Salpicar(new Vector3(oru.position.x + Random.Range(-10f, 10f), Suelo + Random.Range(0.2f, 6f), 0f), Color.Lerp(new Color(0.72f, 0.62f, 1f), Color.gray, t), 2, 2f, 0.2f, true);
        });
        yield return new WaitForSeconds(1.4f);
        Capitulo(5);
        yield return new WaitForSeconds(20f);
    }

    // ---------------------------------------------------------------- Colocar

    void LateUpdate()
    {
        float t = Time.time;
        Vector3 tir = new Vector3(Mathf.Sin(t * 49f), Mathf.Cos(t * 43f), 0f) * 0.07f * tiembla;
        if (Vulnerable) tiembla = Mathf.MoveTowards(tiembla, 0f, Time.deltaTime * 4f);
        cabeza.position = pc + tir;
        if (dir.sqrMagnitude > 0.01f) Cadena.Orientar(cabeza, dir, Arriba + new Vector3(0f, 0f, 0.001f), 22f);
        mandibula.localRotation = Quaternion.Euler(0f, 0f, -38f * boca - 2f - (Vulnerable ? 5f * Mathf.Abs(Mathf.Sin(t * 8f)) : 0f));

        if (arco) ColocarArco();
        else cuerpo.Colocar(tramos, 1.5f, Paso, Arriba);
        cola.position = tramos[tramos.Length - 1].position;
        cola.rotation = tramos[tramos.Length - 1].rotation;

        ojos.intensity = Hacia(ojos.intensity, cayendo ? 0f : 10f + 16f * boca, 6f);
        zona.enabled = sala != null && !cayendo;
        zona.transform.position = new Vector3(pc.x + dir.x * 0.6f, pc.y + 0.3f, 0.5f);
    }

    /// <summary>Cuerpo en arco entre el agujero y la cabeza. Lo que sobra sigue hacia abajo, bajo la arena.</summary>
    void ColocarArco()
    {
        Vector3 a = pc, d = ancla;
        float l = Mathf.Max(3f, (a - d).magnitude);
        Vector3 b = a - dir * l * 0.42f + Vector3.up * (muerde ? 2.6f : 1.6f), c = d + Vector3.up * l * 0.62f;
        curva.Clear();
        const int n = 40;
        for (int i = 0; i <= n; i++)
        {
            float u = i / (float)n, v = 1f - u;
            curva.Add(v * v * v * a + 3f * v * v * u * b + 3f * v * u * u * c + u * u * u * d);
        }
        curva.Add(d + Vector3.down * 60f);
        int k = 0;
        float hecho = 0f;
        for (int i = 0; i < tramos.Length; i++)
        {
            float quiere = 1.5f + Paso * i;
            while (k < curva.Count - 2)
            {
                float s = (curva[k + 1] - curva[k]).magnitude;
                if (hecho + s >= quiere) break;
                hecho += s;
                k++;
            }
            Vector3 e = curva[k] - curva[k + 1];
            float m = Mathf.Max(0.0001f, e.magnitude);
            Vector3 p = curva[k] - e / m * (quiere - hecho);
            float ola = Mathf.Sin(Time.time * 3f - i * 0.55f) * 0.16f;
            tramos[i].position = p + new Vector3(ola, 0f, ola * 0.5f);
            Cadena.Orientar(tramos[i], e, Arriba + Vector3.forward * 0.02f, 16f);
        }
    }
}
