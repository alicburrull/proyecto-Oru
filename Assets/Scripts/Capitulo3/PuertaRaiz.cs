using UnityEngine;

/// <summary>Trenza de raíces que cierra el paso hasta que están abiertos a la vez todos sus capullos.</summary>
[RequireComponent(typeof(Collider))]
public class PuertaRaiz : MonoBehaviour
{
    public Capullo[] capullos;
    public float altura = 3.6f;
    public Transform dibujo;

    private bool abierta;
    private float subida;

    void Update()
    {
        if (!abierta)
        {
            foreach (Capullo c in capullos) if (!c.Abierto) return;
            abierta = true;
            foreach (Capullo c in capullos) c.paraSiempre = true;
            Efectos.Sacudir(0.3f);
            SonidosCapitulo.TocarEn("anillo", transform.position, 0.9f, 0.7f);
        }
        if (subida >= 1f) return;

        subida = Mathf.Min(1f, subida + Time.deltaTime / 1.3f);
        float k = Mathf.SmoothStep(0f, 1f, subida);
        dibujo.localPosition = Vector3.up * altura * k + Vector3.right * Mathf.Sin(Time.time * 45f) * 0.04f * (1f - k);
        dibujo.localRotation = Quaternion.Euler(0f, 160f * k, 0f);
        if (Random.value < Time.deltaTime * 18f) Efectos.Rotura(transform.position + new Vector3(Random.Range(-0.4f, 0.4f), 0.3f, 0f), 0.5f);
        if (subida > 0.6f) GetComponent<Collider>().enabled = false;
        if (subida >= 1f) dibujo.gameObject.SetActive(false);
    }
}
