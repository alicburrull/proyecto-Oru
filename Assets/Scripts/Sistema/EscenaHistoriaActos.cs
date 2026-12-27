using System.Collections;
using UnityEngine;

// Qué pasa en cada escena muda. Los nombres entre comillas son objetos de la escena Historia_N.
public partial class EscenaHistoria
{
    private static readonly Color Ambar = new Color(1f, 0.78f, 0.42f), Violeta = new Color(0.72f, 0.45f, 1f), Tierra = new Color(0.80f, 0.66f, 0.46f);

    IEnumerator Acto(int n)
    {
        switch (n)
        {
            case 1: return Despierta();
            case 3: return SaleDelGusano();
            case 4: return DosHuevos();
            case 5: return LlegaElOlvido();
            case 6: return DelMismoNido();
            case 7: return AbreElOjo();
            case 8: return Amanece();
            default: return Aclarar(1f);
        }
    }

    IEnumerator Latir(string huevo, string luz, float base_, float fuerza)
    {
        Transform h = C(huevo);
        Vector3 e = h.localScale;
        yield return Durante(0.55f, t =>
        {
            float g = Mathf.Exp(-Mathf.Pow((t - 0.18f) / 0.10f, 2f)) + 0.6f * Mathf.Exp(-Mathf.Pow((t - 0.48f) / 0.10f, 2f));
            h.localScale = e * (1f + 0.045f * g);
            Luz(luz, base_ + fuerza * g);
            Pintar(h, Brillo, 1.2f + 3f * g);
        });
        h.localScale = e;
    }

    /// <summary>Capítulo 1. Un nido vacío y un huevo que late. Nadie lo espera al salir.</summary>
    IEnumerator Despierta()
    {
        Vector3 nido = new Vector3(0f, 1.2f, 1.2f);
        Ver("Oru", false);
        Ver("HuevoRoto", false);
        Encuadre(new Vector3(2.6f, 4.2f, -8.5f), nido + new Vector3(0.6f, 0.5f, 0f), 40f);
        Mover(new Vector3(0.6f, 2.6f, -5.6f), nido + new Vector3(0f, 0.25f, 0f), 34f, 7f);
        StartCoroutine(Aclarar(1.8f));
        yield return Espera(1.6f);
        yield return Latir("Huevo", "LuzHuevo", 4f, 16f);
        yield return Espera(1.1f);
        yield return Latir("Huevo", "LuzHuevo", 4f, 20f);
        yield return Espera(0.7f);
        yield return Latir("Huevo", "LuzHuevo", 5f, 26f);
        yield return Espera(0.25f);
        // Se mueve por dentro, cada vez más
        Transform h = C("Huevo");
        for (int i = 0; i < 3; i++)
        {
            float s = i % 2 == 0 ? 1f : -1f, f = 7f + 5f * i;
            yield return Durante(0.42f, t => h.localRotation = Quaternion.Euler(0f, 0f, s * f * Mathf.Sin(t * Mathf.PI * 2f) * (1f - t)));
            Chispas(h.position + Vector3.up * 1.2f, Ambar, 5 + 3 * i, 2.4f, 0.14f);
            temblor = 0.18f + 0.1f * i;
            yield return Espera(0.34f - 0.08f * i);
        }
        yield return Durante(0.45f, t => { Luz("LuzHuevo", 6f + 90f * t * t); Pintar(h, Brillo, 2f + 9f * t * t); h.localScale *= 1f + 0.12f * Time.deltaTime; });
        Ver("Huevo", false);
        Ver("HuevoRoto", true);
        Ver("Oru", true);
        temblor = 0.6f;
        Chispas(nido + Vector3.up * 0.8f, Ambar, 60, 9f, 0.3f);
        Efectos.Rotura(nido + Vector3.up, 1f);
        Actor oru = new Actor(this, "Oru", 0f);
        Transform o = oru.t;
        Vector3 e = o.localScale;
        StartCoroutine(Durante(0.35f, t => o.localScale = e * Mathf.Lerp(0.35f, 1f, Suave(t))));
        Mover(new Vector3(0.4f, 2.9f, -8.2f), nido + new Vector3(0.2f, 0.6f, 0f), 38f, 2.6f);
        yield return Durante(1.2f, t => Luz("LuzHuevo", Mathf.Lerp(90f, 7f, Suave(t * 1.6f))));
        // Busca a los demás
        oru.Mirar(-1f);
        yield return Espera(1.1f);
        oru.Mirar(1f);
        yield return Espera(0.9f);
        // Por un momento los ve como estaban
        Vector3 c = new Vector3(0f, 1.8f, 1.5f);
        Mover(new Vector3(0.2f, 3.3f, -11.2f), nido + new Vector3(0.2f, 0.9f, 0f), 42f, 2.2f);
        yield return Durante(1.6f, t => { Abrir(c, 9f * Suave(t)); Luz("LuzEco", 11f * Suave(t)); });
        oru.Mirar(-1f);
        yield return Espera(2.0f);
        yield return Durante(1.1f, t => { Abrir(c, 9f * (1f - Suave(t))); Luz("LuzEco", 11f * (1f - Suave(t))); });
        Abrir(c, 0f);
        yield return Espera(0.9f);
        // Y se pone en marcha
        oru.Mirar(1f);
        yield return Espera(0.4f);
        yield return oru.Saltar(new Vector3(4.6f, 0f, 0.4f), 1.6f, 0.62f);
        yield return Espera(0.15f);
        StartCoroutine(oru.Andar(16f, 4.6f));
        Mover(new Vector3(3.6f, 3.0f, -11f), new Vector3(4.4f, 1.6f, 0.5f), 42f, 2.4f);
        yield return Espera(1.3f);
        yield return Oscurecer(1.1f);
    }

