using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// El Gusano entero, último jefe. Sale por fin de la tierra: salta por encima de Oru, cruza por el aire y se lanza de cabeza.
/// Cuando se tira en picado y falla, se queda clavado. Cuando aspira, El Penúltimo se le mete en la boca y se la sujeta abierta.
/// </summary>
public class GusanoFinal : JefePiezas
{
    [Header("El Gusano")]
    public Transform cabeza;
    public Transform nodo, cola;
    [Tooltip("Los cuatro pétalos de la boca (giran en su z)")]
    public Transform[] petalos;
    public Transform[] tramos;
    public Renderer rNodo;
    public Light luz;
    public GameObject roca;

    private const float Paso = 2.15f;
    /// Profundidad por la que cruza el camino de Oru
    private const float Via = 1.5f;
    private Cadena cuerpo;
    private Vector3 pc, dir = Vector3.left, ancla;
    private float boca = 0.1f, tiembla, brillo, rueda;
    private bool arco, aspirando, cayendo, vertical;
    private Aliado amigo;
    private readonly List<Vector3> curva = new List<Vector3>();
    private static readonly Color Tierra = new Color(0.82f, 0.68f, 0.46f);

    public Vector3 Cabeza => pc;

    protected override void Awake()
    {
        base.Awake();
        cuerpo = new Cadena(tramos.Length * Paso + 6f);
        pc = transform.position;
        cuerpo.Reiniciar(pc, Vector3.down);
        roca.SetActive(false);
    }

    // ---------------------------------------------------------------- Pelea

    protected override IEnumerator Pelear()
    {
        amigo = FindAnyObjectByType<Aliado>();
        Haciendo = "despierta";
        yield return Pausa(1.1f, () => { Efectos.Sacudir(0.35f); return false; });
        // Sale entero por detrás, para verlo de punta a punta
        float s = oru.position.x < sala.Centro ? 1f : -1f, cx = Mathf.Clamp(oru.position.x + s * 6f, sala.minimo.x + 16f, sala.maximo.x - 16f);
        yield return Seguir(24f, () => Efectos.Sacudir(0.15f), new Vector3(cx + s * 13f, Suelo - 12f, 6.4f), new Vector3(cx + s * 12f, Suelo + 2f, 6.4f), new Vector3(cx + s * 5f, Suelo + 11f, 6f), new Vector3(cx - s * 5f, Suelo + 11.5f, 6f), new Vector3(cx - s * 12f, Suelo + 3f, 6.4f), new Vector3(cx - s * 13f, Suelo - 9f, 6.4f));
        yield return Tragar();

        int turno = 0;
        while (true)
        {
            for (int i = 0; i < (MediaVida ? 3 : 2); i++) yield return Salto();
            yield return Picado();
            if (turno % 2 == 0) yield return Pasada();
            else yield return Aspirar();
            if (MediaVida) yield return Picado();
            turno++;
            if (turno == 2 || turno == 4 || turno == 7) OrbeCuracion.CrearEn(new Vector3(oru.position.x + (oru.position.x < sala.Centro ? 5f : -5f), Suelo + 0.7f, 0.5f));
        }
    }

    IEnumerator Seguir(float velocidad, System.Action cada, params Vector3[] p)
    {
        arco = false;
        cuerpo.Reiniciar(p[0], Vector3.down + Vector3.forward * 0.05f);
        pc = p[0];
        dir = (p[1] - p[0]).normalized;
        float u = 0f, fin = p.Length - 1.001f;
        while (u < fin)
        {
            float queda = velocidad * Time.deltaTime;
            for (int k = 0; k < 14 && queda > 0f && u < fin; k++)
            {
                float du = 0.02f;
                Vector3 q = Cadena.Curva(p, Mathf.Min(fin, u + du));
                float l = (q - pc).magnitude;
                if (l > queda) { q = Vector3.Lerp(pc, q, queda / l); du *= queda / l; l = queda; }
                if (l > 0.0001f) dir = Vector3.Slerp(dir, (q - pc).normalized, 0.35f);
                bool sobre = pc.y > Suelo;
                pc = q;
                if (sobre != pc.y > Suelo) Agujero(pc.x, pc.z);
                u += du;
                queda -= Mathf.Max(l, 0.0001f);
                cuerpo.Avanzar(pc);
            }
            cada?.Invoke();
            yield return null;
        }
    }

