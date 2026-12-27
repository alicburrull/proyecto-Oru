using System.Collections;
using UnityEngine;

/// <summary>
/// El Olvido, jefe del capítulo 5. No tiene forma propia: ataca con trozos grises de jefes que Oru ya venció.
/// Cuando una de esas formas se queda quieta, la luz de la cáscara le devuelve el color; eso es lo único que le duele,
/// y se dobla con el corazón al aire. Al caer deja libre a El Penúltimo, a punto de borrarse: hay que recordarlo también a él.
/// </summary>
public class ElOlvido : JefePiezas
{
    [System.Serializable]
    public class Forma
    {
        public Transform raiz;
        [Tooltip("Lo que se arrastra detrás (el cuello de la serpiente)")]
        public Transform[] cola;
        public Transform[] abre;
        public Light luz;
        [System.NonSerialized] public Renderer[] dibujos;
        [System.NonSerialized] public float disuelto = 1f, gris = 1f, recordado;
        [System.NonSerialized] public bool ocupada;
        [System.NonSerialized] public Cadena rastro;
    }

    [Header("El Olvido")]
    public Transform manto;
    public Transform cabeza, mascara, corazon, manoIzq, manoDer;
    public Renderer rCorazon;
    public Light luz;
    [Tooltip("0 pinza, 1 serpiente, 2 puño, 3 boca del gusano")]
    public Forma[] formas;
    [Tooltip("El Penúltimo, apagado, para el final")]
    public GameObject penultimo;

    private float x, y, inclina, abreMascara, brillo, aprieta, dispersa;
    private bool dolido, cayendo;
    private MaterialPropertyBlock mpb;

    public Vector2 Sitio => new Vector2(x, y);
    /// <summary>Una forma quieta a la que se le puede devolver el color. Para las pruebas.</summary>
    public Transform Quieta { get; private set; }
    private const float Reposo = 3.4f;

    protected override void Awake()
    {
        base.Awake();
        mpb = new MaterialPropertyBlock();
        x = transform.position.x;
        y = transform.position.y;
        foreach (Forma f in formas)
        {
            f.dibujos = f.raiz.GetComponentsInChildren<Renderer>(true);
            f.raiz.gameObject.SetActive(false);
            if (f.cola.Length > 0) f.rastro = new Cadena(f.cola.Length * 1.9f + 4f);
        }
        if (penultimo != null) penultimo.SetActive(false);
    }

    // ---------------------------------------------------------------- Pelea

    protected override IEnumerator Pelear()
    {
        Haciendo = "despierta";
        float y0 = y;
        yield return Durante(1.6f, t => { y = Mathf.Lerp(y0, Suelo + Reposo, Suave(t)); aprieta = Mathf.Sin(t * Mathf.PI); });
        Efectos.Sacudir(0.3f);

        int turno = 0;
        while (true)
        {
            int cual = turno % (MediaVida ? 4 : 3);
            dolido = false;
            Coroutine otra = null;
            if (MediaVida && turno % 2 == 1) otra = StartCoroutine(Atacar((cual + 2) % 4, 1.1f, false));
            yield return Atacar(cual, 0f, true);
            if (dolido)
            {
                if (otra != null) StopCoroutine(otra);
                foreach (Forma f in formas) if (f.ocupada) StartCoroutine(Borrarse(f, 0.4f));
                yield return Dolido();
            }
            else if (otra != null) yield return otra;
            if (dolido) yield return Dolido();
            yield return Vagar(MediaVida ? 0.7f : 1.2f);
            turno++;
            if (MediaVida && turno % 3 == 0) yield return Apagon();
            if (turno == 4 || turno == 9) OrbeCuracion.CrearEn(new Vector3(sala.Centro, Suelo + 0.6f, 0.5f));
        }
    }

    IEnumerator Vagar(float segundos)
    {
        Haciendo = "vaga";
        float meta = Mathf.Clamp(oru.position.x + (oru.position.x < sala.Centro ? 9f : -9f), sala.minimo.x + 8f, sala.maximo.x - 8f);
        yield return Pausa(segundos, () => { x = Hacia(x, meta, 1.6f); y = Hacia(y, Suelo + Reposo + 0.4f * Mathf.Sin(Time.time), 3f); return false; });
    }

