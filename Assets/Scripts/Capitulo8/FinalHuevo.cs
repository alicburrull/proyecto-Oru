using System.Collections;
using UnityEngine;

/// <summary>
/// Final del juego: Oru llega al nido, el trozo de cáscara que ha llevado desde el principio sale volando y encaja en el último huevo,
/// el huevo late, se abre y nace la cría. Después, FIN y vuelta al menú.
/// Detrás del nido esperan todos los huevos que se hayan rescatado por el camino.
/// </summary>
[RequireComponent(typeof(Collider))]
public class FinalHuevo : MonoBehaviour
{
    public Transform huevo, tapa, cria, criaCuerpo, criaCabeza;
    public Light luzHuevo, luzNido;
    public Vector3 dondeSePara;
    public Vector3 camaraFinal = new Vector3(0f, 1.9f, -5.8f);
    public Color ambienteFinal = new Color(0.62f, 0.52f, 0.42f);

    [Header("Huevos rescatados")]
    public Mesh mallaRescatado;
    public Material materialRescatado;

    private readonly System.Collections.Generic.List<Transform> rescatados = new System.Collections.Generic.List<Transform>();
    private readonly System.Collections.Generic.List<Renderer> dibujos = new System.Collections.Generic.List<Renderer>();
    private readonly System.Collections.Generic.List<Vector3> casas = new System.Collections.Generic.List<Vector3>();
    private MaterialPropertyBlock bloque;
    private float fiesta;
    private bool usado;
    private Transform oru;
    private Rigidbody rb;
    private Animator anim;

    void Start()
    {
        GetComponent<Collider>().isTrigger = true;
        tapa.gameObject.SetActive(false);
        cria.gameObject.SetActive(false);
        PonerRescatados();
    }

    void PonerRescatados()
    {
        if (mallaRescatado == null) return;
        bloque = new MaterialPropertyBlock();
        int total = Huevos.Total;
        for (int i = 0; i < total; i++)
        {
            float talla = 0.68f + 0.14f * Mathf.Abs(Mathf.Sin(i * 12.9f));
            Vector3 sitio;
            if (i < 11)
            {
                // Los primeros, dentro del nido, arropando al último por detrás
                bool fuera = i >= 5;
                float angulo = (fuera ? 6f + (i - 5) * 33.6f : 22f + i * 34f) * Mathf.Deg2Rad;
                float radio = fuera ? 2.5f : 1.55f;
                sitio = new Vector3(huevo.position.x + Mathf.Cos(angulo) * radio, huevo.position.y + (fuera ? 0.95f : 0.8f), huevo.position.z + 0.2f + Mathf.Sin(angulo) * radio * 0.75f);
            }
            else
            {
                // Los demás, en el suelo a los dos lados del nido
                int k = i - 11;
                bool derecha = k % 2 == 1;
                int puesto = k / 2;
                float x = derecha ? huevo.position.x + 4.1f + (puesto % 4) * 0.95f : dondeSePara.x - 1.3f - (puesto % 4) * 0.95f;
                sitio = new Vector3(x + (puesto >= 4 ? 0.48f : 0f), dondeSePara.y, 1.5f + (puesto >= 4 ? 0.95f : 0f));
            }
            GameObject g = new GameObject("Rescatado_" + (i + 1));
            g.transform.SetParent(transform.parent, false);
            g.transform.position = sitio;
            casas.Add(sitio);
            g.transform.rotation = Quaternion.Euler(0f, i * 67f, 7f * Mathf.Sin(i * 3.1f));
            g.transform.localScale = Vector3.one * talla;
            g.AddComponent<MeshFilter>().sharedMesh = mallaRescatado;
            MeshRenderer r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = materialRescatado;
            rescatados.Add(g.transform);
            dibujos.Add(r);
        }
    }

