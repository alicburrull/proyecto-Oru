using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bordes rojos de la pantalla: un fogonazo cada vez que golpean a Oru y un latido suave
/// mientras le queda una sola vida. Lo crea ColisionJugador junto con la barra de vida.
/// </summary>
public class AvisoDanio : MonoBehaviour
{
    private ColisionJugador jugador;
    private Image bordes;
    private Texture2D textura;
    private int vidaAnterior;
    private float fogonazo;
    private float latido;

    public static void Crear(ColisionJugador jugador)
    {
        if (FindAnyObjectByType<AvisoDanio>() != null) return;
        new GameObject("HUD_AvisoDanio").AddComponent<AvisoDanio>().Vincular(jugador);
    }

    void Vincular(ColisionJugador oru)
    {
        jugador = oru;
        vidaAnterior = oru.VidaActual;
        oru.OnVidaCambiada += AlCambiarVida;

        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40; // Por debajo de la barra de vida

        GameObject obj = new GameObject("Bordes");
        obj.transform.SetParent(transform, false);
        bordes = obj.AddComponent<Image>();
        bordes.raycastTarget = false;
        RectTransform rt = bordes.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        bordes.sprite = CrearSprite();
        bordes.color = Color.clear;
    }

    void OnDestroy()
    {
        if (jugador != null) jugador.OnVidaCambiada -= AlCambiarVida;
        if (bordes != null && bordes.sprite != null) Destroy(bordes.sprite);
        if (textura != null) Destroy(textura);
    }

    void AlCambiarVida(int vida, int maxima)
    {
        if (vida < vidaAnterior)
        {
            fogonazo = 1f;
            Efectos.Sacudir(vida <= 0 ? 0.8f : 0.5f);
        }
        vidaAnterior = vida;
    }

    void Update()
    {
        fogonazo = Mathf.MoveTowards(fogonazo, 0f, Time.deltaTime / 0.45f);

        // Dos golpes de corazón y una pausa
        float objetivo = vidaAnterior == 1 ? 1f : 0f;
        latido = Mathf.MoveTowards(latido, objetivo, Time.deltaTime * 2f);
        float t = Mathf.Repeat(Time.time, 1.15f);
        float pulso = Mathf.Exp(-Mathf.Pow((t - 0.12f) / 0.09f, 2f)) + 0.7f * Mathf.Exp(-Mathf.Pow((t - 0.38f) / 0.11f, 2f));

        float alfa = Mathf.Max(fogonazo * fogonazo * 0.85f, latido * (0.17f + 0.24f * pulso));
        bordes.color = new Color(0.78f, 0.05f, 0.07f, alfa);
        bordes.enabled = alfa > 0.004f;
    }

    Sprite CrearSprite()
    {
        const int ANCHO = 160, ALTO = 90;
        textura = new Texture2D(ANCHO, ALTO, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color32[] px = new Color32[ANCHO * ALTO];
        for (int y = 0; y < ALTO; y++)
        {
            for (int x = 0; x < ANCHO; x++)
            {
                float dx = Mathf.Abs((x + 0.5f) / ANCHO * 2f - 1f), dy = Mathf.Abs((y + 0.5f) / ALTO * 2f - 1f);
                float d = Mathf.Pow(Mathf.Pow(dx, 3f) + Mathf.Pow(dy, 3f), 1f / 3f);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 1.16f, d));
                px[y * ANCHO + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }
        textura.SetPixels32(px);
        textura.Apply();
        return Sprite.Create(textura, new Rect(0, 0, ANCHO, ALTO), new Vector2(0.5f, 0.5f));
    }
}
