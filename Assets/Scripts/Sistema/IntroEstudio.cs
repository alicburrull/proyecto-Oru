using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// La animación de indierocadevs. Es la primera escena del juego: sale una sola vez, al abrirlo, después de la de
/// Unity y antes del menú (al volver al menú desde un nivel no se repite).
/// Se salta con cualquier tecla, clic o botón del mando. Si el vídeo falla o no arranca, pasa al menú sin más.
/// Suena con el volumen de los efectos de Ajustes.
/// </summary>
public class IntroEstudio : MonoBehaviour
{
    public VideoClip video;
    public string escenaSiguiente = "MenuPrincipal";

    private const float ESPERA_LOGO_UNITY = 15f;
    private const float ESPERA_VIDEO = 5f;
    /// <summary>A partir de aquí el logo ya está quieto: si cargar el menú da un tirón, no se nota.</summary>
    private const float SEGUNDO_CARGA = 5.3f;
    private const float FUNDIDO_SALTAR = 0.25f;
    private const float FUNDIDO_MENU = 0.6f;

    private VideoPlayer reproductor;
    private AudioSource fuente;
    private RenderTexture lienzo;
    private RectTransform marco;
    private RawImage imagen;
    private Image negro;
    private AsyncOperation carga;
    private bool acabado;

    void Start()
    {
        DontDestroyOnLoad(gameObject);
        Cursor.visible = false;
        Montar();
        StartCoroutine(Contarla());
    }

    void OnDestroy()
    {
        Cursor.visible = true;
        if (lienzo == null) return;
        lienzo.Release();
        Destroy(lienzo);
    }

    // ---------------------------------------------------------------- Vida

    IEnumerator Contarla()
    {
        // El juego ya está en marcha mientras se ve el logo de Unity
        for (float t = 0f; !SplashScreen.isFinished && t < ESPERA_LOGO_UNITY; t += Paso) yield return null;

        if (video != null)
        {
            reproductor.Prepare();
            for (float t = 0f; !reproductor.isPrepared && !acabado && t < ESPERA_VIDEO; t += Paso) yield return null;
            if (reproductor.isPrepared && !acabado) yield return Reproducir();
        }

        imagen.enabled = false;
        negro.color = Color.black;
        Cargar();
        carga.allowSceneActivation = true;
        while (!carga.isDone) yield return null;
        reproductor.Stop();
        Cursor.visible = true;

        // El menú aparece desde negro
        yield return null;
        for (float t = 0f; t < 1f; t += Paso / FUNDIDO_MENU)
        {
            negro.color = new Color(0f, 0f, 0f, 1f - t);
            yield return null;
        }
        Destroy(gameObject);
    }

    IEnumerator Reproducir()
    {
        float limite = (float)video.length + 3f;
        reproductor.Play();
        for (float t = 0f; !acabado && t < limite; t += Paso)
        {
            Encajar();
            fuente.volume = GestorAjustes.Efectos;
            if (reproductor.frame > 0) imagen.color = Color.white;
            if (reproductor.time >= SEGUNDO_CARGA) Cargar();
            if (Entrada.Cualquiera())
            {
                for (float s = 0f; s < 1f; s += Paso / FUNDIDO_SALTAR)
                {
                    negro.color = new Color(0f, 0f, 0f, s);
                    fuente.volume = GestorAjustes.Efectos * (1f - s);
                    yield return null;
                }
                fuente.volume = 0f;
                yield break;
            }
            yield return null;
        }
    }

    /// <summary>Deja el menú preparado sin enseñarlo todavía.</summary>
    void Cargar()
    {
        if (carga != null) return;
        carga = SceneManager.LoadSceneAsync(escenaSiguiente);
        carga.allowSceneActivation = false;
    }

    /// <summary>Con el juego en segundo plano el reloj da un salto al volver: no cuenta.</summary>
    static float Paso => Mathf.Min(Time.unscaledDeltaTime, 0.1f);

    // ---------------------------------------------------------------- Montaje

    void Montar()
    {
        Canvas c = gameObject.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 500;

        Crear("Fondo").AddComponent<Image>().color = Color.black;

        imagen = Crear("Video").AddComponent<RawImage>();
        imagen.color = Color.black;
        marco = imagen.rectTransform;
        marco.anchorMin = marco.anchorMax = new Vector2(0.5f, 0.5f);

        negro = Crear("Negro").AddComponent<Image>();
        negro.color = Color.clear;

        foreach (Graphic g in GetComponentsInChildren<Graphic>()) g.raycastTarget = false;

        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.spatialBlend = 0f;

        reproductor = gameObject.AddComponent<VideoPlayer>();
        reproductor.playOnAwake = false;
        reproductor.isLooping = false;
        reproductor.waitForFirstFrame = true;
        reproductor.loopPointReached += _ => acabado = true;
        reproductor.errorReceived += (_, error) =>
        {
            Debug.LogWarning("La animación de indierocadevs no se puede reproducir: " + error);
            acabado = true;
        };
        if (video == null) return;

        lienzo = new RenderTexture((int)video.width, (int)video.height, 0);
        imagen.texture = lienzo;
        reproductor.clip = video;
        reproductor.renderMode = VideoRenderMode.RenderTexture;
        reproductor.targetTexture = lienzo;
        reproductor.audioOutputMode = VideoAudioOutputMode.AudioSource;
        reproductor.EnableAudioTrack(0, true);
        reproductor.SetTargetAudioSource(0, fuente);
        Encajar();
    }

    /// <summary>Llena la pantalla recortando los bordes; en pantallas muy anchas o muy cuadradas deja franja negra antes que cortar el logo.</summary>
    void Encajar()
    {
        if (video == null) return;
        float w = Screen.width / (float)video.width, h = Screen.height / (float)video.height;
        marco.sizeDelta = new Vector2(video.width, video.height) * Mathf.Min(Mathf.Max(w, h), Mathf.Min(w, h) * 1.3f);
    }

    GameObject Crear(string nombre)
    {
        GameObject g = MenuPrincipalController.CrearRect(nombre, transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return g;
    }
}
