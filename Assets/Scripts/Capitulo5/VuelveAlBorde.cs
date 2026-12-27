using System.Collections.Generic;
using UnityEngine;

/// <summary>Foso que no mata: quita una vida y devuelve a Oru al último suelo firme que pisó.</summary>
[RequireComponent(typeof(Collider))]
public class VuelveAlBorde : MonoBehaviour
{
    public int danio = 1;

    private const int RECUERDA = 8;
    private const float SEPARADOS = 1.5f;

    private ColisionJugador vida;
    private SaltoJugador salto;
    private Rigidbody rb;
    private readonly List<Vector3> firmes = new List<Vector3>();
    private Vector3 inicio;
    private float siguiente;

    void Start()
    {
        GetComponent<Collider>().isTrigger = true;
        vida = FindAnyObjectByType<ColisionJugador>();
        if (vida == null) return;
        salto = vida.GetComponent<SaltoJugador>();
        rb = vida.GetComponent<Rigidbody>();
        inicio = rb.position;
    }

    void FixedUpdate()
    {
        if (salto == null || !salto.EstaEnSuelo || Time.time < siguiente) return;
        siguiente = Time.time + 0.15f;
        if (!SePuedeEstar(rb.position)) return;

        // Se guardan los últimos sitios, separados: si el de antes ya no está, vale el anterior
        int ultimo = firmes.Count - 1;
        if (ultimo > 0 && (firmes[ultimo - 1] - rb.position).sqrMagnitude < SEPARADOS * SEPARADOS) firmes[ultimo] = rb.position;
        else firmes.Add(rb.position);
        if (firmes.Count > RECUERDA) firmes.RemoveAt(0);
    }

    /// <summary>Solo cuenta el suelo quieto y con sitio a los dos lados.</summary>
    bool SePuedeEstar(Vector3 p)
    {
        return Firme(p, -0.7f) && Firme(p, 0f) && Firme(p, 0.7f);
    }

    bool Firme(Vector3 p, float dx)
    {
        return Physics.Raycast(p + new Vector3(dx, 0.4f, 0f), Vector3.down, out RaycastHit h, 0.9f, ~(1 << vida.gameObject.layer), QueryTriggerInteraction.Ignore)
            && h.collider.CompareTag("Suelo") && h.collider.attachedRigidbody == null && !VaYViene(h.collider);
    }

    /// <summary>Puentes y plataformas que aparecen y desaparecen: devolver a Oru ahí sería tirarlo otra vez.</summary>
    static bool VaYViene(Collider c)
    {
        return c.GetComponent<Recuerdo>() != null || c.GetComponent<SueloMirado>() != null
            || c.GetComponentInParent<RaizLuz>() != null || c.GetComponentInParent<SetaNoche>() != null
            || c.GetComponentInParent<PlataformaLatido>() != null || c.GetComponentInParent<PuenteCristal>() != null;
    }

    Vector3 Borde()
    {
        for (int i = firmes.Count - 1; i >= 0; i--)
        {
            if (SePuedeEstar(firmes[i])) return firmes[i];
            firmes.RemoveAt(i);
        }
        return inicio;
    }

    void OnTriggerEnter(Collider otro)
    {
        if (vida == null || !otro.CompareTag("Player")) return;
        vida.RecibirDanio(danio, rb.position, 0f, 0f, 0.05f);
        if (vida.VidaActual <= 0) return;
        rb.position = Borde() + Vector3.up * 0.1f;
        vida.transform.position = rb.position;
        rb.linearVelocity = Vector3.zero;
        Efectos.Salpicar(rb.position + Vector3.up, new Color(1f, 0.82f, 0.45f), 26, 5f, 0.24f, true);
    }
}
