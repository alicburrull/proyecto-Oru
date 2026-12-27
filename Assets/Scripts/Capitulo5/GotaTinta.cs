using UnityEngine;

/// <summary>Gotera de tinta: cada poco cae una gota y pinta el sitio donde da. Sirve para enseñar dónde hay suelo.</summary>
public class GotaTinta : MonoBehaviour
{
    public float cadaCuanto = 2.4f;
    public float desfase = 0f;
    public float mancha = 1.7f;
    public Transform gota;

    private float y, v, siguiente;
    private bool cae;

    void Start()
    {
        siguiente = Time.time + desfase;
        gota.gameObject.SetActive(false);
    }

    void Update()
    {
        if (!cae)
        {
            if (Time.time < siguiente) return;
            cae = true;
            y = v = 0f;
            gota.gameObject.SetActive(true);
        }
        v += 16f * Time.deltaTime;
        float paso = v * Time.deltaTime;
        Vector3 p = transform.position + Vector3.down * y;
        if (y > 40f || Physics.Raycast(p, Vector3.down, out RaycastHit h, paso + 0.1f, ~(1 << ConfiguracionCapas.LAYER_JUGADOR), QueryTriggerInteraction.Ignore))
        {
            Pintura.Actual?.Manchar(p + Vector3.down * paso, mancha);
            Efectos.Salpicar(p, new Color(0.10f, 0.09f, 0.16f), 10, 3.5f, 0.18f);
            cae = false;
            gota.gameObject.SetActive(false);
            siguiente = Time.time + cadaCuanto;
            return;
        }
        y += paso;
        gota.position = transform.position + Vector3.down * y;
        gota.localScale = new Vector3(0.16f, 0.16f + v * 0.02f, 0.16f);
    }
}
