using System.Collections;
using UnityEngine;

/// <summary>
/// El Ermitaño, jefe de la playa. Con la marea baja manda él: pinzazos y, metido en la concha, rueda de pared a pared.
/// Al subir la marea la concha flota y lo deja panza arriba, pataleando: ahí es donde se le puede dar.
/// </summary>
public class Ermitano : JefePiezas
{
    [Header("El Ermitaño")]
    public Marea agua;
    [Tooltip("Gira entero (rodar y volcar), con el eje en el centro del cuerpo")]
    public Transform vuelco;
    [Tooltip("Mira a un lado o al otro")]
    public Transform giro;
    public Transform cuerpo, ojos, concha;
    public Renderer panza;
    public Transform[] pinzas, brazos;
    [Tooltip("6 patas: muslo y caña de cada una")]
    public Transform[] patas;
    public GameObject percebe;
    public Light luzPanza;

    private const float Talla = 1.18f, Eje = 1.75f * Talla; // altura del centro del cuerpo sobre los pies
    private float x, alto, rueda, tumba, encoge, brilloPanza, agita;
    private readonly float[] sube = new float[2], golpe = new float[2];
    private readonly Vector3[] pie = new Vector3[6], pieDesde = new Vector3[6];
    private readonly float[] paso = new float[6];
    private bool flotando, cayendo;

    public float Sitio => x;
    public float Altura => alto;
    private float Izq => sala.minimo.x + 3f;
    private float Der => sala.maximo.x - 3f;
    private Vector3 Centro => new Vector3(x, Suelo + alto + Eje, profundidad);

    protected override void Awake()
    {
        base.Awake();
        x = transform.position.x;
        percebe.SetActive(false);
        for (int i = 0; i < 6; i++) { pie[i] = Descanso(i); paso[i] = 1f; }
        encoge = 1f;
    }

    Vector3 Descanso(int i)
    {
        int par = i / 2;
        float lado = i % 2 == 0 ? -1f : 1f;
        return new Vector3(x + mira * (1.5f - par * 1.25f) * Talla, transform.position.y, profundidad + lado * (par == 1 ? 1.75f : 1.45f) * Talla);
    }

    // ---------------------------------------------------------------- Pelea

    protected override IEnumerator Pelear()
    {
        // Parecía una concha vacía
        Haciendo = "despierta";
        Efectos.Sacudir(0.3f);
        yield return Durante(0.9f, t => { agita = t; });
        mira = HaciaOru(x);
        yield return Durante(0.55f, t => encoge = 1f - Suave(t));
        agita = 0f;
        yield return Durante(0.6f, t => sube[0] = sube[1] = Mathf.Sin(t * Mathf.PI));
        Efectos.Sacudir(0.35f);

        int turno = 0;
        while (true)
        {
            yield return Andar(1.2f, 4.6f);
            yield return Pinzazo(0);
            if (MediaVida) yield return Pinzazo(1);
            yield return Rodar();
            if (turno % 2 == 1) yield return Percebes(MediaVida ? 7 : 5);
            yield return MareaAlta();
            turno++;
            if (turno == 2) OrbeCuracion.CrearEn(new Vector3(sala.Centro, Suelo + 0.6f, 0.5f));
        }
    }

    IEnumerator Andar(float segundos, float cerca)
    {
        Haciendo = "anda";
        for (float t = 0f; t < segundos; t += Time.deltaTime)
        {
            float d = oru.position.x - x;
            if (Mathf.Abs(d) > 1f) mira = Mathf.Sign(d);
            if (Mathf.Abs(d) > cerca) x = Mathf.Clamp(x + Mathf.Sign(d) * (MediaVida ? 4.6f : 3.6f) * Time.deltaTime, Izq, Der);
            else if (t > 0.35f) break;
            Rozar();
            yield return null;
        }
    }

    void Rozar()
    {
        if (Time.time > tregua) TocarCaja(new Vector2(x, Suelo + alto + 1.5f), new Vector2(2.6f, 2.6f), 1, 9f, 5f);
    }

    /// <summary>Levanta una pinza y la deja caer delante.</summary>
    IEnumerator Pinzazo(int cual)
    {
        Haciendo = "aviso pinza";
        mira = HaciaOru(x);
        yield return Durante(MediaVida ? 0.5f : 0.62f, t => sube[cual] = Suave(t * 1.3f));
        Haciendo = "pinza";
        yield return Durante(0.13f, t => { sube[cual] = 1f - t; golpe[cual] = t * t; });
        Vector3 p = new Vector3(x + mira * 4.1f * Talla, Suelo, 0.3f);
        Efectos.GolpeSuelo(p, 2.6f);
        Efectos.Sacudir(0.5f);
        SonidosCapitulo.Tocar("picado_suelo", 0.9f, 0.8f);
        TocarCaja(new Vector2(x + mira * 3.7f * Talla, Suelo + 0.9f), new Vector2(4.6f, 2.2f), 1, 9f, 6f);
        yield return new WaitForSeconds(0.32f);
        yield return Durante(0.35f, t => golpe[cual] = 1f - Suave(t));
    }

