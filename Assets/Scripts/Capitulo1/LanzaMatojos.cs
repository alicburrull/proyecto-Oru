using UnityEngine;

/// <summary>Suelta matojos desde su sitio cada pocos segundos, solo mientras Oru anda por el tramo.</summary>
public class LanzaMatojos : MonoBehaviour
{
    public Matojo modelo;
    [Tooltip("x del mundo donde desaparecen")]
    public float hasta = 0f;
    public float velocidad = 6.5f;
    public float cadaCuanto = 2.6f;

    private Matojo[] banda;
    private Transform oru;
    private float siguiente;

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) oru = p.transform;
        banda = new Matojo[6];
        for (int i = 0; i < banda.Length; i++)
        {
            banda[i] = Instantiate(modelo, transform);
            banda[i].gameObject.SetActive(false);
        }
    }

    void Update()
    {
        if (oru == null || Time.time < siguiente) return;
        float a = Mathf.Min(hasta, transform.position.x), b = Mathf.Max(hasta, transform.position.x);
        if (oru.position.x < a - 6f || oru.position.x > b - 3f || Mathf.Abs(oru.position.y - transform.position.y) > 9f) return;
        siguiente = Time.time + cadaCuanto * Random.Range(0.8f, 1.25f);
        foreach (Matojo m in banda)
        {
            if (m.gameObject.activeSelf) continue;
            m.transform.position = transform.position;
            m.Lanzar(Mathf.Sign(hasta - transform.position.x) * velocidad * Random.Range(0.9f, 1.15f), hasta);
            return;
        }
    }
}