    /// <summary>Capítulo 3. El Penúltimo sale solo del agujero del gusano, ve caer la luz de Oru y la sigue.</summary>
    IEnumerator SaleDelGusano()
    {
        Actor el = new Actor(this, "Penultimo", 1f);
        el.t.position = new Vector3(-6.2f, 0.05f, 0.5f);
        StartCoroutine(el.Tumbarse(1f, 1f, 0.1f));
        Luz("LuzPenultimo", 0f);
        Luz("LuzOru", 0f);
        Encuadre(new Vector3(-8.2f, 2.4f, -9.4f), new Vector3(-6.2f, 1.7f, 0.5f), 38f);
        Mover(new Vector3(-6.4f, 2.4f, -10.4f), new Vector3(-5.2f, 2.0f, 0.5f), 39f, 6f);
        StartCoroutine(Aclarar(1.6f));
        yield return Espera(1.4f);
        // Su cáscara vuelve a encenderse, a trompicones
        for (int i = 0; i < 3; i++)
        {
            float f = 3f + 4f * i;
            yield return Durante(0.5f, t => Luz("LuzPenultimo", f * Mathf.Sin(t * Mathf.PI)));
            yield return Espera(0.22f);
        }
        StartCoroutine(Durante(1.6f, t => Luz("LuzPenultimo", 9f * Suave(t))));
        yield return el.Tumbarse(1f, 0f, 1.7f);
        yield return Espera(0.7f);
        el.Mirar(-1f);
        yield return Espera(1.0f);
        el.Mirar(1f);
        // Una luz baja a lo lejos
        Mover(new Vector3(0.6f, 3.2f, -12.6f), new Vector3(2.0f, 2.7f, 1f), 45f, 2.8f);
        Actor oru = new Actor(this, "Oru", 1f);
        oru.Aire(true);
        Transform l = oru.t;
        Vector3 a = new Vector3(7.4f, 12f, 2.2f), b = new Vector3(8.2f, 0f, 2.2f);
        yield return Durante(3.0f, t =>
        {
            l.position = Vector3.Lerp(a, b, 1f - (1f - t) * (1f - t)) + new Vector3(0.6f * Mathf.Sin(t * 7f), 0f, 0f);
            Luz("LuzOru", 26f * Suave(t * 3f));
            if (Random.value < Time.deltaTime * 14f) Chispas(l.position + Vector3.up + Random.insideUnitSphere * 0.5f, Ambar, 1, 0.8f, 0.14f);
        });
        oru.Aire(false);
        yield return el.Andar(-1.6f, 2.2f);
        yield return Espera(1.0f);
        // Oru se aleja: la luz se va por la derecha y queda la suya, violeta
        StartCoroutine(oru.Andar(20f, 3.6f));
        yield return Espera(2.1f);
        el.Mirar(0f);
        Mover(new Vector3(-1.4f, 2.4f, -8.4f), new Vector3(-1.5f, 2.0f, 0.5f), 37f, 2.2f);
        yield return Espera(2.2f);
        StartCoroutine(Durante(0.8f, t => Luz("LuzPenultimo", 9f + 9f * Mathf.Sin(t * Mathf.PI))));
        yield return Espera(0.8f);
        Mover(new Vector3(0.4f, 2.6f, -9.4f), new Vector3(1.4f, 1.7f, 0.5f), 42f, 2f);
        StartCoroutine(el.Andar(14f, 3.0f));
        yield return Espera(1.6f);
        yield return Oscurecer(1.2f);
    }