    /// <summary>Saca una forma gris, ataca con ella y la deja quieta un momento.</summary>
    IEnumerator Atacar(int cual, float retraso, bool principal)
    {
        if (retraso > 0f) yield return new WaitForSeconds(retraso);
        Forma f = formas[cual];
        if (f.ocupada) yield break;
        f.ocupada = true;
        f.gris = 1f;
        f.recordado = 0f;
        f.disuelto = 1f;
        f.raiz.gameObject.SetActive(true);
        if (principal) aprieta = 1f;
        switch (cual)
        {
            case 0: yield return Pinza(f, principal); break;
            case 1: yield return Serpiente(f, principal); break;
            case 2: yield return Puno(f, principal); break;
            default: yield return Boca(f, principal); break;
        }
        aprieta = 0f;

        // Se queda quieta: aquí se le puede devolver el color
        if (principal) Haciendo = "forma quieta";
        Quieta = f.raiz;
        float espera = MediaVida ? 2.7f : 3.3f;
        for (float t = 0f; t < espera && f.recordado < 1f; t += Time.deltaTime)
        {
            Memoria m = Memoria.Actual;
            Vector3 p = f.raiz.position;
            bool llega = m != null && m.Radio > 2.5f && Vector2.Distance(m.Centro, p) < m.Radio * 0.85f;
            f.recordado = Mathf.Clamp01(f.recordado + Time.deltaTime * (llega ? 1.7f : -0.6f));
            f.gris = 1f - f.recordado;
            if (f.luz != null) f.luz.intensity = 22f * f.recordado;
            yield return null;
        }
        if (Quieta == f.raiz) Quieta = null;
        if (f.recordado >= 1f)
        {
            dolido = true;
            Efectos.Sacudir(0.5f);
            Efectos.Salpicar(f.raiz.position + Vector3.back * 0.6f, new Color(1f, 0.8f, 0.45f), 44, 10f, 0.32f, true);
            StartCoroutine(Borrarse(f, 0.6f));
        }
        else yield return Borrarse(f, 0.5f);
    }

    IEnumerator Borrarse(Forma f, float segundos)
    {
        float d0 = f.disuelto;
        yield return Durante(segundos, t => { f.disuelto = Mathf.Lerp(d0, 1f, t); if (f.luz != null) f.luz.intensity *= 1f - t; });
        f.raiz.gameObject.SetActive(false);
        f.ocupada = false;
    }

    void Aparecer(Forma f, float t) { f.disuelto = 1f - Suave(t); }

    /// <summary>La pinza del Ermitaño: busca a Oru desde arriba y cae.</summary>
    IEnumerator Pinza(Forma f, bool principal)
    {
        for (int k = 0; k < (MediaVida ? 2 : 1); k++)
        {
            if (principal) Haciendo = "aviso pinza";
            float px = k == 0 ? oru.position.x : f.raiz.position.x;
            float y0 = k == 0 ? Suelo + 8f : f.raiz.position.y;
            yield return Durante(k == 0 ? 0.95f : 0.6f, t =>
            {
                if (k == 0) Aparecer(f, t * 1.6f);
                if (t < 0.82f) px = Mathf.Lerp(px, oru.position.x, 1f - Mathf.Exp(-8f * Time.deltaTime));
                f.raiz.position = new Vector3(px, Mathf.Lerp(y0, Suelo + 8.4f, Suave(t * 2f)) + 0.6f * Suave(t), 0.7f);
                f.raiz.rotation = Quaternion.Euler(0f, 0f, -90f + Mathf.Sin(Time.time * 7f) * 5f);
                if (Random.value < Time.deltaTime * 24f) Efectos.Salpicar(new Vector3(px + Random.Range(-1f, 1f), Suelo + 0.05f, 0f), Color.gray, 1, 1.6f, 0.2f);
            });
            if (principal) Haciendo = "pinza";
            Vector3 a = f.raiz.position, b = new Vector3(px, Suelo + 3.6f, 0.7f);
            yield return Durante(0.17f, t => { f.raiz.position = Vector3.Lerp(a, b, t * t); if (t > 0.3f) TocarCaja(new Vector2(px, f.raiz.position.y - 2f), new Vector2(2f, 3.6f), 1, 9f, 6f); });
            Efectos.GolpeSuelo(new Vector3(px, Suelo, 0.3f), 3f);
            Efectos.Sacudir(0.5f);
            SonidosCapitulo.Tocar("picado_suelo", 0.9f, 0.7f);
            if (k == 0 && MediaVida) yield return new WaitForSeconds(0.25f);
        }
    }

