using UnityEngine;

/// <summary>
/// Huevos escondidos: tres por capítulo, y se guardan en cuanto se cogen aunque Oru muera después.
/// Los del capítulo 1 dan daño (GestorHuevosMejora). Desde el 2, completar los tres de un capítulo da una mejora para siempre:
/// una marca de vida o más luz en la cáscara. Los del 8 no dan nada: todos los rescatados aparecen en el nido del final.
/// </summary>
public static class Huevos
{
    public enum Mejora { Ninguna, Vida, Cascara }

    public const int POR_CAPITULO = 3;
    public const float LUZ_POR_MEJORA = 0.2f;

    private static readonly Mejora[] mejoras =
    {
        Mejora.Ninguna, Mejora.Vida, Mejora.Cascara, Mejora.Vida, Mejora.Cascara, Mejora.Cascara, Mejora.Vida, Mejora.Ninguna
    };

    public static event System.Action AlCambiar;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        AlCambiar = null;
    }

    public static int Maximo => Progreso.Capitulos * POR_CAPITULO;
    public static Mejora MejoraDe(int capitulo) => mejoras[capitulo - 1];
    private static string Clave(int capitulo, int cual) => "Oru_Huevo_" + capitulo + "_" + cual;

    public static bool Tiene(int capitulo, int cual)
    {
        return PlayerPrefs.GetInt(Clave(capitulo, cual), 0) == 1;
    }

    public static int DeCapitulo(int capitulo)
    {
        int n = 0;
        for (int i = 0; i < POR_CAPITULO; i++) if (Tiene(capitulo, i)) n++;
        return n;
    }

    public static bool Completo(int capitulo) => DeCapitulo(capitulo) == POR_CAPITULO;

    public static int Total
    {
        get
        {
            int n = 0;
            for (int c = 1; c <= Progreso.Capitulos; c++) n += DeCapitulo(c);
            return n;
        }
    }

    static int Cuantas(Mejora m)
    {
        int n = 0;
        for (int c = 1; c <= Progreso.Capitulos; c++) if (MejoraDe(c) == m && Completo(c)) n++;
        return n;
    }

    public static int VidaExtra => Cuantas(Mejora.Vida);
    /// <summary>Por cuánto se multiplica lo que dura encendida la cáscara.</summary>
    public static float FactorCascara => 1f + LUZ_POR_MEJORA * Cuantas(Mejora.Cascara);

    public static void Coger(int capitulo, int cual)
    {
        if (cual < 0 || cual >= POR_CAPITULO || Tiene(capitulo, cual)) return;
        PlayerPrefs.SetInt(Clave(capitulo, cual), 1);
        PlayerPrefs.Save();
        Logros.HuevosRescatados(Total, Maximo);
        AlCambiar?.Invoke();
    }
}
