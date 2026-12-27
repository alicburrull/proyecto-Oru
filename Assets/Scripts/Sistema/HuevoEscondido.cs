using UnityEngine;

/// <summary>
/// Uno de los tres huevos escondidos de un capítulo (del 2 en adelante). Late más fuerte cuanto más cerca está Oru.
/// Cogerlo lo cura del todo; el tercero del capítulo da la mejora. Si ya se tenía, queda solo su sombra.
/// </summary>
[RequireComponent(typeof(Collider))]
public class HuevoEscondido : MonoBehaviour
{
    [Range(2, 8)] public int capitulo = 2;
    [Range(0, 2)] public int cual;
    [Tooltip("Solo se ve y se puede coger con la cáscara encendida cerca")]
    public bool soloConLuz = false;
    public Transform dibujo;
    public Light luz;
    public Color color = new Color(1f, 0.76f, 0.40f);

    private Transform oru;
    private ColisionJugador vida;
    private Vector3 casa;
    private Renderer[] renders;
    private MaterialPropertyBlock bloque;
    private bool cogido;
    private float sale, visible = 1f;
    private static readonly int Brillo = Shader.PropertyToID("_Brillo");
    private static readonly int Gris = Shader.PropertyToID("_Gris");

    void Start()
    {
        GetComponent<Collider>().isTrigger = true;
        casa = dibujo.localPosition;
        renders = dibujo.GetComponentsInChildren<Renderer>();
        bloque = new MaterialPropertyBlock();
        vida = FindAnyObjectByType<ColisionJugador>();
        if (vida != null) oru = vida.transform;
        if (soloConLuz) visible = 0f;
        if (!Huevos.Tiene(capitulo, cual)) return;

        // Ya rescatado: no se ve, para no dejar dudas de cuáles faltan
        cogido = true;
        gameObject.SetActive(false);
    }

    void OnTriggerEnter(Collider otro)
    {
        Coger(otro);
    }

    void OnTriggerStay(Collider otro)
    {
        if (soloConLuz) Coger(otro);
    }

    void Coger(Collider otro)
    {
        if (visible < 0.4f) return;
        if (cogido || !otro.CompareTag("Player") || vida == null || vida.VidaActual <= 0) return;
        cogido = true;
        Huevos.Coger(capitulo, cual);
        Efectos.Sacudir(0.25f);
        Efectos.Salpicar(dibujo.position, color, 44, 6.5f, 0.26f, true);
        OndaLuz.Crear().Lanzar(dibujo.position, 8f, color);
        SonidosCapitulo.Tocar("huevo", 0.9f, 1.1f);

        int lleva = Huevos.DeCapitulo(capitulo);
        if (lleva < Huevos.POR_CAPITULO)
        {
            Aviso.Mostrar("HUEVO RESCATADO", "=" + Textos.Con("Llevas {0} de {1} en este capítulo.", lleva, Huevos.POR_CAPITULO), 4f);
        }
        else
        {
            switch (Huevos.MejoraDe(capitulo))
            {
                case Huevos.Mejora.Vida:
                    vida.vidaMaxima++;
                    Aviso.Mostrar("NIDO COMPLETO", "Oru tiene una marca de vida más, para siempre.", 6f);
                    break;
                case Huevos.Mejora.Cascara:
                    if (LuzCascara.Actual != null) LuzCascara.Actual.segundosEncendida *= 1f + Huevos.LUZ_POR_MEJORA;
                    Aviso.Mostrar("NIDO COMPLETO", "La cáscara aguanta más tiempo encendida, para siempre.", 6f);
                    break;
                default:
                    Aviso.Mostrar("NIDO COMPLETO", "Te esperan al final del camino.", 6f);
                    break;
            }
        }
        vida.Curar(vida.vidaMaxima);
    }

    void Update()
    {
        if (cogido)
        {
            // Se va hacia Oru y se guarda en la cáscara
            sale += Time.deltaTime * 2.2f;
            if (oru != null) dibujo.position = Vector3.Lerp(dibujo.position, oru.position + Vector3.up * 1.4f, Time.deltaTime * 9f);
            dibujo.localScale = Vector3.one * Mathf.Max(0f, 1f - sale);
            if (luz != null) luz.intensity = 40f * Mathf.Max(0f, 1f - sale);
            if (sale >= 1f) gameObject.SetActive(false);
            return;
        }

        if (soloConLuz)
        {
            LuzCascara l = LuzCascara.Actual;
            bool toca = l != null && l.Encendida && Vector2.Distance(l.Centro, transform.position) < l.radio + 1.5f;
            visible = Mathf.MoveTowards(visible, toca ? 1f : 0f, Time.deltaTime * (toca ? 3f : 1.4f));
            dibujo.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, visible);
        }

        float cerca = oru != null ? Mathf.InverseLerp(11f, 2f, Vector2.Distance(oru.position + Vector3.up, transform.position)) : 0f;
        float t = Time.time * Mathf.Lerp(1.5f, 3.2f, cerca);
        float latido = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t)), 6f);
        dibujo.localPosition = casa + Vector3.up * (0.06f * Mathf.Sin(Time.time * 1.7f));
        dibujo.localRotation = Quaternion.Euler(0f, 0f, 5f * latido * Mathf.Sin(Time.time * 26f));
        if (luz != null) luz.intensity = 3f + 5f * cerca + (5f + 14f * cerca) * latido;
        if (luz != null && soloConLuz) luz.intensity *= visible;
        foreach (Renderer r in renders)
        {
            r.GetPropertyBlock(bloque);
            bloque.SetFloat(Brillo, 0.35f + 0.5f * cerca + 0.9f * latido);
            r.SetPropertyBlock(bloque);
        }
    }
}
