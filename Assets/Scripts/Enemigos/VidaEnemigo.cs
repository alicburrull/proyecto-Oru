using System.Collections;
using UnityEngine;

public class VidaEnemigo : MonoBehaviour, IDaniable
{
    public int vidaMaxima = 3;
    public float duracionParpadeo = 0.1f;
    [Tooltip("Tiene caparazón: solo le hace daño el golpe en picado (capítulo 2)")]
    public bool soloConPicado = false;
    /// <summary>Ahora mismo no se le puede hacer daño (las sombras del capítulo 3 a oscuras).</summary>
    [HideInInspector] public bool protegido;

    [Header("Drop de curación (1 cada 2 enemigos básicos derrotados)")]
    [Tooltip("Deja desmarcado para que tanto hormigas como murciélagos suelten un orbe rojo cada 2 bajas.")]
    public bool desactivarDrop = false;
    public int enemigosPorDrop = 2;

    private static int contadorEnemigosDerrotados = 0;

    private int vidaActual;
    private Renderer[] renderersModelo;
    private Coroutine rutinaParpadeo;

    void Awake()
    {
        vidaActual = vidaMaxima;
        if (enemigosPorDrop <= 0) enemigosPorDrop = 2;
    }

    void Start()
    {
        renderersModelo = GetComponentsInChildren<Renderer>(true);
    }

    public void RecibirDanio(int cantidad)
    {
        if (protegido || (soloConPicado && !GolpePicado.Golpeando))
        {
            SendMessage("AlPararGolpe", SendMessageOptions.DontRequireReceiver);
            return;
        }

        vidaActual -= cantidad;
        Debug.Log(gameObject.name + " vida: " + vidaActual);

        if (vidaActual <= 0)
        {
            ComprobarDropCuracion();
            Logros.EnemigoDerrotado();
            Efectos.EnemigoRoto(gameObject);
            Destroy(gameObject);
            return;
        }

        if (rutinaParpadeo != null) StopCoroutine(rutinaParpadeo);
        rutinaParpadeo = StartCoroutine(ParpadearUnGolpe());
    }

    void ComprobarDropCuracion()
    {
        if (desactivarDrop) return;

        int cadaCuantos = enemigosPorDrop > 0 ? enemigosPorDrop : 2;
        contadorEnemigosDerrotados++;
        if (contadorEnemigosDerrotados % cadaCuantos == 0)
        {
            OrbeCuracion.CrearEn(transform.position);
            Debug.Log("Drop de curación soltado tras derrotar " + contadorEnemigosDerrotados + " enemigos básicos.");
        }
    }

    IEnumerator ParpadearUnGolpe()
    {
        EstablecerVisibilidad(false);
        yield return new WaitForSeconds(duracionParpadeo);
        EstablecerVisibilidad(true);
        rutinaParpadeo = null;
    }

    void EstablecerVisibilidad(bool visible)
    {
        if (renderersModelo == null) return;
        foreach (Renderer r in renderersModelo)
        {
            if (r == null) continue;
            if (transform.childCount > 0 && r.gameObject == gameObject) continue;
            r.enabled = visible;
        }
    }
}
