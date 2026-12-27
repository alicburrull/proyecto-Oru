using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Efectos cortos que dan peso a lo que pasa: polvo al correr, saltar y caer, chispas y una pausa mínima
/// al acertar un golpe, enemigos que salen despedidos y revientan, y temblores de cámara.
/// Se crea solo la primera vez que alguien lo usa en cada escena. Se llama desde cualquier script:
///   Efectos.Impacto(punto, direccion, fuerte);  Efectos.PolvoAterrizaje(pie, velocidad);  Efectos.Sacudir(0.4f);
/// </summary>
public class Efectos : MonoBehaviour
{
    private static Efectos instancia;
    private static Texture2D texturaSuave, texturaEstrella;

    private ParticleSystem polvo, chispas, destello;
    private Material materialPolvo, materialLuz, materialDestello;
    private Color colorPolvo = new Color(0.5f, 0.5f, 0.45f);
    private Coroutine pausaGolpe;
    private bool tiempoFrenado;

    static Efectos Instancia
    {
        get
        {
            if (instancia == null) instancia = new GameObject("Efectos").AddComponent<Efectos>();
            return instancia;
        }
    }

    // ---------------------------------------------------------------- Llamadas

    /// <summary>Un golpe de espada que acierta: destello, chispas, pausa mínima y temblor.</summary>
    public static void Impacto(Vector3 punto, float direccion, bool fuerte)
    {
        Efectos e = Instancia;
        punto.z = Mathf.Min(punto.z, 0.5f) - 0.7f;
        e.destello.Emit(Particula(punto, Vector3.zero, fuerte ? 4.2f : 2.6f, fuerte ? 0.16f : 0.11f, new Color(1f, 0.9f, 0.66f)), 1);
        for (int i = 0; i < (fuerte ? 22 : 11); i++)
        {
            float angulo = Random.Range(-65f, 65f) * Mathf.Deg2Rad;
            Vector3 v = new Vector3(Mathf.Cos(angulo) * direccion, Mathf.Sin(angulo) + 0.25f, Random.Range(-0.35f, 0.1f)) * Random.Range(5f, fuerte ? 16f : 11f);
            e.chispas.Emit(Particula(punto, v, Random.Range(0.05f, 0.11f), Random.Range(0.14f, 0.32f), Color.Lerp(new Color(1f, 0.62f, 0.25f), Color.white, Random.value)), 1);
        }
        e.Frenar(fuerte ? 0.085f : 0.045f);
        Sacudir(fuerte ? 0.42f : 0.2f);
    }

    /// <summary>El enemigo no desaparece sin más: su cuerpo sale despedido girando y acaba en una nube de polvo.</summary>
    public static void EnemigoRoto(GameObject enemigo)
    {
        Efectos e = Instancia;
        GameObject oru = GameObject.FindGameObjectWithTag("Player");
        float direccion = oru != null && oru.transform.position.x > enemigo.transform.position.x ? -1f : 1f;

        Bounds caja = new Bounds(enemigo.transform.position, Vector3.zero);
        bool hayCaja = false;
        GameObject resto = new GameObject("RestoEnemigo");
        foreach (Renderer r in enemigo.GetComponentsInChildren<Renderer>(true))
        {
            if (!r.gameObject.activeInHierarchy) continue;
            if (enemigo.transform.childCount > 0 && r.gameObject == enemigo) continue;

            Mesh malla = null;
            bool propia = false;
            if (r is SkinnedMeshRenderer piel && piel.sharedMesh != null)
            {
                malla = new Mesh();
                piel.BakeMesh(malla, true);
                propia = true;
            }
            else if (r is MeshRenderer && r.TryGetComponent(out MeshFilter filtro)) malla = filtro.sharedMesh;
            if (malla == null) continue;

            GameObject copia = new GameObject(r.name);
            copia.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
            copia.transform.localScale = r.transform.lossyScale;
            copia.AddComponent<MeshFilter>().sharedMesh = malla;
            copia.AddComponent<MeshRenderer>().sharedMaterials = r.sharedMaterials;
            copia.transform.SetParent(resto.transform, true);
            if (propia) resto.AddComponent<MallaPropia>().malla = malla;

            if (hayCaja) caja.Encapsulate(r.bounds);
            else { caja = r.bounds; hayCaja = true; }
        }

        e.Nube(caja.center, 9, 2.4f, 0.55f, 1.1f, Color.Lerp(e.colorPolvo, Color.black, 0.45f));
        if (hayCaja) e.StartCoroutine(e.Despedir(resto.transform, caja, direccion));
        else Destroy(resto);
    }