    void Update()
    {
        // Laten bajito; cuando nace la cría, se menean todos
        for (int i = 0; i < rescatados.Count; i++)
        {
            float late = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Time.time * 1.6f + i * 0.55f)), 8f);
            Vector3 p = rescatados[i].position;
            p.y = casas[i].y + 0.28f * fiesta * Mathf.Abs(Mathf.Sin(Time.time * 5.2f + i * 0.7f));
            rescatados[i].position = p;
            rescatados[i].rotation = Quaternion.Euler(0f, i * 67f, 7f * Mathf.Sin(i * 3.1f) + (3f + 9f * fiesta) * Mathf.Sin(Time.time * (3f + 5f * fiesta) + i) * Mathf.Max(late, fiesta));
            bloque.SetFloat("_Brillo", 0.18f + 0.5f * late + 0.55f * fiesta);
            dibujos[i].SetPropertyBlock(bloque);
        }
    }

    void OnTriggerEnter(Collider otro)
    {
        if (usado || !otro.CompareTag("Player")) return;
        usado = true;
        oru = otro.transform;
        StartCoroutine(Final());
    }

    IEnumerator Final()
    {
        rb = oru.GetComponent<Rigidbody>();
        ColisionJugador vida = oru.GetComponent<ColisionJugador>();
        MovimientoJugador mov = oru.GetComponent<MovimientoJugador>();
        foreach (Animator a in oru.GetComponentsInChildren<Animator>(true)) if (a.runtimeAnimatorController != null) { anim = a; break; }
        mov.Mirar(1f);
        foreach (Behaviour b in new Behaviour[] { mov, oru.GetComponent<SaltoJugador>(), oru.GetComponent<AtaqueJugador>() }) if (b != null) b.enabled = false;
        vida.Proteger(999f);
        CameraFollow sigue = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        if (sigue != null) sigue.enabled = false;
        Transform cam = Camera.main.transform;
        StartCoroutine(Encuadrar(cam));

        // Se acerca andando
        if (anim != null) { anim.SetBool("EnAire", false); anim.SetBool("Corriendo", true); }
        for (float t = 0f; t < 5f && Mathf.Abs(dondeSePara.x - oru.position.x) > 0.12f; t += Time.deltaTime)
        {
            float s = Mathf.Sign(dondeSePara.x - oru.position.x);
            rb.linearVelocity = new Vector3(s * 2.6f, rb.linearVelocity.y, 0f);
            if (mov.modeloVisual != null) mov.modeloVisual.localRotation = Quaternion.Slerp(mov.modeloVisual.localRotation, Quaternion.Euler(0f, s * 90f, 0f), Time.deltaTime * 12f);
            yield return null;
        }
        rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        if (anim != null) anim.SetBool("Corriendo", false);
        if (mov.modeloVisual != null) mov.modeloVisual.localRotation = Quaternion.Euler(0f, 90f, 0f);
        yield return new WaitForSeconds(1.1f);

        // El trozo de cáscara se despega y va hasta su sitio
        Vector3 sitio = tapa.position, de = oru.position + new Vector3(0f, 1.9f, -0.1f);
        Quaternion giro = tapa.rotation;
        Light luz = new GameObject("LuzTrozo").AddComponent<Light>();
        luz.transform.SetParent(tapa, false);
        luz.transform.localPosition = new Vector3(0f, 0.6f, -1f);
        luz.color = new Color(1f, 0.8f, 0.46f);
        luz.range = 9f;
        tapa.gameObject.SetActive(true);
        Efectos.Salpicar(de, luz.color, 20, 3f, 0.2f, true);
        SonidosCapitulo.Tocar("latido", 0.8f, 1.4f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 3.4f)
        {
            float k = Mathf.SmoothStep(0f, 1f, t);
            tapa.position = Vector3.Lerp(de, sitio, k) + Vector3.up * (1.5f * Mathf.Sin(Mathf.PI * k));
            tapa.rotation = Quaternion.Slerp(Quaternion.Euler(0f, 0f, 20f), giro, k) * Quaternion.Euler(0f, 360f * (1f - k), 0f);
            tapa.localScale = Vector3.one * Mathf.Lerp(0.32f, 1f, k);
            luz.intensity = 14f + 10f * Mathf.Sin(Time.time * 6f);
            if (Random.value < Time.deltaTime * 22f) Efectos.Salpicar(tapa.position, luz.color, 1, 0.8f, 0.16f, true);
            yield return null;
        }
        tapa.SetPositionAndRotation(sitio, giro);
        tapa.localScale = Vector3.one;
        Efectos.Sacudir(0.3f);
        OndaLuz.Crear().Lanzar(sitio, 9f, luz.color);
        Efectos.Salpicar(sitio, luz.color, 40, 6f, 0.24f, true);
        yield return new WaitForSeconds(1.2f);

        // Late: despacio primero, cada vez más fuerte
        Color ambiente = RenderSettings.ambientLight;
        Quaternion giroHuevo = huevo.rotation;
        for (int i = 0; i < 5; i++)
        {
            SonidosCapitulo.Tocar("latido", 0.6f + 0.1f * i, 1f + 0.08f * i);
            Efectos.Sacudir(0.08f + 0.05f * i);
            for (float t = 0f; t < 1f; t += Time.deltaTime / (1.1f - 0.13f * i))
            {
                float g = Mathf.Exp(-t * 4f);
                luzHuevo.intensity = (10f + 14f * i) * (0.4f + g);
                float s = Mathf.Sin(Time.time * 38f) * g * (0.6f + 0.9f * i);
                huevo.rotation = giroHuevo * Quaternion.Euler(0f, 0f, s);
                tapa.rotation = giro * Quaternion.Euler(0f, 0f, s);
                RenderSettings.ambientLight = Color.Lerp(ambiente, ambienteFinal, (i + t) / 7f);
                if (luzNido != null) luzNido.intensity = 14f + 5f * i;
                yield return null;
            }
        }

        // Se abre
        EfectoPantalla e = EfectoPantalla.Asegurar();
        Efectos.Sacudir(0.55f);
        Efectos.Salpicar(sitio, new Color(1f, 0.93f, 0.78f), 60, 9f, 0.3f, true);
        OndaLuz.Crear().Lanzar(sitio, 16f, new Color(1f, 0.9f, 0.62f));
        cria.gameObject.SetActive(true);
        Vector3 suelta = new Vector3(1.6f, 6f, -0.6f), p = tapa.position, criaEn = cria.position;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.6f)
        {
            e.velo = new Color(1f, 0.96f, 0.86f, Mathf.Clamp01(1f - t * 2.2f));
            suelta.y -= 13f * Time.deltaTime;
            p += suelta * Time.deltaTime;
            if (p.y > huevo.position.y - 0.1f) { tapa.position = p; tapa.Rotate(0f, 0f, -190f * Time.deltaTime); }
            cria.position = criaEn + Vector3.up * (-0.7f * (1f - Mathf.SmoothStep(0f, 1f, t * 1.4f)));
            cria.localScale = Vector3.one * Mathf.SmoothStep(0.4f, 1f, t * 1.6f);
            luzHuevo.intensity = Mathf.Lerp(90f, 8f, t);
            yield return null;
        }
        e.velo = Color.clear;

        // Se miran
        SonidosCapitulo.Tocar("sang_salto", 0.7f, 1.7f);
        for (float t = 0f; t < 6.5f; t += Time.deltaTime)
        {
            fiesta = Mathf.MoveTowards(fiesta, t > 1.2f ? 1f : 0f, Time.deltaTime * 0.9f);
            float salto = Mathf.Max(0f, Mathf.Sin(t * 4.2f)) * (t > 1.4f && t < 4.4f ? 0.22f : 0f);
            criaCuerpo.localPosition = Vector3.up * salto;
            criaCabeza.localRotation = Quaternion.Euler(0f, 0f, 8f * Mathf.Sin(t * 2.6f) + (t > 0.8f ? 12f : -6f));
            RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, ambienteFinal, Time.deltaTime * 0.7f);
            if (Random.value < Time.deltaTime * 9f) Efectos.Salpicar(huevo.position + new Vector3(Random.Range(-3f, 3f), Random.Range(0f, 3f), Random.Range(0f, 1.5f)), new Color(1f, 0.86f, 0.5f), 1, 0.5f, 0.15f, true);
            yield return null;
        }

        // Sale del huevo a saltitos y se planta delante de Oru
        Vector3 desde = cria.position, meta = new Vector3(dondeSePara.x + 1.2f, dondeSePara.y + 1.38f, oru.position.z - 0.15f); // en el borde del nido
        for (int i = 0; i < 4; i++)
        {
            Vector3 a = i == 0 ? desde : Vector3.Lerp(new Vector3(desde.x, meta.y, desde.z), meta, 0.25f + i * 0.25f - 0.25f + 0.15f * (i == 1 ? 1f : 0f));
            Vector3 b = Vector3.Lerp(new Vector3(desde.x, meta.y, desde.z), meta, i == 3 ? 1f : 0.25f + i * 0.25f + 0.15f * (i == 0 ? 1f : 0f));
            float alto = i == 0 ? 0.9f : 0.35f;
            SonidosCapitulo.Tocar("sang_salto", 0.4f, 1.8f + 0.1f * i);
            for (float t = 0f; t < 1f; t += Time.deltaTime / (i == 0 ? 0.6f : 0.34f))
            {
                cria.position = Vector3.Lerp(a, b, t) + Vector3.up * (alto * 4f * t * (1f - t));
                criaCabeza.localRotation = Quaternion.Euler(0f, 0f, 14f * Mathf.Sin(t * Mathf.PI));
                yield return null;
            }
            cria.position = b;
            Efectos.Salpicar(b, new Color(0.85f, 0.7f, 0.4f), 5, 1.6f, 0.14f);
            yield return new WaitForSeconds(i == 0 ? 0.25f : 0.08f);
        }
        for (float t = 0f; t < 3.2f; t += Time.deltaTime)
        {
            criaCuerpo.localPosition = Vector3.up * (0.16f * Mathf.Max(0f, Mathf.Sin(t * 5f)) * (t < 1.6f ? 1f : 0f));
            criaCabeza.localRotation = Quaternion.Slerp(criaCabeza.localRotation, Quaternion.Euler(0f, 0f, 16f + 3f * Mathf.Sin(t * 2f)), Time.deltaTime * 5f);
            yield return null;
        }

        for (; fiesta > 0f; fiesta -= Time.deltaTime * 1.2f) yield return null;
        fiesta = 0f;
        Logros.JuegoTerminado();
        TarjetaCapitulo.Fin();
    }

    IEnumerator Encuadrar(Transform cam)
    {
        Vector3 a = cam.position, b = new Vector3((dondeSePara.x + huevo.position.x) * 0.5f, huevo.position.y, 0f) + camaraFinal;
        Quaternion ga = cam.rotation, gb = Quaternion.Euler(8f, 0f, 0f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 4.5f)
        {
            float k = Mathf.SmoothStep(0f, 1f, t);
            cam.SetPositionAndRotation(Vector3.Lerp(a, b, k), Quaternion.Slerp(ga, gb, k));
            yield return null;
        }
        while (true)
        {
            cam.position = b + new Vector3(0.12f * Mathf.Sin(Time.time * 0.4f), 0.08f * Mathf.Sin(Time.time * 0.6f), 0f);
            yield return null;
        }
    }
}
