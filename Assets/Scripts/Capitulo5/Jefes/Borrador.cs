using System.Collections;
using UnityEngine;

/// <summary>
/// El Borrador, jefe de la página en blanco. Una goma enorme con dos lápices por brazos: lo que aplasta, deja de estar dibujado,
/// y lo que no está dibujado no aguanta a nadie. Tras tres saltos se gasta y se queda mareado.
/// El suelo se vuelve a dibujar solo al cabo de un rato.
/// </summary>
public class Borrador : JefePiezas
{
    [Header("El Borrador")]
    public Transform cuerpo;
    public Transform cara, ojos, boca, lapizIzq, lapizDer;
    [Tooltip("Trozos de suelo que se pueden borrar, de izquierda a derecha")]
    public Transform[] losas;
    public GameObject lapiz;
    public float segundosBorrada = 5.5f;

    private float x, alto, aplasta, inclina, mareo, frota, enfado;
    private float[] vuelve;
    private Collider[] pisa;
    private bool cayendo;
    private static readonly Color Miga = new Color(1f, 0.62f, 0.74f), Tinta = new Color(0.1f, 0.09f, 0.16f);

    public float Sitio => x;
    private float Izq => sala.minimo.x + 2.4f;
    private float Der => sala.maximo.x - 2.4f;

    protected override void Awake()
    {
        base.Awake();
        x = transform.position.x;
        lapiz.SetActive(false);
        vuelve = new float[losas.Length];
        pisa = new Collider[losas.Length];
        for (int i = 0; i < losas.Length; i++) pisa[i] = losas[i].GetComponent<Collider>();
    }

    protected override void Start()
    {
        base.Start();
        // El suelo de la sala ya viene dibujado
        foreach (Transform l in losas) Dibujar(l.position, 1f);
        for (float px = l0 - 3f; px < l1 + 3f; px += 1.6f) Dibujar(new Vector3(px, losas[0].position.y, 0f), 1f);
    }

    private float l0 => losas[0].position.x - 1.5f;
    private float l1 => losas[losas.Length - 1].position.x + 1.5f;

    void Dibujar(Vector3 p, float fuerza)
    {
        if (Pintura.Actual == null) return;
        for (int k = -1; k <= 1; k++) Pintura.Actual.Manchar(new Vector3(p.x + k * 1.05f, p.y - 0.35f, 0f), 1.15f, fuerza);
    }

    void Borrar(int i)
    {
        vuelve[i] = Time.time + segundosBorrada;
        pisa[i].enabled = false;
        Vector3 p = losas[i].position;
        Dibujar(p, -1f);
        Dibujar(p + Vector3.down * 0.8f, -1f);
        Efectos.Salpicar(new Vector3(p.x, p.y, 0f), Miga, 14, 4f, 0.24f);
    }

    /// <summary>Borra las losas que toca el cuerpo.</summary>
    void BorrarDebajo(float medio)
    {
        for (int i = 0; i < losas.Length; i++)
            if (pisa[i].enabled && Mathf.Abs(losas[i].position.x - x) < medio + 0.6f) Borrar(i);
    }

    protected override void Update()
    {
        base.Update();
        for (int i = 0; i < losas.Length; i++)
        {
            if (pisa[i].enabled || Time.time < vuelve[i]) continue;
            // No reaparece encima de Oru
            if (oru != null && Mathf.Abs(oru.position.x - losas[i].position.x) < 2f && oru.position.y < losas[i].position.y + 0.1f && oru.position.y > losas[i].position.y - 3f) continue;
            pisa[i].enabled = true;
            Dibujar(losas[i].position, 1f);
            Efectos.Salpicar(new Vector3(losas[i].position.x, losas[i].position.y, 0f), Tinta, 10, 3f, 0.2f);
        }
    }

    // ---------------------------------------------------------------- Pelea

