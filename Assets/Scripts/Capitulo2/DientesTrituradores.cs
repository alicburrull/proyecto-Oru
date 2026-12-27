using UnityEngine;

/// <summary>
/// Hilera de dientes que baja de golpe, se queda clavada un momento y vuelve a subir.
/// Avisa temblando antes de caer. Hace daño solo mientras baja; clavada en el suelo es un obstáculo.
/// </summary>
public class DientesTrituradores : MonoBehaviour
{
    public float recorrido = 5f;
    public float cadaCuanto = 3.4f;
    public float desfase = 0f;
    public float aviso = 0.65f;
    public float bajada = 0.16f;
    public float clavado = 0.55f;
    public float subida = 0.9f;
    public int danio = 1;
    [Tooltip("Ancho y alto de la zona que hace daño, medida desde la punta de los dientes")]
    public Vector2 zona = new Vector2(2.6f, 1.6f);

    private Rigidbody cuerpo;
    private Vector3 arriba;
    private int golpeAnterior = -1;

    void Awake()
    {
        cuerpo = GetComponent<Rigidbody>();
        if (cuerpo == null) cuerpo = gameObject.AddComponent<Rigidbody>();
        cuerpo.isKinematic = true;
        cuerpo.interpolation = RigidbodyInterpolation.Interpolate;
        arriba = transform.position;
    }

    void FixedUpdate()
    {
        float reloj = Time.fixedTime + desfase;
        float t = Mathf.Repeat(reloj, cadaCuanto);
        float reposo = cadaCuanto - aviso - bajada - clavado - subida;
        float baja = 0f, tiembla = 0f;
        bool peligro = false;

        if (t < reposo) { }
        else if ((t -= reposo) < aviso) tiembla = t / aviso;
        else if ((t -= aviso) < bajada)
        {
            float k = t / bajada;
            baja = k * k;
            peligro = true;
        }
        else if ((t -= bajada) < clavado)
        {
            baja = 1f;
            int golpe = Mathf.FloorToInt(reloj / cadaCuanto);
            if (golpe != golpeAnterior)
            {
                golpeAnterior = golpe;
                peligro = true;
                AlClavarse();
            }
        }
        else baja = 1f - Mathf.SmoothStep(0f, 1f, (t - clavado) / subida);

        Vector3 sitio = arriba + Vector3.down * (baja * recorrido);
        if (tiembla > 0f) sitio += new Vector3(Mathf.Sin(Time.fixedTime * 70f) * 0.06f, -0.25f * tiembla, 0f);
        cuerpo.MovePosition(sitio);
        if (peligro) BuscarOru(sitio);
    }

    void AlClavarse()
    {
        Vector3 punta = arriba + Vector3.down * recorrido;
        Efectos.Rotura(punta, 0.8f);
        SonidosCapitulo.TocarEn("dientes", punta, 0.9f, Random.Range(0.92f, 1.05f));
        Camera cam = Camera.main;
        if (cam != null && Mathf.Abs(cam.transform.position.x - punta.x) < 11f) Efectos.Sacudir(0.26f);
    }

    void BuscarOru(Vector3 sitio)
    {
        Vector3 centro = new Vector3(sitio.x, sitio.y + zona.y * 0.5f - 0.35f, 0.5f);
        foreach (Collider c in Physics.OverlapBox(centro, new Vector3(zona.x * 0.5f, zona.y * 0.5f, 0.8f)))
        {
            if (!c.CompareTag("Player")) continue;
            c.GetComponentInParent<ColisionJugador>()?.RecibirDanio(danio, new Vector3(sitio.x, c.bounds.center.y, 0f), 8f, 4f, 0.25f);
            return;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Vector3 p = Application.isPlaying ? arriba : transform.position;
        Gizmos.DrawWireCube(p + Vector3.down * recorrido + Vector3.up * (zona.y * 0.5f - 0.35f), new Vector3(zona.x, zona.y, 1.6f));
    }
}