    void Agujero(float px, float pz)
    {
        Efectos.Sacudir(0.6f);
        Efectos.Rotura(new Vector3(px, Suelo + 0.4f, Mathf.Min(pz, 1f)), 2.8f);
        Efectos.Salpicar(new Vector3(px, Suelo + 0.2f, 0f), Tierra, 30, 9f, 0.4f);
        SonidosCapitulo.Tocar("picado_suelo", 1f, 0.45f);
    }

    /// <summary>El resto del cuerpo se mete por el agujero.</summary>
    IEnumerator Tragar(System.Action cada = null, float velocidad = 30f)
    {
        float falta = tramos.Length * Paso + 4f;
        while (falta > 0f)
        {
            float l = velocidad * Time.deltaTime;
            pc += Vector3.down * l;
            dir = Vector3.down;
            falta -= l;
            cuerpo.Avanzar(pc);
            cada?.Invoke();
            yield return null;
        }
    }

    void Golpear()
    {
        if (Time.time < tregua || !OruVivo) return;
        float ox = colOru.bounds.center.x;
        foreach (Transform t in tramos)
        {
            Vector3 p = t.position;
            if (Mathf.Abs(p.z - 0.5f) > 1.8f || Mathf.Abs(p.x - ox) > 3.4f || p.y < Suelo - 1.6f) continue;
            if (Tocar(p, 1.75f * t.localScale.y, 1, 11f, 6f)) return;
        }
        if (Mathf.Abs(pc.z - 0.5f) < 1.8f && pc.y > Suelo - 1f) Tocar(pc + dir * 0.9f, 1.9f, 1, 12f, 6f);
    }

    /// <summary>Sale por un lado, pasa por encima y entra por el otro. La tierra se levanta donde va a salir y donde va a caer.</summary>
    IEnumerator Salto()
    {
        Haciendo = "aviso salto";
        float s = Random.value < 0.5f ? 1f : -1f, medio = 8.2f;
        if (oru.position.x - s * medio < sala.minimo.x + 1f || oru.position.x - s * medio > sala.maximo.x - 1f) s = -s;
        float a = oru.position.x - s * medio, b = oru.position.x + s * medio;
        yield return Pausa(MediaVida ? 0.75f : 0.95f, () =>
        {
            // Persigue a Oru un poco mientras avisa: el que tiene que caer cerca es el cuerpo que baja
            b = Mathf.MoveTowards(b, oru.position.x + s * 1.5f, 9f * Time.deltaTime);
            Polvo(a, 1.4f);
            Polvo(b, 1.4f);
            Efectos.Sacudir(0.1f);
            return false;
        });
        Haciendo = "salto";
        float m = (a + b) * 0.5f, h = Suelo + 8.6f;
        boca = 0.7f;
        yield return Seguir(MediaVida ? 30f : 26f, Golpear, new Vector3(a - s * 1.2f, Suelo - 12f, Via), new Vector3(a, Suelo - 3f, Via), new Vector3(a + s * 0.8f, Suelo + 4f, Via), new Vector3(m, h, Via), new Vector3(b - s * 0.8f, Suelo + 4f, Via), new Vector3(b, Suelo - 3f, Via), new Vector3(b + s * 1f, Suelo - 11f, Via));
        boca = 0.1f;
        yield return Tragar(Golpear);
        Haciendo = "bajo tierra";
        yield return new WaitForSeconds(MediaVida ? 0.25f : 0.45f);
    }

    void Polvo(float px, float ancho)
    {
        if (Random.value < Time.deltaTime * 44f) Efectos.Salpicar(new Vector3(px + Random.Range(-ancho, ancho), Suelo + 0.05f, -0.4f), Tierra, 6, 5.2f, 0.5f);
        if (Random.value < Time.deltaTime * 7f) Efectos.Rotura(new Vector3(px + Random.Range(-ancho, ancho), Suelo + 0.2f, 0f), 0.8f);
    }