    protected override IEnumerator Pelear()
    {
        Haciendo = "despierta";
        yield return Durante(0.5f, t => aplasta = 0.3f * Mathf.Sin(t * Mathf.PI * 2f));
        enfado = 1f;
        Efectos.Sacudir(0.4f);
        yield return new WaitForSeconds(0.4f);

        int turno = 0;
        while (true)
        {
            for (int i = 0; i < 3; i++) yield return Salto(i == 2);
            yield return Mareado();
            if (turno % 2 == 0) yield return Lapices(MediaVida ? 8 : 5);
            yield return Frotar();
            turno++;
            if (turno == 2) OrbeCuracion.CrearEn(new Vector3(sala.minimo.x + 1.4f, Suelo + 0.7f, 0.5f));
        }
    }

    void Rozar() { if (Time.time > tregua) TocarCaja(new Vector2(x, Suelo + alto + 1.3f), new Vector2(3.2f, 2.1f), 1, 9f, 5f); }

    /// <summary>Salta encima de Oru. Al despegar se lleva el dibujo que tenía debajo.</summary>
    IEnumerator Salto(bool ultimo)
    {
        Haciendo = "aviso salto";
        mira = HaciaOru(x);
        yield return Durante(MediaVida ? 0.5f : 0.6f, t => { aplasta = 0.34f * Suave(t); Rozar(); });
        Haciendo = "salto";
        BorrarDebajo(1.5f);
        float x0 = x, x1 = Mathf.Clamp(oru.position.x + cuerpoOru.linearVelocity.x * 0.08f, Mathf.Max(Izq, x - 12f), Mathf.Min(Der, x + 12f));
        // El último lo da hacia un sitio donde haya suelo, para poder marearse encima
        if (ultimo) x1 = Mathf.Clamp(x1, sala.Centro - 8f, sala.Centro + 8f);
        yield return Durante(0.8f, t =>
        {
            x = Mathf.Lerp(x0, x1, t);
            alto = 4f * 5.2f * t * (1f - t);
            aplasta = Mathf.Lerp(-0.2f, 0.05f, t);
            inclina = Mathf.Sin(t * Mathf.PI) * -mira * 14f;
            if (t > 0.55f) TocarCaja(new Vector2(x, Suelo + alto + 1.3f), new Vector2(3.8f, 2.4f), 1, 9f, 5f);
        });
        alto = inclina = 0f;
        Efectos.Sacudir(0.55f);
        Efectos.Salpicar(new Vector3(x, Suelo + 0.2f, 0f), Miga, 26, 7f, 0.28f);
        SonidosCapitulo.Tocar("picado_suelo", 1f, 0.8f);
        for (int i = 0; i < losas.Length; i++) if (!pisa[i].enabled && Mathf.Abs(losas[i].position.x - x) < 2.4f) vuelve[i] = Mathf.Max(vuelve[i], Time.time + 1f);
        yield return Durante(0.3f, t => { aplasta = 0.4f * (1f - t) * Mathf.Cos(t * 8f); Rozar(); });
        aplasta = 0f;
    }

    IEnumerator Mareado()
    {
        Haciendo = "mareado";
        // Debajo tiene que haber suelo para que Oru llegue
        for (int i = 0; i < losas.Length; i++) if (Mathf.Abs(losas[i].position.x - x) < 6.5f) vuelve[i] = 0f;
        yield return Descuido(4.4f, t =>
        {
            mareo = Mathf.Min(1f, t * 4f);
            inclina = 9f * Mathf.Sin(t * 3.2f);
            aplasta = 0.14f + 0.05f * Mathf.Sin(t * 6.4f);
        });
        Haciendo = "espabila";
        yield return Durante(0.35f, t => { mareo = 1f - t; aplasta = 0.3f * Mathf.Sin(t * Mathf.PI); });
        mareo = inclina = aplasta = 0f;
        Apartar(x, 4f);
    }

