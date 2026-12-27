using System;
using System.Collections.Generic;
using UnityEngine;

public enum MetalLogro { Bronce, Plata, Oro, Platino }

public class Logro
{
    public readonly string id;
    public readonly MetalLogro metal;
    public readonly string nombre;
    public readonly string descripcion;
    public readonly bool oculto;

    public Logro(string id, MetalLogro metal, string nombre, string descripcion, bool oculto = false)
    {
        this.id = id;
        this.metal = metal;
        this.nombre = nombre;
        this.descripcion = descripcion;
        this.oculto = oculto;
    }
}

/// <summary>
/// Lista de logros, su guardado (PlayerPrefs) y las reglas para conseguirlos.
/// Los scripts del juego solo avisan de lo que pasa (Logros.EnemigoDerrotado(), Logros.GolpeRecibido()...);
/// GestorLogros enseña el aviso y el menú principal pinta la lista.
/// El dibujo de cada logro está en Texturas/Resources/Logros con el nombre de su id.
/// </summary>
public static class Logros
{
    public const string TEXTO_OCULTO = "???";
    public const string ICONO_OCULTO = "oculto";
    public const int ENEMIGOS_CONTROL_PLAGAS = 25;

    private const string ESCENA_PRIMER_NIVEL = "Nivel1";
    private const string CLAVE_LOGRO = "Oru_Logro_";
    private const string CLAVE_ENEMIGOS = "Oru_Logros_EnemigosDerrotados";
    private const string CLAVE_LATIDOS = "Oru_Logros_Latidos";
    public const int LATIDOS_MARCAPASOS = 40;
    private static int golpesAlEmpezarTramo;

    /// <summary>En el orden en que se ven en el menú.</summary>
    public static readonly Logro[] Todos =
    {
        new Logro("primer_tajo",   MetalLogro.Bronce,  "Primer tajo",        "Derrota a tu primer enemigo."),
        new Logro("primer_huevo",  MetalLogro.Bronce,  "Algo late dentro",   "Recoge tu primer huevo de dinosaurio."),
        new Logro("nivel1",        MetalLogro.Bronce,  "Adiós, pradera",     "Supera el Nivel 1."),
        new Logro("peonza",        MetalLogro.Bronce,  "Peonza",             "Golpea a un enemigo con el ataque cargado."),
        new Logro("cura",          MetalLogro.Bronce,  "Tirita",             "Cúrate con un orbe rojo."),
        new Logro("muerte",        MetalLogro.Bronce,  "Vuelta al cascarón", "Muere por primera vez."),
        new Logro("golem",         MetalLogro.Plata,   "Montón de piedras",  "Derrota al Golem."),
        new Logro("planta",        MetalLogro.Plata,   "Poda radical",       "Derrota a la Planta Carnívora."),
        new Logro("nido",          MetalLogro.Plata,   "Nido completo",      "Reúne los 3 huevos en una misma partida."),
        new Logro("plagas",        MetalLogro.Plata,   "Control de plagas",  "Derrota a 25 enemigos en total."),
        new Logro("por_los_pelos", MetalLogro.Plata,   "Por los pelos",      "Derrota a un jefe con una sola marca de vida."),
        new Logro("final",         MetalLogro.Oro,     "El último huevo",    "Termina el capítulo 1."),
        new Logro("sin_morir",     MetalLogro.Oro,     "De un tirón",        "Termina el capítulo 1 sin morir ni una vez."),
        new Logro("sin_rasguno",   MetalLogro.Oro,     "Ni un rasguño",      "Derrota a un jefe sin recibir ni un golpe en todo el nivel."),
        // Capítulos 2 a 8
        new Logro("cap2",          MetalLogro.Plata,   "Mala digestión",     "Termina el capítulo 2."),
        new Logro("cap3",          MetalLogro.Plata,   "Echar raíces",       "Termina el capítulo 3."),
        new Logro("cap4",          MetalLogro.Plata,   "A contracorriente",  "Termina el capítulo 4."),
        new Logro("cap5",          MetalLogro.Plata,   "En la punta de la lengua", "Termina el capítulo 5."),
        new Logro("cap6",          MetalLogro.Plata,   "De todo corazón",    "Termina el capítulo 6."),
        new Logro("cap7",          MetalLogro.Oro,     "Matar el gusanillo", "Termina el capítulo 7."),
        new Logro("cap8",          MetalLogro.Oro,     "Ya no eres el último", "Termina el capítulo 8."),
        new Logro("clavar",        MetalLogro.Bronce,  "Chincheta",          "Cuélgate de una pared con la espada."),
        new Logro("rebotes",       MetalLogro.Bronce,  "El suelo es lava",   "Rebota 5 veces seguidas con el golpe en picado sin tocar el suelo."),
        new Logro("destello",      MetalLogro.Bronce,  "Sonríe a la cámara", "Suelta tu primer destello."),
        new Logro("aire",          MetalLogro.Bronce,  "Última bocanada",    "Coge aire cuando estás a punto de quedarte sin él."),
        new Logro("latidos",       MetalLogro.Bronce,  "Marcapasos",         "Da 40 latidos con la cáscara."),
        new Logro("limpio",        MetalLogro.Plata,   "Sin masticar",       "Escapa por la garganta del gusano sin que te toque nada."),
        new Logro("estatuas",      MetalLogro.Plata,   "Un, dos, tres, piedra", "Llega hasta La Estatua sin que nada te golpee en el pueblo."),
        new Logro("penultimo",     MetalLogro.Plata,   "Hermano mayor",      "Devuélvele el recuerdo a El Penúltimo."),
        new Logro("recuerdos",     MetalLogro.Plata,   "Me suena de algo",   "Encuentra todos los recuerdos del capítulo 1."),
        new Logro("media_docena",  MetalLogro.Plata,   "Huevera",            "Rescata 12 huevos."),
        new Logro("todos_huevos",  MetalLogro.Oro,     "Familia numerosa",   "Rescata los 24 huevos."),
        new Logro("intocable",     MetalLogro.Platino, "Intocable",          "Termina el juego entero sin que te golpeen ni una sola vez.", oculto: true)
    };