    /// <summary>Se levanta por detrás, busca a Oru desde lo alto y se tira de cabeza. Si falla se queda clavado.</summary>
    IEnumerator Picado()
    {
        Haciendo = "aviso picado";
        float s = oru.position.x < sala.Centro ? 1f : -1f, xa = Mathf.Clamp(oru.position.x + s * 9f, sala.minimo.x + 3f, sala.maximo.x - 3f);
        arco = true;
        vertical = false;
        ancla = new Vector3(xa, Suelo - 3f, 5.6f);
        Vector3 a = ancla + Vector3.down * 3f, alto = new Vector3(Mathf.Lerp(xa, oru.position.x, 0.45f), Suelo + 11.6f, 2.4f);
        Agujero(xa, 5.6f);
        yield return Durante(0.75f, t => { pc = Vector3.Lerp(a, alto, Suave(t)); dir = Vector3.Slerp(Vector3.up, new Vector3(-s, 0.2f, -0.3f).normalized, t); });
        float px = oru.position.x;
        yield return Durante(MediaVida ? 0.8f : 1f, t =>
        {
            if (t < 0.8f) px = Mathf.Lerp(px, oru.position.x + cuerpoOru.linearVelocity.x * 0.12f, 1f - Mathf.Exp(-8f * Time.deltaTime));
            pc = Vector3.Lerp(pc, new Vector3(px + s * 1.6f, Suelo + 12.2f, 1.6f), 1f - Mathf.Exp(-5f * Time.deltaTime));
            dir = Vector3.Slerp(dir, (new Vector3(px, Suelo, 0.6f) - pc).normalized, 1f - Mathf.Exp(-7f * Time.deltaTime)).normalized;
            boca = Suave(t * 1.3f);
            tiembla = t;
            Polvo(px, 1.6f);
        });
        tiembla = 0f;
        Haciendo = "picado";
        px = Mathf.Clamp(px, sala.minimo.x + 2.2f, sala.maximo.x - 2.2f);
        Vector3 de = pc, fin = new Vector3(px, Suelo + 1.9f, Via), d = (fin - de).normalized;
        yield return Durante(0.26f, t =>
        {
            pc = Vector3.Lerp(de, fin, t * t);
            dir = Vector3.Slerp(d, Vector3.down, t * 0.4f);
            if (t > 0.4f) Tocar(pc + dir * 1.6f, 2f, 1, 12f, 6f);
        });
        boca = 0.35f;
        Agujero(px, 0.6f);
        TocarCaja(new Vector2(px, Suelo + 0.8f), new Vector2(4.6f, 1.6f), 1, 11f, 6f);
        Haciendo = "clavado";
        Vector3 c = pc;
        yield return Descuido(3.7f, t =>
        {
            pc = c + new Vector3(Mathf.Sin(t * 21f) * 0.09f, Mathf.Abs(Mathf.Sin(t * 4.4f)) * 0.22f, 0f);
            rueda = Mathf.Sin(t * 7f) * 9f;
            brillo = 0.8f + 0.3f * Mathf.Sin(t * 8f);
        });
        rueda = brillo = 0f;
        Haciendo = "se suelta";
        Apartar(px, 4.4f);
        Vector3 q = pc;
        yield return Durante(0.5f, t => { pc = Vector3.Lerp(q, new Vector3(Mathf.Lerp(px, xa, 0.5f), Suelo + 9f, 3f), Suave(t)); boca = 0.35f * (1f - t); dir = Vector3.Slerp(dir, new Vector3(s * 0.4f, -1f, 0.2f).normalized, t * 0.3f); });
        q = pc;
        yield return Durante(0.6f, t => { pc = Vector3.Lerp(q, ancla + Vector3.down * 5f, t * t); dir = Vector3.Slerp(dir, Vector3.down, t); });
        Agujero(xa, 5.6f);
        Haciendo = "bajo tierra";
        yield return new WaitForSeconds(0.45f);
    }

    /// <summary>Cruza por el aire a media altura (hay que quedarse abajo) y va soltando rocas.</summary>
    IEnumerator Pasada()
    {
        Haciendo = "aviso pasada";
        float s = oru.position.x < sala.Centro ? -1f : 1f, x0 = Mathf.Clamp(oru.position.x - s * 17f, sala.minimo.x - 2f, sala.maximo.x + 2f), x1 = Mathf.Clamp(oru.position.x + s * 20f, sala.minimo.x - 2f, sala.maximo.x + 2f), y = Suelo + 6.4f;
        yield return Pausa(0.8f, () => { Polvo(x0, 1.6f); Efectos.Sacudir(0.14f); return false; });
        Haciendo = "pasada";
        float siguiente = 0f;
        boca = 0.8f;
        yield return Seguir(MediaVida ? 23f : 20f, () =>
        {
            Golpear();
            if (Time.time < siguiente || pc.y < Suelo + 5f) return;
            siguiente = Time.time + (MediaVida ? 0.13f : 0.19f);
            Lanzar(roca, new Vector3(pc.x - s * 2f, y - 1.8f, 0.5f), new Vector2(-s * Random.Range(0.5f, 4f), 1.5f), 13f, 0.7f, 160f);
        }, new Vector3(x0 - s * 1f, Suelo - 12f, 1.6f), new Vector3(x0, Suelo - 2f, 1.4f), new Vector3(x0 + s * 3f, y - 0.6f, Via), new Vector3(x0 + s * 9f, y, Via), new Vector3((x0 + x1) * 0.5f, y + 0.8f, Via), new Vector3(x1 - s * 9f, y, Via), new Vector3(x1 - s * 3f, y - 0.8f, Via), new Vector3(x1, Suelo - 2f, 1.4f), new Vector3(x1 + s * 0.6f, Suelo - 11f, 1.6f));
        boca = 0.1f;
        yield return Tragar(Golpear);
        Haciendo = "bajo tierra";
        yield return new WaitForSeconds(0.5f);
    }

