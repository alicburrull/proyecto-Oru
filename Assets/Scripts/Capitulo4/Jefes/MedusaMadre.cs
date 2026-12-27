using System.Collections;
using UnityEngine;

/// <summary>
/// La Medusa Madre, jefa del arrecife. Vive pegada al techo, donde no se llega, y desde allí deja caer sus hilos eléctricos.
/// Si Oru llama a la marea, baja a nadar con él. Si entonces suelta el agua de golpe, se queda varada en la arena.
/// </summary>
public class MedusaMadre : JefePiezas
{
    [Header("La Medusa Madre")]
    public Marea agua;
    public Transform cuerpo, campana, faldon, nucleo;
    public Transform[] brazosLargos, hilos;
    public Renderer rCampana, rNucleo;
    [Tooltip("Hilos que caen del techo")]
    public Transform[] rayos;
    public GameObject gota;
    public Light luz, luzRayo;

    private float x, y, vx, pulso, fuerzaPulso = 1f, aplasta, inclina, carga, brillo = 1f;
    private bool cayendo;

    private float Arriba => sala.maximo.y - 3.4f;
    private float Izq => sala.minimo.x + 3.4f;
    private float Der => sala.maximo.x - 3.4f;
    public Vector2 Sitio => new Vector2(x, y);
    private bool HayAgua => agua.Altura > Suelo + 4.6f;

    protected override void Awake()
    {
        base.Awake();
        x = transform.position.x;
        y = transform.position.y;
        gota.SetActive(false);
        foreach (Transform r in rayos) r.gameObject.SetActive(false);
    }

    // ---------------------------------------------------------------- Pelea

    protected override IEnumerator Pelear()
    {
        Haciendo = "despierta";
        float y0 = y;
        yield return Durante(1.4f, t => { y = Mathf.Lerp(y0, Arriba, Suave(t)); brillo = 1f + 1.5f * Mathf.Sin(t * Mathf.PI); });
        Efectos.Sacudir(0.25f);

        int turno = 0;
        while (true)
        {
            if (HayAgua) { yield return Bucear(); continue; }
            if (turno % 3 == 2) yield return Gotas(MediaVida ? 9 : 6);
            else yield return Hilos(MediaVida ? 3 : 2);
            yield return Flotar(MediaVida ? 0.8f : 1.2f);
            turno++;
            if (turno == 5) OrbeCuracion.CrearEn(new Vector3(sala.Centro, Suelo + 0.6f, 0.5f));
        }
    }

    /// <summary>Se mueve despacio hacia encima de Oru.</summary>
    void Mover(float quiereX, float quiereY, float v)
    {
        float dt = Time.deltaTime;
        vx = Mathf.Lerp(vx, Mathf.Clamp((quiereX - x) * 1.2f, -v, v), 1f - Mathf.Exp(-dt * 2.5f));
        x = Mathf.Clamp(x + vx * dt, Izq, Der);
        y = Mathf.MoveTowards(y, quiereY, v * 0.9f * dt);
    }

    IEnumerator Flotar(float segundos)
    {
        Haciendo = "flota";
        yield return Pausa(segundos, () => { Mover(oru.position.x, Arriba, 4f); return HayAgua; });
    }

