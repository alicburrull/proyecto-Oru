using System.Collections;
using UnityEngine;

/// <summary>
/// El Penúltimo, jefe del nido: el hermano de Oru. Usa el mismo modelo, los mismos huesos y las mismas animaciones que él,
/// así que pelea con sus movimientos: tajo a la carrera, golpe en picado, salto desde la pared y giro cargado.
/// Entre latidos solo se le ven los ojos. A media vida, además, imita a Oru en espejo.
/// No muere: al final reconoce la cáscara y se marcha.
/// Se le puede dar siempre, pero tras unos cuantos golpes seguidos se aparta de un salto.
/// </summary>
[DefaultExecutionOrder(60)]
public class Penultimo : JefeSala
{
    [Header("Partes")]
    public Transform modelo;
    public Animator animador;
    public Renderer[] ojos;
    public BoxCollider zona;
    public Light luzOjos;

    [Header("Movimiento")]
    public float velocidad = 10.5f;
    public float alturaSalto = 5.6f;
    public float profundidad = 1.1f;
    [Tooltip("Donde espera al principio, dentro de su huevo")]
    public Vector2 espera = new Vector2(150f, 4.9f);
    public float profundidadEspera = 3.9f;

    protected const string TAJO = "Standing Melee Combo Attack Ver_ 3", GIRO = "Standing Melee Attack 360 High";
    protected static readonly int Corriendo = Animator.StringToHash("Corriendo"), EnAire = Animator.StringToHash("EnAire"), Clavado = Animator.StringToHash("Clavado"), Picado = Animator.StringToHash("Picado");
    protected static readonly int Brillo = Shader.PropertyToID("_Brillo"), Descubierto = Shader.PropertyToID("_Descubierto"), Luz = Shader.PropertyToID("_Luz");

    protected Vector2 p;
    protected float z;
    protected float dir = -1f, brilloOjos = 0f, brilloQuiere = 0f, descubierto;
    protected bool apartarse, orbeSoltado;
    protected Animator animOru;
    protected Color colorOjos = new Color(1.7f, 0.04f, 0.70f);

    protected float Izq => sala.minimo.x + 1.3f;
    protected float Der => sala.maximo.x - 1.3f;
    protected float DistanciaX => Mathf.Abs(oru.position.x - p.x);
    protected float HaciaOru => oru.position.x < p.x ? -1f : 1f;

    protected override void Awake()
    {
        base.Awake();
        p = espera;
        z = profundidadEspera;
        Colocar(1f);
        PonerOjos();
        zona.enabled = false;
    }

    // ---------------------------------------------------------------- Pelea

    protected override IEnumerator Pelear()
    {
        BuscarAnimadorDeOru();

        // Dos ojos que se abren en la oscuridad. Con el latido se ve de quién son
        Haciendo = "despierta";
        dir = HaciaOru;
        yield return new WaitForSeconds(0.7f);
        brilloQuiere = 1f;
        yield return EsperarLatido(2.6f);
        yield return new WaitForSeconds(0.9f);
        zona.enabled = true;
        AbrirGuardia();
        yield return SaltarA(Mathf.Clamp(p.x - HaciaOru * 2f, Izq, Der), 3.6f, 0.7f);

        int turno = 0;
        while (true)
        {
            if (MediaVida && !orbeSoltado)
            {
                orbeSoltado = true;
                OrbeCuracion.CrearEn(new Vector3(sala.Centro, Suelo + 0.6f, 0.5f));
            }

            yield return Acechar();
            int n = MediaVida ? 5 : 4;
            switch (turno % n)
            {
                case 0: yield return TajoALaCarrera(MediaVida ? 2 : 1); break;
                case 1: yield return CaerEnPicado(); break;
                case 2: yield return DesdeLaPared(); break;
                case 3: yield return GiroCargado(); break;
                default: yield return Espejo(6.5f); break;
            }
            turno++;
        }
    }

    protected void BuscarAnimadorDeOru()
    {
        foreach (Animator a in oru.GetComponentsInChildren<Animator>(true)) if (a.runtimeAnimatorController != null) { animOru = a; break; }
    }