    /// <summary>Asoma de cara, abre la boca y aspira. Si Oru aguanta, El Penúltimo se le mete dentro y se la sujeta.</summary>
    IEnumerator Aspirar()
    {
        Haciendo = "aviso aspirar";
        float s = oru.position.x < sala.Centro ? 1f : -1f, xa = Mathf.Clamp(oru.position.x + s * 13f, sala.minimo.x + 3.5f, sala.maximo.x - 3.5f);
        yield return Pausa(0.7f, () => { Polvo(xa, 1.8f); Efectos.Sacudir(0.12f); return false; });
        arco = true;
        vertical = true;
        ancla = new Vector3(xa + s * 0.6f, Suelo - 3f, Via);
        Agujero(xa, 0.8f);
        Vector3 a = ancla + Vector3.down * 3f, b = new Vector3(xa - s * 1.8f, Suelo + 2.7f, Via), frente = new Vector3(-s, 0f, 0f);
        yield return Durante(0.6f, t =>
        {
            pc = Vector3.Lerp(a, b + Vector3.up * (1.6f * Mathf.Sin(t * Mathf.PI)), Suave(t));
            dir = Vector3.Slerp(Vector3.up, frente, Suave(t));
            if (t > 0.3f) Tocar(pc, 2f, 1, 10f, 6f);
        });
        yield return Durante(0.5f, t => boca = Suave(t));
        Haciendo = "aspira";
        aspirando = true;
        bool mordido = false;
        for (float t = 0f; t < 3.4f; t += Time.deltaTime)
        {
            boca = 1f + 0.05f * Mathf.Sin(t * 34f);
            tiembla = 0.6f;
            brillo = 0.35f;
            Efectos.Sacudir(0.08f);
            if (Random.value < Time.deltaTime * 46f)
            {
                Vector3 p = new Vector3(pc.x - s * Random.Range(3f, 13f), Suelo + Random.Range(0.1f, 4.4f), 0f);
                Efectos.Salpicar(p, Tierra, 2, 2f, 0.22f);
            }
            if (Tocar(pc + frente * 1.8f, 1.7f, 1, 15f, 6f)) { mordido = true; break; }
            yield return null;
        }
        aspirando = false;
        tiembla = 0f;
        if (!mordido)
        {
            Haciendo = "atragantado";
            Vector3 va = pc + frente * 1.7f + new Vector3(0f, -1.1f, -0.1f), de = amigo != null ? amigo.transform.position : va;
            if (amigo != null)
            {
                amigo.enabled = false;
                yield return Durante(0.4f, t => amigo.transform.position = Vector3.Lerp(de, va, t) + Vector3.up * (2.4f * Mathf.Sin(t * Mathf.PI)));
                if (amigo.modelo != null) amigo.modelo.localRotation = Quaternion.Euler(0f, s > 0f ? 90f : -90f, 0f);
            }
            Efectos.Sacudir(0.5f);
            Efectos.Salpicar(va + Vector3.up, new Color(0.8f, 0.5f, 1f), 26, 7f, 0.26f, true);
            Vector3 c = pc;
            yield return Descuido(4.4f, t =>
            {
                boca = 1.05f + 0.07f * Mathf.Sin(t * 26f);
                brillo = 1.2f + 0.4f * Mathf.Sin(t * 8f);
                rueda = Mathf.Sin(t * 13f) * 5f;
                pc = c + new Vector3(0f, Mathf.Sin(t * 9f) * 0.12f, 0f);
                if (amigo != null) amigo.transform.position = va + new Vector3(0f, Mathf.Sin(t * 9f) * 0.12f, 0f);
            });
            rueda = 0f;
            if (amigo != null)
            {
                Vector3 e = amigo.transform.position, f = new Vector3(Mathf.Clamp(oru.position.x - s * 1.6f, sala.minimo.x + 1f, sala.maximo.x - 1f), Suelo, 1f);
                StartCoroutine(Durante(0.5f, t => { amigo.transform.position = Vector3.Lerp(e, f, t) + Vector3.up * (2.6f * Mathf.Sin(t * Mathf.PI)); if (t >= 1f) amigo.enabled = true; }));
            }
            Apartar(pc.x, 5f);
        }
        Haciendo = "se esconde";
        brillo = 0f;
        Vector3 q = pc;
        yield return Durante(0.6f, t => { boca = Mathf.Lerp(1f, 0.05f, t); pc = Vector3.Lerp(q, ancla + Vector3.down * 5f, t * t); dir = Vector3.Slerp(frente, Vector3.up, Suave(t)); });
        Agujero(xa, 0.8f);
        Haciendo = "bajo tierra";
        yield return new WaitForSeconds(0.5f);
    }