    /// <summary>Primero se ven los hilos, finos; luego les pasa la corriente.</summary>
    IEnumerator Hilos(int tandas)
    {
        for (int k = 0; k < tandas && !HayAgua; k++)
        {
            Haciendo = "aviso hilos";
            int n = MediaVida ? 5 : 3;
            float[] px = new float[n];
            float hueco = MediaVida ? 4.4f : 5.2f, centro = oru.position.x + cuerpoOru.linearVelocity.x * 0.25f;
            for (int i = 0; i < n; i++) px[i] = Mathf.Clamp(centro + (i - (n - 1) / 2) * hueco, sala.minimo.x + 0.8f, sala.maximo.x - 0.8f);
            float alto = sala.maximo.y - Suelo;
            for (int i = 0; i < n; i++) rayos[i].gameObject.SetActive(true);
            yield return Durante(MediaVida ? 0.74f : 0.86f, t =>
            {
                carga = t;
                Mover(centro, Arriba, 3f);
                for (int i = 0; i < n; i++)
                {
                    rayos[i].position = new Vector3(px[i], sala.maximo.y, 0.5f);
                    rayos[i].localScale = new Vector3(0.45f, alto * Mathf.Min(1f, t * 3f), 0.45f);
                    Pintar(rayos[i].GetComponentInChildren<Renderer>(), Brillo, 0.4f + t);
                }
            });
            Haciendo = "hilos";
            Efectos.Sacudir(0.35f);
            SonidosCapitulo.Tocar("latido", 0.9f, 1.8f);
            for (int i = 0; i < n; i++) Efectos.Salpicar(new Vector3(px[i], Suelo + 0.2f, 0f), new Color(0.85f, 0.7f, 1f), 14, 7f, 0.26f, true);
            bool dado = false;
            yield return Durante(0.3f, t =>
            {
                for (int i = 0; i < n; i++)
                {
                    float g = 4.6f * (1f - t * 0.6f) * (0.7f + 0.3f * Mathf.Sin(Time.time * 90f + i));
                    rayos[i].localScale = new Vector3(g, alto, g);
                    Pintar(rayos[i].GetComponentInChildren<Renderer>(), Brillo, 6f * (1f - t));
                    if (!dado && t < 0.6f) dado = TocarCaja(new Vector2(px[i], Suelo + alto * 0.5f), new Vector2(0.8f, alto), 1, 7f, 5f);
                }
                luzRayo.transform.position = new Vector3(oru.position.x, Suelo + 5f, -1.5f);
                luzRayo.intensity = 90f * (1f - t);
            });
            luzRayo.intensity = carga = 0f;
            for (int i = 0; i < n; i++) rayos[i].gameObject.SetActive(false);
            yield return Pausa(0.45f, () => { Mover(oru.position.x, Arriba, 4f); return HayAgua; });
        }
    }

    /// <summary>Se encoge y suelta gotas de luz en abanico.</summary>
    IEnumerator Gotas(int cuantas)
    {
        Haciendo = "aviso gotas";
        yield return Durante(0.7f, t => { carga = t; aplasta = -0.2f * Suave(t); Mover(sala.Centro, Arriba, 5f); });
        Haciendo = "gotas";
        fuerzaPulso = 2f;
        aplasta = 0.25f;
        for (int i = 0; i < cuantas; i++)
        {
            float a = Mathf.Lerp(-1f, 1f, (i + 0.5f) / cuantas);
            Lanzar(gota, new Vector3(x + a * 2f, y - 0.6f, 0.5f), new Vector2(a * 9.5f, 2.5f - Mathf.Abs(a)), 8f, 0.62f, 60f);
            if (MediaVida || i % 2 == 1) yield return new WaitForSeconds(0.07f);
        }
        yield return Durante(0.5f, t => { carga = 1f - t; aplasta = 0.25f * (1f - t); });
        fuerzaPulso = 1f;
        carga = 0f;
        yield return Pausa(0.7f, () => HayAgua);
    }

    /// <summary>Con agua baja a por Oru. Si el agua se va estando dentro, se queda varada.</summary>
    IEnumerator Bucear()
    {
        Haciendo = "baja";
        float siguiente = 1.5f;
        for (float t = 0f; ; t += Time.deltaTime)
        {
            bool sumergida = y < agua.Altura - 0.2f;
            if (agua.Altura < Suelo + 3.4f && y < Suelo + 6.2f) { yield return Varada(); yield break; }
            if (!HayAgua && y > Suelo + 6.2f) yield break; // no le ha dado tiempo a meterse: vuelve al techo
            float meta = Mathf.Clamp(CentroOru.y + 0.4f, Suelo + 2.2f, Mathf.Max(Suelo + 2.2f, agua.Altura - 1.2f));
            Mover(oru.position.x, HayAgua ? meta : y, MediaVida ? 4.7f : 3.9f);
            if (sumergida && t > siguiente && Vector2.Distance(Sitio, CentroOru) < 6.5f)
            {
                siguiente = t + 1.9f;
                yield return Descarga();
            }
            if (sumergida && Time.time > tregua) TocarCaja(new Vector2(x, y + 0.7f), new Vector2(3.2f, 1.9f), 1, 7f, 3f);
            yield return null;
        }
    }

