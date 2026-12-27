using UnityEngine;

/// <summary>
/// Tronco que cuelga de las raíces: mientras le da la luz viaja hacia "destino"; a oscuras vuelve despacio a su sitio.
/// </summary>
public class PlataformaLuz : PlataformaMovil
{
    [Tooltip("Metros desde su sitio")]
    public Vector2 recorrido = new Vector2(0f, 7f);
    public float velocidad = 3.2f;
    public float vuelta = 1.5f;
    public Light luz;

    private float camino, rapidez, ultimaLuz = -10f;

    protected override Vector3 Destino(float t)
    {
        if (FocoLuz.EnTramo((Vector2)cuerpo.position - Vector2.right * 1.5f, (Vector2)cuerpo.position + Vector2.right * 1.5f, 0.5f)) ultimaLuz = t;
        bool va = t - ultimaLuz < 0.3f;
        float total = recorrido.magnitude;
        float quiere = va ? (camino < total ? velocidad : 0f) : (t - ultimaLuz > 1.1f && camino > 0f ? -vuelta : 0f);
        rapidez = Mathf.MoveTowards(rapidez, quiere, 9f * Time.fixedDeltaTime);
        camino = Mathf.Clamp(camino + rapidez * Time.fixedDeltaTime, 0f, total);
        if (luz != null) luz.intensity = va ? 11f : 2.5f;
        return origen + (Vector3)(recorrido.normalized * camino);
    }

    protected override Quaternion Giro(float t)
    {
        return Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.1f + origen.x) * 1.2f);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(transform.position, transform.position + (Vector3)recorrido);
    }
}