    void FixedUpdate()
    {
        if (!aspirando || movOru == null) return;
        float d = pc.x - oru.position.x;
        if (Mathf.Abs(d) < 24f) movOru.SumarViento(Mathf.Sign(d) * (MediaVida ? 6f : 5.2f));
    }

    protected override void AlHerir(int cantidad)
    {
        Efectos.Salpicar(pc + dir * 1.2f + new Vector3(0f, 0.6f, -1.6f), new Color(1f, 0.6f, 0.3f), 18, 7f, 0.32f, true);
        tiembla = 0.8f;
    }

    protected override void AlParar()
    {
        Efectos.Salpicar(new Vector3(Mathf.Lerp(oru.position.x, pc.x, 0.6f), CentroOru.y + 0.4f, 0f), new Color(0.95f, 0.8f, 0.6f), 8, 4.5f, 0.18f);
    }

    /// <summary>Se levanta una última vez contra el cielo y se queda de piedra. La Gran Madre se lo sacude de encima.</summary>
    protected override IEnumerator Caer()
    {
        cayendo = true;
        aspirando = false;
        zona.enabled = false;
        if (amigo != null) amigo.enabled = true;
        Haciendo = "cae";
        arco = true;
        vertical = false;
        float s = pc.x < sala.Centro ? 1f : -1f;
        Vector3 p0 = pc, alto = new Vector3(Mathf.Clamp(pc.x + s * 3f, sala.minimo.x + 7f, sala.maximo.x - 7f), Suelo + 11f, 2.6f);
        ancla = new Vector3(Mathf.Clamp(alto.x + s * 5f, sala.minimo.x + 3f, sala.maximo.x - 3f), Suelo - 3f, 4.6f);
        yield return Durante(1.1f, t => { pc = Vector3.Lerp(p0, alto, Suave(t)); dir = Vector3.Slerp(dir, new Vector3(-s * 0.5f, 0.8f, -0.2f).normalized, t * 0.3f); boca = Suave(t); tiembla = 1f; brillo = 1f; });
        yield return Durante(1.4f, t => { tiembla = 1.5f; boca = 1f; brillo = 1f + t; Efectos.Sacudir(0.3f + 0.3f * t); });
        Haciendo = "de piedra";
        tiembla = 0f;
        yield return Durante(1.2f, t => { PonerEnTodos(Gris, Suave(t)); brillo = 2f * (1f - t); });
        yield return new WaitForSeconds(0.6f);
        // Se desmorona desde la cabeza
        Haciendo = "se desmorona";
        Efectos.Sacudir(0.9f);
        int n = tramos.Length;
        yield return Durante(2.6f, t =>
        {
            Efectos.Sacudir(0.3f * (1f - t));
            foreach (Renderer r in cabeza.GetComponentsInChildren<Renderer>()) Pintar(r, Disuelve, Mathf.Clamp01(t * 3f));
            for (int i = 0; i < n; i++)
            {
                float k = Mathf.Clamp01(t * 3.4f - i * 2.2f / n);
                Pintar(tramos[i].GetComponent<Renderer>(), Disuelve, k);
                if (k > 0.1f && k < 0.6f && Random.value < Time.deltaTime * 8f) Efectos.Rotura(tramos[i].position, 1.6f);
            }
            Pintar(cola.GetComponent<Renderer>(), Disuelve, Mathf.Clamp01(t * 3f - 2f));
        });
        foreach (Renderer r in dibujos) r.enabled = false;

        // Se hace de día
        Haciendo = "amanece";
        Light sol = RenderSettings.sun;
        float s0 = sol != null ? sol.intensity : 0f;
        Color c0 = sol != null ? sol.color : Color.white;
        EfectoPantalla e = EfectoPantalla.Asegurar();
        yield return Durante(3.6f, t =>
        {
            if (sol != null) { sol.intensity = Mathf.Lerp(s0, s0 * 1.7f, Suave(t)); sol.color = Color.Lerp(c0, new Color(1f, 0.86f, 0.62f), Suave(t)); }
            e.velo = new Color(1.7f, 1.4f, 1f, Suave((t - 0.7f) / 0.3f));
        });
        yield return new WaitForSeconds(0.4f);
        Capitulo(8);
        yield return new WaitForSeconds(20f);
    }