    /// <summary>Capítulo 4. Antes de todo: dos huevos. El primero en salir se queda guardando el otro, hasta que llega el gusano.</summary>
    IEnumerator DosHuevos()
    {
        EfectoPantalla p = EfectoPantalla.Asegurar();
        p.velo = new Color(1f, 0.74f, 0.40f, 0.045f);
        Ver("Penultimo", false);
        Ver("HuevoRoto", false);
        Gusano g = new Gusano(this);
        g.Poner(new Vector3(-22f, -14f, 4f), Vector3.down);
        Vector3 nido = new Vector3(0f, 1.2f, 1.2f);
        Encuadre(new Vector3(-1.4f, 3.4f, -9.4f), nido + new Vector3(0f, 0.6f, 0f), 38f);
        Mover(new Vector3(-0.3f, 2.7f, -7.2f), nido + new Vector3(0f, 0.45f, 0f), 36f, 6f);
        StartCoroutine(Aclarar(1.8f));
        yield return Espera(1.6f);
        StartCoroutine(Latir("HuevoOru", "LuzOru", 5f, 12f));
        yield return Latir("HuevoEl", "LuzEl", 5f, 12f);
        yield return Espera(0.7f);
        Transform h = C("HuevoEl");
        for (int i = 0; i < 2; i++)
        {
            float f = 9f + 6f * i;
            yield return Durante(0.42f, t => h.localRotation = Quaternion.Euler(0f, 0f, f * Mathf.Sin(t * Mathf.PI * 2f) * (1f - t)));
            yield return Espera(0.26f);
        }
        // Sale el primero
        Ver("HuevoEl", false);
        Ver("HuevoRoto", true);
        Ver("Penultimo", true);
        temblor = 0.4f;
        Chispas(h.position + Vector3.up * 0.9f, Violeta, 40, 7f, 0.26f);
        Luz("LuzEl", 0f);
        Actor el = new Actor(this, "Penultimo", 0f);
        Vector3 e = el.t.localScale;
        StartCoroutine(Durante(0.35f, t => el.t.localScale = e * Mathf.Lerp(0.3f, 1f, Suave(t))));
        yield return Espera(1.0f);
        el.Mirar(1f);
        yield return Espera(0.9f);
        yield return el.Andar(C("HuevoOru").position.x - 0.95f, 1.2f);
        StartCoroutine(Latir("HuevoOru", "LuzOru", 5f, 18f));
        yield return Espera(1.0f);
        // Pasan los días y ahí sigue
        Light sol = RenderSettings.sun;
        float s0 = sol.intensity;
        Color c0 = sol.color;
        Mover(new Vector3(0.4f, 2.5f, -7.6f), nido + new Vector3(0.3f, 0.5f, 0f), 37f, 4.4f);
        float mira = 1f;
        yield return Durante(4.2f, t =>
        {
            float d = 0.5f + 0.5f * Mathf.Cos(t * Mathf.PI * 6f);
            sol.intensity = s0 * Mathf.Lerp(0.16f, 1.5f, d);
            sol.color = Color.Lerp(new Color(0.42f, 0.56f, 1f), new Color(1f, 0.88f, 0.66f), d);
            float quiere = Mathf.Sin(t * Mathf.PI * 6f) > 0f ? 1f : -1f;
            if (quiere != mira) { mira = quiere; el.Mirar(mira); }
        });
        sol.intensity = s0;
        sol.color = c0;
        el.Mirar(1f);
        yield return Latir("HuevoOru", "LuzOru", 5f, 18f);
        // Tiembla la tierra
        StartCoroutine(Durante(1.7f, t => { temblor = Mathf.Max(temblor, 0.25f + 0.35f * t); if (Random.value < Time.deltaTime * 40f) Efectos.Salpicar(new Vector3(Random.Range(-9f, 8f), 7f, Random.Range(0f, 3f)), Tierra, 2, 1.5f, 0.18f); }));
        yield return Espera(0.5f);
        el.Mirar(-1f);
        Mover(new Vector3(-2.4f, 2.9f, -10.4f), new Vector3(-2.7f, 2.4f, 1.0f), 45f, 1.3f);
        yield return Espera(1.1f);
        Efectos.Rotura(new Vector3(-10.5f, 0.4f, 3f), 2.8f);
        Efectos.Salpicar(new Vector3(-10.5f, 0.4f, 2f), Tierra, 50, 11f, 0.4f);
        temblor = 1f;
        Vector3 cp = el.t.position;
        // El más pequeño se pone delante
        StartCoroutine(el.Saltar(new Vector3(-3.6f, 0f, 0.7f), 0.9f, 0.5f));
        g.Poner(new Vector3(-10.5f, -8f, 4f), Vector3.down);
        g.boca = 0.1f;
        yield return g.Seguir(15f, t => g.boca = Suave(t * 1.4f - 0.3f), new Vector3(-10.5f, -8f, 4f), new Vector3(-10.5f, 1f, 3.6f), new Vector3(-10f, 6.2f, 2.8f), new Vector3(-8.2f, 7.4f, 2f), new Vector3(-7.4f, 6.4f, 1.4f));
        el.Mirar(-1f);
        yield return Durante(0.7f, t => { temblor = 0.3f; g.boca = 1f; });
        bool mordido = false;
        StartCoroutine(Latir("HuevoOru", "LuzOru", 5f, 30f));
        yield return g.Seguir(26f, t =>
        {
            if (!mordido && g.pc.x > -4.6f)
            {
                mordido = true;
                temblor = 0.9f;
                Chispas(el.Pecho, Violeta, 46, 9f, 0.3f);
                StartCoroutine(Durante(0.35f, k => p.velo = Color.Lerp(new Color(1f, 0.2f, 0.12f, 0.55f), new Color(1f, 0.74f, 0.40f, 0.045f), k)));
            }
            if (mordido) { g.boca = Mathf.MoveTowards(g.boca, 0.05f, Time.deltaTime * 5f); el.t.position = g.pc + g.dir * 0.8f + Vector3.down * 0.6f; }
        }, new Vector3(-7.4f, 6.4f, 1.4f), new Vector3(-5.4f, 2.6f, 0.9f), new Vector3(-3.4f, 1.2f, 0.7f), new Vector3(-0.6f, 4.8f, -1.2f), new Vector3(4.6f, 8.6f, 0.6f), new Vector3(9.4f, 5.4f, 3f), new Vector3(10.6f, -2f, 4f), new Vector3(10.6f, -9f, 4f));
        Ver("Penultimo", false);
        Efectos.Rotura(new Vector3(10.6f, 0.4f, 3f), 2.8f);
        Efectos.Salpicar(new Vector3(10.6f, 0.4f, 2f), Tierra, 40, 9f, 0.4f);
        yield return g.Seguir(24f, null, new Vector3(10.6f, -9f, 4f), new Vector3(10.6f, -26f, 4f), new Vector3(10.6f, -42f, 4f));
        // Y el otro se queda solo
        Mover(new Vector3(0.7f, 2.2f, -5.6f), C("HuevoOru").position + Vector3.up * 0.7f, 34f, 3f);
        yield return Espera(1.5f);
        yield return Latir("HuevoOru", "LuzOru", 4f, 14f);
        yield return Espera(0.9f);
        yield return Latir("HuevoOru", "LuzOru", 3f, 9f);
        yield return Oscurecer(1.4f);
    }

