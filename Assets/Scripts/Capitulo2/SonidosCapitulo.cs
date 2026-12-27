using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sonidos sueltos de los niveles del gusano. Los clips están en Sounds/Capitulo2/Resources/Cap2.
/// SonidosCapitulo.Tocar("clavar") o, si importa la distancia, SonidosCapitulo.TocarEn("anillo", posicion).
/// </summary>
public static class SonidosCapitulo
{
    private static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private static AudioSource[] fuentes;
    private static int turno;

    public static void Tocar(string nombre, float volumen = 1f, float tono = 1f)
    {
        if (!clips.TryGetValue(nombre, out AudioClip clip) || clip == null)
        {
            clip = Resources.Load<AudioClip>("Cap2/" + nombre);
            clips[nombre] = clip;
        }
        if (!Sonidos.Suena(clip)) return;

        if (fuentes == null || fuentes[0] == null)
        {
            GameObject obj = new GameObject("SonidosCapitulo");
            Object.DontDestroyOnLoad(obj);
            fuentes = new AudioSource[10];
            for (int i = 0; i < fuentes.Length; i++)
            {
                fuentes[i] = obj.AddComponent<AudioSource>();
                fuentes[i].playOnAwake = false;
            }
        }

        AudioSource f = fuentes[turno++ % fuentes.Length];
        f.pitch = tono;
        f.clip = clip;
        f.volume = volumen * GestorAjustes.Efectos;
        f.Play();
    }

    /// <summary>Se oye menos cuanto más lejos de la cámara, y nada fuera de pantalla.</summary>
    public static void TocarEn(string nombre, Vector3 sitio, float volumen = 1f, float tono = 1f)
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        float d = Vector2.Distance(cam.transform.position, sitio);
        float v = volumen * Mathf.InverseLerp(20f, 6f, d);
        if (v > 0.02f) Tocar(nombre, v, tono);
    }
}
