using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// El Penúltimo, la revancha: espera a Oru en las raíces profundas y ahora él también sabe encenderse.
/// Conserva sus golpes del nido y añade dos: el apagón (una onda que le deja la cáscara muerta a Oru unos segundos)
/// y los reflejos, copias suyas hechas de sombra que se deshacen con la luz.
/// Si Oru suelta un destello mientras él carga el apagón, las dos luces chocan y se queda deslumbrado.
/// </summary>
public class PenultimoRaices : Penultimo
{
    [Header("Su luz")]
    public Light luzCascara;
    public Color colorLuz = new Color(0.72f, 0.30f, 1f);
    [Tooltip("Copia de su modelo hecha de sombra (apagada)")]
    public ReflejoPenultimo reflejo;
    public float radioApagon = 13f;

    private float fuerzaLuz, luzQuiere;
    private bool cargando, chocado;
    private LuzCascara oida;
    private OndaLuz onda;
    private readonly List<ReflejoPenultimo> copias = new List<ReflejoPenultimo>();
    private Penumbra penumbra;

    public bool Cargando => cargando;

    protected override void Awake()
    {
        base.Awake();
        reflejo.gameObject.SetActive(false);
        luzCascara.intensity = 0f;
        dir = 1f;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (oida != null) oida.AlDestellar -= AlDestellar;
        if (onda != null) Destroy(onda.gameObject);
    }

    void AlDestellar(Vector3 desde, float radio)
    {
        if (cargando && Vector2.Distance(desde, new Vector2(p.x, p.y + 2f)) < radio + 2.5f) chocado = true;
    }

    protected override IEnumerator Pelear()
    {
        BuscarAnimadorDeOru();
        oida = LuzCascara.Actual;
        if (oida != null) oida.AlDestellar += AlDestellar;
        onda = OndaLuz.Crear();
        penumbra = Penumbra.Tomar();

        // De espaldas, quieto. Se enciende antes de darse la vuelta
        Haciendo = "espera";
        dir = -HaciaOru;
        yield return Durante(1.2f, t => penumbra.Poner(0.72f * t));
        luzQuiere = 1f;
        yield return new WaitForSeconds(0.8f);
        brilloDe(1f);
        dir = HaciaOru;
        yield return new WaitForSeconds(0.9f);
        zona.enabled = true;
        AbrirGuardia();

        int turno = 0;
        while (true)
        {
            if (MediaVida && !orbeSoltado)
            {
                orbeSoltado = true;
                OrbeCuracion.CrearEn(new Vector3(sala.Centro, Suelo + 0.6f, 0.5f));
            }

            luzQuiere = 0.25f;
            yield return Acechar();
            switch (turno % 6)
            {
                case 0: yield return TajoALaCarrera(MediaVida ? 2 : 1); break;
                case 1: yield return Apagon(); break;
                case 2: yield return DesdeLaPared(); break;
                case 3: yield return MediaVida ? Reflejos() : CaerEnPicado(); break;
                case 4: yield return Apagon(); break;
                default: yield return GiroCargado(); break;
            }
            turno++;
        }
    }

    void brilloDe(float v)
    {
        brilloQuiere = v;
    }

    /// <summary>Carga la cáscara y suelta una onda que apaga a Oru. Un destello a tiempo la rompe.</summary>
    IEnumerator Apagon()
    {
        Haciendo = "aviso apagon";
        dir = HaciaOru;
        chocado = false;
        cargando = true;
        animador.SetBool(Corriendo, false);
        for (float t = 0f; t < 1f && !chocado; t += Time.deltaTime / 1.25f)
        {
            luzQuiere = 0.4f + 1.5f * t;
            brilloQuiere = 1f + 2.5f * t;
            dir = HaciaOru;
            if (Random.value < Time.deltaTime * 50f)
            {
                Vector2 a = Random.insideUnitCircle.normalized * 3.4f;
                Efectos.Salpicar(new Vector3(p.x + a.x, p.y + 2f + a.y, 0.6f), colorLuz, 1, 0.6f, 0.18f, true);
            }
            yield return null;
        }
        cargando = false;
        brilloQuiere = 1f;

        if (chocado)
        {
            Haciendo = "deslumbrado";
            luzQuiere = 0f;
            brilloQuiere = 0.15f;
            Efectos.Sacudir(0.6f);
            onda.Lanzar(new Vector3(p.x, p.y + 2f, 0f), 6f, new Color(1f, 0.8f, 0.5f));
            float s = -HaciaOru;
            animador.SetBool(EnAire, true);
            float x0 = p.x;
            yield return Durante(0.4f, t => { p.x = Mathf.Clamp(x0 + s * 3f * t, Izq, Der); p.y = Suelo + 4f * 1.2f * t * (1f - t); });
            p.y = Suelo;
            animador.SetBool(EnAire, false);
            animador.SetBool(Picado, true);
            AbrirGuardia();
            apartarse = false;
            for (float t = 0f; t < 3.4f && !apartarse; t += Time.deltaTime) yield return null;
            animador.SetBool(Picado, false);
            brilloQuiere = 1f;
            if (apartarse) yield return Apartarse();
            yield break;
        }

        Haciendo = "apagon";
        luzQuiere = 0.25f;
        onda.Lanzar(new Vector3(p.x, p.y + 2f, 0f), radioApagon, colorLuz, 0.55f);
        Efectos.Sacudir(0.35f);
        SonidosCapitulo.Tocar("apagar", 1f, 0.7f);
        yield return new WaitForSeconds(0.18f);
        if (oida != null && Vector2.Distance(oida.Centro, new Vector2(p.x, p.y + 2f)) < radioApagon) oida.Ahogar(3.6f);
        // A oscuras ataca enseguida
        yield return Quieto(0.25f);
        yield return TajoALaCarrera(1);
    }

