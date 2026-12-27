using UnityEngine;

/// <summary>Alveolo de los pulmones: se hincha y sube cuando la Gran Madre coge aire, y se deshincha y baja cuando lo suelta. Se pisa por arriba.</summary>
public class Alveolo : PlataformaMovil
{
    [Tooltip("Metros que sube al hincharse")]
    public float sube = 5f;
    [Tooltip("Al revés: se hincha cuando los demás se deshinchan")]
    public bool alReves = false;
    public float segundos = 0.9f;
    public Transform dibujo;

    private float aire;

    protected override Vector3 Destino(float t)
    {
        bool lleno = PulsoMadre.Actual != null && PulsoMadre.Actual.Inspira != alReves;
        aire = Mathf.MoveTowards(aire, lleno ? 1f : 0f, Time.fixedDeltaTime / segundos);
        return origen + Vector3.up * (sube * Mathf.SmoothStep(0f, 1f, aire) + 0.05f * Mathf.Sin(t * 1.4f + origen.x));
    }

    void Update()
    {
        float k = Mathf.SmoothStep(0f, 1f, aire);
        if (dibujo != null) dibujo.localScale = new Vector3(Mathf.Lerp(0.86f, 1.06f, k), Mathf.Lerp(0.55f, 1.1f, k), Mathf.Lerp(0.86f, 1.06f, k));
    }
}
