using UnityEngine;

/// <summary>
/// Punto de paso de todos los sonidos del juego: mira en ListaSonidos si cada uno está encendido.
/// Se encienden y apagan desde Herramientas > Sonidos del juego, sin tocar código ni borrar archivos.
/// En código nuevo: fuente.Sonar(clip, volumen) en vez de PlayOneShot, y Sonidos.Aplicar(fuente) antes de Play().
/// </summary>
public static class Sonidos
{
    private const string RECURSO = "ListaSonidos";
    private static ListaSonidos lista;

    /// <summary>Un sonido que no esté en la lista suena siempre.</summary>
    public static bool Suena(AudioClip clip)
    {
        if (clip == null) return false;
        if (lista == null) lista = Resources.Load<ListaSonidos>(RECURSO);
        if (lista == null) return true;

        ListaSonidos.Entrada e = lista.Buscar(clip);
        return e == null || e.suena;
    }

    public static void Sonar(this AudioSource fuente, AudioClip clip, float volumen = 1f)
    {
        if (Suena(clip)) fuente.PlayOneShot(clip, volumen * GestorAjustes.Efectos);
    }

    /// <summary>Para música y bucles: la fuente sigue en marcha, pero muda si su sonido está apagado.</summary>
    public static void Aplicar(AudioSource fuente)
    {
        if (fuente != null && fuente.clip != null) fuente.mute = !Suena(fuente.clip);
    }
}