    /// <summary>Se mete en la concha y rueda hasta la otra pared.</summary>
    IEnumerator Rodar()
    {
        Haciendo = "aviso rodar";
        mira = HaciaOru(x);
        float s = mira;
        yield return Durante(0.72f, t => { encoge = Suave(t * 1.8f); agita = t; });
        agita = 0f;
        Haciendo = "rueda";
        float v = 0f, meta = s > 0f ? Der : Izq;
        while ((meta - x) * s > 0f)
        {
            v = Mathf.MoveTowards(v, MediaVida ? 15f : 13f, 26f * Time.deltaTime);
            float dx = s * v * Time.deltaTime;
            x += dx;
            rueda -= dx / 2.5f * Mathf.Rad2Deg;
            TocarCaja(new Vector2(x, Suelo + 1.55f), new Vector2(2.7f, 2.9f), 1, 10f, 7f);
            if (Random.value < Time.deltaTime * 26f) Efectos.PolvoCarrera(new Vector3(x - s, Suelo, 0.2f), s);
            yield return null;
        }
        x = meta;
        Efectos.Sacudir(0.6f);
        Efectos.Rotura(new Vector3(x + s * 2.4f, Suelo + 2f, 0.3f), 1.8f);
        SonidosCapitulo.Tocar("picado_suelo", 1f, 0.6f);
        // Rebota y acaba derecho
        float x0 = x, r0 = rueda, r1 = Mathf.Round(rueda / 360f) * 360f;
        yield return Durante(0.75f, t =>
        {
            x = x0 - s * 2.4f * Suave(t);
            alto = 1.1f * 4f * t * (1f - t);
            rueda = Mathf.Lerp(r0, r1, Suave(t));
        });
        rueda = alto = 0f;
        mira = HaciaOru(x);
        yield return Durante(0.4f, t => encoge = 1f - Suave(t));
        yield return new WaitForSeconds(0.25f);
    }

    /// <summary>Sacude la concha y salta la costra de percebes.</summary>
    IEnumerator Percebes(int cuantos)
    {
        Haciendo = "aviso percebes";
        yield return Durante(0.7f, t => agita = t * 1.4f);
        Haciendo = "percebes";
        for (int i = 0; i < cuantos; i++)
        {
            float k = (i + 0.5f) / cuantos, meta = Mathf.Lerp(sala.minimo.x + 2.5f, sala.maximo.x - 2.5f, k) + Random.Range(-1.2f, 1.2f), dura = 1.35f;
            Lanzar(percebe, new Vector3(x - mira * 0.8f, Suelo + 4f, 0.5f), new Vector2((meta - x) / dura, 16f * dura * 0.5f - 4f / dura), 16f, 0.55f);
        }
        SonidosCapitulo.Tocar("burbuja", 0.8f, 0.7f);
        Efectos.Sacudir(0.3f);
        yield return Durante(0.5f, t => agita = 1.4f * (1f - t));
        yield return new WaitForSeconds(0.8f);
    }