    public static event Action<Logro> AlDesbloquear;

    // Una partida empieza al cargar el Nivel 1, igual que el contador de huevos, y tiene que seguir entera hasta el final
    // y se guarda para poder dejarla a medias y continuar otro día
    private const string CLAVE_GOLPES = "Oru_Partida_Golpes";
    private const string CLAVE_MUERTES = "Oru_Partida_Muertes";
    private const string CLAVE_ENTERA = "Oru_Partida_Entera";
    private static bool partidaDesdeElPrincipio { get => PlayerPrefs.GetInt(CLAVE_ENTERA, 0) == 1; set => PlayerPrefs.SetInt(CLAVE_ENTERA, value ? 1 : 0); }
    private static int golpesPartida { get => PlayerPrefs.GetInt(CLAVE_GOLPES, 0); set => PlayerPrefs.SetInt(CLAVE_GOLPES, value); }
    private static int muertesPartida { get => PlayerPrefs.GetInt(CLAVE_MUERTES, 0); set => PlayerPrefs.SetInt(CLAVE_MUERTES, value); }
    private static int golpesNivel;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ReiniciarEstadoEstatico()
    {
        AlDesbloquear = null;
        golpesNivel = 0;
    }

    // =========================================================================
    // CONSULTA Y GUARDADO
    // =========================================================================

    public static int EnemigosDerrotados => PlayerPrefs.GetInt(CLAVE_ENEMIGOS, 0);

    public static bool Conseguido(Logro logro)
    {
        return PlayerPrefs.GetInt(CLAVE_LOGRO + logro.id, 0) == 1;
    }

    public static int ContarConseguidos()
    {
        int total = 0;
        foreach (Logro l in Todos)
        {
            if (Conseguido(l)) total++;
        }
        return total;
    }

    public static void ContarMetal(MetalLogro metal, out int conseguidos, out int total)
    {
        conseguidos = 0;
        total = 0;
        foreach (Logro l in Todos)
        {
            if (l.metal != metal) continue;
            total++;
            if (Conseguido(l)) conseguidos++;
        }
    }

    public static Logro Buscar(string id)
    {
        foreach (Logro l in Todos)
        {
            if (l.id == id) return l;
        }
        return null;
    }

    public static void Desbloquear(string id)
    {
        Logro logro = Buscar(id);
        if (logro == null)
        {
            Debug.LogError("[Logros] No existe el logro '" + id + "'.");
            return;
        }
        if (Conseguido(logro)) return;

        PlayerPrefs.SetInt(CLAVE_LOGRO + id, 1);
        PlayerPrefs.Save();
        Debug.Log("[Logros] Conseguido: " + logro.nombre + " (" + logro.metal + ")");
        AlDesbloquear?.Invoke(logro);
    }