    /// <summary>Suelta la corriente en el agua: hay que alejarse, salir o vaciarla.</summary>
    IEnumerator Descarga()
    {
        Haciendo = "aviso descarga";
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.95f)
        {
            if (agua.Altura < y - 0.6f) { carga = 0f; Haciendo = "baja"; yield break; }
            carga = t;
            aplasta = -0.22f * Suave(t);
            Mover(x, y, 1f);
            yield return null;
        }
        Haciendo = "descarga";
        aplasta = 0.3f;
        Efectos.Sacudir(0.35f);
        Efectos.Salpicar(new Vector3(x, y, -0.4f), new Color(0.85f, 0.7f, 1f), 44, 12f, 0.32f, true);
        SonidosCapitulo.Tocar("latido", 1f, 1.7f);
        luzRayo.transform.position = new Vector3(x, y, -2f);
        if (Nadar.Actual != null && Nadar.Actual.Dentro) Tocar(new Vector2(x, y), 4.4f, 1, 9f, 3f);
        yield return Durante(0.45f, t => { carga = 1f - t; aplasta = 0.3f * (1f - t); luzRayo.intensity = 110f * (1f - t); });
        luzRayo.intensity = carga = 0f;
        Haciendo = "baja";
    }

    IEnumerator Varada()
    {
        Haciendo = "varada";
        carga = 0f;
        float y0 = y;
        yield return Durante(0.4f, t => { y = Mathf.Lerp(y0, Suelo + 0.7f, t * t); inclina = 14f * t; });
        Efectos.GolpeSuelo(new Vector3(x, Suelo, 0.3f), 3f);
        Efectos.Sacudir(0.5f);
        Efectos.Salpicar(new Vector3(x, Suelo + 0.5f, 0f), new Color(0.8f, 0.95f, 1f), 34, 7f, 0.3f, true);
        aplasta = 0.42f;
        yield return Descuido(5.6f, t =>
        {
            aplasta = 0.36f + 0.06f * Mathf.Sin(t * 5.5f);
            inclina = 14f + 4f * Mathf.Sin(t * 3f);
            fuerzaPulso = 0.3f;
        });
        Haciendo = "se levanta";
        Apartar(x, 3.6f);
        fuerzaPulso = 2f;
        yield return Durante(1.2f, t => { y = Mathf.Lerp(Suelo + 0.7f, Arriba, Suave(t)); aplasta = Mathf.Lerp(0.36f, 0f, Suave(t * 2f)); inclina = 14f * (1f - t); });
        fuerzaPulso = 1f;
        aplasta = inclina = 0f;
    }

    protected override void AlHerir(int cantidad)
    {
        Efectos.Salpicar(new Vector3(x, y + 0.6f, -0.6f), new Color(1f, 0.55f, 0.85f), 13, 5.5f, 0.28f, true);
        aplasta = 0.5f;
    }

    protected override void AlParar()
    {
        Efectos.Salpicar(new Vector3(x, y + 0.6f, -0.6f), new Color(0.8f, 0.7f, 1f), 7, 4f, 0.18f, true);
    }

    protected override IEnumerator Caer()
    {
        cayendo = true;
        zona.enabled = false;
        foreach (Transform r in rayos) r.gameObject.SetActive(false);
        luzRayo.intensity = carga = 0f;
        Haciendo = "cae";
        yield return Durante(1.2f, t => { aplasta = 0.42f + 0.08f * Mathf.Sin(t * 30f) * (1f - t); brillo = 1f + t * 1.6f; });
        // Se va hacia arriba, ligera, y se apaga como una lámpara
        Haciendo = "se va";
        fuerzaPulso = 1.4f;
        float y0 = y;
        yield return Durante(2.6f, t =>
        {
            y = Mathf.Lerp(y0, Suelo + 7.5f, Suave(t));
            aplasta = Mathf.Lerp(0.42f, -0.05f, Suave(t * 1.6f));
            inclina = 14f * (1f - t);
            PonerEnTodos(Disuelve, Mathf.Clamp01((t - 0.35f) / 0.65f));
            luz.intensity = 26f * (1f - t);
            if (Random.value < Time.deltaTime * 34f) Efectos.Salpicar(new Vector3(x + Random.Range(-2.4f, 2.4f), y + Random.Range(-3f, 1.6f), 0f), new Color(1f, 0.75f, 0.98f), 2, 1.6f, 0.2f, true);
        });
        foreach (Renderer r in dibujos) r.enabled = false;
        yield return new WaitForSeconds(0.3f);
    }

    // ---------------------------------------------------------------- Colocar

    void LateUpdate()
    {
        float t = Time.time;
        pulso += Time.deltaTime * (2.2f + 1.6f * fuerzaPulso);
        float p = Mathf.Sin(pulso) * 0.07f * fuerzaPulso, a = aplasta;
        transform.position = new Vector3(x, y + 0.12f * Mathf.Sin(t * 1.3f), profundidad);
        cuerpo.localRotation = Quaternion.Euler(0f, t * 6f % 360f, 0f) ;
        transform.rotation = Quaternion.Euler(0f, 0f, inclina - vx * 2.2f);
        float ancho = 1f + a * 0.55f + p, largo = Mathf.Max(0.3f, 1f - a - p * 1.2f);
        campana.localScale = new Vector3(ancho, largo, ancho);
        faldon.localScale = new Vector3(ancho * (1f + p), Mathf.Max(0.2f, 1f - a * 1.6f), ancho * (1f + p));
        nucleo.localPosition = new Vector3(0f, 0.55f - 0.2f * a, 0f);
        nucleo.localScale = Vector3.one * (1f + 0.28f * carga + 0.5f * Mathf.Max(0f, a) + 0.05f * Mathf.Sin(t * 9f));

        float enSuelo = Mathf.Clamp01(a * 2.4f);
        for (int i = 0; i < brazosLargos.Length; i++)
        {
            float f = i * 1.37f;
            Quaternion cuelga = Quaternion.Euler(Mathf.Sin(t * 1.5f + f) * 9f, i * 60f, Mathf.Cos(t * 1.2f + f) * 8f + vx * 3f), tirado = Quaternion.Euler(0f, i * 60f, 82f);
            brazosLargos[i].localRotation = Quaternion.Slerp(cuelga, tirado, enSuelo);
            brazosLargos[i].localScale = new Vector3(0.9f, Mathf.Lerp(0.72f, 0.5f, enSuelo) * (1f + p), 0.9f);
        }
        for (int i = 0; i < hilos.Length; i++)
        {
            float f = i * 2.1f, g = 1f + 1.5f * carga;
            Quaternion cuelga = Quaternion.Euler(Mathf.Sin(t * 1.1f + f) * 7f, 0f, Mathf.Sin(t * 0.9f + f) * 7f + vx * 4f), tirado = Quaternion.Euler(0f, i * 36f, 86f);
            hilos[i].localRotation = Quaternion.Slerp(cuelga, tirado, enSuelo);
            hilos[i].localScale = new Vector3(g, Mathf.Lerp(3.4f + 0.7f * Mathf.Sin(f), 1.6f, enSuelo), g);
        }

        float late = 0.75f + 0.25f * Mathf.Sin(t * 3f);
        Pintar(rCampana, Brillo, (0.7f + 1.8f * carga) * brillo * late);
        Pintar(rNucleo, Brillo, ((Vulnerable ? 2.4f : 0.5f) + 3f * carga) * brillo);
        if (!cayendo) luz.intensity = Hacia(luz.intensity, 12f + 50f * carga + (Vulnerable ? 16f : 0f), 9f);
        zona.enabled = sala != null && !cayendo;
        zona.center = new Vector3(0f, 0.7f, 0.5f - profundidad);
    }
}