    /// <summary>La marea lo levanta, la concha se da la vuelta y se queda panza arriba.</summary>
    IEnumerator MareaAlta()
    {
        Haciendo = "sube la marea";
        agua.Orden = 1f;
        Efectos.Sacudir(0.25f);
        // Se agarra al fondo mientras puede
        yield return Pausa(6f, () => { if (agua.Altura < Suelo + 1.4f) Rozar(); return agua.Altura > Suelo + 3.4f; });
        Haciendo = "flota";
        flotando = true;
        yield return Durante(1.0f, t => { alto = Mathf.Lerp(0f, Flote(), Suave(t)); tumba = 180f * Suave(t * 1.1f); agita = Mathf.Sin(t * Mathf.PI); });
        Efectos.Salpicar(new Vector3(x, agua.Altura, 0f), new Color(0.78f, 0.97f, 1f), 40, 8f, 0.34f, true);
        AbrirGuardia();
        float x0 = x, aspa = MediaVida ? 3.4f : 99f;
        for (float t = 0f; t < 8f && !Harto; t += Time.deltaTime)
        {
            alto = Mathf.Lerp(alto, Flote(), Time.deltaTime * 6f);
            x = Mathf.Clamp(x0 + Mathf.Sin(t * 0.55f) * 2.6f, Izq, Der);
            agita = 0.5f + 0.5f * Mathf.Sin(t * 7f);
            brilloPanza = 1f;
            if (t > aspa)
            {
                // Con menos vida intenta apartar a Oru dando un aspa con las pinzas
                aspa = t + 4.2f;
                yield return Aspa();
            }
            yield return null;
        }
        Vulnerable = false;
        brilloPanza = 0f;

        Haciendo = "baja la marea";
        agua.Orden = 0f;
        yield return Pausa(5f, () => { alto = Mathf.Lerp(alto, Flote(), Time.deltaTime * 6f); return agua.Altura < Suelo + 2.6f; });
        float a0 = alto;
        yield return Durante(0.55f, t => { tumba = Mathf.Lerp(180f, 0f, Suave(t)); alto = Mathf.Lerp(a0, 0f, t * t); });
        tumba = alto = agita = 0f;
        flotando = false;
        Efectos.GolpeSuelo(new Vector3(x, Suelo, 0.3f), 3f);
        Efectos.Sacudir(0.55f);
        tregua = Time.time + 0.8f;
        Apartar(x, 3.4f);
        mira = HaciaOru(x);
        yield return new WaitForSeconds(0.6f);
    }

    float Flote() { return Mathf.Max(0f, agua.Altura - Suelo - Eje - 0.15f + 0.12f * Mathf.Sin(Time.time * 1.9f)); }

    IEnumerator Aspa()
    {
        Haciendo = "aviso aspa";
        yield return Durante(1.05f, t => { sube[0] = sube[1] = Suave(t); agita = 1f; });
        Haciendo = "aspa";
        bool dado = false;
        yield return Durante(0.75f, t =>
        {
            rueda = 360f * Suave(t);
            sube[0] = sube[1] = 1f - t;
            if (!dado && t > 0.15f && t < 0.8f) dado = Tocar(new Vector2(x, Suelo + alto + Eje), 2.7f, 1, 9f, 3f);
        });
        rueda = 0f;
        Haciendo = "flota";
    }

    protected override void AlHerir(int cantidad)
    {
        Efectos.Salpicar(Centro + new Vector3(0f, 0.8f, -1f), new Color(1f, 0.62f, 0.66f), 12, 5f, 0.26f, true);
    }

    protected override void AlParar()
    {
        Efectos.Salpicar(Centro + new Vector3(HaciaOru(x) * 1.6f, 0f, -1f), new Color(1f, 0.85f, 0.6f), 6, 4f, 0.15f);
    }

    protected override IEnumerator Caer()
    {
        cayendo = true;
        zona.enabled = false;
        Haciendo = "cae";
        brilloPanza = 0f;
        agua.Orden = 0f;
        float e0 = encoge;
        // Se despide de la concha: baja con el agua y el bicho, ya sin fuerzas, se esconde dentro para siempre
        yield return Durante(1.0f, t => { agita = 1.4f * (1f - t); sube[0] = sube[1] = 0.6f * (1f - t); });
        yield return Pausa(5f, () => { alto = Mathf.Min(alto, Mathf.Lerp(alto, Flote(), Time.deltaTime * 6f)); return agua.Altura < Suelo + 1.9f; });
        float a0 = alto, v0 = tumba;
        yield return Durante(0.6f, t => { alto = Mathf.Lerp(a0, 0f, t * t); tumba = Mathf.Lerp(v0, 360f, Suave(t)); });
        Efectos.GolpeSuelo(new Vector3(x, Suelo, 0.3f), 3f);
        Efectos.Sacudir(0.5f);
        yield return Durante(1.1f, t => encoge = Mathf.Lerp(e0, 1f, Suave(t)));
        yield return new WaitForSeconds(0.4f);
    }

    // ---------------------------------------------------------------- Colocar