    public static void PolvoCarrera(Vector3 pie, float direccion)
    {
        Efectos e = Instancia;
        for (int i = 0; i < 2; i++)
        {
            Vector3 v = new Vector3(-direccion * Random.Range(0.4f, 1.4f), Random.Range(0.3f, 0.9f), Random.Range(-0.3f, 0.3f));
            e.EmitirPolvo(pie + new Vector3(-direccion * 0.25f, 0.08f, Random.Range(-0.5f, 0.1f)), v, Random.Range(0.35f, 0.62f), Random.Range(0.4f, 0.7f), 0.6f, e.colorPolvo);
        }
    }

    public static void PolvoSalto(Vector3 pie, bool enElAire)
    {
        Efectos e = Instancia;
        for (int i = 0; i < 14; i++)
        {
            float a = i * Mathf.PI * 2f / 14f;
            Vector3 v = new Vector3(Mathf.Cos(a) * 2.2f, enElAire ? -0.6f : 0.35f, Mathf.Sin(a) * 1.1f);
            e.EmitirPolvo(pie + new Vector3(Mathf.Cos(a) * 0.25f, 0.08f, -0.2f), v, Random.Range(0.36f, 0.58f), Random.Range(0.3f, 0.5f), enElAire ? 0.4f : 0.6f, enElAire ? new Color(0.85f, 0.9f, 1f) : e.colorPolvo);
        }
    }

    public static void PolvoAterrizaje(Vector3 pie, float velocidad)
    {
        float fuerza = Mathf.InverseLerp(3f, 15f, velocidad);
        if (velocidad < 2.5f) return;
        Efectos e = Instancia;
        int cuantas = Mathf.RoundToInt(Mathf.Lerp(6f, 16f, fuerza));
        for (int i = 0; i < cuantas; i++)
        {
            float lado = i % 2 == 0 ? 1f : -1f;
            Vector3 v = new Vector3(lado * Random.Range(1.2f, 2.4f + 3f * fuerza), Random.Range(0.2f, 0.7f + fuerza), Random.Range(-0.6f, 0.4f));
            e.EmitirPolvo(pie + new Vector3(lado * 0.3f, 0.08f, Random.Range(-0.5f, 0.1f)), v, Random.Range(0.36f, 0.62f + 0.35f * fuerza), Random.Range(0.4f, 0.7f), 0.62f, e.colorPolvo);
        }
        if (fuerza > 0.75f) Sacudir(0.14f);
    }

    /// <summary>Algo muy pesado contra el suelo, como los puños del Golem.</summary>
    public static void GolpeSuelo(Vector3 pie, float ancho)
    {
        Efectos e = Instancia;
        for (int i = 0; i < 26; i++)
        {
            float lado = i % 2 == 0 ? 1f : -1f;
            Vector3 v = new Vector3(lado * Random.Range(2f, 9f), Random.Range(0.6f, 3.4f), Random.Range(-1f, 0.6f));
            e.EmitirPolvo(pie + new Vector3(lado * Random.Range(0f, ancho), 0.15f, Random.Range(-0.9f, 0.3f)), v, Random.Range(0.6f, 1.3f), Random.Range(0.5f, 1.1f), 0.6f, e.colorPolvo);
        }
        Sacudir(0.75f);
    }

    /// <summary>La espada entra en la pared: salpica hacia fuera.</summary>
    public static void Clavada(Vector3 punto, float haciaFuera)
    {
        Efectos e = Instancia;
        punto.z = -1.5f;
        for (int i = 0; i < 12; i++)
        {
            Vector3 v = new Vector3(haciaFuera * Random.Range(0.6f, 4.5f), Random.Range(-1.5f, 3.5f), 0f);
            if (i < 5) e.chispas.Emit(Particula(punto, v * 1.6f, 0.06f, 0.25f, new Color(1f, 0.75f, 0.5f)), 1);
            else e.EmitirPolvo(punto, v, Random.Range(0.14f, 0.34f), Random.Range(0.25f, 0.5f), 0.85f, Color.Lerp(e.colorPolvo, Color.black, 0.25f));
        }
        Sacudir(0.12f);
    }

    /// <summary>Salpicadura de un color suelto: burbujas, babas, luz.</summary>
    public static void Salpicar(Vector3 punto, Color color, int cuantas, float velocidad, float tamano, bool luz = false)
    {
        Efectos e = Instancia;
        punto.z = Mathf.Min(punto.z, 0.5f) - 0.6f;
        for (int i = 0; i < cuantas; i++)
        {
            Vector2 d = Random.insideUnitCircle;
            Vector3 v = new Vector3(d.x, d.y + 0.35f, 0f) * velocidad;
            if (luz) e.chispas.Emit(Particula(punto, v, tamano * Random.Range(0.5f, 1f), Random.Range(0.25f, 0.5f), color), 1);
            else e.EmitirPolvo(punto, v, tamano * Random.Range(0.6f, 1.2f), Random.Range(0.3f, 0.6f), 0.8f, color);
        }
    }

