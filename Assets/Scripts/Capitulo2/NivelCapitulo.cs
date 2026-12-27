using UnityEngine;

/// <summary>
/// Ficha de un nivel a partir del capítulo 2. Cada escena lleva uno y aquí se decide todo lo que cambia
/// de un nivel a otro: qué habilidades tiene Oru, la música, los pasos, el ambiente y a dónde se guarda la partida.
/// Los demás scripts preguntan a NivelCapitulo.Actual, así que un nivel nuevo no obliga a tocar código.
/// </summary>
[DefaultExecutionOrder(-50)]
public class NivelCapitulo : MonoBehaviour
{
    public enum Ambiente { Ninguno, Garganta, Estomago, Nido, Bosque, Tronco, Profundo, Arbol,
        Playa, Arrecife, Fosa, Mar, Gris, Pueblo, Papel, Olvido, Venas, Pulmones, CorazonMadre, Temblor, Espalda, Nubes, Camino, NidoFinal }

    public static NivelCapitulo Actual { get; private set; }

    [Header("Partida")]
    public int capitulo = 2;
    [Tooltip("Nombre que se enseña en CONTINUAR")]
    public string nombre = "La garganta";

    [Header("Habilidades de Oru en este nivel")]
    public bool clavarEspada = true;
    public bool golpePicado = false;
    [Tooltip("La cáscara se enciende con cada latido (necesita un LatidoCorazon en la escena)")]
    public bool latidoCascara = false;
    [Tooltip("Oru enciende la cáscara cuando quiere (capítulo 3)")]
    public bool luzCascara = false;
    [Tooltip("Además puede soltar un destello")]
    public bool destello = false;
    [Tooltip("Segundos que aguanta encendida la cáscara. 0 = lo normal")]
    public float segundosLuz = 0f;
    [Tooltip("Oru nada en las masas de agua (capítulo 4)")]
    public bool nadar = false;
    [Tooltip("Bajo el agua se le acaba el aire")]
    public bool aireLimitado = false;
    [Tooltip("La cáscara encendida enseña cómo era el sitio antes (capítulo 5)")]
    public bool recuerdos = false;

    [Header("Sonido")]
    public AudioClip musica;
    public AudioClip paso;

    [Header("Imagen")]
    public Ambiente ambiente = Ambiente.Garganta;
    public Color colorPolvo = new Color(0.85f, 0.42f, 0.38f);

    void Awake()
    {
        Actual = this;
    }

    void Start()
    {
        Progreso.Guardar(gameObject.scene.name, capitulo, nombre);

        ColisionJugador oru = FindAnyObjectByType<ColisionJugador>();
        if (oru == null) return;
        if (clavarEspada) oru.gameObject.AddComponent<ClavarEspada>();
        if (golpePicado) oru.gameObject.AddComponent<GolpePicado>();
        if (luzCascara)
        {
            oru.gameObject.AddComponent<LuzCascara>().puedeDestello = destello;
            BarraLuzHUD.Crear();
            if (segundosLuz > 0f) LuzCascara.Actual.segundosEncendida = segundosLuz;
            LuzCascara.Actual.segundosEncendida *= Huevos.FactorCascara;
        }
        if (recuerdos) oru.gameObject.AddComponent<Memoria>();
        if (nadar) oru.gameObject.AddComponent<Nadar>();
        if (aireLimitado) oru.gameObject.AddComponent<Aire>();
    }

    void OnDestroy()
    {
        if (Actual == this) Actual = null;
    }
}
