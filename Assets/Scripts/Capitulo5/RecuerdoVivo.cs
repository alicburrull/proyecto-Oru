using UnityEngine;

/// <summary>Bicho del pasado: mientras no se le recuerda no está, y al recordarlo vuelve donde lo dejó, con sus malas pulgas.</summary>
[DefaultExecutionOrder(20)]
public class RecuerdoVivo : MonoBehaviour
{
    public float aguanta = 0.35f;

    private Rigidbody rb;
    private Collider[] colisiones;
    private Renderer[] dibujos;
    private MonoBehaviour[] cerebro;
    private bool vivo = true;
    private float ultima = -10f;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        colisiones = GetComponentsInChildren<Collider>(true);
        dibujos = GetComponentsInChildren<Renderer>(true);
        cerebro = System.Array.FindAll(GetComponents<MonoBehaviour>(), m => m != this && !(m is VidaEnemigo));
        Poner(false);
    }

    void Update()
    {
        Bounds b = new Bounds(transform.position + Vector3.up * 0.5f, Vector3.one);
        if (Memoria.Alcanza(b, 0.2f)) ultima = Time.time;
        bool si = Time.time - ultima < aguanta;
        if (si != vivo) Poner(si);
    }

    void Poner(bool si)
    {
        bool antes = vivo;
        vivo = si;
        foreach (Collider c in colisiones) if (c != null) c.enabled = si;
        foreach (Renderer r in dibujos) if (r != null) r.enabled = si;
        foreach (MonoBehaviour m in cerebro) if (m != null) m.enabled = si;
        if (rb != null)
        {
            if (!si && !rb.isKinematic) rb.linearVelocity = Vector3.zero;
            rb.isKinematic = !si;
        }
        if (antes != si && Time.timeSinceLevelLoad > 1f) Efectos.Salpicar(transform.position + Vector3.up * 0.6f, new Color(1f, 0.82f, 0.45f), 12, 3f, 0.2f, true);
    }
}
