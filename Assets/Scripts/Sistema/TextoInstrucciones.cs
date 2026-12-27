using System.Text;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El texto de INSTRUCCIONES, el mismo en el menú principal y en la pausa. Se escribe cada vez que se abre:
/// lo básico y las habilidades que Oru ya ha aprendido. Las que no se habían leído salen marcadas con NUEVA.
/// </summary>
[RequireComponent(typeof(Text))]
public class TextoInstrucciones : MonoBehaviour
{
    private Text rotulo;

    /// <summary>Crea el texto dentro de un panel, ocupándolo entero.</summary>
    public static void Crear(Transform cuerpo, Font fuente)
    {
        GameObject obj = MenuPrincipalController.CrearRect("TextoInstrucciones", cuerpo, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.offsetMin = new Vector2(36f, 16f);
        rt.offsetMax = new Vector2(-36f, -8f);

        Text t = obj.AddComponent<Text>();
        t.font = fuente;
        t.fontStyle = FontStyle.Normal;
        t.supportRichText = true;
        t.alignment = TextAnchor.MiddleLeft;
        t.lineSpacing = 1.24f;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        // Con todas las habilidades aprendidas la letra encoge un poco para que quepa
        t.verticalOverflow = VerticalWrapMode.Truncate;
        t.fontSize = 21;
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 15;
        t.resizeTextMaxSize = 21;
        t.color = MenuPrincipalController.ColorMarfil;
        t.raycastTarget = false;

        Shadow s = obj.AddComponent<Shadow>();
        s.effectColor = new Color(0f, 0f, 0f, 0.55f);
        s.effectDistance = new Vector2(1f, -2f);

        obj.AddComponent<TextoInstrucciones>();
    }

    void OnEnable()
    {
        rotulo = GetComponent<Text>();
        Textos.AlCambiarIdioma += Escribir;
        Entrada.AlCambiar += Escribir;
        Escribir();
    }

    void OnDisable()
    {
        Textos.AlCambiarIdioma -= Escribir;
        Entrada.AlCambiar -= Escribir;
        // Al cerrar el panel ya se han visto
        Habilidades.MarcarLeidas();
    }

    void Escribir()
    {
        StringBuilder s = new StringBuilder(Textos.De("@instr_base"));
        s.Append("\n\n").Append(Textos.De("@instr_aprendido")).Append('\n');
        bool alguna = false;
        foreach (Habilidades.Habilidad h in Habilidades.Todas)
        {
            if (!Habilidades.Aprendida(h)) continue;
            alguna = true;
            s.Append("  • ");
            if (Habilidades.SinLeer(h)) s.Append("<color=#FFBD4A><b>").Append(Textos.De("NUEVA")).Append("</b></color>  ");
            s.Append(Textos.De(h.texto)).Append('\n');
        }
        if (!alguna) s.Append("  • ").Append(Textos.De("@instr_nada")).Append('\n');
        s.Append('\n').Append(Textos.De("@instr_final"));
        rotulo.text = s.ToString();
    }
}