    // ---------------------------------------------------------------- Colocar

    void LateUpdate()
    {
        float t = Time.time;
        if (Vulnerable) tiembla = Mathf.MoveTowards(tiembla, 0f, Time.deltaTime * 4f);
        cabeza.position = pc + new Vector3(Mathf.Sin(t * 49f), Mathf.Cos(t * 43f), 0f) * 0.09f * tiembla;
        if (dir.sqrMagnitude > 0.01f) Cadena.Orientar(cabeza, dir, Mathf.Abs(dir.y) > 0.92f ? new Vector3(-dir.y * 0.4f, 0.2f, 0.05f) : Vector3.up + Vector3.forward * 0.001f, 20f);
        for (int i = 0; i < petalos.Length; i++) petalos[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-34f, 50f, boca) + Mathf.Sin(t * 3f + i * 1.6f) * 4f);
        nodo.localScale = Vector3.one * (0.75f + 0.5f * Mathf.Clamp01(brillo) + 0.05f * Mathf.Sin(t * 9f));

        if (arco) ColocarArco();
        else cuerpo.Colocar(tramos, 2.2f, Paso, Vector3.up);
        Transform u = tramos[tramos.Length - 1];
        cola.position = u.position;
        cola.rotation = u.rotation;
        if (rueda != 0f) cabeza.Rotate(rueda, 0f, 0f, Space.Self);

        Pintar(rNodo, Brillo, 0.3f + 1.7f * brillo);
        luz.intensity = 26f * brillo + 10f * Mathf.Clamp01(boca);
        zona.enabled = sala != null && !cayendo;
        Vector3 z = pc + (vertical ? dir * 1.2f : -dir * 0.6f);
        zona.transform.position = new Vector3(z.x, Mathf.Max(Suelo2 + 1.7f, z.y), 0.5f);
    }

    private float Suelo2 => sala != null ? Suelo : -99f;

    void ColocarArco()
    {
        Vector3 a = pc - dir * 1.2f, d = ancla;
        float l = Mathf.Max(3f, (a - d).magnitude);
        Vector3 b = a - dir * l * 0.45f + Vector3.up * (vertical ? 0f : 1.4f), c = d + Vector3.up * l * 0.6f;
        curva.Clear();
        const int n = 40;
        for (int i = 0; i <= n; i++)
        {
            float u = i / (float)n, v = 1f - u;
            curva.Add(v * v * v * a + 3f * v * v * u * b + 3f * v * u * u * c + u * u * u * d);
        }
        curva.Add(d + Vector3.down * 70f);
        int k = 0;
        float hecho = 0f;
        for (int i = 0; i < tramos.Length; i++)
        {
            float quiere = 0.9f + Paso * i;
            while (k < curva.Count - 2)
            {
                float s = (curva[k + 1] - curva[k]).magnitude;
                if (hecho + s >= quiere) break;
                hecho += s;
                k++;
            }
            Vector3 e = curva[k] - curva[k + 1];
            float m = Mathf.Max(0.0001f, e.magnitude), ola = Mathf.Sin(Time.time * 2.6f - i * 0.6f) * (cayendo && Haciendo != "cae" ? 0f : 0.14f);
            tramos[i].position = curva[k] - e / m * (quiere - hecho) + new Vector3(ola, 0f, 0f);
            Cadena.Orientar(tramos[i], e, Mathf.Abs(e.y) > 0.92f * m ? new Vector3(0.3f, 0.2f, 0.05f) : Vector3.up + Vector3.forward * 0.02f, 16f);
        }
    }
}
