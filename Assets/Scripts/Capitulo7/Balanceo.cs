using UnityEngine;

/// <summary>
/// La Gran Madre camina y su espalda se ladea: se inclina la vista y Oru resbala hacia el lado que baja.
/// A cada paso, un golpe. Se pone uno por nivel.
/// </summary>
[DefaultExecutionOrder(210)]
public class Balanceo : MonoBehaviour
{
    public float grados = 7.5f;
    public float segundos = 7f;
    [Tooltip("Metros por segundo que resbala Oru con la inclinación máxima")]
    public float resbala = 4.2f;
    public float desdeX = 14f, hastaX = 200f;

    /// <summary>-1 a 1: hacia dónde está ladeada.</summary>
    public static float Lado { get; private set; }

    private MovimientoJugador oru;
    private Transform camara;
    private float fase, fuerza;
    private int paso;

    void Start()
    {
        oru = FindAnyObjectByType<MovimientoJugador>();
        if (Camera.main != null) camara = Camera.main.transform;
    }

    void OnDestroy() { Lado = 0f; }

    void Update()
    {
        if (oru == null) return;
        bool si = oru.transform.position.x > desdeX && oru.transform.position.x < hastaX;
        fuerza = Mathf.MoveTowards(fuerza, si ? 1f : 0f, Time.deltaTime * 0.6f);
        fase += Time.deltaTime / segundos;
        // Se queda un momento en cada lado, como quien apoya un pie
        float s = Mathf.Sin(fase * 2f * Mathf.PI);
        Lado = Mathf.Clamp(s * 1.35f, -1f, 1f) * fuerza;
        int n = Mathf.FloorToInt(fase * 2f + 0.25f);
        if (n != paso)
        {
            paso = n;
            if (fuerza > 0.5f) Efectos.Sacudir(0.38f);
        }
    }

    void FixedUpdate()
    {
        if (oru != null && Mathf.Abs(Lado) > 0.05f) oru.SumarViento(resbala * Lado);
    }

    void LateUpdate()
    {
        if (camara == null) return;
        Vector3 e = camara.eulerAngles;
        camara.rotation = Quaternion.Euler(e.x, e.y, grados * Lado);
    }
}