    /// <summary>Capítulo 5. El Penúltimo se para ante el dibujo de los dos huevos. Llega El Olvido y le quita hasta el color.</summary>
    IEnumerator LlegaElOlvido()
    {
        EfectoPantalla p = EfectoPantalla.Asegurar();
        p.gris = 1f;
        Actor el = new Actor(this, "Penultimo", 1f);
        el.t.position = new Vector3(-11f, 0f, 0.5f);
        p.Seguir(el.t);
        Transform o = C("Olvido");
        Vector3 fuera = new Vector3(-5.2f, -9.5f, 3.2f), dentro = new Vector3(-4.6f, -0.2f, 2.6f);
        o.position = fuera;
        o.gameObject.SetActive(false);
        Abrir(new Vector3(0f, 2f, 1f), 40f);
        p.radioColor = 40f;
        Encuadre(new Vector3(-5.6f, 2.8f, -10.4f), new Vector3(-4.4f, 1.9f, 0.6f), 42f);
        StartCoroutine(Aclarar(1.8f));
        Mover(new Vector3(-0.6f, 2.6f, -9f), new Vector3(0.2f, 1.7f, 0.8f), 40f, 4.8f);
        yield return Espera(0.6f);
        yield return el.Andar(-1.7f, 2.4f);
        yield return Espera(0.5f);
        // Se reconoce en el dibujo
        el.Mirar(1.45f);
        Mover(new Vector3(-0.1f, 2.4f, -6.6f), new Vector3(0.5f, 1.7f, 1f), 38f, 2.4f);
        yield return Durante(1.6f, t => { Luz("LuzMural", 4f + 16f * Suave(t)); });
        yield return Espera(1.2f);
        // Detrás se levanta algo
        o.gameObject.SetActive(true);
        Mover(new Vector3(-1.4f, 3.6f, -12.4f), new Vector3(-1.2f, 3.1f, 1f), 46f, 2.4f);
        Vector3 centro() => el.Pecho;
        yield return Durante(2.6f, t =>
        {
            o.position = Vector3.Lerp(fuera, dentro, Suave(t));
            o.rotation = Quaternion.Euler(0f, 0f, 2f * Mathf.Sin(Time.time * 1.7f));
            p.radioColor = Mathf.Lerp(40f, 9f, Suave(t));
            Abrir(centro(), p.radioColor);
            temblor = Mathf.Max(temblor, 0.16f);
            if (Random.value < Time.deltaTime * 30f) Efectos.Salpicar(o.position + new Vector3(Random.Range(-3f, 3f), Random.Range(0f, 6f), -1f), new Color(0.7f, 0.7f, 0.74f), 2, 1.8f, 0.22f);
        });
        el.Mirar(-1f);
        yield return Espera(0.7f);
        // Quiere seguir viendo el dibujo, y el dibujo se borra
        el.Mirar(1f);
        StartCoroutine(el.Andar(-0.9f, 1.0f));
        yield return Durante(3.0f, t =>
        {
            p.radioColor = Mathf.Lerp(9f, 1.3f, Suave(t));
            Abrir(centro(), Mathf.Lerp(9f, 0f, Suave(t * 1.1f)));
            Luz("LuzMural", 20f * (1f - Suave(t)));
            o.position = Vector3.Lerp(dentro, dentro + new Vector3(1.6f, 0f, -0.4f), Suave(t));
        });
        Abrir(centro(), 0f);
        el.Mirar(0f);
        Mover(new Vector3(-0.9f, 2.3f, -7.4f), new Vector3(-0.9f, 1.95f, 0.5f), 36f, 2.6f);
        yield return Espera(1.5f);
        // Se le apaga la cáscara y se queda quieto, como las estatuas del pueblo
        yield return Durante(1.6f, t => { p.radioColor = Mathf.Lerp(1.3f, 0f, t); Luz("LuzPenultimo", 8f * (1f - t)); });
        el.Quieto(true);
        yield return Espera(1.0f);
        Vector3 q0 = o.position, q1 = el.t.position + new Vector3(-0.1f, -0.3f, 0.2f);
        yield return Durante(1.6f, t => { o.position = Vector3.Lerp(q0, q1, Suave(t)); p.velo = new Color(0.62f, 0.62f, 0.66f, 0.7f * Suave(t * 1.3f - 0.3f)); });
        yield return Oscurecer(1.1f);
    }

