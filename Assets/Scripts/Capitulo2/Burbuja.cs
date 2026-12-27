using UnityEngine;

/// <summary>
/// Burbuja de gas del estómago. Con el golpe en picado estalla y lanza a Oru hacia arriba; se vuelve a hinchar al rato.
/// Con recorrido, sube desde su sitio hasta esa altura, estalla sola y vuelve a empezar.
/// </summary>
[RequireComponent(typeof(Collider))]
public class Burbuja : MonoBehaviour, IRebotable
{
    public float impulso = 12.5f;
    public float reaparece = 1.6f;
    public float recorrido = 0f;
    public float velocidad = 1.6f;
    public float desfase = 0f;

    private Vector3 origen, tamano;
    private Collider colision;
    private Renderer dibujo;
    private float rota = -10f, camino;

    void Awake()
    {
        origen = transform.position;
        tamano = transform.localScale;
        colision = GetComponent<Collider>();
        colision.isTrigger = true;
        dibujo = GetComponent<Renderer>();
        camino = desfase;
    }

    public float AlRebotar()
    {
        Estallar(true);
        return impulso;
    }

    void Estallar(bool fuerte)
    {
        rota = Time.time;
        colision.enabled = false;
        dibujo.enabled = false;
        camino = 0f;
        Efectos.Salpicar(transform.position, new Color(0.8f, 1f, 0.4f), fuerte ? 18 : 9, fuerte ? 5f : 2.5f, 0.2f, true);
        if (fuerte) SonidosCapitulo.Tocar("burbuja", 0.9f, Random.Range(0.8f, 0.95f));
        else SonidosCapitulo.TocarEn("burbuja", transform.position, 0.3f, Random.Range(1f, 1.3f));
    }

    void FixedUpdate()
    {
        float desde = Time.time - rota - reaparece;
        if (desde < 0f) return;
        if (!dibujo.enabled)
        {
            dibujo.enabled = true;
            colision.enabled = true;
        }

        float crece = Mathf.SmoothStep(0f, 1f, desde / 0.5f);
        transform.localScale = tamano * Mathf.Max(0.05f, crece);
        Vector3 vaiven = new Vector3(Mathf.Sin(Time.time * 1.3f + origen.x) * 0.15f, Mathf.Sin(Time.time * 1.9f + origen.y) * 0.12f, 0f);
        if (recorrido > 0f)
        {
            camino += velocidad * Time.fixedDeltaTime * crece;
            if (camino > recorrido)
            {
                Estallar(false);
                return;
            }
        }
        transform.position = origen + vaiven + Vector3.up * camino;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        if (recorrido > 0f) Gizmos.DrawLine(transform.position, transform.position + Vector3.up * recorrido);
    }
}
