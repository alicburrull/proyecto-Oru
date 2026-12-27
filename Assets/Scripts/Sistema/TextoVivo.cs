using UnityEngine;
using UnityEngine.UI;

/// <summary>Rótulo que se vuelve a escribir cuando cambia el idioma o los controles. Lo pone Textos.Poner.</summary>
public class TextoVivo : MonoBehaviour
{
    private Text rotulo;
    private string original;

    public void Poner(Text t, string texto)
    {
        rotulo = t;
        original = texto;
        Escribir();
    }

    void OnEnable()
    {
        Textos.AlCambiarIdioma += Escribir;
        Entrada.AlCambiar += Escribir;
        Escribir();
    }

    void OnDisable()
    {
        Textos.AlCambiarIdioma -= Escribir;
        Entrada.AlCambiar -= Escribir;
    }

    void Escribir()
    {
        if (rotulo != null) rotulo.text = Textos.De(original);
    }
}