    /// <summary>Capítulo 6. Con el color de vuelta los dos recuerdan lo mismo: son del mismo nido.</summary>
    IEnumerator DelMismoNido()
    {
        Actor oru = new Actor(this, "Oru", 1f), el = new Actor(this, "Penultimo", -1f);
        Ver("Pequeno", false);
        Ver("TrozoOru", false);
        Ver("TrozoEl", false);
        Encuadre(new Vector3(0f, 2.6f, -9.6f), new Vector3(0f, 1.6f, 0.5f), 40f);
        Mover(new Vector3(0f, 2.3f, -7.6f), new Vector3(0f, 1.5f, 0.5f), 38f, 4f);
        StartCoroutine(Aclarar(1.6f));
        yield return Espera(2.2f);
        // Oru saca su trozo de cáscara; El Penúltimo, el suyo
        Transform a = C("TrozoOru"), b = C("TrozoEl");
        Vector3 pa = oru.Pecho + new Vector3(0.5f, 0.1f, -0.4f), pb = el.Pecho + new Vector3(-0.5f, 0.1f, -0.4f), c = new Vector3(0f, 2.5f, 0.2f);
        a.position = pa;
        b.position = pb;
        Ver("TrozoOru", true);
        Chispas(pa, Ambar, 14, 3f, 0.2f);
        yield return Durante(0.9f, t => { a.position = Vector3.Lerp(pa, pa + new Vector3(0.7f, 0.7f, 0f), Suave(t)); a.localScale = Vector3.one * 0.62f * Suave(t * 2f); a.Rotate(0f, 80f * Time.deltaTime, 0f); });
        yield return Espera(0.8f);
        Ver("TrozoEl", true);
        Chispas(pb, Violeta, 14, 3f, 0.2f);
        yield return Durante(0.9f, t => { b.position = Vector3.Lerp(pb, pb + new Vector3(-0.7f, 0.7f, 0f), Suave(t)); b.localScale = Vector3.one * 0.62f * Suave(t * 2f); b.Rotate(0f, -80f * Time.deltaTime, 0f); });
        yield return Espera(0.4f);
        // Encajan
        Vector3 a0 = a.position, b0 = b.position;
        Quaternion ra = a.rotation, rb = b.rotation;
        yield return Durante(1.0f, t =>
        {
            a.position = Vector3.Lerp(a0, c + new Vector3(-0.10f, 0f, 0f), t * t);
            b.position = Vector3.Lerp(b0, c + new Vector3(0.10f, 0f, 0f), t * t);
            a.rotation = Quaternion.Slerp(ra, Quaternion.identity, t);
            b.rotation = Quaternion.Slerp(rb, Quaternion.Euler(0f, 180f, 0f), t);
        });
        temblor = 0.35f;
        Chispas(c, Ambar, 40, 8f, 0.28f);
        Chispas(c, Violeta, 30, 7f, 0.26f);
        // El recuerdo de los dos huevos, con el pequeño haciendo guardia
        Ver("Pequeno", true);
        Actor chico = new Actor(this, "Pequeno", 1f);
        Vector3 m = new Vector3(0f, 1.6f, 2.4f);
        Mover(new Vector3(0f, 2.6f, -10.2f), new Vector3(0f, 2.0f, 1.2f), 40f, 2.4f);
        Vector3 e = chico.t.localScale;
        yield return Durante(1.8f, t => { Abrir(m, 4.6f * Suave(t)); chico.t.localScale = e * Suave(t * 2f - 0.8f); Luz("LuzEco", 24f * Suave(t)); });
        oru.Mirar(1.35f);
        el.Mirar(-1.35f);
        yield return Espera(1.2f);
        chico.Mirar(-1f);
        yield return Espera(0.9f);
        chico.Mirar(1f);
        yield return Espera(1.1f);
        yield return Durante(1.2f, t => { Abrir(m, 4.6f * (1f - Suave(t))); chico.t.localScale = e * (1f - Suave(t * 2f)); Luz("LuzEco", 24f * (1f - Suave(t))); });
        Abrir(m, 0f);
        Ver("Pequeno", false);
        oru.Mirar(1f);
        el.Mirar(-1f);
        yield return Espera(0.9f);
        // Cada uno recoge su mitad y se van juntos
        a0 = a.position;
        b0 = b.position;
        yield return Durante(0.7f, t => { a.position = Vector3.Lerp(a0, oru.Pecho, t * t); b.position = Vector3.Lerp(b0, el.Pecho, t * t); a.localScale = b.localScale = Vector3.one * 0.62f * (1f - 0.8f * t); });
        Ver("TrozoOru", false);
        Ver("TrozoEl", false);
        Luz("LuzPenultimo", 12f);
        Chispas(el.Pecho, Ambar, 20, 4f, 0.22f);
        yield return Espera(0.8f);
        el.Mirar(1f);
        yield return Espera(0.5f);
        Mover(new Vector3(2.4f, 2.6f, -10.4f), new Vector3(3.2f, 1.8f, 0.5f), 42f, 2.6f);
        StartCoroutine(el.Andar(18f, 3.6f));
        yield return Espera(0.35f);
        StartCoroutine(oru.Andar(18f, 3.8f));
        yield return Espera(1.7f);
        yield return Oscurecer(1.2f);
    }

