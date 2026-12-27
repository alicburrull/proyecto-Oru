using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// La Estatua, jefa del pueblo olvidado. Solo se mueve cuando Oru le da la espalda. Mirándola es de piedra y no le entra nada;
/// pero si Oru se gira justo cuando está a medio zarpazo, se queda clavada con el pecho abierto.
/// Si se la mira demasiado rato, parpadea ella: se apaga todo un instante y aparece detrás. Con media vida ya no está sola.
/// </summary>
public class Estatua : JefePiezas
{
    [System.Serializable]
    public class Figura
    {
        public Transform raiz, cuerpo, cabeza, grieta, brazoIzq, brazoDer, alaIzq, alaDer;
        public Renderer[] ojos;
        public Renderer rGrieta;
        public Light luz;
        [System.NonSerialized] public float x, alto, mira = -1f, alza, golpe, alas, ojo, abre, rompe;
        [System.NonSerialized] public bool activa, pillada, rota;
        [System.NonSerialized] public string hace = "";
    }

    [Header("La Estatua")]
    public Figura real;
    public Figura copia;
    public GameObject pluma;

    private float mirada;
    private bool cayendo;
    private readonly List<Proyectil> plumas = new List<Proyectil>();

    public float Sitio => real.x;
    public float SitioCopia => copia.x;
    public bool HayCopia => copia.activa && !copia.rota;
    private float Izq => sala.minimo.x + 2.6f;
    private float Der => sala.maximo.x - 2.6f;

    protected override void Awake()
    {
        base.Awake();
        real.x = real.raiz.position.x;
        copia.x = real.x;
        copia.raiz.gameObject.SetActive(false);
        pluma.SetActive(false);
    }

    /// <summary>¿Está Oru de cara a ese punto?</summary>
    bool Mirada(float x)
    {
        return (x - oru.position.x) * movOru.DireccionActual > 0f;
    }

    // ---------------------------------------------------------------- Pelea

    protected override IEnumerator Pelear()
    {
        Haciendo = "quieta";
        real.activa = true;
        real.mira = HaciaOru(real.x);
        yield return Durante(0.8f, t => real.ojo = t);
        StartCoroutine(Vivir(real, true));

        bool orbe = false;
        while (true)
        {
            // Demasiado rato mirándola: parpadea
            mirada = Mirada(real.x) && !real.pillada ? mirada + Time.deltaTime : Mathf.Max(0f, mirada - Time.deltaTime * 2f);
            if (mirada > (MediaVida ? 2.6f : 3.4f) && real.hace == "piedra") { mirada = 0f; yield return Parpadeo(); }
            if (MediaVida && !copia.activa)
            {
                if (!orbe) { orbe = true; OrbeCuracion.CrearEn(new Vector3(sala.Centro, Suelo + 0.6f, 0.5f)); }
                yield return Desdoblar();
            }
            Haciendo = real.hace;
            yield return null;
        }
    }

    /// <summary>Todo se apaga un instante y aparece a la espalda de Oru.</summary>
    IEnumerator Parpadeo()
    {
        EfectoPantalla e = EfectoPantalla.Asegurar();
        yield return Durante(0.35f, t => real.ojo = 1f + 2.5f * t);
        Haciendo = "parpadeo";
        for (float t = 0f; t < 0.12f; t += Time.deltaTime) { e.velo = new Color(0f, 0f, 0f, t / 0.12f); yield return null; }
        e.velo = Color.black;
        float s = -movOru.DireccionActual, nx = oru.position.x + s * 7.5f;
        if (nx < Izq || nx > Der) nx = Mathf.Clamp(nx, Izq, Der);
        if (Mathf.Abs(nx - oru.position.x) > 3.6f) real.x = nx;
        real.alza = real.golpe = 0f;
        SonidosCapitulo.Tocar("anillo", 0.5f, 1.5f);
        yield return new WaitForSeconds(0.28f);
        for (float t = 0f; t < 0.16f; t += Time.deltaTime) { e.velo = new Color(0f, 0f, 0f, 1f - t / 0.16f); yield return null; }
        e.velo = Color.clear;
        real.ojo = 1f;
    }

