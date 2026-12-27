using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Idioma del juego. Los textos se escriben en español en el código y en las escenas, y aquí se cambian al mostrarlos.
/// La tabla está en Idiomas/Resources/Textos.txt: una línea por texto con tres columnas separadas por tabuladores
/// (original, español, inglés). En español se pone "=" cuando es igual que el original.
/// Los controles van entre llaves, {Saltar}, y salen con la tecla o el botón que tenga puesto cada jugador.
/// Textos.Poner(texto, "JUGAR") deja el rótulo enganchado: cambia solo con el idioma y con los controles.
/// </summary>
public static class Textos
{
    private static Dictionary<string, string[]> tabla;
    private static readonly HashSet<string> avisados = new HashSet<string>();
    private static bool? ingles;

    public static event System.Action AlCambiarIdioma;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        AlCambiarIdioma = null;
        tabla = null;
        ingles = null;
        avisados.Clear();
    }

    public static bool Ingles
    {
        get
        {
            if (ingles == null)
            {
                // La primera vez, el idioma del ordenador
                bool delSistema = !(Application.systemLanguage == SystemLanguage.Spanish || Application.systemLanguage == SystemLanguage.Catalan || Application.systemLanguage == SystemLanguage.Basque);
                ingles = PlayerPrefs.GetInt("Oru_Ajuste_Ingles", delSistema ? 1 : 0) == 1;
            }
            return ingles.Value;
        }
        set
        {
            if (Ingles == value) return;
            ingles = value;
            PlayerPrefs.SetInt("Oru_Ajuste_Ingles", value ? 1 : 0);
            PlayerPrefs.Save();
            AlCambiarIdioma?.Invoke();
        }
    }

    public static string De(string original)
    {
        if (string.IsNullOrEmpty(original)) return original;
        if (original[0] == '=') return original.Substring(1); // Ya viene traducido, con sus números puestos
        if (tabla == null) Leer();

        // "CAPÍTULO {0}|3": la frase y sus números
        int corte = original.IndexOf('|');
        if (corte > 0 && tabla.ContainsKey(original.Substring(0, corte))) return Con(original.Substring(0, corte), original.Substring(corte + 1).Split('|'));

        string t = original;
        if (tabla.TryGetValue(original, out string[] fila)) t = Ingles ? fila[1] : fila[0];
        else if (Ingles && avisados.Add(original)) Debug.LogWarning("[Textos] Sin traducir: " + original);
        return t.IndexOf('{') < 0 ? t : PonerControles(t);
    }

    /// <summary>Con huecos: Textos.Con("{0} de {1} conseguidos", 3, 15).</summary>
    public static string Con(string original, params object[] datos)
    {
        string t = De(original);
        for (int i = 0; i < datos.Length; i++) t = t.Replace("{" + i + "}", datos[i].ToString());
        return t;
    }

    static string PonerControles(string t)
    {
        StringBuilder s = new StringBuilder();
        for (int i = 0; i < t.Length; i++)
        {
            int fin = t[i] == '{' ? t.IndexOf('}', i) : -1;
            if (fin > 0 && System.Enum.TryParse(t.Substring(i + 1, fin - i - 1), out Accion a) && !char.IsDigit(t[i + 1]))
            {
                s.Append(Entrada.Nombre(a));
                i = fin;
            }
            else s.Append(t[i]);
        }
        return s.ToString();
    }

    static void Leer()
    {
        tabla = new Dictionary<string, string[]>();
        TextAsset archivo = Resources.Load<TextAsset>("Textos");
        if (archivo == null)
        {
            Debug.LogError("[Textos] Falta Idiomas/Resources/Textos.txt");
            return;
        }
        foreach (string linea in archivo.text.Split('\n'))
        {
            string[] c = linea.TrimEnd('\r').Split('\t');
            if (c.Length < 3 || c[0].StartsWith("#")) continue;
            for (int i = 0; i < 3; i++) c[i] = c[i].Replace("\\n", "\n");
            tabla[c[0]] = new[] { c[1] == "=" ? c[0] : c[1], c[2] };
        }
    }

    public static bool Existe(string original)
    {
        if (tabla == null) Leer();
        return tabla.ContainsKey(original);
    }

    public static void Poner(Text rotulo, string original)
    {
        TextoVivo v = rotulo.GetComponent<TextoVivo>();
        if (v == null) v = rotulo.gameObject.AddComponent<TextoVivo>();
        v.Poner(rotulo, original);
    }
}
