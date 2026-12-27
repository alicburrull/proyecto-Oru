using UnityEditor;
using UnityEngine;

/// <summary>
/// Atajo para ver el final de la demo sin tener que derrotar a la Planta: en Play, dentro de un nivel.
/// </summary>
public static class ProbarFinalDemo
{
    private const string MENU = "Herramientas/Probar final de la demo";

    [MenuItem(MENU)]
    static void Probar()
    {
        FinalDemo.Reproducir();
    }

    [MenuItem(MENU, true)]
    static bool PuedeProbar()
    {
        return Application.isPlaying && !FinalDemo.EnCurso;
    }
}
