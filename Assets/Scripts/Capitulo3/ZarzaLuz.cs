using UnityEngine;

/// <summary>Mata de espinas que se encoge y no pincha mientras le da la luz.</summary>
[RequireComponent(typeof(Collider))]
public class ZarzaLuz : MonoBehaviour
{
    public Transform dibujo;
    public float espera = 0.8f;
    public int danio = 1;

    private Collider zona;
    private float fuera = 1f, ultimaLuz = -10f;
    private Vector3 reposo;

    void Awake()
    {
        zona = GetComponent<Collider>();
        zona.isTrigger = true;
        reposo = dibujo.localScale;
    }

    void Update()
    {
        if (FocoLuz.En((Vector2)transform.position + Vector2.up * 0.5f, 0.6f)) ultimaLuz = Time.time;
        bool dentro = Time.time - ultimaLuz < espera;
        float antes = fuera;
        fuera = Mathf.MoveTowards(fuera, dentro ? 0f : 1f, Time.deltaTime * (dentro ? 4.5f : 3f));
        if (antes == 1f && fuera < 1f) SonidosCapitulo.TocarEn("espinas", transform.position, 0.5f, 1.2f);

        float k = Mathf.SmoothStep(0f, 1f, fuera), t = fuera > 0f && fuera < 1f ? Mathf.Sin(Time.time * 50f) * 0.03f : 0f;
        dibujo.localScale = Vector3.Scale(reposo, new Vector3(Mathf.Lerp(0.72f, 1f, k) + t, Mathf.Lerp(0.06f, 1f, k), Mathf.Lerp(0.8f, 1f, k)));
        zona.enabled = fuera > 0.55f;
    }

    void OnTriggerStay(Collider otro)
    {
        if (!otro.CompareTag("Player")) return;
        ColisionJugador v = otro.GetComponentInParent<ColisionJugador>();
        if (v != null) v.RecibirDanio(danio, transform.position, 7f, 6f, 0.3f);
    }
}
