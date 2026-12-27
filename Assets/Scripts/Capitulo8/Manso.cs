using UnityEngine;

/// <summary>Bicho de los capítulos anteriores que ya no quiere pelea: flota en su sitio y mira pasar a Oru.</summary>
public class Manso : MonoBehaviour
{
    public Vector2 vaiven = new Vector2(0.6f, 0.5f);
    public float ritmo = 0.5f;
    public Transform cuerpo;

    private Vector3 casa;

    void Start()
    {
        casa = transform.position;
        if (cuerpo == null) cuerpo = transform;
    }

    void Update()
    {
        float t = Time.time * ritmo * 2f * Mathf.PI + casa.x;
        transform.position = casa + new Vector3(Mathf.Sin(t * 0.5f) * vaiven.x, Mathf.Sin(t) * vaiven.y, 0f);
        float s = 0.06f * Mathf.Sin(t * 2f);
        cuerpo.localScale = new Vector3(1f + s, 1f - s, 1f + s);
    }
}
