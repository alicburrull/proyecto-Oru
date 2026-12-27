using UnityEngine;

/// <summary>
/// Lo que Oru ha ido aprendiendo. INSTRUCCIONES solo cuenta lo que ya sabe hacer, y se avisa cuando hay algo nuevo por leer.
/// Una habilidad se apunta la primera vez que sale su letrero (PistaHabilidad), por el título.
/// Para añadir una: una línea en Todas y su texto en Idiomas/Resources/Textos.txt.
/// </summary>
public static class Habilidades
{
    public class Habilidad
    {
        public readonly string id, letrero, texto;
        public readonly int capitulo;

        public Habilidad(string id, int capitulo, string letrero, string texto)
        {
            this.id = id;
            this.capitulo = capitulo;
            this.letrero = letrero;
            this.texto = texto;
        }
    }

    public static readonly Habilidad[] Todas =
    {
        new Habilidad("clavar",   2, "CLAVAR LA ESPADA",    "@hab_clavar"),
        new Habilidad("picado",   2, "GOLPE EN PICADO",     "@hab_picado"),
        new Habilidad("cascara",  3, "ENCENDER LA CÁSCARA", "@hab_cascara"),
        new Habilidad("destello", 3, "DESTELLO",            "@hab_destello"),
        new Habilidad("nadar",    4, "NADAR",               "@hab_nadar"),
        new Habilidad("marea",    4, "LLAMAR A LA MAREA",   "@hab_marea"),
        new Habilidad("recordar", 5, "RECORDAR",            "@hab_recordar"),
        new Habilidad("latidos",  6, "DAR EL LATIDO",       "@hab_latidos")
    };

    private const string CLAVE = "Oru_Habilidad_"; // 0: no la sabe. 1: aprendida y sin leer. 2: ya leída en INSTRUCCIONES
    private static bool? nuevas;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        nuevas = null;
    }

    /// <summary>También cuentan las de los capítulos ya pasados, por las partidas de antes de que existiera esta lista.</summary>
    public static bool Aprendida(Habilidad h)
    {
        return PlayerPrefs.GetInt(CLAVE + h.id, 0) > 0 || Progreso.CapituloMaximo > h.capitulo;
    }

    public static bool SinLeer(Habilidad h)
    {
        return PlayerPrefs.GetInt(CLAVE + h.id, 0) == 1;
    }

    /// <summary>Hay alguna habilidad aprendida que todavía no se ha visto en INSTRUCCIONES.</summary>
    public static bool HayNuevas
    {
        get
        {
            if (nuevas == null)
            {
                nuevas = false;
                foreach (Habilidad h in Todas) if (SinLeer(h)) nuevas = true;
            }
            return nuevas.Value;
        }
    }

    /// <returns>true si ese letrero enseña una habilidad que Oru no tenía.</returns>
    public static bool Aprender(string letrero)
    {
        foreach (Habilidad h in Todas)
        {
            if (h.letrero != letrero) continue;
            if (Aprendida(h)) return false;
            PlayerPrefs.SetInt(CLAVE + h.id, 1);
            PlayerPrefs.Save();
            nuevas = true;
            return true;
        }
        return false;
    }

    public static void MarcarLeidas()
    {
        if (!HayNuevas) return;
        foreach (Habilidad h in Todas) if (SinLeer(h)) PlayerPrefs.SetInt(CLAVE + h.id, 2);
        PlayerPrefs.Save();
        nuevas = false;
    }
}