    /// <summary>Clava los lápices en el cielo de la página: primero la marca de tinta, luego el lápiz.</summary>
    IEnumerator Lapices(int cuantos)
    {
        Haciendo = "aviso lápices";
        yield return Durante(0.5f, t => { aplasta = -0.12f * Suave(t); Rozar(); });
        Haciendo = "lápices";
        for (int i = 0; i < cuantos; i++)
        {
            float px = Mathf.Clamp(oru.position.x + cuerpoOru.linearVelocity.x * 0.35f + (i % 2 == 0 ? 0f : Random.Range(-4.5f, 4.5f)), sala.minimo.x + 1f, sala.maximo.x - 1f);
            StartCoroutine(Lapiz(px));
            yield return Pausa(MediaVida ? 0.26f : 0.4f, () => { Rozar(); return false; });
        }
        yield return Durante(0.4f, t => aplasta = -0.12f * (1f - t));
        yield return new WaitForSeconds(0.8f);
    }

    IEnumerator Lapiz(float px)
    {
        for (float t = 0f; t < 0.72f; t += Time.deltaTime)
        {
            if (Random.value < Time.deltaTime * 26f) Efectos.Salpicar(new Vector3(px + Random.Range(-0.4f, 0.4f), Suelo + 0.1f, 0f), Tinta, 2, 1.8f, 0.2f);
            yield return null;
        }
        Lanzar(lapiz, new Vector3(px, sala.maximo.y, 0.5f), new Vector2(0f, -22f), 10f, 0.6f, 0f);
    }

    /// <summary>Se tumba en una punta y frota la página entera. Hay que saltarlo hacia la punta de la que sale.</summary>
    IEnumerator Frotar()
    {
        float s = x < sala.Centro ? 1f : -1f, x0 = s > 0f ? Izq : Der, x1 = s > 0f ? Der : Izq, xa = x;
        Haciendo = "va a la punta";
        if (Mathf.Abs(xa - x0) > 0.6f) yield return Durante(0.7f, t => { x = Mathf.Lerp(xa, x0, t); alto = 4f * 3.6f * t * (1f - t); if (t > 0.4f) Rozar(); });
        alto = 0f;
        mira = s;
        Haciendo = "aviso frotar";
        yield return Durante(MediaVida ? 0.95f : 1.1f, t =>
        {
            inclina = -s * 16f * Suave(t * 2f);
            frota = t;
            Rozar();
            if (Random.value < Time.deltaTime * 30f) Efectos.Salpicar(new Vector3(x - s * 1.6f, Suelo + 0.1f, 0f), Miga, 2, 3f, 0.2f);
        });
        Haciendo = "frota";
        float v = 3f;
        while ((x1 - x) * s > 0f)
        {
            v = Mathf.MoveTowards(v, MediaVida ? 13.5f : 11.5f, 18f * Time.deltaTime);
            x += s * v * Time.deltaTime;
            frota = 1f;
            inclina = -s * 16f + Mathf.Sin(Time.time * 34f) * 3f;
            for (int i = 0; i < losas.Length; i++) if (pisa[i].enabled && (losas[i].position.x - x) * s < -2.2f && (losas[i].position.x - x0) * s > 0f) Borrar(i);
            TocarCaja(new Vector2(x, Suelo + 1.15f), new Vector2(3.6f, 2f), 1, 10f, 7f);
            if (Random.value < Time.deltaTime * 40f) Efectos.Salpicar(new Vector3(x - s * 2f, Suelo + 0.1f, 0f), Miga, 3, 4f, 0.24f);
            Efectos.Sacudir(0.08f);
            yield return null;
        }
        x = x1;
        Efectos.Sacudir(0.5f);
        yield return Durante(0.4f, t => { inclina = -s * 16f * (1f - t); frota = 1f - t; });
        inclina = frota = 0f;
        yield return Pausa(1.2f, () => { Rozar(); return false; });
    }

    protected override void AlHerir(int cantidad)
    {
        Efectos.Salpicar(new Vector3(x + HaciaOru(x) * 1.4f, Suelo + 1.6f, 0f), Miga, 18, 6f, 0.28f);
        aplasta = 0.3f;
    }