    /// <summary>Capítulo 7. Con el corazón latiendo, la colina abre un ojo. El gusano también se despierta.</summary>
    IEnumerator AbreElOjo()
    {
        Actor oru = new Actor(this, "Oru", 1f), el = new Actor(this, "Penultimo", 1f);
        oru.t.position = new Vector3(-12f, 0f, 0.4f);
        el.t.position = new Vector3(-13.6f, 0f, 0.9f);
        Transform arriba = C("ParpadoArriba"), abajo = C("ParpadoAbajo"), pupila = C("Pupila"), ojo = C("Ojo");
        Vector3 co = ojo.position;
        Quaternion ojo0 = ojo.rotation, pupila0 = pupila.rotation;
        float radio = 2.42f * 0.98f * ojo.lossyScale.x, abierto = 0f;
        Vector2 mirada = Vector2.zero;
        // El ojo gira entero, con la pupila pegada. Al cerrarse, la pupila se hunde para no asomar por el párpado.
        System.Action coloca = () =>
        {
            Quaternion q = Quaternion.Euler(mirada.y * 14f, -mirada.x * 14f, 0f);
            ojo.rotation = q * ojo0;
            pupila.rotation = q * pupila0;
            pupila.position = co + q * Vector3.back * radio * Mathf.Lerp(0.84f, 1f, abierto * 6f);
        };
        System.Action<float> abre = k => { abierto = k; arriba.localRotation = Quaternion.Euler(Mathf.Lerp(4f, 62f, k), 0f, 0f); abajo.localRotation = Quaternion.Euler(Mathf.Lerp(-2f, -34f, k), 0f, 0f); coloca(); };
        abre(0f);
        Gusano g = new Gusano(this);
        g.Poner(new Vector3(24f, -14f, 9f), Vector3.down);
        Luz("LuzOjo", 0f);
        System.Action<float, float> mira = (x, y) => { mirada = new Vector2(x, y); coloca(); };
        Encuadre(new Vector3(-7f, 2.4f, -11f), new Vector3(-6.4f, 2.2f, 0.6f), 42f);
        StartCoroutine(Aclarar(1.4f));
        StartCoroutine(oru.Andar(-3.4f, 3.4f));
        StartCoroutine(el.Andar(-5.0f, 3.4f));
        Mover(new Vector3(-2.6f, 2.6f, -12f), new Vector3(-1.6f, 2.6f, 1f), 44f, 2.8f);
        yield return Espera(2.9f);
        // Un latido que se siente en el suelo
        for (int i = 0; i < 2; i++)
        {
            temblor = 0.4f + 0.15f * i;
            for (int k = 0; k < 16; k++) Efectos.Salpicar(new Vector3(-8f + k, 0.1f, 0.8f), new Color(0.6f, 0.86f, 0.36f), 2, 2.4f, 0.16f);
            oru.Mirar(i == 0 ? -1f : 1f);
            yield return Espera(0.95f);
        }
        // Se abre
        Mover(new Vector3(-0.4f, 3.4f, -14.5f), new Vector3(1.4f, 4.0f, 2f), 46f, 2.6f);
        yield return Durante(0.9f, t => { abre(0.16f * Suave(t)); Luz("LuzOjo", 10f * t); temblor = 0.3f; });
        yield return Espera(0.4f);
        yield return Durante(1.8f, t =>
        {
            abre(Mathf.Lerp(0.16f, 1f, Suave(t)));
            Luz("LuzOjo", Mathf.Lerp(10f, 60f, Suave(t)));
            temblor = 0.45f * (1f - t);
            if (Random.value < Time.deltaTime * 46f) Efectos.Salpicar(co + new Vector3(Random.Range(-3f, 3f), Random.Range(1f, 3.4f), -3f), Tierra, 3, 2f, 0.22f);
        });
        yield return Espera(0.5f);
        // Los busca hasta que los encuentra
        yield return Durante(0.5f, t => mira(1.5f * Suave(t), 0.5f * Suave(t)));
        yield return Espera(0.5f);
        yield return Durante(0.8f, t => mira(Mathf.Lerp(1.5f, -1.7f, Suave(t)), Mathf.Lerp(0.5f, -1.1f, Suave(t))));
        Vector3 e = pupila.localScale;
        yield return Durante(0.9f, t => pupila.localScale = new Vector3(e.x * (1f + 0.7f * Suave(t)), e.y, e.z));
        oru.Mirar(0.4f);
        yield return Espera(0.9f);
        yield return Durante(0.22f, t => abre(1f - Suave(t)));
        yield return Durante(0.3f, t => abre(Suave(t)));
        yield return Espera(0.8f);
        // Y entonces mira detrás de ellos
        yield return Durante(0.3f, t => { mira(Mathf.Lerp(-1.7f, 1.6f, t), Mathf.Lerp(-1.1f, 1.2f, t)); pupila.localScale = Vector3.Lerp(new Vector3(e.x * 1.7f, e.y, e.z), new Vector3(e.x * 0.6f, e.y, e.z), t); });
        temblor = 0.9f;
        Mover(new Vector3(1.4f, 4.6f, -18.5f), new Vector3(3.4f, 5.2f, 3f), 50f, 1.6f);
        StartCoroutine(Durante(3f, t => { temblor = Mathf.Max(temblor, 0.45f); }));
        yield return g.Seguir(21f, t => g.boca = Suave(t * 2f - 1f), new Vector3(24f, -14f, 9f), new Vector3(20f, 2f, 9f), new Vector3(15.5f, 10.5f, 8.6f), new Vector3(9f, 13.4f, 7.6f), new Vector3(4.2f, 12.0f, 6f), new Vector3(3.4f, 10.4f, 4.6f));
        oru.Mirar(1f);
        el.Mirar(1f);
        yield return Durante(0.8f, t => { temblor = 0.8f; g.boca = 1f; Luz("LuzOjo", 60f + 50f * t); });
        yield return Oscurecer(0.45f);
        yield return Espera(0.4f);
    }