    IEnumerator Desdoblar()
    {
        Haciendo = "se desdobla";
        copia.activa = true;
        copia.rota = false;
        copia.x = Mathf.Clamp(oru.position.x + (oru.position.x > real.x ? 9f : -9f), Izq, Der);
        copia.mira = HaciaOru(copia.x);
        copia.raiz.gameObject.SetActive(true);
        Efectos.Sacudir(0.4f);
        yield return Durante(0.7f, t => copia.rompe = 1f - t);
        copia.rompe = 0f;
        copia.ojo = 1f;
        StartCoroutine(Vivir(copia, false));
    }

    IEnumerator Vivir(Figura f, bool buena)
    {
        float siguientePluma = Time.time + 4f;
        while (!cayendo)
        {
            if (Mirada(f.x))
            {
                f.hace = "piedra";
                yield return null;
                continue;
            }
            float d = oru.position.x - f.x, a = Mathf.Abs(d);
            f.mira = Mathf.Sign(d);
            // Las dos nunca se amontonan en el mismo lado
            Figura otra = buena ? copia : real;
            if (!buena && Mathf.Abs(otra.x - f.x) < 4.4f && (otra.x - oru.position.x) * (f.x - oru.position.x) > 0f) { f.hace = "espera"; yield return null; continue; }
            if (a > 3.5f)
            {
                if (a > 7.5f && Time.time > siguientePluma)
                {
                    siguientePluma = Time.time + (MediaVida ? 5f : 6.5f);
                    yield return Plumas(f);
                    continue;
                }
                // Avanza a saltitos secos
                f.hace = "se acerca";
                float v = MediaVida ? 8.4f : 7.2f, x0 = f.x;
                for (float t = 0f; t < 1f && !Mirada(f.x); t += Time.deltaTime / 0.3f)
                {
                    f.x = Mathf.Clamp(f.x + f.mira * v * Time.deltaTime, Izq, Der);
                    f.alto = 0.5f * Mathf.Sin(t * Mathf.PI);
                    if (Mathf.Abs(oru.position.x - f.x) < 3.2f) break;
                    yield return null;
                }
                f.alto = 0f;
                Efectos.PolvoAterrizaje(new Vector3(f.x, Suelo, 0.3f), 8f);
                if (!Mirada(f.x)) yield return Pausa(0.07f);
                continue;
            }
            yield return Zarpazo(f, buena);
        }
    }

    /// <summary>Levanta los brazos por la espalda. Si Oru se gira a tiempo, la pilla con el pecho al aire.</summary>
    IEnumerator Zarpazo(Figura f, bool buena)
    {
        f.hace = "aviso zarpazo";
        SonidosCapitulo.Tocar("anillo", 0.4f, 1.8f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / (MediaVida ? 0.62f : 0.75f))
        {
            f.alza = Suave(t * 1.3f);
            f.ojo = 1f + 2f * t;
            if (Mirada(f.x))
            {
                if (t > 0.18f) { yield return Pillada(f, buena); yield break; }
                f.alza = 0f;
                f.ojo = 1f;
                yield break;
            }
            yield return null;
        }
        f.hace = "zarpazo";
        bool dado = false;
        float x0 = f.x, x1 = Mathf.Clamp(f.mira > 0f ? Mathf.Min(f.x + 2.4f, Mathf.Max(f.x, oru.position.x - 1.7f)) : Mathf.Max(f.x - 2.4f, Mathf.Min(f.x, oru.position.x + 1.7f)), Izq, Der);
        yield return Durante(0.2f, t =>
        {
            f.golpe = Suave(t * 1.5f);
            f.alza = 1f - t;
            f.x = Mathf.Lerp(x0, x1, t);
            if (!dado && t > 0.3f) dado = TocarCaja(new Vector2(f.x + f.mira * 1.9f, Suelo + 1.8f), new Vector2(3.4f, 3.4f), 1, 11f, 6f);
        });
        Efectos.Sacudir(0.35f);
        f.ojo = 1f;
        yield return Pausa(0.35f);
        // Se retira de un salto
        x0 = f.x;
        x1 = Mathf.Clamp(f.x - f.mira * 4.5f, Izq, Der);
        yield return Durante(0.45f, t => { f.golpe = 1f - t; f.x = Mathf.Lerp(x0, x1, Suave(t)); f.alto = 1.6f * Mathf.Sin(t * Mathf.PI); });
        f.golpe = f.alto = 0f;
        yield return Pausa(MediaVida ? 0.5f : 0.9f);
    }