    protected override void AlParar()
    {
        Efectos.Salpicar(new Vector3(x + HaciaOru(x) * 1.9f, Suelo + 1.6f, 0f), Miga, 6, 3.5f, 0.16f);
        aplasta = Mathf.Max(aplasta, 0.12f);
    }

    /// <summary>Se gasta frotando hasta que no queda nada, y la página se vuelve a dibujar.</summary>
    protected override IEnumerator Caer()
    {
        cayendo = true;
        zona.enabled = false;
        Haciendo = "se gasta";
        float a0 = alto;
        yield return Durante(0.25f, t => alto = Mathf.Lerp(a0, 0f, t * t));
        float x0 = x;
        yield return Durante(2.4f, t =>
        {
            gasta = Suave(t);
            x = x0 + Mathf.Sin(t * 34f) * 1.1f * (1f - t);
            inclina = Mathf.Cos(t * 34f) * 9f;
            mareo = 1f;
            if (Random.value < Time.deltaTime * 60f) Efectos.Salpicar(new Vector3(x + Random.Range(-1.6f, 1.6f), Suelo + 0.2f, 0f), Miga, 4, 4.5f, 0.26f);
        });
        foreach (Renderer r in dibujos) r.enabled = false;
        for (int i = 0; i < losas.Length; i++) vuelve[i] = 0f;
        for (float px = sala.minimo.x; px < sala.maximo.x; px += 1.4f)
        {
            if (Pintura.Actual != null) for (float py = 0f; py < 9f; py += 2.2f) Pintura.Actual.Manchar(new Vector3(px, Suelo + py, 0f), 1.9f);
            if ((int)(px * 10f) % 3 == 0) yield return null;
        }
        yield return new WaitForSeconds(0.4f);
    }

    private float gasta;

    // ---------------------------------------------------------------- Colocar

    void LateUpdate()
    {
        float t = Time.time, y0 = sala != null ? Suelo : transform.position.y;
        transform.position = new Vector3(x, y0 + alto, profundidad);
        float a = aplasta + Mathf.Sin(t * 2.6f) * 0.015f;
        cuerpo.localScale = new Vector3(1f + a * 0.5f, (1f - a) * (1f - 0.94f * gasta), 1f + a * 0.4f);
        cuerpo.localRotation = Quaternion.Slerp(cuerpo.localRotation, Quaternion.Euler(0f, 0f, inclina), 1f - Mathf.Exp(-20f * Time.deltaTime));
        // La cara se corre hacia el lado al que mira
        cara.localPosition = new Vector3(Hacia(cara.localPosition.x, mira > 0f ? 0f : -2.05f, 9f), 0f, 0f);
        float entorna = mareo > 0f ? 0.55f + 0.25f * Mathf.Sin(t * 9f) : enfado > 0f ? 1f : 0.12f;
        ojos.localScale = new Vector3(1f, Hacia(ojos.localScale.y, entorna, 12f), 1f);
        ojos.localPosition = new Vector3(0f, 1.75f * (1f - ojos.localScale.y), 0f);
        boca.localScale = new Vector3(1f, 1f + 0.5f * frota + 0.12f * Mathf.Sin(t * 7f), 1f);
        for (int i = 0; i < 2; i++)
        {
            Transform l = i == 0 ? lapizIzq : lapizDer;
            float s = i == 0 ? -1f : 1f, sube = Mathf.Clamp01(-aplasta * 9f);
            float g = Mathf.Lerp(s * (24f + 6f * Mathf.Sin(t * 3f + i)), s * 168f, sube);
            if (alto > 0.2f) g = s * 118f;
            if (mareo > 0f) g = s * (60f + 26f * Mathf.Sin(t * 5f + i * 2f));
            l.localRotation = Quaternion.Slerp(l.localRotation, Quaternion.Euler(0f, 0f, g), 1f - Mathf.Exp(-10f * Time.deltaTime));
        }
        zona.enabled = sala != null && !cayendo;
        zona.center = new Vector3(0f, 1.35f, 0.5f - profundidad);
    }
}
