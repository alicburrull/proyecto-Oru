using UnityEngine;

/// <summary>
/// Babosa con caparazón: va y viene despacio por su repisa. La espada rebota en la concha;
/// solo muere con el golpe en picado sobre la coronilla blanda (VidaEnemigo con "solo con picado").
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(VidaEnemigo))]
public class Babosa : MonoBehaviour
{
    public float velocidad = 1.3f;
    [Tooltip("Hijo con el cuerpo, que se estira al andar")]
    public Transform cuerpoVisual;
    public Transform concha;

    private Rigidbody cuerpo;
    private Collider colision;
    private float direccion = -1f, escondida, reloj, giro;

    void Start()
    {
        cuerpo = GetComponent<Rigidbody>();
        colision = GetComponent<Collider>();
        cuerpo.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
        giro = 180f;
    }

    void FixedUpdate()
    {
        if (Time.time < escondida)
        {
            cuerpo.linearVelocity = new Vector3(0f, cuerpo.linearVelocity.y, 0f);
            return;
        }
        if (HayBorde()) direccion = -direccion;
        cuerpo.linearVelocity = new Vector3(direccion * velocidad * (0.6f + 0.4f * Mathf.Sin(reloj * 4f)), cuerpo.linearVelocity.y, 0f);
    }

    bool HayBorde()
    {
        int capas = ~(1 << gameObject.layer | 1 << ConfiguracionCapas.LAYER_JUGADOR);
        Bounds b = colision.bounds;
        if (!Physics.Raycast(b.center, Vector3.down, b.extents.y + 0.3f, capas, QueryTriggerInteraction.Ignore)) return false;
        if (Physics.Raycast(b.center, Vector3.right * direccion, b.extents.x + 0.3f, capas, QueryTriggerInteraction.Ignore)) return true;
        return !Physics.Raycast(b.center + Vector3.right * direccion * (b.extents.x + 0.2f), Vector3.down, b.extents.y + 0.8f, capas, QueryTriggerInteraction.Ignore);
    }

    /// <summary>Lo llama VidaEnemigo cuando el golpe no le hace nada.</summary>
    void AlPararGolpe()
    {
        escondida = Time.time + 1.1f;
        Vector3 p = colision.bounds.center + Vector3.up * 0.3f;
        Efectos.Salpicar(new Vector3(p.x, p.y, -0.5f), new Color(1f, 0.9f, 0.6f), 9, 5f, 0.12f, true);
        SonidosCapitulo.Tocar("caparazon", 0.8f, Random.Range(0.92f, 1.08f));
    }

    void Update()
    {
        reloj += Time.deltaTime;
        giro = Mathf.MoveTowards(giro, direccion > 0f ? 0f : 180f, Time.deltaTime * 420f);
        if (cuerpoVisual == null) return;

        bool dentro = Time.time < escondida;
        float onda = Mathf.Sin(reloj * 4f);
        Quaternion r = Quaternion.Euler(0f, giro, 0f);
        cuerpoVisual.localRotation = r;
        Vector3 estira = dentro ? new Vector3(0.45f, 0.6f, 0.9f) : new Vector3(1f + 0.07f * onda, 1f - 0.05f * onda, 1f);
        cuerpoVisual.localScale = Vector3.Lerp(cuerpoVisual.localScale, estira, Time.deltaTime * 14f);
        if (concha == null) return;
        concha.localRotation = r * Quaternion.Euler(0f, 0f, onda * 2.5f);
        concha.localPosition = Vector3.Lerp(concha.localPosition, new Vector3(0f, dentro ? -0.3f : 0.02f * onda, 0f), Time.deltaTime * 14f);
    }
}