    public static void BorrarTodos()
    {
        foreach (Logro l in Todos)
        {
            PlayerPrefs.DeleteKey(CLAVE_LOGRO + l.id);
        }
        PlayerPrefs.DeleteKey(CLAVE_ENEMIGOS);
        PlayerPrefs.DeleteKey(CLAVE_LATIDOS);
        PlayerPrefs.Save();
    }

    // =========================================================================
    // LO QUE PASA EN EL JUEGO
    // =========================================================================

    public static void EscenaCargada(string nombreEscena)
    {
        golpesNivel = 0;

        if (nombreEscena == ESCENA_PRIMER_NIVEL)
        {
            partidaDesdeElPrincipio = true;
            golpesPartida = 0;
            muertesPartida = 0;
        }
    }

    public static void GolpeRecibido()
    {
        golpesPartida++;
        golpesNivel++;
    }

    public static void Muerte()
    {
        muertesPartida++;
        Desbloquear("muerte");
    }

    public static void EnemigoDerrotado()
    {
        int total = EnemigosDerrotados + 1;
        PlayerPrefs.SetInt(CLAVE_ENEMIGOS, total);

        Desbloquear("primer_tajo");
        if (total >= ENEMIGOS_CONTROL_PLAGAS) Desbloquear("plagas");
    }

    public static void GolpeCargado()
    {
        Desbloquear("peonza");
    }

    public static void Curado()
    {
        Desbloquear("cura");
    }

    public static void HuevoRecogido(int recogidos, int maximo)
    {
        Desbloquear("primer_huevo");
        if (recogidos >= maximo) Desbloquear("nido");
    }

    /// <param name="id">Logro propio del jefe ("golem", "planta"). Vacío si no tiene.</param>
    public static void JefeDerrotado(string id)
    {
        if (!string.IsNullOrEmpty(id)) Desbloquear(id);

        ColisionJugador jugador = UnityEngine.Object.FindAnyObjectByType<ColisionJugador>();
        if (jugador != null && jugador.VidaActual == 1) Desbloquear("por_los_pelos");
        if (golpesNivel == 0) Desbloquear("sin_rasguno");
    }

    public static void NivelSuperado(string nombreEscena)
    {
        if (nombreEscena == ESCENA_PRIMER_NIVEL) Desbloquear("nivel1");
    }

    public static void DemoTerminada()
    {
        Desbloquear("final");
        if (!partidaDesdeElPrincipio) return;

        if (muertesPartida == 0) Desbloquear("sin_morir");
    }

    /// <summary>Se llama al terminar el último capítulo.</summary>
    public static void JuegoTerminado()
    {
        Desbloquear("cap8");
        if (partidaDesdeElPrincipio && golpesPartida == 0) Desbloquear("intocable");
    }

    public static void CapituloTerminado(int capitulo)
    {
        if (capitulo >= 2) Desbloquear("cap" + capitulo);
    }

    public static void HuevosRescatados(int total, int maximo)
    {
        if (total >= 12) Desbloquear("media_docena");
        if (total >= maximo) Desbloquear("todos_huevos");
    }

    public static void LatidoDado()
    {
        int n = PlayerPrefs.GetInt(CLAVE_LATIDOS, 0) + 1;
        PlayerPrefs.SetInt(CLAVE_LATIDOS, n);
        if (n >= LATIDOS_MARCAPASOS) Desbloquear("latidos");
    }

    /// <summary>Desde aquí hasta Logros.TramoLimpio no se puede recibir ningún golpe.</summary>
    public static void EmpiezaTramo()
    {
        golpesAlEmpezarTramo = golpesNivel;
    }

    public static bool TramoLimpio => golpesNivel == golpesAlEmpezarTramo;

    public static void EmpiezaJefe(string escena)
    {
        if (escena == "Cap5_Pueblo" && golpesNivel == 0) Desbloquear("estatuas");
    }

    /// <summary>Al empezar por un capítulo suelto, la partida ya no cuenta para los logros de juego entero.</summary>
    public static void PartidaIncompleta()
    {
        partidaDesdeElPrincipio = false;
    }
}
