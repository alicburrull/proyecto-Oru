using System;
using UnityEngine;

/// <summary>
/// Todos los sonidos del juego, con lo que es cada uno, cuándo suena y si está encendido.
/// El archivo es Sounds/Resources/ListaSonidos.asset y se maneja desde Herramientas > Sonidos del juego.
/// </summary>
public class ListaSonidos : ScriptableObject
{
    [Serializable]
    public class Entrada
    {
        public AudioClip clip;
        [Tooltip("Nombre del clip. Solo hace falta en los que se crean por código y no tienen archivo.")]
        public string nombre;
        public string grupo;
        public string queEs;
        public string cuandoSuena;
        [Tooltip("Añadido con la pausa, los logros, la animación del gusano o el capítulo 2")]
        public bool nuevo;
        public bool suena;
    }

    public Entrada[] sonidos = new Entrada[0];

    public Entrada Buscar(AudioClip clip)
    {
        foreach (Entrada e in sonidos)
        {
            if (ReferenceEquals(e.clip, clip)) return e;
        }
        string nombre = clip.name;
        foreach (Entrada e in sonidos)
        {
            if (e.clip == null && e.nombre == nombre) return e;
        }
        return null;
    }
}
