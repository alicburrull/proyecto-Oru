using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Letrero que explica una habilidad al entrar en su zona y desaparece al salir o al rato.
/// Se coloca en la escena con un BoxCollider en modo trigger.
/// Si Oru no la tenía, la apunta en INSTRUCCIONES y lo dice (Habilidades).
/// </summary>
[RequireComponent(typeof(Collider))]
public class PistaHabilidad : MonoBehaviour
{
    public string titulo = "CLAVAR LA ESPADA";
    [TextArea] public string texto = "Salta contra la pared de carne para colgarte.";
    public float segundosMaximo = 14f;

    private CanvasGroup grupo;
    private float visible, desde = -1f;
    private bool dentro;
    private Text linea;
    private RectTransform marco;
    private float alto = 118f;

    void Start()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider otro)
    {
        if (!otro.CompareTag("Player")) return;
        dentro = true;
        if (desde < 0f) desde = Time.time;
        if (grupo == null) Construir();
    }

    void OnTriggerExit(Collider otro)
    {
        if (otro.CompareTag("Player")) dentro = false;
    }

    void Update()
    {
        if (grupo == null) return;
        bool toca = dentro && Time.time - desde < segundosMaximo;
        visible = Mathf.MoveTowards(visible, toca ? 1f : 0f, Time.deltaTime * 3f);
        grupo.alpha = visible;
        // El ancho sigue al texto, que cambia con el idioma y con los controles
        marco.sizeDelta = new Vector2(Mathf.Max(alto > 118f ? 760f : 620f, linea.preferredWidth + 100f), alto);
    }

    void Construir()
    {
        GameObject obj = new GameObject("CanvasPista");
        obj.transform.SetParent(transform, false);
        Canvas canvas = obj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 48;
        CanvasScaler escala = obj.AddComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.matchWidthOrHeight = 0.5f;
        grupo = obj.AddComponent<CanvasGroup>();
        grupo.alpha = 0f;
        grupo.blocksRaycasts = false;

        bool nueva = Habilidades.Aprender(titulo);
        if (nueva) alto = 158f;
        float sube = (alto - 118f) * 0.5f;

        Vector2 abajo = new Vector2(0.5f, 0f);
        GameObject caja = MenuPrincipalController.CrearRect("Caja", obj.transform, abajo, abajo, new Vector2(0f, 120f + sube), new Vector2(980f, alto));
        Image fondo = caja.AddComponent<Image>();
        fondo.sprite = MenuPrincipalController.CrearSpriteMarcoRedondeado(64, 12, 2, Color.white, new Color(0.96f, 0.74f, 0.32f, 0.65f));
        fondo.type = Image.Type.Sliced;
        fondo.color = new Color(0.06f, 0.05f, 0.06f, 0.86f);
        fondo.raycastTarget = false;

        Escribir(caja.transform, titulo, 26, FontStyle.Bold, MenuPrincipalController.ColorAmbar, 28f + sube);
        linea = Escribir(caja.transform, texto, 25, FontStyle.Normal, MenuPrincipalController.ColorMarfil, -18f + sube);
        if (nueva) Escribir(caja.transform, "Habilidad nueva: la tienes en INSTRUCCIONES, en el menú de pausa.", 20, FontStyle.Italic, MenuPrincipalController.ColorAmbar, -50f);
        marco = caja.GetComponent<RectTransform>();
    }

    static Text Escribir(Transform padre, string que, int cuerpo, FontStyle estilo, Color color, float y)
    {
        Vector2 centro = new Vector2(0.5f, 0.5f);
        Text t = MenuPrincipalController.CrearRect("Texto", padre, centro, centro, new Vector2(0f, y), new Vector2(940f, 44f)).AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = cuerpo;
        t.fontStyle = estilo;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.color = color;
        t.raycastTarget = false;
        Textos.Poner(t, que);
        return t;
    }
}