    protected IEnumerator EsperarLatido(float limite)
    {
        LatidoCorazon c = LatidoCorazon.Actual;
        int antes = c != null ? c.Numero : 0;
        for (float t = 0f; t < limite && c != null && c.Numero == antes; t += Time.deltaTime) yield return null;
    }

    /// <summary>Se mueve a oscuras hasta ponerse a media distancia y espera el latido, para que se le vea antes de atacar.</summary>
    protected IEnumerator Acechar()
    {
        Haciendo = "acecha";
        AbrirGuardia();
        apartarse = false;
        float lado = Random.value < 0.35f ? HaciaOru : -HaciaOru, destino = oru.position.x + lado * Random.Range(7f, 9.5f);
        if (destino < Izq || destino > Der) destino = oru.position.x - lado * 8f;
        yield return CorrerA(Mathf.Clamp(destino, Izq, Der), velocidad * 0.9f, 1.5f);
        dir = HaciaOru;
        yield return EsperarLatido(1.5f);
        dir = HaciaOru;
        yield return Quieto(MediaVida ? 0.12f : 0.26f);
    }

    /// <summary>Destello de los ojos: lo que viene ahora hace daño.</summary>
    protected IEnumerator Avisar(float segundos)
    {
        brilloOjos = 3.4f;
        dir = HaciaOru;
        yield return Quieto(segundos);
    }

    protected IEnumerator TajoALaCarrera(int veces)
    {
        for (int i = 0; i < veces; i++)
        {
            Haciendo = "aviso tajo";
            yield return Avisar(i == 0 ? 0.62f : 0.4f);
            Haciendo = "tajo";
            animador.SetBool(Corriendo, true);
            float lleva = dir;
            for (float t = 0f; t < 1.1f && (oru.position.x - p.x) * lleva > 3.6f; t += Time.deltaTime)
            {
                p.x = Mathf.Clamp(p.x + lleva * velocidad * 1.2f * Time.deltaTime, Izq, Der);
                Rastro();
                yield return null;
            }
            animador.SetBool(Corriendo, false);
            yield return Golpear(TAJO, 0.22f, 0.8f, lleva * 3f, () => TocarCaja(new Vector2(p.x + dir * 2.2f, p.y + 1.6f), new Vector2(3.4f, 2.9f)));
        }
        yield return Descuido(2f);
    }

    protected IEnumerator CaerEnPicado()
    {
        Haciendo = "aviso picado";
        yield return Avisar(0.3f);
        // Sube por encima de Oru, se queda un instante en el aire y baja
        float x0 = p.x, y0 = p.y, x1 = Mathf.Clamp(oru.position.x, Izq, Der), y1 = Suelo + 7.6f;
        animador.SetBool(EnAire, true);
        yield return Durante(0.62f, t => { p.x = Mathf.Lerp(x0, Mathf.Clamp(oru.position.x, Izq, Der), Suave(t)); p.y = Mathf.Lerp(y0, y1, 1f - (1f - t) * (1f - t)); });
        x1 = p.x;
        brilloOjos = 4f;
        animador.SetBool(Picado, true);
        yield return Durante(0.34f, t => { p.y = y1 + 0.35f * Mathf.Sin(t * Mathf.PI); });
        Haciendo = "picado";
        yield return Durante(0.2f, t =>
        {
            p.y = Mathf.Lerp(y1, Suelo, t * t);
            TocarCaja(new Vector2(x1, p.y + 1f), new Vector2(2.6f, 3f));
            Rastro();
        });
        p.y = Suelo;
        TocarCaja(new Vector2(x1, Suelo + 0.7f), new Vector2(5f, 1.4f));
        Efectos.GolpeSuelo(new Vector3(x1, Suelo, 0.4f), 2.2f);
        animador.SetBool(EnAire, false);
        Haciendo = "clavado en el suelo";
        yield return Quieto(1.7f);
        animador.SetBool(Picado, false);
        yield return Descuido(0.5f);
    }