    /// <summary>Capítulo 8. El gusano ya es piedra. Amanece, y a lo lejos queda un huevo por abrirse.</summary>
    IEnumerator Amanece()
    {
        Actor oru = new Actor(this, "Oru", 1f), el = new Actor(this, "Penultimo", 1f);
        Light sol = RenderSettings.sun;
        float s1 = sol.intensity;
        Color c1 = sol.color;
        sol.intensity = s1 * 0.4f;
        sol.color = new Color(0.56f, 0.62f, 1f);
        Luz("LuzHuevo", 0f);
        Encuadre(new Vector3(-5.4f, 2.0f, -8.4f), new Vector3(-4.2f, 1.5f, 0.6f), 40f);
        Mover(new Vector3(-1.6f, 2.6f, -10.6f), new Vector3(-0.6f, 2.0f, 0.8f), 42f, 7f);
        StartCoroutine(Aclarar(1.8f));
        StartCoroutine(Durante(8f, t => { sol.intensity = Mathf.Lerp(s1 * 0.4f, s1 * 1.15f, Suave(t)); sol.color = Color.Lerp(new Color(0.56f, 0.62f, 1f), c1, Suave(t)); }));
        yield return Espera(2.2f);
        el.Mirar(-1f);
        yield return Espera(1.3f);
        // La luz de Oru parpadea: se le está acabando
        for (int i = 0; i < 2; i++) yield return Durante(0.6f, t => Luz("LuzOru", 11f * (1f - 0.8f * Mathf.Sin(t * Mathf.PI))));
        yield return Durante(0.8f, t => Luz("LuzOru", Mathf.Lerp(11f, 5f, t)));
        el.Mirar(1f);
        yield return Espera(0.8f);
        // El Penúltimo le señala el camino
        yield return el.Andar(1.5f, 2.6f);
        yield return Espera(0.4f);
        el.Mirar(-1f);
        yield return Espera(0.9f);
        el.Mirar(1f);
        StartCoroutine(Durante(2.4f, t => Luz("LuzHuevo", 26f * Suave(t))));
        Mover(new Vector3(17.5f, 4.4f, -9.4f), new Vector3(20.4f, 3.7f, 2f), 38f, 4.2f);
        yield return Espera(4.0f);
        yield return Latir("Huevo", "LuzHuevo", 26f, 40f);
        yield return Espera(0.8f);
        yield return Latir("Huevo", "LuzHuevo", 20f, 26f);
        yield return Espera(0.6f);
        Mover(new Vector3(2.2f, 3.0f, -12.4f), new Vector3(3.6f, 2.4f, 0.8f), 44f, 2.2f);
        yield return Espera(1.3f);
        StartCoroutine(oru.Andar(15f, 3.6f));
        yield return Espera(0.5f);
        StartCoroutine(el.Andar(15f, 3.4f));
        yield return Espera(1.4f);
        yield return Oscurecer(1.3f);
    }
}