    IEnumerator Pillada(Figura f, bool buena)
    {
        f.hace = "pillada";
        f.pillada = true;
        f.alza = 1f;
        f.ojo = 0f;
        Efectos.Sacudir(0.3f);
        Efectos.Salpicar(new Vector3(f.x + f.mira * 1.2f, Suelo + 2.6f, 0f), new Color(1f, 0.8f, 0.45f), 22, 6f, 0.24f, true);
        if (buena)
        {
            Haciendo = "pillada";
            yield return Durante(0.12f, t => f.abre = t);
            ColorCerca(4.5f);
            yield return Descuido(3.6f, t => { Haciendo = "pillada"; });
            ColorCerca();
            f.abre = 0f;
            Apartar(f.x, 3.8f);
        }
        else
        {
            // La copia no tiene corazón: se resquebraja sola y tarda en volver
            yield return new WaitForSeconds(0.35f);
            Efectos.Rotura(new Vector3(f.x, Suelo + 2f, 0.3f), 2.4f);
            f.rota = true;
            yield return Durante(0.9f, t => f.rompe = t);
            f.raiz.gameObject.SetActive(false);
            f.pillada = false;
            f.alza = 0f;
            yield return new WaitForSeconds(7f);
            f.x = Mathf.Clamp(oru.position.x - movOru.DireccionActual * 9f, Izq, Der);
            f.mira = HaciaOru(f.x);
            f.raiz.gameObject.SetActive(true);
            yield return Durante(0.7f, t => f.rompe = 1f - t);
            f.rompe = 0f;
            f.rota = false;
            f.ojo = 1f;
            yield break;
        }
        f.pillada = false;
        f.ojo = 1f;
        yield return Durante(0.3f, t => f.alza = 1f - t);
    }

