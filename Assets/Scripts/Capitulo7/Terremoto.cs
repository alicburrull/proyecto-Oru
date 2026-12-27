using UnityEngine;

/// <summary>Cada cierto tiempo la Gran Madre se remueve: tiembla la cámara y se sueltan piedras por encima de Oru.</summary>
public class Terremoto : MonoBehaviour
{
    public float cadaCuanto = 7.5f;
    public float dura = 1.4f;
    public GameObject piedra;
    public int piedras = 4;
    public float altura = 11f;
    public float desdeX = 10f, hastaX = 150f;

    /// <summary>0-1 mientras tiembla.</summary>
    public static float Fuerza { get; private set; }

    private Transform oru;
    private float siguiente, desde = -10f, siguientePiedra;

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) oru = p.transform;
        siguiente = Time.time + 4f;
    }

    void OnDestroy() { Fuerza = 0f; }

    void Update()
    {
        if (oru == null) return;
        if (Time.time > siguiente)
        {
            siguiente = Time.time + cadaCuanto;
            desde = Time.time;
        }
        float t = Time.time - desde;
        Fuerza = t < dura ? Mathf.Sin(Mathf.PI * t / dura) : 0f;
        if (Fuerza <= 0f) return;
        Efectos.Sacudir(0.42f * Fuerza);
        if (piedra == null || Time.time < siguientePiedra || oru.position.x < desdeX || oru.position.x > hastaX) return;
        siguientePiedra = Time.time + dura / piedras;
        Vector3 p = new Vector3(oru.position.x + Random.Range(-7f, 8f), oru.position.y + altura, 0.5f);
        Instantiate(piedra, p, Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));
    }
}
