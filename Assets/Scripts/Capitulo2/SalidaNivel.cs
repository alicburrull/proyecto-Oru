using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Válvula por la que se pasa al nivel siguiente. Se abre cuando Oru se acerca.
/// Con esperaJefe marcado se queda cerrada hasta que alguien llame a Abrir().
/// Sin escena siguiente, enseña el cierre provisional del capítulo.
/// </summary>
[RequireComponent(typeof(Collider))]
public class SalidaNivel : MonoBehaviour
{
    public string escenaSiguiente = "";
    public bool esperaJefe = false;
    [Tooltip("Pétalos de carne que se abren (giran alrededor de su base)")]
    public Transform[] petalos;
    public Light luz;
    public float distanciaApertura = 9f;

    private bool usada;
    private float abierta;
    private Transform oru;
    private Quaternion[] reposo;

    void Start()
    {
        GetComponent<Collider>().isTrigger = true;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) oru = p.transform;
        reposo = new Quaternion[petalos.Length];
        for (int i = 0; i < petalos.Length; i++) reposo[i] = petalos[i].localRotation;
    }

    public void Abrir()
    {
        esperaJefe = false;
    }

    void Update()
    {
        bool cerca = !esperaJefe && oru != null && Vector2.Distance(oru.position, transform.position) < distanciaApertura;
        float antes = abierta;
        abierta = Mathf.MoveTowards(abierta, cerca ? 1f : 0f, Time.deltaTime * 1.3f);
        if (antes == 0f && abierta > 0f) SonidosCapitulo.TocarEn("anillo", transform.position, 0.8f, 0.75f);

        float k = Mathf.SmoothStep(0f, 1f, abierta);
        for (int i = 0; i < petalos.Length; i++)
        {
            float late = Mathf.Sin(Time.time * 2.2f + i) * 3f;
            petalos[i].localRotation = reposo[i] * Quaternion.Euler(78f * k + late * (1f - k), 0f, 0f);
        }
        if (luz != null) luz.intensity = Mathf.Lerp(4f, 26f, k);
    }

    void OnTriggerStay(Collider otro)
    {
        if (usada || esperaJefe || abierta < 0.6f || !otro.CompareTag("Player")) return;
        ColisionJugador vida = otro.GetComponentInParent<ColisionJugador>();
        if (vida == null || vida.VidaActual <= 0) return;

        usada = true;
        RegistroPruebas.NivelAcabado();
        vida.Proteger(30f);
        if (string.IsNullOrEmpty(escenaSiguiente))
        {
            TarjetaCapitulo.Continuara(NivelCapitulo.Actual != null ? NivelCapitulo.Actual.capitulo : 2);
            return;
        }

        IrisTransicion iris = FindAnyObjectByType<IrisTransicion>();
        if (iris != null) iris.CambiarEscena(escenaSiguiente);
        else SceneManager.LoadScene(escenaSiguiente);
    }
}