    /// <summary>La cabeza de la serpiente cruza la sala a ras de suelo.</summary>
    IEnumerator Serpiente(Forma f, bool principal)
    {
        if (principal) Haciendo = "aviso serpiente";
        float s = oru.position.x < sala.Centro ? -1f : 1f, x0 = Mathf.Clamp(oru.position.x - s * 12.5f, sala.minimo.x + 2.5f, sala.maximo.x - 2.5f), py = Suelo + 1.25f;
        f.rastro.Reiniciar(new Vector3(x0, py, 0.7f), new Vector3(-s, 0f, 0.35f));
        f.raiz.rotation = Quaternion.Euler(0f, s > 0f ? 0f : 180f, 0f);
        yield return Durante(1.05f, t =>
        {
            Aparecer(f, t * 1.4f);
            f.raiz.position = new Vector3(x0 - s * 1.2f * Suave(t), py + 0.12f * Mathf.Sin(Time.time * 20f) * t, 0.7f);
            foreach (Transform q in f.abre) q.localRotation = Quaternion.Euler(0f, 0f, -32f * Suave(t));
            Arrastrar(f, f.raiz.position);
        });
        if (principal) Haciendo = "serpiente";
        float v = 6f, x1 = Mathf.Clamp(oru.position.x + s * 13f, sala.minimo.x + 4f, sala.maximo.x - 4f), px = f.raiz.position.x;
        while ((x1 - px) * s > 0f)
        {
            v = Mathf.MoveTowards(v, MediaVida ? 24f : 20f, 50f * Time.deltaTime);
            px += s * v * Time.deltaTime;
            f.raiz.position = new Vector3(px, py, 0.7f);
            Arrastrar(f, f.raiz.position);
            // Se salta por encima de la cabeza; el cuello es bajo y corto
            TocarCaja(new Vector2(px + s * 0.8f, py - 0.1f), new Vector2(3f, 1.9f), 1, 11f, 6f);
            foreach (Transform q in f.cola) if (Mathf.Abs(q.position.x - oru.position.x) < 1.6f) TocarCaja(q.position, new Vector2(1.6f, 1.3f), 1, 9f, 6f);
            Efectos.PolvoCarrera(new Vector3(px, Suelo, 0.2f), s);
            yield return null;
        }
        Efectos.Sacudir(0.5f);
        Efectos.Rotura(new Vector3(px + s * 2.4f, Suelo + 1.5f, 0.3f), 1.6f);
        foreach (Transform q in f.abre) q.localRotation = Quaternion.Euler(0f, 0f, -10f);
    }

    void Arrastrar(Forma f, Vector3 p)
    {
        f.rastro.Avanzar(p);
        f.rastro.Colocar(f.cola, 1.7f, 1.5f, Vector3.up);
    }

