using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Aire que le queda a Oru bajo el agua. Se rellena en la superficie y en las burbujas grandes.
/// Solo lo llevan los niveles que lo piden (NivelCapitulo.aireLimitado). Al acabarse quita vida poco a poco.
/// </summary>
public class Aire : MonoBehaviour
{
    public static Aire Actual { get; private set; }

    public float segundos = 17f;
    public float segundosEntreDanios = 1.6f;

    public float Queda { get; private set; } = 1f;

    private ColisionJugador vida;
    private Image[] burbujas;
    private CanvasGroup grupo;
    private float siguiente;
    private const int Cuantas = 8;

    void Awake()
    {
        Actual = this;
        vida = GetComponent<ColisionJugador>();
        CrearHUD();
    }

    void OnDestroy()
    {
        if (Actual == this) Actual = null;
        if (grupo != null) Destroy(grupo.gameObject);
    }

    public void Rellenar(float cuanto = 1f)
    {
        if (Queda > 0f && Queda < 0.12f) Logros.Desbloquear("aire");
        Queda = Mathf.Clamp01(Queda + cuanto);
    }

    void Update()
    {
        Nadar n = Nadar.Actual;
        bool bajo = n != null && n.Dentro && !n.EnSuperficie;
        Queda = Mathf.Clamp01(Queda + (bajo ? -Time.deltaTime / segundos : Time.deltaTime * 1.6f));

        if (Queda <= 0f && vida.VidaActual > 0 && Time.time > siguiente)
        {
            siguiente = Time.time + segundosEntreDanios;
            vida.RecibirDanio(1, transform.position, 0f, 0f, 0.05f);
            Efectos.Salpicar(transform.position + Vector3.up * 1.6f, new Color(0.8f, 0.95f, 1f), 12, 2.5f, 0.2f, true);
        }

        grupo.alpha = Mathf.MoveTowards(grupo.alpha, bajo || Queda < 0.99f ? 1f : 0f, Time.deltaTime * 3f);
        for (int i = 0; i < Cuantas; i++)
        {
            float k = Mathf.Clamp01(Queda * Cuantas - i);
            float tiembla = Queda < 0.3f ? 1f + 0.12f * Mathf.Sin(Time.time * 14f + i) : 1f;
            burbujas[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(0.25f, 1f, k) * tiembla;
            burbujas[i].color = Color.Lerp(new Color(0.3f, 0.4f, 0.5f, 0.35f), Queda < 0.3f ? new Color(1f, 0.5f, 0.42f, 1f) : new Color(0.72f, 0.94f, 1f, 1f), k);
        }
    }

    void CrearHUD()
    {
        GameObject g = new GameObject("AireHUD");
        Canvas c = g.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 49;
        CanvasScaler e = g.AddComponent<CanvasScaler>();
        e.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        e.referenceResolution = new Vector2(1920f, 1080f);
        grupo = g.AddComponent<CanvasGroup>();
        grupo.alpha = 0f;

        Sprite s = Circulo();
        burbujas = new Image[Cuantas];
        for (int i = 0; i < Cuantas; i++)
        {
            GameObject b = new GameObject("Burbuja" + i, typeof(RectTransform));
            b.transform.SetParent(g.transform, false);
            Image im = b.AddComponent<Image>();
            im.sprite = s;
            im.raycastTarget = false;
            RectTransform r = im.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(56f + i * 38f, -146f);
            r.sizeDelta = new Vector2(30f, 30f);
            burbujas[i] = im;
        }
    }

    static Sprite Circulo()
    {
        const int n = 64;
        Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "Burbuja" };
        Color32[] p = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f, r = Mathf.Sqrt(dx * dx + dy * dy);
                float borde = Mathf.Clamp01((0.96f - r) * n * 0.5f);
                float aro = Mathf.SmoothStep(0.62f, 0.9f, r);
                float brillo = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(dx, dy), new Vector2(-0.35f, 0.4f)) / 0.28f);
                float a = borde * Mathf.Clamp01(0.32f + 0.68f * aro + brillo);
                p[y * n + x] = new Color(1f, 1f, 1f, a);
            }
        }
        t.SetPixels32(p);
        t.Apply(true, true);
        return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
    }
}
