using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Partida guardada (PlayerPrefs): el nivel en el que está Oru, los huevos que llevaba al entrar
/// y el capítulo más avanzado al que ha llegado. Se guarda solo al entrar en cada nivel.
/// </summary>
public static class Progreso
{
    private const string CLAVE_ESCENA = "Oru_Partida_Escena";
    private const string CLAVE_NOMBRE = "Oru_Partida_Nombre";
    private const string CLAVE_HUEVOS = "Oru_Partida_Huevos";
    private const string CLAVE_IDS = "Oru_Partida_IdsHuevos";
    private const string CLAVE_CAPITULO = "Oru_Capitulo_Maximo";

    public const string ESCENA_CAPITULO_1 = "Nivel1";
    public const string ESCENA_CAPITULO_2 = "Cap2_Garganta";
    public const string ESCENA_CAPITULO_3 = "Cap3_Raices";

    /// <summary>Nombre y primera escena de cada capítulo. Al añadir uno aquí ya sale en el menú.</summary>
    private static readonly string[,] capitulos =
    {
        { "RECORDAR", ESCENA_CAPITULO_1 }, { "ESCAPE", ESCENA_CAPITULO_2 }, { "RAÍCES", ESCENA_CAPITULO_3 }, { "MAREA", "Cap4_Playa" },
        { "OLVIDO", "Cap5_Pradera" }, { "LATIDO", "Cap6_Venas" }, { "DESPERTAR", "Cap7_Temblor" }, { "EL ÚLTIMO HUEVO", "Cap8_Camino" }
    };

    public static int Capitulos => capitulos.GetLength(0);
    public static string NombreDe(int capitulo) => capitulos[capitulo - 1, 0];
    public static string EscenaDe(int capitulo) => capitulos[capitulo - 1, 1];

    public static int CapituloMaximo => PlayerPrefs.GetInt(CLAVE_CAPITULO, 1);
    public static string EscenaGuardada => PlayerPrefs.GetString(CLAVE_ESCENA, "");
    public static string NombreGuardado => PlayerPrefs.GetString(CLAVE_NOMBRE, "");

    /// <summary>Hay algo que continuar: una partida que ya pasó del primer nivel.</summary>
    public static bool HayPartida => EscenaGuardada != "" && EscenaGuardada != ESCENA_CAPITULO_1 && Application.CanStreamedLevelBeLoaded(EscenaGuardada);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Arrancar()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
        AlCargarEscena(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        // Los niveles del capítulo 1 no llevan ficha NivelCapitulo
        switch (escena.name)
        {
            case "Nivel1": Guardar(escena.name, 1, "La pradera"); break;
            case "Nivel2": Guardar(escena.name, 1, "El desierto"); break;
            case "Nivel3": Guardar(escena.name, 1, "La cueva"); break;
        }
    }

    public static void Guardar(string escena, int capitulo, string nombre)
    {
        GestorHuevosMejora huevos = GestorHuevosMejora.Instancia;
        int cuantos = escena == ESCENA_CAPITULO_1 || huevos == null ? 0 : huevos.HuevosRecogidos;

        PlayerPrefs.SetString(CLAVE_ESCENA, escena);
        PlayerPrefs.SetString(CLAVE_NOMBRE, nombre);
        PlayerPrefs.SetInt(CLAVE_HUEVOS, cuantos);
        PlayerPrefs.SetString(CLAVE_IDS, cuantos > 0 ? huevos.IdsComoTexto() : "");
        if (capitulo > CapituloMaximo) PlayerPrefs.SetInt(CLAVE_CAPITULO, capitulo);
        if (capitulo > 1 && capitulo <= Capitulos && escena == EscenaDe(capitulo)) PlayerPrefs.SetInt(ClaveHuevosDe(capitulo), cuantos);
        PlayerPrefs.Save();
    }

    /// <summary>Los huevos que llevaba Oru la última vez que empezó ese capítulo.</summary>
    private static string ClaveHuevosDe(int capitulo) => "Oru_Capitulo" + capitulo + "_Huevos";

    /// <summary>Devuelve a Oru los huevos que tenía. Llamar justo antes de cargar el nivel.</summary>
    /// <param name="desdeCapitulo">Capítulo que se empieza desde el menú; 0 para continuar la partida guardada.</param>
    public static void RestaurarHuevos(int desdeCapitulo = 0)
    {
        bool capituloSuelto = desdeCapitulo > 0;
        int cuantos = PlayerPrefs.GetInt(capituloSuelto ? ClaveHuevosDe(desdeCapitulo) : CLAVE_HUEVOS, 0);
        string ids = capituloSuelto ? "" : PlayerPrefs.GetString(CLAVE_IDS, "");
        GestorHuevosMejora.AsegurarInstancia().Restaurar(cuantos, ids);
    }
}
