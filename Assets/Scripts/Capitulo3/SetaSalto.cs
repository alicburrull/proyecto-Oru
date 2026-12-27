using UnityEngine;

/// <summary>
/// Seta blanda: al caer encima lanza a Oru hacia arriba. Con el golpe en picado, bastante más.
/// </summary>
[RequireComponent(typeof(Collider))]
public class SetaSalto : MonoBehaviour, IRebotable
{
    public float impulso = 12.2f;
    public float impulsoPicado = 15.6f;
    public Transform sombrero;

    private Vector3 reposo;
    private float muelle, ultimo = -1f;

    void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
        reposo = sombrero.localScale;
    }

    public float AlRebotar()
    {
        Aplastar(true);
        return impulsoPicado;
    }

    void OnTriggerStay(Collider otro)
    {
        if (!otro.CompareTag("Player") || Time.time - ultimo < 0.25f) return;
        Rigidbody r = otro.attachedRigidbody;
        if (r == null || r.linearVelocity.y > -1f || otro.bounds.min.y < transform.position.y - 0.45f) return;
        GolpePicado picado = r.GetComponent<GolpePicado>();
        if (picado != null && picado.EnPicado) return; // Ya le llega por AlRebotar

        Vector3 v = r.linearVelocity;
        r.linearVelocity = new Vector3(v.x, impulso, 0f);
        SaltoJugador salto = r.GetComponent<SaltoJugador>();
        if (salto != null) salto.PonerSaltosGastados(1);
        Aplastar(false);
    }

    void Aplastar(bool fuerte)
    {
        ultimo = Time.time;
        muelle = 1f;
        Efectos.Salpicar(transform.position + Vector3.up * 0.3f, new Color(1f, 0.6f, 0.85f), fuerte ? 16 : 9, fuerte ? 5f : 3f, 0.25f, true);
        SonidosCapitulo.Tocar("burbuja", 0.7f, fuerte ? 0.75f : Random.Range(0.9f, 1f));
    }

    void Update()
    {
        muelle = Mathf.MoveTowards(muelle, 0f, Time.deltaTime * 1.7f);
        float o = muelle * muelle * Mathf.Cos((1f - muelle) * 26f) * 0.38f + Mathf.Sin(Time.time * 1.6f + transform.position.x) * 0.02f;
        sombrero.localScale = Vector3.Scale(reposo, new Vector3(1f + o * 0.6f, 1f - o, 1f + o * 0.6f));
    }
}