    /// <summary>Abre las alas y suelta esquirlas. Las esquirlas tampoco se mueven si se las mira.</summary>
    IEnumerator Plumas(Figura f)
    {
        f.hace = "aviso plumas";
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f)
        {
            if (Mirada(f.x)) { f.alas = 0f; yield break; }
            f.alas = Suave(t);
            yield return null;
        }
        f.hace = "plumas";
        plumas.RemoveAll(p => p == null);
        for (int i = 0; i < (MediaVida ? 5 : 3); i++)
        {
            Vector3 de = new Vector3(f.x - f.mira * 0.4f, Suelo + 2.2f + i * 0.75f, 0.5f);
            Vector2 a = ((Vector2)CentroOru + Vector2.up * (i * 0.35f - 0.4f) - (Vector2)de).normalized;
            Proyectil p = Lanzar(pluma, de, a * 10.5f, 0f, 0.5f, 0f);
            p.transform.rotation = Quaternion.FromToRotation(Vector3.right, a);
            p.parado = q => Mirada(q.transform.position.x);
            plumas.Add(p);
        }
        yield return Durante(0.4f, t => f.alas = 1f - t);
        f.alas = 0f;
        yield return Pausa(0.5f);
    }

    protected override void AlHerir(int cantidad)
    {
        Efectos.Salpicar(real.grieta.position + Vector3.back, new Color(1f, 0.75f, 0.35f), 14, 6f, 0.26f, true);
    }

    protected override void AlParar()
    {
        Efectos.Salpicar(new Vector3(Mathf.Lerp(oru.position.x, real.x, 0.6f), CentroOru.y + 0.3f, 0f), new Color(0.85f, 0.85f, 0.9f), 8, 4.5f, 0.15f);
    }

    protected override IEnumerator Caer()
    {
        cayendo = true;
        zona.enabled = false;
        EfectoPantalla.Asegurar().velo = Color.clear;
        foreach (Proyectil p in plumas) if (p != null) Destroy(p.gameObject);
        Haciendo = "cae";
        real.abre = 1f;
        real.alto = real.golpe = 0f;
        // La grieta se le corre por todo el cuerpo
        yield return Durante(1.5f, t =>
        {
            real.abre = 1f + t * 1.4f;
            real.ojo = 1f - t;
            if (copia.raiz.gameObject.activeSelf) copia.rompe = t;
            if (Random.value < Time.deltaTime * 30f) Efectos.Salpicar(new Vector3(real.x + Random.Range(-1.6f, 1.6f), Suelo + Random.Range(0.6f, 4.4f), 0f), new Color(1f, 0.8f, 0.45f), 4, 4f, 0.2f, true);
        });
        copia.raiz.gameObject.SetActive(false);
        Haciendo = "se rompe";
        Efectos.Sacudir(0.7f);
        Efectos.Rotura(new Vector3(real.x, Suelo + 2.4f, 0.2f), 3.2f);
        real.luz.intensity = 0f;
        yield return Desarmar(new[] { real.cuerpo, real.cabeza, real.brazoIzq, real.brazoDer, real.alaIzq, real.alaDer, real.grieta }, 2.4f, 6f);
        real.raiz.gameObject.SetActive(false);
        yield return new WaitForSeconds(0.3f);
    }

    // ---------------------------------------------------------------- Colocar

    void LateUpdate()
    {
        if (Haciendo == "se rompe") return;
        Colocar(real);
        if (copia.activa) Colocar(copia);
        zona.enabled = sala != null && !cayendo;
        zona.transform.position = new Vector3(real.x + real.mira * 0.4f, (sala != null ? Suelo : real.raiz.position.y) + 2.3f + real.alto, 0.5f);
    }

    void Colocar(Figura f)
    {
        float y0 = sala != null ? Suelo : f.raiz.position.y - f.alto;
        f.raiz.position = new Vector3(f.x, y0 + f.alto, profundidad);
        // De piedra no hay animación: los giros y los gestos solo pasan cuando no se la mira
        f.raiz.rotation = Quaternion.Euler(0f, f.mira > 0f ? 0f : 180f, 0f);
        float a = f.alza, g = f.golpe;
        f.cuerpo.localRotation = Quaternion.Euler(0f, 0f, 10f * a - 16f * g);
        f.cabeza.localPosition = Quaternion.Euler(0f, 0f, 10f * a - 16f * g) * new Vector3(0.62f, 3.7f, 0f);
        f.cabeza.localRotation = Quaternion.Euler(0f, 0f, 22f * a - 26f * g);
        float brazo = Mathf.Lerp(Mathf.Lerp(-32f, 96f, a), -28f, g), abre = Mathf.Lerp(8f, 34f, a);
        f.brazoDer.localPosition = Quaternion.Euler(0f, 0f, 10f * a - 16f * g) * new Vector3(0.55f, 3.05f, -0.82f);
        f.brazoIzq.localPosition = Quaternion.Euler(0f, 0f, 10f * a - 16f * g) * new Vector3(0.55f, 3.05f, 0.82f);
        f.brazoDer.localRotation = Quaternion.Euler(0f, abre, brazo);
        f.brazoIzq.localRotation = Quaternion.Euler(0f, -abre, brazo + 10f);
        float ala = Mathf.Lerp(18f, 62f, Mathf.Max(f.alas, a * 0.7f));
        f.alaDer.localRotation = Quaternion.Euler(0f, ala, 14f * f.alas);
        f.alaIzq.localRotation = Quaternion.Euler(0f, -ala, 14f * f.alas);
        f.grieta.localRotation = f.cuerpo.localRotation;
        f.grieta.localScale = Vector3.one * (f.abre > 0f ? 1f + 0.05f * Mathf.Sin(Time.time * 9f) : 0.92f);
        Pintar(f.rGrieta, Brillo, f == real ? 0.12f + 2.6f * f.abre : 0f);
        foreach (Renderer r in f.ojos) Pintar(r, Brillo, 2.2f * f.ojo);
        f.luz.intensity = 26f * f.abre + 5f * f.ojo;
        if (f.rompe > 0f || f == copia) foreach (Renderer r in f.raiz.GetComponentsInChildren<Renderer>()) Pintar(r, Disuelve, f.rompe);
    }
}
