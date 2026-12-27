using UnityEngine;

/// <summary>Vecino que se quedó quieto como una estatua. Cuando la luz lo alcanza, respira, parpadea y mira a Oru.</summary>
public class EstatuaVecino : MonoBehaviour
{
    public Transform cuerpo, cabeza;
    [Tooltip("Ya no es una estatua: está vivo sin que haya que alumbrarlo (capítulo 8)")]
    public bool siempre = false;
    private float vida, desfase;
    private Vector3 escala;
    private Quaternion giroCabeza;

    void Start()
    {
        desfase = transform.position.x;
        escala = cuerpo.localScale;
        if (cabeza != null) giroCabeza = cabeza.localRotation;
    }

    void Update()
    {
        bool si = siempre || Memoria.Alcanza(new Bounds(transform.position + Vector3.up, Vector3.one), 1f);
        vida = Mathf.MoveTowards(vida, si ? 1f : 0f, Time.deltaTime * 2.5f);
        float r = Mathf.Sin(Time.time * 2.3f + desfase) * vida;
        cuerpo.localScale = Vector3.Scale(escala, new Vector3(1f - 0.02f * r, 1f + 0.035f * r, 1f - 0.02f * r));
        if (cabeza == null) return;
        float hacia = Memoria.Actual != null ? Mathf.Clamp((Memoria.Actual.Centro.y - cabeza.position.y) * 8f, -16f, 16f) : 0f;
        cabeza.localRotation = giroCabeza * Quaternion.Euler(6f * Mathf.Sin(Time.time * 1.3f + desfase) * vida, 0f, hacia * vida + 5f * r);
    }
}
