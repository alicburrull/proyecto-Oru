using UnityEngine;
using UnityEngine.UI;

/// <summary>Lo que le queda de luz a la cáscara: una tira fina debajo de la vida. Se apaga sola cuando está llena.</summary>
public class BarraLuzHUD : MonoBehaviour
{
    private Image tira, fondo;
    private CanvasGroup grupo;
    private float vista = 3f;

    public static void Crear()
    {
        new GameObject("BarraLuzHUD").AddComponent<BarraLuzHUD>();
    }

    void Awake()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 49;
        CanvasScaler escala = gameObject.AddComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        grupo = gameObject.AddComponent<CanvasGroup>();

        fondo = Trozo("Fondo", transform, new Color(0.06f, 0.07f, 0.1f, 0.8f));
        RectTransform f = fondo.rectTransform;
        f.anchorMin = f.anchorMax = f.pivot = new Vector2(0f, 1f);
        f.anchoredPosition = new Vector2(36f, -100f);
        f.sizeDelta = new Vector2(340f, 16f);

        tira = Trozo("Luz", fondo.transform, Color.white);
        RectTransform t = tira.rectTransform;
        t.anchorMin = Vector2.zero;
        t.anchorMax = Vector2.one;
        t.pivot = new Vector2(0f, 0.5f);
        t.offsetMin = new Vector2(12f, 4f);
        t.offsetMax = new Vector2(-12f, -4f);
    }

    static Image Trozo(string nombre, Transform padre, Color color)
    {
        GameObject g = new GameObject(nombre, typeof(RectTransform));
        g.transform.SetParent(padre, false);
        Image i = g.AddComponent<Image>();
        i.color = color;
        i.raycastTarget = false;
        return i;
    }

    void Update()
    {
        LuzCascara l = LuzCascara.Actual;
        if (l == null)
        {
            grupo.alpha = 0f;
            return;
        }

        if (l.Energia < 0.995f || l.Encendida || l.Ahogada) vista = 1.6f;
        else vista -= Time.unscaledDeltaTime;
        grupo.alpha = Mathf.MoveTowards(grupo.alpha, vista > 0f ? 1f : 0f, Time.unscaledDeltaTime * 3f);

        tira.rectTransform.localScale = new Vector3(Mathf.Max(0.001f, l.Energia), 1f, 1f);
        Color c = Color.Lerp(new Color(0.95f, 0.36f, 0.16f), new Color(1f, 0.82f, 0.42f), Mathf.Clamp01(l.Energia * 2f));
        if (l.Ahogada) c = new Color(0.42f, 0.32f, 0.62f);
        else if (l.Encendida) c = Color.Lerp(c, Color.white, 0.25f + 0.15f * Mathf.Sin(Time.time * 9f));
        tira.color = c;
    }
}