    /// <summary>El puño del Golem va dando botes detrás de Oru.</summary>
    IEnumerator Puno(Forma f, bool principal)
    {
        if (principal) Haciendo = "aviso puño";
        float s0 = oru.position.x < sala.Centro ? 1f : -1f, px = Mathf.Clamp(oru.position.x + s0 * 9f, sala.minimo.x + 2f, sala.maximo.x - 2f);
        yield return Durante(0.75f, t => { Aparecer(f, t * 1.5f); f.raiz.position = new Vector3(px, Suelo + 1.35f + 1.2f * Suave(t), 0.7f); f.raiz.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 30f) * 4f * t); });
        if (principal) Haciendo = "puño";
        int botes = MediaVida ? 4 : 3;
        for (int k = 0; k < botes; k++)
        {
            float a = px, b = Mathf.Clamp(oru.position.x, Mathf.Max(sala.minimo.x + 2f, px - 8f), Mathf.Min(sala.maximo.x - 2f, px + 8f)), y0 = k == 0 ? 1.2f : 0f;
            yield return Durante(0.62f, t =>
            {
                px = Mathf.Lerp(a, b, t);
                float h = 4f * 4.4f * t * (1f - t) + y0 * (1f - t);
                f.raiz.position = new Vector3(px, Suelo + 1.35f + h, 0.7f);
                f.raiz.rotation = Quaternion.Euler(0f, 0f, (b - a) * -9f * t);
                if (t > 0.5f) TocarCaja(f.raiz.position, new Vector2(2.5f, 2.4f), 1, 10f, 6f);
            });
            Efectos.GolpeSuelo(new Vector3(px, Suelo, 0.3f), 3f);
            Efectos.Sacudir(0.45f);
            SonidosCapitulo.Tocar("picado_suelo", 0.9f, 0.6f);
            yield return new WaitForSeconds(0.22f);
        }
    }

    /// <summary>La boca del gusano sale del suelo debajo de Oru.</summary>
    IEnumerator Boca(Forma f, bool principal)
    {
        if (principal) Haciendo = "aviso boca";
        float px = oru.position.x;
        f.disuelto = 0f;
        f.raiz.rotation = Quaternion.Euler(0f, 0f, 90f);
        f.raiz.position = new Vector3(px, Suelo - 4.5f, 0.9f);
        for (float t = 0f; t < 1.05f; t += Time.deltaTime)
        {
            if (t < 0.65f) px = Mathf.MoveTowards(px, oru.position.x, 6f * Time.deltaTime);
            Efectos.Salpicar(new Vector3(px + Random.Range(-1.8f, 1.8f), Suelo + 0.05f, 0f), Color.gray, 1, 2f + 3f * t, 0.24f);
            Efectos.Sacudir(0.1f * t);
            yield return null;
        }
        if (principal) Haciendo = "boca";
        px = Mathf.Clamp(px, sala.minimo.x + 2f, sala.maximo.x - 2f);
        yield return Durante(0.3f, t =>
        {
            f.raiz.position = new Vector3(px, Suelo - 4.5f + 5.6f * Suave(t), 0.9f);
            foreach (Transform q in f.abre) q.localRotation = Quaternion.Euler(0f, 0f, 52f * Mathf.Sin(t * Mathf.PI * 0.6f));
            TocarCaja(new Vector2(px, Suelo + 1.4f), new Vector2(3.6f, 3f), 1, 7f, 11f);
        });
        Efectos.Rotura(new Vector3(px, Suelo + 0.4f, 0.2f), 2.6f);
        Efectos.Sacudir(0.6f);
        yield return Durante(0.25f, t => { foreach (Transform q in f.abre) q.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(50f, 12f, t)); });
    }

    /// <summary>Apaga la cáscara un momento. Se oye venir.</summary>
    IEnumerator Apagon()
    {
        Haciendo = "aviso apagón";
        yield return Durante(0.9f, t => { aprieta = t; brillo = t; });
        Haciendo = "apagón";
        if (LuzCascara.Actual != null) LuzCascara.Actual.Ahogar(2.2f);
        Efectos.Sacudir(0.4f);
        EfectoPantalla e = EfectoPantalla.Asegurar();
        yield return Durante(0.6f, t => { e.velo = new Color(0f, 0f, 0f, 0.75f * (1f - t)); aprieta = 1f - t; brillo = 1f - t; });
        e.velo = Color.clear;
    }

    /// <summary>Le ha dolido: se dobla hasta el suelo y se le abre el pecho.</summary>
    IEnumerator Dolido()
    {
        dolido = false;
        Haciendo = "se dobla";
        aprieta = 0f;
        float y0 = y, x0 = x, meta = Mathf.Clamp(Mathf.MoveTowards(x, oru.position.x, 7f), sala.minimo.x + 5f, sala.maximo.x - 5f);
        yield return Durante(0.75f, t => { y = Mathf.Lerp(y0, Suelo + 0.1f, Suave(t)); x = Mathf.Lerp(x0, meta, Suave(t)); inclina = Suave(t); abreMascara = Suave(t); });
        Haciendo = "dolido";
        Efectos.Sacudir(0.35f);
        ColorCerca(6.5f);
        yield return Descuido(4.9f, t => { brillo = 0.8f + 0.3f * Mathf.Sin(t * 7f); y = Suelo + 0.1f + 0.08f * Mathf.Sin(t * 5f); });
        ColorCerca();
        Haciendo = "se levanta";
        Apartar(x, 4f);
        yield return Durante(0.8f, t => { inclina = abreMascara = 1f - Suave(t); y = Mathf.Lerp(Suelo + 0.1f, Suelo + Reposo, Suave(t)); brillo = 1.6f * (1f - t); });
        brillo = 0f;
    }

    protected override void AlHerir(int cantidad)
    {
        Color[] c = { new Color(1f, 0.4f, 0.55f), new Color(1f, 0.8f, 0.35f), new Color(0.4f, 0.85f, 1f), new Color(0.7f, 0.5f, 1f) };
        Efectos.Salpicar(corazon.position + Vector3.back, c[Random.Range(0, 4)], 18, 7f, 0.3f, true);
    }

    protected override void AlParar()
    {
        Efectos.Salpicar(new Vector3(x, CentroOru.y + 0.4f, 0f), new Color(0.5f, 0.5f, 0.55f), 7, 3.5f, 0.2f);
    }

    /// <summary>Se deshace y suelta a El Penúltimo, gris. Al recordarlo vuelve el color a todo.</summary>
    protected override IEnumerator Caer()
    {
        cayendo = true;
        zona.enabled = false;
        Haciendo = "cae";
        foreach (Forma f in formas) f.raiz.gameObject.SetActive(false);
        EfectoPantalla e = EfectoPantalla.Asegurar();
        e.velo = Color.clear;
        Vector3 centro = new Vector3(x, Suelo, 0.9f);
        yield return Durante(0.5f, t => { inclina = Mathf.Lerp(inclina, 1f, t); abreMascara = Mathf.Lerp(abreMascara, 1f, t); brillo = 2f; });
        if (penultimo != null)
        {
            penultimo.SetActive(true);
            penultimo.transform.position = centro;
            Aliado a = penultimo.GetComponent<Aliado>();
            if (a != null) a.enabled = false;
        }
        yield return Durante(2.2f, t =>
        {
            dispersa = t;
            brillo = 2f * (1f - t);
            if (Random.value < Time.deltaTime * 50f) Efectos.Salpicar(new Vector3(x + Random.Range(-2.6f, 2.6f), Suelo + Random.Range(0.4f, 7f), 0f), new Color(0.75f, 0.76f, 0.8f), 3, 2.6f, 0.26f);
        });
        foreach (Renderer r in dibujos) r.enabled = false;
        luz.intensity = 0f;
        if (oru != null) movOru.AplicarEmpuje(new Vector3(HaciaOru(x) * 7f, 3f, 0f), 0.25f, false);

        // Hay que acercarse con la cáscara encendida
        Haciendo = "recuerda al penultimo";
        float dado = 0f;
        for (float t = 0f; dado < 1f && t < 40f; t += Time.deltaTime)
        {
            Memoria m = Memoria.Actual;
            bool llega = m != null && m.Radio > 2.5f && Mathf.Abs(m.Centro.x - x) < m.Radio * 0.7f;
            dado = Mathf.Clamp01(dado + Time.deltaTime * (llega ? 1.1f : -0.4f));
            if (Random.value < Time.deltaTime * (3f + 26f * dado)) Efectos.Salpicar(centro + new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(0.2f, 1.9f), -0.6f), new Color(1f, 0.8f, 0.45f), 2, 1.8f, 0.18f, true);
            yield return null;
        }

        Haciendo = "vuelve el color";
        Logros.Desbloquear("penultimo");
        Efectos.Sacudir(0.4f);
        Efectos.Salpicar(centro + new Vector3(0f, 1.2f, -0.6f), new Color(1f, 0.82f, 0.45f), 60, 11f, 0.34f, true);
        if (Memoria.Actual != null) Memoria.Actual.enabled = false;
        Light sol = RenderSettings.sun;
        float s0 = sol != null ? sol.intensity : 1f;
        yield return Durante(3.2f, t =>
        {
            e.radioColor = Mathf.Lerp(3f, 46f, t * t);
            e.gris = 1f - Suave((t - 0.55f) / 0.45f);
            Shader.SetGlobalVector("_OruRecuerdo", new Vector4(oru.position.x, oru.position.y + 1.1f, 0.5f, e.radioColor));
            if (sol != null) sol.intensity = Mathf.Lerp(s0, 1.35f, Suave(t));
        });
        if (penultimo != null)
        {
            Aliado a = penultimo.GetComponent<Aliado>();
            if (a != null && a.modelo != null)
            {
                Quaternion q0 = a.modelo.localRotation, q1 = Quaternion.Euler(0f, oru.position.x > x ? 90f : -90f, 0f);
                yield return Durante(0.4f, t => a.modelo.localRotation = Quaternion.Slerp(q0, q1, Suave(t)));
            }
        }
        yield return new WaitForSeconds(2.2f);
        Capitulo(6);
        yield return new WaitForSeconds(20f);
    }

    // ---------------------------------------------------------------- Colocar

    void LateUpdate()
    {
        float t = Time.time;
        transform.position = new Vector3(x, y, profundidad);
        float s = oru != null ? Mathf.Clamp((oru.position.x - x) * 0.12f, -1f, 1f) : 0f;
        manto.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 0.7f) * 9f + 90f, 0f);
        manto.localScale = new Vector3(1f + 0.03f * Mathf.Sin(t * 1.9f), Mathf.Lerp(1f, 0.74f, inclina) + 0.02f * Mathf.Sin(t * 2.3f), 1f + 0.03f * Mathf.Cos(t * 1.7f));
        float alto = Mathf.Lerp(6.1f, 4.0f, inclina);
        cabeza.localPosition = new Vector3(s * (0.4f + 0.9f * inclina), alto + 0.1f * Mathf.Sin(t * 1.6f), -0.35f - 0.8f * inclina);
        cabeza.localRotation = Quaternion.Euler(24f * inclina, 90f - s * 42f, 0f);
        mascara.localPosition = new Vector3(0.86f + 0.25f * abreMascara, -0.05f - 0.75f * abreMascara, 0.35f * abreMascara);
        mascara.localRotation = Quaternion.Euler(28f * abreMascara, 0f, -46f * abreMascara);
        corazon.localPosition = new Vector3(s * 0.5f, Mathf.Lerp(3.6f, 2.3f, inclina), Mathf.Lerp(-0.6f, -2.0f, inclina));
        corazon.localScale = Vector3.one * (Mathf.Lerp(0.2f, 1.05f, inclina) * (1f + 0.08f * Mathf.Sin(t * 7f)));
        corazon.Rotate(0f, 60f * Time.deltaTime, 20f * Time.deltaTime, Space.Self);
        for (int i = 0; i < 2; i++)
        {
            Transform m = i == 0 ? manoIzq : manoDer;
            float l = i == 0 ? -1f : 1f, f = i * 1.7f;
            Vector3 casa = new Vector3(l * 2.9f + 0.2f * Mathf.Sin(t * 1.3f + f), 3.4f + 0.35f * Mathf.Sin(t * 1.7f + f), -1.3f);
            casa = Vector3.Lerp(casa, new Vector3(l * 2.4f, 5.6f, -1.2f), aprieta);
            casa = Vector3.Lerp(casa, new Vector3(l * 2.1f, 0.5f, -1.9f), inclina);
            m.localPosition = Vector3.Lerp(m.localPosition, casa, 1f - Mathf.Exp(-7f * Time.deltaTime));
            m.localRotation = Quaternion.Slerp(m.localRotation, Quaternion.Euler(0f, i == 0 ? 180f : 0f, 14f * Mathf.Sin(t * 2f + f) + 40f * aprieta - 20f * inclina), 1f - Mathf.Exp(-7f * Time.deltaTime));
        }
        PonerEnTodos(Disuelve, dispersa);
        Pintar(rCorazon, Brillo, 0.4f + 1.4f * brillo);
        luz.intensity = 20f * brillo;
        luz.transform.position = corazon.position + Vector3.back * 1.4f;
        foreach (Forma f in formas)
        {
            if (!f.raiz.gameObject.activeSelf) continue;
            foreach (Renderer r in f.dibujos)
            {
                r.GetPropertyBlock(mpb);
                mpb.SetFloat(Disuelve, f.disuelto);
                mpb.SetFloat(Gris, f.gris);
                r.SetPropertyBlock(mpb);
            }
        }
        zona.enabled = sala != null && !cayendo && inclina > 0.5f;
        zona.center = new Vector3(s * 0.5f, 2.3f, 0.5f - profundidad);
    }
}
