using UnityEngine;

/// <summary>
/// La garganta que se cierra detrás de Oru en la huida. Va un poco más despacio que él, y si se queda muy atrás acelera.
/// Si lo alcanza, le hace daño y lo empuja hacia delante.
/// </summary>
public class MuroGarganta : MonoBehaviour
{
    public float velocidad = 5.9f;
    [Tooltip("Metros de ventaja a partir de los que acelera")]
    public float ventaja = 11f;
    public float final = 118f;

    private bool activo;
    private Transform oru;
    private Collider col;
    private ColisionJugador vida;
    private MovimientoJugador movimiento;
    private Renderer[] dibujos;

    void Awake()
    {
        dibujos = GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in dibujos) r.enabled = false;
    }

    public void Perseguir()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p == null || activo) return;
        oru = p.transform;
        col = p.GetComponent<Collider>();
        vida = p.GetComponent<ColisionJugador>();
        movimiento = p.GetComponent<MovimientoJugador>();
        foreach (Renderer r in dibujos) r.enabled = true;
        activo = true;
        Logros.EmpiezaTramo();
    }

    void FixedUpdate()
    {
        if (!activo) return;
        Vector3 q = transform.position;
        float lejos = oru.position.x - q.x - ventaja;
        q.x = Mathf.Min(final, q.x + (velocidad + Mathf.Max(0f, lejos) * 1.1f) * Time.fixedDeltaTime);
        transform.position = q + Vector3.zero;

        Efectos.Sacudir(Mathf.InverseLerp(16f, 4f, oru.position.x - q.x) * 0.24f + 0.06f);
        if (Random.value < 0.18f) Efectos.Rotura(new Vector3(q.x + 1.6f, oru.position.y + Random.Range(-1f, 6f), 0f), 0.9f);
        if (col.bounds.min.x > q.x + 1.6f || vida.VidaActual <= 0) return;
        vida.RecibirDanio(1, new Vector3(q.x, col.bounds.center.y, 0f), 0f, 0f);
        if (vida.VidaActual > 0) movimiento.AplicarEmpuje(new Vector3(12f, 6f, 0f), 0.3f);
    }
}
