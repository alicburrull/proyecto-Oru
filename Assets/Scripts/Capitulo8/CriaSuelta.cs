using UnityEngine;

/// <summary>Cría que ya ha salido del huevo: corretea por su trozo de suelo, se para a mirar a Oru y da saltitos.</summary>
public class CriaSuelta : MonoBehaviour
{
    public float recorrido = 3f;
    public float velocidad = 2.4f;
    public Transform cuerpo, cabeza;

    private float casa, destino, dir = 1f, espera, alto, vy, fase;
    private Transform oru;

    void Start()
    {
        casa = destino = transform.position.x;
        fase = casa;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) oru = p.transform;
    }

    void Update()
    {
        float x = transform.position.x;
        bool mira = oru != null && Mathf.Abs(oru.position.x - x) < 3.5f;
        bool anda = Mathf.Abs(destino - x) > 0.1f && !mira;
        if (anda)
        {
            dir = Mathf.Sign(destino - x);
            x = Mathf.MoveTowards(x, destino, velocidad * Time.deltaTime);
            fase += Time.deltaTime * 13f;
        }
        else if ((espera -= Time.deltaTime) < 0f)
        {
            espera = Random.Range(0.8f, 2.6f);
            destino = casa + Random.Range(-recorrido, recorrido);
            if (alto <= 0f && (mira || Random.value < 0.4f)) vy = 3.6f;
        }
        if (mira) dir = Mathf.Sign(oru.position.x - x);
        alto = Mathf.Max(0f, alto + vy * Time.deltaTime);
        vy = alto > 0f || vy > 0f ? vy - 12f * Time.deltaTime : 0f;
        if (alto <= 0f && vy < 0f) vy = 0f;
        Vector3 p = transform.position;
        p.x = x;
        transform.position = p;
        cuerpo.localPosition = new Vector3(0f, alto + (anda ? 0.06f * Mathf.Abs(Mathf.Sin(fase)) : 0f), 0f);
        cuerpo.localRotation = Quaternion.Slerp(cuerpo.localRotation, Quaternion.Euler(0f, dir > 0f ? -18f : 198f, anda ? 5f * Mathf.Sin(fase) : 0f), Time.deltaTime * 10f);
        cabeza.localRotation = Quaternion.Euler(0f, 0f, mira ? 14f + 5f * Mathf.Sin(Time.time * 5f) : 5f * Mathf.Sin(Time.time * 2f + casa));
    }
}
