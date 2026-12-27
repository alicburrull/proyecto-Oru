using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Rellena la pantalla LOGROS del menú principal: una tarjeta por logro, tres por fila, con desplazamiento.
/// Los que faltan se ven apagados; los ocultos salen con ??? en el nombre y en la descripción hasta conseguirlos.
/// </summary>
public static class PanelLogros
{
    public static Color ColorMetal(MetalLogro metal)
    {
        switch (metal)
        {
            case MetalLogro.Platino: return new Color(0.70f, 0.92f, 1f, 1f);
            case MetalLogro.Oro: return new Color(1f, 0.78f, 0.24f, 1f);
            case MetalLogro.Plata: return new Color(0.80f, 0.86f, 0.92f, 1f);
            default: return new Color(0.90f, 0.58f, 0.34f, 1f);
        }
    }

    public static Sprite CargarIcono(string id)
    {
        Sprite sprite = Resources.Load<Sprite>("Logros/" + id);
        if (sprite == null) Debug.LogWarning("[Logros] Falta el dibujo Texturas/Resources/Logros/" + id + ".png");
        return sprite;
    }

    public static void Rellenar(Transform cuerpo, Font fuente, Sprite marco, Sprite circulo)
    {
        for (int i = cuerpo.childCount - 1; i >= 0; i--)
        {
            Object.Destroy(cuerpo.GetChild(i).gameObject);
        }

        CrearResumen(cuerpo, fuente, circulo);

        // Ventana con desplazamiento: ya no caben todos a la vez
        GameObject ventana = MenuPrincipalController.CrearRect("Ventana", cuerpo, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        ventana.AddComponent<RectMask2D>();
        ventana.AddComponent<Image>().color = Color.clear; // Para que la rueda y el arrastre funcionen también en los huecos
        GameObject rejilla = MenuPrincipalController.CrearRect("Rejilla", ventana.transform, new Vector2(0f, 1f), Vector2.one, Vector2.zero, Vector2.zero);
        rejilla.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
        rejilla.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        GridLayoutGroup grid = rejilla.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(496f, 132f);
        grid.spacing = new Vector2(14f, 11f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 3;
        grid.childAlignment = TextAnchor.UpperCenter;

        foreach (Logro logro in Logros.Todos)
        {
            CrearTarjeta(rejilla.transform, fuente, marco, logro);
        }

        GameObject carril = MenuPrincipalController.CrearRect("Carril", cuerpo, new Vector2(1f, 0f), Vector2.one, new Vector2(7f, 0f), new Vector2(8f, -8f));
        Image fondoCarril = carril.AddComponent<Image>();
        fondoCarril.sprite = marco;
        fondoCarril.type = Image.Type.Sliced;
        fondoCarril.color = new Color(1f, 1f, 1f, 0.08f);
        GameObject pastilla = MenuPrincipalController.CrearRect("Pastilla", carril.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image dibujo = pastilla.AddComponent<Image>();
        dibujo.color = MenuPrincipalController.ColorAmbar;
        Scrollbar barra = carril.AddComponent<Scrollbar>();
        barra.direction = Scrollbar.Direction.BottomToTop;
        barra.handleRect = pastilla.GetComponent<RectTransform>();
        barra.targetGraphic = dibujo;
        barra.navigation = new Navigation { mode = Navigation.Mode.None };

        ScrollRect lista = ventana.AddComponent<ScrollRect>();
        lista.viewport = ventana.GetComponent<RectTransform>();
        lista.content = rejilla.GetComponent<RectTransform>();
        lista.horizontal = false;
        lista.movementType = ScrollRect.MovementType.Clamped;
        lista.scrollSensitivity = 36f;
        lista.verticalScrollbar = barra;
        ventana.AddComponent<DesplazarLista>();
    }

    static void CrearResumen(Transform cuerpo, Font fuente, Sprite circulo)
    {
        // Va en la cabecera, por encima del cuerpo: total a la izquierda y metales a la derecha
        GameObject total = MenuPrincipalController.CrearRect("Total", cuerpo, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(420f, 40f));
        RectTransform totalRt = total.GetComponent<RectTransform>();
        totalRt.pivot = new Vector2(0f, 0.5f);
        totalRt.anchoredPosition = new Vector2(16f, 58f);
        EscribirTexto(total, fuente, Textos.Con("{0} de {1} conseguidos", Logros.ContarConseguidos(), Logros.Todos.Length), 23, FontStyle.Bold, TextAnchor.MiddleLeft, MenuPrincipalController.ColorMarfil);

        for (int i = 0; i < 4; i++)
        {
            MetalLogro metal = (MetalLogro)i;
            Logros.ContarMetal(metal, out int conseguidos, out int cuantos);

            Vector2 esquina = new Vector2(1f, 1f);
            float x = -98f * (3 - i) - 16f;
            GameObject punto = MenuPrincipalController.CrearRect("Punto" + metal, cuerpo, esquina, esquina, new Vector2(x - 66f, 58f), new Vector2(20f, 20f));
            Image img = punto.AddComponent<Image>();
            img.sprite = circulo;
            img.color = ColorMetal(metal);
            img.raycastTarget = false;

            GameObject cuenta = MenuPrincipalController.CrearRect("Cuenta" + metal, cuerpo, esquina, esquina, new Vector2(x - 24f, 58f), new Vector2(56f, 34f));
            EscribirTexto(cuenta, fuente, conseguidos + "/" + cuantos, 20, FontStyle.Bold, TextAnchor.MiddleLeft, MenuPrincipalController.ColorMarfilSuave);
        }
    }

    static void CrearTarjeta(Transform padre, Font fuente, Sprite marco, Logro logro)
    {
        bool conseguido = Logros.Conseguido(logro);
        bool secreto = logro.oculto && !conseguido;
        Color metal = ColorMetal(logro.metal);

        GameObject tarjeta = new GameObject("Logro_" + logro.id);
        tarjeta.transform.SetParent(padre, false);
        tarjeta.AddComponent<RectTransform>();
        Image fondo = tarjeta.AddComponent<Image>();
        fondo.sprite = marco;
        fondo.type = Image.Type.Sliced;
        fondo.color = conseguido ? new Color(0.17f, 0.24f, 0.25f, 0.98f) : new Color(0.09f, 0.12f, 0.13f, 0.92f);
        fondo.raycastTarget = false;

        Vector2 izquierda = new Vector2(0f, 0.5f);
        GameObject icono = MenuPrincipalController.CrearRect("Icono", tarjeta.transform, izquierda, izquierda, new Vector2(68f, 0f), new Vector2(116f, 116f));
        Image img = icono.AddComponent<Image>();
        img.sprite = CargarIcono(secreto ? Logros.ICONO_OCULTO : logro.id);
        img.color = conseguido || secreto ? Color.white : new Color(0.42f, 0.45f, 0.48f, 1f);
        img.preserveAspect = true;
        img.raycastTarget = false;

        Color colorNombre = MenuPrincipalController.ColorMarfil;
        Color colorTexto = MenuPrincipalController.ColorMarfilSuave;
        if (!conseguido)
        {
            colorNombre.a = 0.62f;
            colorTexto.a = 0.55f;
            metal.a = 0.62f;
        }

        string descripcion = Textos.De(logro.descripcion);
        if (logro.id == "plagas" && !conseguido)
        {
            descripcion += " (" + Mathf.Min(Logros.EnemigosDerrotados, Logros.ENEMIGOS_CONTROL_PLAGAS) + "/" + Logros.ENEMIGOS_CONTROL_PLAGAS + ")";
        }

        CrearLinea(tarjeta.transform, fuente, Textos.De(logro.metal.ToString().ToUpperInvariant()), 14, FontStyle.Bold, metal, -24f, 20f);
        CrearLinea(tarjeta.transform, fuente, secreto ? Logros.TEXTO_OCULTO : Textos.De(logro.nombre), 25, FontStyle.Bold, colorNombre, -51f, 34f);
        CrearLinea(tarjeta.transform, fuente, secreto ? Logros.TEXTO_OCULTO : descripcion, 18, FontStyle.Normal, colorTexto, -93f, 48f);
    }

    static void CrearLinea(Transform tarjeta, Font fuente, string contenido, int tamano, FontStyle estilo, Color color, float y, float alto)
    {
        GameObject obj = MenuPrincipalController.CrearRect("Texto", tarjeta, new Vector2(0f, 1f), Vector2.one, Vector2.zero, Vector2.zero);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.offsetMin = new Vector2(138f, y - alto * 0.5f);
        rt.offsetMax = new Vector2(-14f, y + alto * 0.5f);
        Text txt = EscribirTexto(obj, fuente, contenido, tamano, estilo, tamano == 18 ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft, color);
        if (tamano == 18) txt.horizontalOverflow = HorizontalWrapMode.Wrap;
    }

    public static Text EscribirTexto(GameObject obj, Font fuente, string contenido, int tamano, FontStyle estilo, TextAnchor alineacion, Color color)
    {
        Text txt = obj.AddComponent<Text>();
        txt.text = contenido;
        txt.font = fuente;
        txt.fontSize = tamano;
        txt.fontStyle = estilo;
        txt.alignment = alineacion;
        txt.color = color;
        txt.horizontalOverflow = HorizontalWrapMode.Overflow;
        txt.verticalOverflow = VerticalWrapMode.Overflow;
        txt.raycastTarget = false;

        Shadow sombra = obj.AddComponent<Shadow>();
        sombra.effectColor = new Color(0f, 0f, 0f, 0.65f);
        sombra.effectDistance = new Vector2(0f, -2f);
        return txt;
    }
}

/// <summary>Mueve una lista larga con las teclas de arriba y abajo o con el mando.</summary>
public class DesplazarLista : MonoBehaviour
{
    public float velocidad = 1100f;
    private ScrollRect lista;

    void Start()
    {
        lista = GetComponent<ScrollRect>();
        lista.verticalNormalizedPosition = 1f;
    }

    void Update()
    {
        float v = (Entrada.Mantenida(Accion.Arriba) ? 1f : 0f) - (Entrada.Mantenida(Accion.Abajo) ? 1f : 0f);
        float sobra = lista.content.rect.height - lista.viewport.rect.height;
        if (v != 0f && sobra > 1f) lista.verticalNormalizedPosition = Mathf.Clamp01(lista.verticalNormalizedPosition + v * velocidad * Time.unscaledDeltaTime / sobra);
    }
}
