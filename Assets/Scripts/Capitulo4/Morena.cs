using UnityEngine;

/// <summary>
/// Morena escondida en un agujero de la pared. Asoma los ojos cuando Oru se acerca y da un bocado en línea recta.
/// El objeto mira hacia +x (girar 180 grados para el otro lado). Solo se le puede dar mientras está fuera.
/// </summary>
[RequireComponent(typeof(VidaEnemigo))]
public class Morena : MonoBehaviour
{
    public float alcance = 4.2f;
    public float altura = 1.7f;
    public float aviso = 0.6f;
    public Transform cabeza;
    public Transform[] tramos;
    public Light ojos;
    public Collider zona;

    private VidaEnemigo vida;
    private Transform oru;
    private float fuera, desde, siguiente;
    private int fase; // 0 escondida, 1 aviso, 2 sale, 3 aguanta, 4 vuelve

    void Start()
    {
        vida = GetComponent<VidaEnemigo>();
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) oru = p.transform;
    }

    void Update()
    {
        if (oru == null) return;
        Vector3 d = transform.InverseTransformPoint(oru.position + Vector3.up * 0.9f);
        float t = Time.time - desde;
        switch (fase)
        {
            case 0:
                fuera = Mathf.MoveTowards(fuera, d.x > 0f && d.x < alcance + 3f && Mathf.Abs(d.y) < 4f ? 0.10f : 0f, Time.deltaTime * 0.4f);
                if (Time.time > siguiente && d.x > -0.5f && d.x < alcance + 0.8f && Mathf.Abs(d.y) < altura) Pasar(1);
                break;
            case 1: fuera = 0.12f + 0.02f * Mathf.Sin(Time.time * 60f); if (t > aviso) Pasar(2); break;
            case 2:
                fuera = Mathf.MoveTowards(fuera, 1f, Time.deltaTime / 0.16f);
                if (fuera >= 1f) Pasar(3);
                break;
            case 3: if (t > 0.75f) Pasar(4); break;
            case 4:
                fuera = Mathf.MoveTowards(fuera, 0f, Time.deltaTime / 0.8f);
                if (fuera <= 0f) { Pasar(0); siguiente = Time.time + 1.3f; }
                break;
        }

        float l = alcance * fuera;
        cabeza.localPosition = new Vector3(l - 0.8f, 0.10f * Mathf.Sin(Time.time * 3f) * fuera, 0f);
        cabeza.localRotation = Quaternion.Euler(0f, 0f, 5f * Mathf.Sin(Time.time * 4f));
        for (int i = 0; i < tramos.Length; i++)
        {
            float a = (l - 0.8f) * i / tramos.Length - 0.35f * (tramos.Length - i) / tramos.Length, b = (l - 0.8f) * (i + 1) / tramos.Length + 0.06f;
            float ya = 0.14f * Mathf.Sin(a * 1.6f + Time.time * 5f) * fuera, yb = i == tramos.Length - 1 ? cabeza.localPosition.y : 0.14f * Mathf.Sin(b * 1.6f + Time.time * 5f) * fuera;
            Vector3 v = new Vector3(b - a, yb - ya, 0f);
            tramos[i].localPosition = new Vector3(a, ya, 0f);
            tramos[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg);
            tramos[i].localScale = new Vector3(Mathf.Max(0.05f, v.magnitude), 1f, 1f);
        }
        vida.protegido = fuera < 0.3f;
        zona.enabled = fuera > 0.3f;
        zona.transform.localPosition = new Vector3(l * 0.5f, 0f, 0f);
        zona.transform.localScale = new Vector3(Mathf.Max(0.2f, l), 0.62f, 1f);
        if (ojos != null) ojos.intensity = fase == 1 ? 10f + 6f * Mathf.Sin(Time.time * 40f) : 1f + 5f * fuera;
    }

    void Pasar(int f)
    {
        fase = f;
        desde = Time.time;
        if (f == 2) SonidosCapitulo.TocarEn("sang_salto", transform.position, 0.7f, 0.8f);
    }
}