    protected IEnumerator DesdeLaPared()
    {
        Haciendo = "va a la pared";
        bool derecha = p.x > oru.position.x ? Der - p.x < 16f : Der - p.x < p.x - Izq;
        float pared = derecha ? Der + 0.35f : Izq - 0.35f, haciaPared = derecha ? 1f : -1f;
        yield return CorrerA(pared - haciaPared * 2.4f, velocidad * 1.2f, 1.4f);
        dir = haciaPared;
        float x0 = p.x;
        animador.SetBool(EnAire, true);
        yield return Durante(0.4f, t => { p.x = Mathf.Lerp(x0, pared, t); p.y = Suelo + 4.4f * (1f - (1f - t) * (1f - t)); });
        animador.SetBool(Clavado, true);
        Efectos.Clavada(new Vector3(pared + haciaPared * 0.6f, p.y + 2.5f, 0.5f), -haciaPared);
        Haciendo = "en la pared";
        yield return EsperarLatido(1.6f);
        brilloOjos = 4f;
        yield return Quieto(0.5f);

        Haciendo = "salta de la pared";
        animador.SetBool(Clavado, false);
        dir = -haciaPared;
        x0 = p.x;
        float y0 = p.y, x1 = Mathf.Clamp(oru.position.x - haciaPared * 1.5f, Izq, Der), dura = Mathf.Clamp(Mathf.Abs(x1 - x0) / 17f, 0.42f, 1.15f);
        animador.CrossFadeInFixedTime(TAJO, 0.05f);
        yield return Durante(dura, t =>
        {
            p.x = Mathf.Lerp(x0, x1, t);
            p.y = Mathf.Lerp(y0, Suelo, t * t);
            Rastro();
            TocarCaja(new Vector2(p.x + dir * 1.2f, p.y + 1.7f), new Vector2(3f, 3f));
        });
        p.y = Suelo;
        animador.SetBool(EnAire, false);
        Efectos.PolvoAterrizaje(new Vector3(p.x, Suelo, 0.5f), 16f);
        float patina = 5f;
        yield return Durante(0.3f, t => p.x = Mathf.Clamp(p.x + dir * patina * (1f - t) * Time.deltaTime, Izq, Der));
        yield return Descuido(1.9f);
    }

    protected IEnumerator GiroCargado()
    {
        Haciendo = "aviso giro";
        yield return CorrerA(Mathf.Clamp(oru.position.x - HaciaOru * 2.6f, Izq, Der), velocidad, 0.9f);
        dir = HaciaOru;
        brilloOjos = 4f;
        yield return Golpear(GIRO, 0.5f, 0.92f, 2.2f, () => TocarCaja(new Vector2(p.x, p.y + 1.7f), new Vector2(7.4f, 3.2f), 1, 12f, 6f), "giro");
        yield return Descuido(2f);
    }

    /// <summary>Hace lo mismo que Oru pero al revés, y cada vez más cerca. Si Oru ataca, él también, un poco más tarde.</summary>
    protected IEnumerator Espejo(float segundos)
    {
        Haciendo = "espejo";
        AbrirGuardia();
        float eje = sala.Centro, desde = p.x, ataca = -1f;
        bool atacaba = false;
        for (float t = 0f; t < segundos && !apartarse; t += Time.deltaTime)
        {
            eje = Mathf.MoveTowards(eje, oru.position.x, Time.deltaTime * 1.5f);
            float x = Mathf.Clamp(2f * eje - oru.position.x, Izq, Der), k = Suave(t / 0.7f);
            if (Mathf.Abs(x - oru.position.x) < 2.6f) x = oru.position.x + (x < oru.position.x ? -2.6f : 2.6f);
            p.x = Mathf.Lerp(desde, Mathf.Clamp(x, Izq, Der), k);
            p.y = Mathf.Lerp(Suelo, Mathf.Max(Suelo, colOru.bounds.min.y), k);
            dir = HaciaOru;
            bool corre = movOru.QuiereMoverse, aire = !saltoOru.EstaEnSuelo;
            animador.SetBool(Corriendo, (corre || k < 1f) && !aire);
            animador.SetBool(EnAire, aire && k >= 1f);

            AnimatorStateInfo i = animOru.GetCurrentAnimatorStateInfo(0);
            bool ahora = i.IsName(TAJO) || i.IsName(GIRO);
            if (ahora && !atacaba && ataca < 0f) ataca = Time.time + 0.42f;
            atacaba = ahora;
            if (ataca > 0f && Time.time > ataca)
            {
                ataca = -1f;
                brilloOjos = 3.4f;
                animador.SetBool(Corriendo, false);
                p.y = Suelo;
                yield return Golpear(TAJO, 0.22f, 0.8f, 1.5f, () => TocarCaja(new Vector2(p.x + dir * 2.4f, p.y + 2f), new Vector2(4.2f, 3.8f)), "espejo");
                desde = p.x;
                t = Mathf.Max(t, 0.75f);
            }
            yield return null;
        }
        animador.SetBool(Corriendo, false);
        animador.SetBool(EnAire, false);
        if (p.y > Suelo + 0.05f) { float y0 = p.y; yield return Durante(0.25f, t => p.y = Mathf.Lerp(y0, Suelo, t * t)); }
        p.y = Suelo;
        yield return Apartarse();
    }

