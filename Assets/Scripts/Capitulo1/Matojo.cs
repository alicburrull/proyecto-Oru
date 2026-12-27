using UnityEngine;

/// <summary>Planta rodadora que empuja el viento del desierto. Va botando, hace daño al chocar y se deshace de un tajo.</summary>
[RequireComponent(typeof(SphereCollider))]
public class Matojo : MonoBehaviour, IDaniable
{
    public Transform dibujo;

    private float velocidad, hasta, vy, siguienteBote;
    private bool roto;

    public void Lanzar(float v, float xFinal)
    {
        velocidad = v;
        hasta = xFinal;
        roto = false;
        vy = 3f;
        dibujo.localRotation = Random.rotation;
        gameObject.SetActive(true);
    }

    public void RecibirDanio(int cantidad) { Romper(); }

    void Romper()
    {
        if (roto) return;
        roto = true;
        Efectos.Salpicar(transform.position + new Vector3(0f, 0f, -0.4f), new Color(0.88f, 0.70f, 0.42f), 22, 5f, 0.22f);
        Efectos.Rotura(transform.position, 0.7f);
        gameObject.SetActive(false);
    }

    void Update()
    {
        float dt = Time.deltaTime, r = 0.62f;
        Vector3 p = transform.position;
        p.x += velocidad * dt;
        vy -= 15f * dt;
        p.y += vy * dt;
        // Bota en el suelo que haya; en los agujeros se cae
        if (vy < 0f && Physics.Raycast(p + Vector3.up * 0.7f, Vector3.down, out RaycastHit h, 0.72f + r, 1, QueryTriggerInteraction.Ignore) && h.collider.CompareTag("Suelo"))
        {
            p.y = h.point.y + r;
            if (h.normal.y < 0.5f) { transform.position = p; Romper(); return; }
            vy = Random.Range(3.2f, 5.6f);
            if (Time.time > siguienteBote) { siguienteBote = Time.time + 0.2f; Efectos.Salpicar(p + Vector3.down * 0.5f, new Color(0.88f, 0.76f, 0.54f), 4, 1.8f, 0.2f); }
        }
        // Contra un escalón se rompe
        if (Physics.Raycast(p, Vector3.right * Mathf.Sign(velocidad), out RaycastHit w, r + 0.1f, 1, QueryTriggerInteraction.Ignore) && w.collider.CompareTag("Suelo")) { transform.position = p; Romper(); return; }
        transform.position = p;
        dibujo.Rotate(0f, 0f, -velocidad / r * Mathf.Rad2Deg * dt * 0.8f, Space.World);
        if ((hasta - p.x) * velocidad < 0f || p.y < -14f) gameObject.SetActive(false);
    }

    void OnTriggerEnter(Collider c)
    {
        if (roto || !c.CompareTag("Player")) return;
        ColisionJugador v = c.GetComponentInParent<ColisionJugador>();
        if (v == null) return;
        v.RecibirDanio(1, transform.position, 7f, 4f, 0.25f);
        Romper();
    }
}