    void LateUpdate()
    {
        float dt = Time.deltaTime, y0 = sala != null ? Suelo : transform.position.y;
        transform.position = new Vector3(x, y0, profundidad);
        float tiembla = agita * 0.05f;
        vuelco.localPosition = new Vector3(Mathf.Sin(Time.time * 47f) * tiembla, alto + Eje + (flotando ? 0f : Mathf.Sin(Time.time * 2.1f) * 0.05f) + 0.08f * encoge, 0f);
        vuelco.localRotation = Quaternion.Euler(0f, 0f, rueda + tumba * -mira + (flotando ? Mathf.Sin(Time.time * 1.6f) * 6f : 0f));
        vuelco.localScale = Vector3.one * Talla;
        giro.localRotation = Quaternion.Slerp(giro.localRotation, Quaternion.Euler(0f, mira > 0f ? 0f : 180f, 0f), 1f - Mathf.Exp(-9f * dt));

        float fuera = 1f - Mathf.Clamp01(encoge);
        cuerpo.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, fuera);
        cuerpo.localPosition = new Vector3(-0.9f * (1f - fuera), -0.35f + 0.3f * (1f - fuera), 0f);
        concha.localPosition = Vector3.Lerp(new Vector3(-0.75f, 0.72f, 0.1f), Vector3.zero, 1f - fuera);
        ojos.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.3f) * 4f, 0f, Mathf.Sin(Time.time * 1.9f) * 5f - 60f * (1f - fuera));

        Quaternion orienta = vuelco.rotation * giro.localRotation;
        Vector3 c = vuelco.position;
        for (int i = 0; i < 2; i++)
        {
            float lado = i == 0 ? -1f : 1f, grande = i == 0 ? 1.28f : 0.95f;
            float g = golpe[i], s = sube[i] + (flotando ? 0.35f + 0.35f * Mathf.Sin(Time.time * 8f + i * 2f) * agita : 0f);
            Vector3 mano = new Vector3(1.55f, 0.05f, lado * 1.1f);
            mano = Vector3.Lerp(mano, new Vector3(0.9f, 2.6f, lado * 0.9f), s);
            mano = Vector3.Lerp(mano, new Vector3(2.1f, -0.95f, lado * 0.7f), g);
            float angulo = Mathf.Lerp(Mathf.Lerp(-6f, 62f, s), -16f, g) + Mathf.Sin(Time.time * 2.2f + i) * 3f;
            Vector3 hombro = c + orienta * new Vector3(0.75f, -0.3f, lado * 0.62f) * Talla, p = c + orienta * Vector3.Lerp(new Vector3(0.1f, -0.2f, lado * 0.4f), mano, fuera) * Talla;
            Hueso(brazos[i], hombro, p, 1.15f * Talla * Mathf.Max(0.05f, fuera));
            pinzas[i].position = p;
            pinzas[i].rotation = orienta * Quaternion.Euler(0f, 0f, angulo);
            pinzas[i].localScale = Vector3.one * grande * Talla * Mathf.Max(0.05f, fuera);
        }

        for (int i = 0; i < 6; i++)
        {
            int par = i / 2;
            float lado = i % 2 == 0 ? -1f : 1f;
            Vector3 cadera = c + orienta * new Vector3(0.45f - par * 0.5f, -0.45f, lado * 0.45f) * Talla, punta;
            if (flotando || fuera < 0.95f)
            {
                float m = Time.time * 9f + i * 1.7f;
                Vector3 aire = new Vector3(0.9f - par * 1.1f + Mathf.Sin(m) * 0.35f, -1.5f + Mathf.Cos(m) * 0.25f, lado * 1.55f);
                punta = c + orienta * Vector3.Lerp(new Vector3(0f, -0.3f, lado * 0.2f), aire, fuera) * Talla;
                pie[i] = Descanso(i);
                paso[i] = 1f;
            }
            else
            {
                // Pasos: cada pata se queda clavada hasta que el cuerpo se aleja
                Vector3 quiere = Descanso(i);
                quiere.y = y0;
                bool turno = paso[(i + 2) % 6] >= 1f && paso[(i + 5) % 6] >= 1f;
                if (paso[i] >= 1f && (quiere - pie[i]).sqrMagnitude > 0.55f && turno) { paso[i] = 0f; pieDesde[i] = pie[i]; }
                if (paso[i] < 1f)
                {
                    paso[i] = Mathf.Min(1f, paso[i] + dt / 0.15f);
                    pie[i] = Vector3.Lerp(pieDesde[i], quiere, paso[i]);
                }
                punta = pie[i] + Vector3.up * (0.55f * Mathf.Sin(paso[i] * Mathf.PI) + alto);
            }
            Vector3 r = Rodilla(cadera, punta, 1.45f * Talla, 1.75f * Talla, orienta * new Vector3(0f, 1f, lado * 0.9f));
            float grueso = Talla * Mathf.Max(0.05f, fuera);
            Hueso(patas[i * 2], cadera, r, grueso);
            Hueso(patas[i * 2 + 1], r, punta, grueso);
        }

        Pintar(panza, Brillo, 0.25f + 2.2f * brilloPanza * (0.7f + 0.3f * Mathf.Sin(Time.time * 7f)));
        luzPanza.intensity = Hacia(luzPanza.intensity, 16f * brilloPanza, 5f);
        zona.enabled = sala != null && !cayendo;
        zona.center = new Vector3(0f, alto + Eje + (flotando ? 0.35f : 0f), 0.5f - profundidad);
    }
}
