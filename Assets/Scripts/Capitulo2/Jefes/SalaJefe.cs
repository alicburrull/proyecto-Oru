using System.Collections;
using UnityEngine;

/// <summary>
/// La sala donde se pelea con un jefe. Al entrar Oru bajan las puertas, la cámara se aleja para ver la sala entera
/// y empieza la pelea. Cuando el jefe cae, suben las puertas y se abre la salida del nivel.
/// </summary>
public class SalaJefe : MonoBehaviour
{
    public JefeSala jefe;
    public SalidaNivel salida;
    [Tooltip("Telones de carne. En la escena se colocan cerrados; al empezar el nivel se suben solos")]
    public Transform[] puertas;
    public float alturaPuerta = 7.6f;

    [Header("Medidas de la sala (metros, en el mundo)")]
    public Vector2 minimo = new Vector2(102.4f, -62f);
    public Vector2 maximo = new Vector2(134f, -50f);
    [Tooltip("Metros que tiene que entrar Oru para que se cierre")]
    public float entrada = 3.6f;

    [Header("Cámara durante la pelea")]
    public float distanciaCamara = 13.8f;
    [Tooltip("Altura de la cámara sobre el suelo de la sala")]
    public float alturaCamara = 7.3f;

    public float Suelo => minimo.y;
    public float Centro => (minimo.x + maximo.x) * 0.5f;
    public bool Peleando { get; private set; }

    private Vector3[] cerradas;
    private Transform oru;
    private CameraFollow camara;
    private Vector3 despAntes;
    private float minXAntes, maxXAntes, minYAntes, maxYAntes, adelantoAntes, adelantoParadoAntes;

    void Start()
    {
        cerradas = new Vector3[puertas.Length];
        for (int i = 0; i < puertas.Length; i++)
        {
            cerradas[i] = puertas[i].position;
            puertas[i].position += Vector3.up * alturaPuerta;
            puertas[i].gameObject.SetActive(false);
        }

        if (salida != null) salida.esperaJefe = true;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) oru = p.transform;
        if (Camera.main != null) camara = Camera.main.GetComponent<CameraFollow>();
        StartCoroutine(Esperar());
    }

    public bool Dentro(Vector3 p, float margen = 0f)
    {
        return p.x > minimo.x + margen && p.x < maximo.x - margen && p.y > minimo.y - 1f && p.y < maximo.y;
    }

    IEnumerator Esperar()
    {
        while (oru == null || !Dentro(oru.position, entrada)) yield return null;

        Peleando = true;
        StartCoroutine(MoverPuertas(true));
        StartCoroutine(MoverCamara(true));
        yield return new WaitForSeconds(0.9f);
        jefe.Empezar(this);
    }

    /// <summary>Lo llama el jefe cuando ya ha caído.</summary>
    public void Vencida()
    {
        if (!Peleando) return;
        Peleando = false;
        StartCoroutine(MoverPuertas(false));
        StartCoroutine(MoverCamara(false));
        if (salida != null) salida.Abrir();
    }

    IEnumerator MoverPuertas(bool cerrar)
    {
        foreach (Transform p in puertas) p.gameObject.SetActive(true);
        float dura = cerrar ? 0.42f : 1.3f;
        for (float t = 0f; t < 1f; )
        {
            t = Mathf.Min(1f, t + Time.deltaTime / dura);
            float k = cerrar ? t * t : 1f - Mathf.SmoothStep(0f, 1f, t);
            for (int i = 0; i < puertas.Length; i++) puertas[i].position = cerradas[i] + Vector3.up * (alturaPuerta * (1f - k));
            yield return null;
        }

        if (cerrar)
        {
            Efectos.Sacudir(0.35f);
            foreach (Vector3 c in cerradas) Efectos.Rotura(new Vector3(c.x, c.y + 0.4f, 0.2f), 1.6f);
            SonidosCapitulo.Tocar("anillo", 0.8f, 0.8f);
        }
        else
        {
            foreach (Transform p in puertas) p.gameObject.SetActive(false);
        }
    }

    IEnumerator MoverCamara(bool pelea)
    {
        if (camara == null) yield break;
        if (pelea)
        {
            despAntes = camara.desplazamiento;
            minXAntes = camara.limiteMinX; maxXAntes = camara.limiteMaxX;
            minYAntes = camara.limiteMinY; maxYAntes = camara.limiteMaxY;
            adelantoAntes = camara.adelanto; adelantoParadoAntes = camara.adelantoParado;
        }

        Camera c = camara.GetComponent<Camera>();
        float mitad = Mathf.Tan(c.fieldOfView * 0.5f * Mathf.Deg2Rad) * c.aspect * (distanciaCamara + 0.5f);
        float x0 = minimo.x + mitad - 1.6f, x1 = maximo.x - mitad + 1.6f;
        if (x0 > x1) x0 = x1 = Centro;
        float y = minimo.y + alturaCamara;

        Vector3 sitio = camara.transform.position, desp = camara.desplazamiento;
        Vector4 lim = new Vector4(sitio.x, sitio.x, sitio.y, sitio.y);
        Vector4 fin = pelea ? new Vector4(x0, x1, y, y) : new Vector4(minXAntes, maxXAntes, minYAntes, maxYAntes);
        Vector3 despFin = pelea ? new Vector3(0f, despAntes.y, -distanciaCamara) : despAntes;
        float ad0 = camara.adelanto, ad1 = camara.adelantoParado;

        for (float t = 0f; t < 1f; )
        {
            t = Mathf.Min(1f, t + Time.deltaTime / 1.4f);
            float k = Mathf.SmoothStep(0f, 1f, t);
            Vector4 l = Vector4.Lerp(lim, fin, k);
            camara.usarLimites = camara.usarLimitesY = true;
            camara.limiteMinX = l.x; camara.limiteMaxX = l.y; camara.limiteMinY = l.z; camara.limiteMaxY = l.w;
            camara.desplazamiento = Vector3.Lerp(desp, despFin, k);
            camara.adelanto = Mathf.Lerp(ad0, pelea ? 0.8f : adelantoAntes, k);
            camara.adelantoParado = Mathf.Lerp(ad1, pelea ? 0f : adelantoParadoAntes, k);
            yield return null;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.6f, 0.2f);
        Gizmos.DrawWireCube((Vector3)((minimo + maximo) * 0.5f), (Vector3)(maximo - minimo) + Vector3.forward);
    }
}