    /// <summary>Nube pequeña, para cosas que se rompen.</summary>
    public static void Rotura(Vector3 punto, float tamano)
    {
        Efectos e = Instancia;
        e.Nube(punto, 10, 2.6f * tamano, 0.35f * tamano, 0.8f * tamano, e.colorPolvo);
    }

    /// <summary>De 0 a 1. Los temblores no se suman: manda el más fuerte.</summary>
    public static void Sacudir(float fuerza)
    {
        CameraFollow.Sacudir(fuerza);
        Entrada.Vibrar(fuerza);
    }

    public static Material CrearMaterialParticula(float sumaLuz, float intensidad)
    {
        Material m = new Material(Resources.Load<Shader>("Particula"));
        m.SetTexture("_MainTex", TexturaSuave());
        m.SetColor("_Color", new Color(intensidad, intensidad, intensidad, 1f));
        m.SetFloat("_Suma", sumaLuz);
        return m;
    }

    // ---------------------------------------------------------------- Interno

    void Awake()
    {
        switch (SceneManager.GetActiveScene().name)
        {
            case "Nivel1": colorPolvo = new Color(0.70f, 0.74f, 0.58f); break;
            case "Nivel2": colorPolvo = new Color(0.93f, 0.84f, 0.67f); break;
            case "Nivel3": colorPolvo = new Color(0.62f, 0.68f, 0.84f); break;
            default: if (NivelCapitulo.Actual != null) colorPolvo = NivelCapitulo.Actual.colorPolvo; break;
        }

        materialPolvo = CrearMaterialParticula(0f, 1f);
        materialLuz = CrearMaterialParticula(1f, 2.4f);
        materialDestello = CrearMaterialParticula(1f, 1.7f);
        materialDestello.SetTexture("_MainTex", TexturaEstrella());
        materialDestello.SetFloat("_Profundidad", 8f); // Se ve entero aunque el golpe sea a ras de suelo

        polvo = CrearSistema("Polvo", 260, materialPolvo, 0f);
        ParticleSystem.SizeOverLifetimeModule crece = polvo.sizeOverLifetime;
        crece.enabled = true;
        crece.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.45f), new Keyframe(0.35f, 1f), new Keyframe(1f, 1.35f)));
        ParticleSystem.LimitVelocityOverLifetimeModule freno = polvo.limitVelocityOverLifetime;
        freno.enabled = true;
        freno.drag = 3.5f;
        freno.limit = 100f;
        freno.multiplyDragByParticleSize = false;

        chispas = CrearSistema("Chispas", 200, materialLuz, 1.6f);
        ParticleSystemRenderer estirado = chispas.GetComponent<ParticleSystemRenderer>();
        estirado.renderMode = ParticleSystemRenderMode.Stretch;
        estirado.velocityScale = 0.045f;
        estirado.lengthScale = 1.4f;

        destello = CrearSistema("Destello", 20, materialDestello, 0f);
    }

    void OnDestroy()
    {
        // Si la escena cambia en mitad de la pausa, el juego no puede quedarse frenado
        if (tiempoFrenado && !MenuPausa.EstaPausado) Time.timeScale = 1f;
        if (materialPolvo != null) Destroy(materialPolvo);
        if (materialLuz != null) Destroy(materialLuz);
        if (materialDestello != null) Destroy(materialDestello);
        if (instancia == this) instancia = null;
    }

    ParticleSystem CrearSistema(string nombre, int maximo, Material material, float gravedad)
    {
        GameObject obj = new GameObject(nombre);
        obj.SetActive(false);
        obj.transform.SetParent(transform, false);
        ParticleSystem p = obj.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = p.main;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = maximo;
        main.gravityModifier = gravedad;
        ParticleSystem.EmissionModule emision = p.emission;
        emision.enabled = false;
        ParticleSystem.ShapeModule forma = p.shape;
        forma.enabled = false;

        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.75f, 0.3f), new GradientAlphaKey(0f, 1f) });
        ParticleSystem.ColorOverLifetimeModule apagado = p.colorOverLifetime;
        apagado.enabled = true;
        apagado.color = g;

        ParticleSystemRenderer r = obj.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.maxParticleSize = 1f;
        obj.SetActive(true);
        return p;
    }

    static ParticleSystem.EmitParams Particula(Vector3 sitio, Vector3 velocidad, float tamano, float vida, Color color)
    {
        return new ParticleSystem.EmitParams
        {
            position = sitio,
            velocity = velocidad,
            startSize = tamano,
            startLifetime = vida,
            startColor = color,
            rotation = Random.Range(0f, 360f)
        };
    }

    void EmitirPolvo(Vector3 sitio, Vector3 velocidad, float tamano, float vida, float opacidad, Color color)
    {
        color = Color.Lerp(color, Color.white, Random.Range(0f, 0.15f));
        color.a = opacidad;
        polvo.Emit(Particula(sitio, velocidad, tamano, vida, color), 1);
    }

    void Nube(Vector3 centro, int cuantas, float velocidad, float tamMin, float tamMax, Color color)
    {
        for (int i = 0; i < cuantas; i++)
        {
            Vector2 d = Random.insideUnitCircle;
            EmitirPolvo(centro + new Vector3(d.x * 0.35f, d.y * 0.35f, -0.5f), new Vector3(d.x, d.y + 0.25f, 0f) * velocidad, Random.Range(tamMin, tamMax), Random.Range(0.35f, 0.75f), 0.62f, color);
        }
    }

    void Frenar(float segundos)
    {
        if (MenuPausa.EstaPausado || FinalDemo.EnCurso) return;
        if (pausaGolpe != null) StopCoroutine(pausaGolpe);
        pausaGolpe = StartCoroutine(PausaDeGolpe(segundos));
    }

    IEnumerator PausaDeGolpe(float segundos)
    {
        tiempoFrenado = true;
        Time.timeScale = 0.03f;
        yield return new WaitForSecondsRealtime(segundos);
        // El menú de pausa y el final mandan sobre el tiempo: si han entrado mientras, no se toca
        if (!MenuPausa.EstaPausado && !FinalDemo.EnCurso) Time.timeScale = 1f;
        tiempoFrenado = false;
        pausaGolpe = null;
    }

    IEnumerator Despedir(Transform resto, Bounds caja, float direccion)
    {
        Transform eje = new GameObject("RestoEnemigoGiro").transform;
        eje.position = caja.center;
        resto.SetParent(eje, true);

        Vector3 v = new Vector3(direccion * Random.Range(4.5f, 6f), Random.Range(4.5f, 6f), 0f);
        float giro = -direccion * Random.Range(420f, 620f);
        const float DURACION = 0.62f;
        for (float t = 0f; t < DURACION; t += Time.deltaTime)
        {
            v.y -= 19f * Time.deltaTime;
            eje.position += v * Time.deltaTime;
            eje.Rotate(0f, 0f, giro * Time.deltaTime, Space.World);
            float k = t / DURACION;
            eje.localScale = Vector3.one * (1f - k * k * k * 0.75f);
            yield return null;
        }

        Nube(eje.position, 8, 1.8f, 0.35f, 0.75f, Color.Lerp(colorPolvo, Color.white, 0.2f));
        for (int i = 0; i < 7; i++)
        {
            Vector2 d = Random.insideUnitCircle.normalized * Random.Range(2f, 5f);
            chispas.Emit(Particula(eje.position, new Vector3(d.x, d.y + 1f, 0f), 0.06f, 0.3f, new Color(1f, 0.8f, 0.5f)), 1);
        }
        Destroy(eje.gameObject);
    }

    static Texture2D TexturaSuave()
    {
        if (texturaSuave != null) return texturaSuave;

        const int N = 64;
        texturaSuave = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "ParticulaSuave", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        Color32[] px = new Color32[N * N];
        for (int y = 0; y < N; y++)
        {
            for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                a = a * a * (3f - 2f * a);
                px[y * N + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }
        texturaSuave.SetPixels32(px);
        texturaSuave.Apply();
        return texturaSuave;
    }

    static Texture2D TexturaEstrella()
    {
        if (texturaEstrella != null) return texturaEstrella;

        const int N = 128;
        texturaEstrella = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "DestelloEstrella", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        Color32[] px = new Color32[N * N];
        for (int y = 0; y < N; y++)
        {
            for (int x = 0; x < N; x++)
            {
                float dx = Mathf.Abs((x + 0.5f) / N * 2f - 1f), dy = Mathf.Abs((y + 0.5f) / N * 2f - 1f);
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float puntas = Mathf.Exp(-dx * dy * 260f) * Mathf.Pow(Mathf.Clamp01(1f - r), 1.6f);
                float centro = Mathf.Exp(-r * r * 38f);
                px[y * N + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(puntas + centro) * 255f));
            }
        }
        texturaEstrella.SetPixels32(px);
        texturaEstrella.Apply();
        return texturaEstrella;
    }

    /// <summary>Libera la malla copiada del enemigo cuando desaparecen sus restos.</summary>
    private class MallaPropia : MonoBehaviour
    {
        public Mesh malla;
        void OnDestroy() { if (malla != null) Destroy(malla); }
    }
}