    // ---------------------------------------------------------------- Movimientos

    protected IEnumerator Golpear(string estado, float ini, float fin, float avanza, System.Action da, string nombre = "tajo")
    {
        Haciendo = nombre;
        animador.CrossFadeInFixedTime(estado, 0.05f, 0, 0f);
        float t = 0f;
        while (!animador.GetCurrentAnimatorStateInfo(0).IsName(estado) && t < 0.3f) { t += Time.deltaTime; yield return null; }
        while (t < 3f)
        {
            AnimatorStateInfo i = animador.GetCurrentAnimatorStateInfo(0);
            if (!i.IsName(estado) || i.normalizedTime > 0.95f) break;
            if (i.normalizedTime > ini && i.normalizedTime < fin)
            {
                da();
                p.x = Mathf.Clamp(p.x + avanza * Time.deltaTime, Izq, Der);
            }
            t += Time.deltaTime;
            yield return null;
        }
    }

    protected IEnumerator CorrerA(float x, float vel, float limite)
    {
        animador.SetBool(Corriendo, true);
        for (float t = 0f; t < limite && Mathf.Abs(x - p.x) > 0.15f; t += Time.deltaTime)
        {
            dir = Mathf.Sign(x - p.x);
            p.x = Mathf.MoveTowards(p.x, x, vel * Time.deltaTime);
            yield return null;
        }
        animador.SetBool(Corriendo, false);
    }

    protected IEnumerator SaltarA(float x, float sube, float dura)
    {
        float x0 = p.x, y0 = p.y;
        animador.SetBool(EnAire, true);
        yield return Durante(dura, t =>
        {
            p.x = Mathf.Lerp(x0, x, t);
            p.y = Mathf.Lerp(y0, Suelo, t) + 4f * sube * t * (1f - t);
        });
        p.y = Suelo;
        animador.SetBool(EnAire, false);
        Efectos.PolvoAterrizaje(new Vector3(p.x, Suelo, 0.5f), 13f);
    }

    protected IEnumerator Quieto(float segundos)
    {
        for (float t = 0f; t < segundos; t += Time.deltaTime) yield return null;
    }

    /// <summary>Se queda recuperando el aliento: el momento de darle.</summary>
    protected IEnumerator Descuido(float segundos)
    {
        Haciendo = "descuido";
        for (float t = 0f; t < segundos && !apartarse; t += Time.deltaTime) yield return null;
        if (apartarse) yield return Apartarse();
    }

    protected IEnumerator Apartarse()
    {
        Haciendo = "se aparta";
        apartarse = false;
        float lado = -HaciaOru, x = p.x + lado * 7f;
        if (x < Izq || x > Der) x = p.x - lado * 9f;
        dir = HaciaOru;
        yield return SaltarA(Mathf.Clamp(x, Izq, Der), 3.2f, 0.55f);
    }

    protected override void AlHerir(int cantidad)
    {
        Efectos.Salpicar(new Vector3(p.x, p.y + 2.4f, 0.2f), new Color(0.85f, 0.35f, 1f), 9, 5f, 0.2f, true);
        if (Harto) apartarse = true;
    }

    protected override void AlParar()
    {
        apartarse = true;
    }

    protected void Rastro()
    {
        if (Random.value < Time.deltaTime * 60f) Efectos.Salpicar(new Vector3(p.x - dir * 0.6f, p.y + Random.Range(1f, 3.6f), 0.8f), new Color(0.75f, 0.2f, 0.9f), 1, 0.8f, 0.2f, true);
    }