    /// <summary>Se deshace en humo y aparece repetido: él y dos reflejos se lanzan por turnos.</summary>
    IEnumerator Reflejos()
    {
        Haciendo = "reflejos";
        Humo(new Vector2(p.x, p.y + 1.8f));
        int cual = Random.Range(0, 3);
        float ancho = Mathf.Min(9f, (Der - Izq) * 0.3f), c = Mathf.Clamp(oru.position.x, Izq + ancho, Der - ancho);
        float[] sitios = { c - ancho, c + ancho, c + (Random.value < 0.5f ? -ancho : ancho) * 0.5f };
        for (int i = 0; i < 3; i++)
        {
            float x = Mathf.Clamp(sitios[i], Izq, Der);
            if (i == cual)
            {
                p.x = x;
                dir = HaciaOru;
            }
            else
            {
                ReflejoPenultimo r = Instantiate(reflejo, transform.parent);
                r.gameObject.SetActive(true);
                r.Salir(new Vector2(x, Suelo), profundidad, oru, vidaOru, 0.9f + 0.55f * copias.Count);
                copias.Add(r);
            }
            Humo(new Vector2(x, Suelo + 1.8f));
        }
        dir = HaciaOru;
        yield return Quieto(0.7f + 0.5f * cual);
        yield return TajoALaCarrera(1);
        copias.RemoveAll(r => r == null);
        foreach (ReflejoPenultimo r in copias) r.Deshacer();
        copias.Clear();
    }

    void Humo(Vector2 q)
    {
        Efectos.Salpicar(new Vector3(q.x, q.y, 0.6f), new Color(0.35f, 0.16f, 0.6f), 22, 4f, 0.5f);
    }

    protected override IEnumerator Caer()
    {
        cargando = false;
        foreach (ReflejoPenultimo r in copias) if (r != null) r.Deshacer();
        luzQuiere = 0f;
        StartCoroutine(Aclarar());
        yield return base.Caer();
    }

    // Al final su cáscara deja el violeta y se enciende del mismo color que la de Oru
    IEnumerator Aclarar()
    {
        yield return new WaitForSeconds(2f);
        Color antes = colorLuz, ambar = new Color(1f, 0.78f, 0.42f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 2.4f)
        {
            penumbra.Poner(0.72f * (1f - t));
            colorLuz = Color.Lerp(antes, ambar, t);
            luzQuiere = 1.1f * Suave(t * 1.6f);
            yield return null;
        }
        penumbra.Poner(0f);
    }

    protected override void LateUpdate()
    {
        // Se le ve cuando se enciende él o cuando le da la luz de Oru
        bool visto = FocoLuz.En(new Vector2(p.x, p.y + 2f), -1f);
        fuerzaLuz = Mathf.Lerp(fuerzaLuz, luzQuiere, 1f - Mathf.Exp(-Time.deltaTime * 6f));
        if (!Vencido) descubierto = Mathf.MoveTowards(descubierto, visto || Vulnerable && Haciendo != "acecha" ? 0.9f : Mathf.Clamp01(0.22f + fuerzaLuz * 0.5f), Time.deltaTime * 4f);
        base.LateUpdate();
        if (!modelo.gameObject.activeSelf)
        {
            luzCascara.intensity = 0f;
            return;
        }
        luzCascara.color = colorLuz;
        luzCascara.intensity = fuerzaLuz * 34f;
        luzCascara.transform.position = new Vector3(p.x, p.y + 2.4f, z - 2.2f);
    }
}
