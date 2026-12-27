using UnityEditor;
using UnityEngine;

/// <summary>
/// Atajos para probar los logros sin tener que jugar.
/// </summary>
public static class ProbarLogros
{
    private const string MENU_AVISOS = "Herramientas/Logros/Ver un aviso de cada metal";
    private const string MENU_BORRAR = "Herramientas/Logros/Borrar todos los logros";

    // Enseña los avisos con su sonido, pero no desbloquea nada
    [MenuItem(MENU_AVISOS)]
    static void VerAvisos()
    {
        foreach (string id in new[] { "primer_tajo", "nido", "final", "intocable" })
        {
            GestorLogros.Instancia.MostrarAviso(Logros.Buscar(id));
        }
    }

    [MenuItem(MENU_AVISOS, true)]
    static bool PuedeVerAvisos()
    {
        return Application.isPlaying && GestorLogros.Instancia != null;
    }

    [MenuItem(MENU_BORRAR)]
    static void Borrar()
    {
        if (EditorUtility.DisplayDialog("Borrar logros", "Se borran todos los logros conseguidos en este ordenador. ¿Seguir?", "Borrar", "Cancelar"))
        {
            Logros.BorrarTodos();
        }
    }
}