    // ---------------------------------------------------------------- Final

    /// <summary>La cáscara de Oru se enciende, él la reconoce, y se va por donde no se puede seguir.</summary>
    protected override IEnumerator Caer()
    {
        Haciendo = "reconoce";
        zona.enabled = false;
        foreach (int b in new[] { Corriendo, Clavado, Picado }) animador.SetBool(b, false);
        float y0 = p.y;
        yield return Durante(0.3f, t => p.y = Mathf.Lerp(y0, Suelo, t * t));
        animador.SetBool(EnAire, false);
        vidaOru.Proteger(8f);
        dir = -HaciaOru;
        yield return SaltarA(Mathf.Clamp(p.x + dir * 4f, Izq + 2f, Der - 2f), 1.8f, 0.45f);
        dir = HaciaOru;
        brilloQuiere = 0.35f;
        yield return new WaitForSeconds(0.6f);

        // Se encienden los dos a la vez: sus ojos pasan del magenta al ámbar de Oru
        yield return EsperarLatido(2.6f);
        Color antes = colorOjos, ambar = new Color(1.9f, 0.85f, 0.18f);
        yield return Durante(1.6f, t =>
        {
            descubierto = Suave(t * 2f);
            colorOjos = Color.Lerp(antes, ambar, Suave(t));
            brilloQuiere = Mathf.Lerp(0.35f, 1.2f, t);
        });
        yield return new WaitForSeconds(1.1f);

        // Da la espalda y se marcha trepando por la pared más lejana
        bool derecha = HaciaOru < 0f;
        if (derecha ? Der - p.x < 3f : p.x - Izq < 3f) derecha = !derecha;
        float pared = derecha ? Der + 0.35f : Izq - 0.35f, s = derecha ? 1f : -1f;
        yield return CorrerA(pared - s * 2.4f, velocidad * 0.85f, 4f);
        dir = s;
        float x0 = p.x;
        animador.SetBool(EnAire, true);
        yield return Durante(0.4f, t => { p.x = Mathf.Lerp(x0, pared, t); p.y = Suelo + 4.6f * (1f - (1f - t) * (1f - t)); });
        animador.SetBool(Clavado, true);
        Efectos.Clavada(new Vector3(pared + s * 0.6f, p.y + 2.5f, 0.5f), -s);
        yield return new WaitForSeconds(0.45f);
        dir = -s;
        yield return new WaitForSeconds(0.55f);
        dir = s;
        animador.SetBool(Clavado, false);
        y0 = p.y;
        yield return Durante(0.75f, t => { p.y = Mathf.Lerp(y0, sala.maximo.y + 4f, t * (1.6f - 0.6f * t)); descubierto = 1f - t; });
        modelo.gameObject.SetActive(false);
        luzOjos.enabled = false;
    }

    // ---------------------------------------------------------------- Colocar

    void Colocar(float k)
    {
        transform.position = new Vector3(p.x, p.y, z);
        modelo.localRotation = Quaternion.Slerp(modelo.localRotation, Quaternion.Euler(0f, dir > 0f ? 90f : -90f, 0f), k);
    }

    void PonerOjos()
    {
        foreach (Renderer r in ojos)
        {
            r.GetPropertyBlock(bloque);
            bloque.SetFloat(Brillo, brilloOjos);
            bloque.SetVector(Luz, colorOjos);
            r.SetPropertyBlock(bloque);
        }
        luzOjos.color = new Color(colorOjos.r, colorOjos.g, colorOjos.b) / 1.8f;
        luzOjos.intensity = brilloOjos * 2f;
    }

    protected virtual void LateUpdate()
    {
        if (!modelo.gameObject.activeSelf) return;
        if (zona.enabled) z = Mathf.MoveTowards(z, profundidad, Time.deltaTime * 3f);
        Colocar(1f - Mathf.Exp(-Time.deltaTime * 16f));
        brilloOjos = Mathf.Lerp(brilloOjos, brilloQuiere, 1f - Mathf.Exp(-Time.deltaTime * 5f));
        PonerOjos();
        PonerEnTodos(Descubierto, descubierto);
        luzOjos.transform.position = ojos[0].transform.position + new Vector3(dir * 1.5f, -0.4f, -1.2f);
    }
}
