using UnityEngine;
using UnityEngine.UI;

/// <summary>Etiqueta NUEVA que se pega a un botón de INSTRUCCIONES mientras haya habilidades sin leer.</summary>
public class MarcaNueva : MonoBehaviour
{
    private GameObject marca;

    /// <param name="donde">Desde la esquina superior derecha del botón.</param>
    public static void Poner(GameObject boton, Vector2 donde, Font fuente)
    {
        Vector2 esquina = new Vector2(1f, 1f);
        GameObject obj = MenuPrincipalController.CrearRect("MarcaNueva", boton.transform, esquina, esquina, donde, new Vector2(78f, 28f));
        Image fondo = obj.AddComponent<Image>();
        fondo.sprite = MenuPrincipalController.CrearSpriteMarcoRedondeado(32, 10, 0, Color.white, Color.white);
        fondo.type = Image.Type.Sliced;
        fondo.color = MenuPrincipalController.ColorAmbar;
        fondo.raycastTarget = false;

        Text t = MenuPrincipalController.CrearRect("Texto", obj.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).AddComponent<Text>();
        t.font = fuente;
        t.fontSize = 17;
        t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.color = new Color(0.10f, 0.07f, 0.03f, 1f);
        t.raycastTarget = false;
        Textos.Poner(t, "NUEVA");

        MarcaNueva m = boton.AddComponent<MarcaNueva>();
        m.marca = obj;
        m.Update();
    }

    void Update()
    {
        if (marca != null && marca.activeSelf != Habilidades.HayNuevas) marca.SetActive(Habilidades.HayNuevas);
    }
}
