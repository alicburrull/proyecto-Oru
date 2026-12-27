using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// El Penúltimo como compañero: sigue los pasos de Oru con un poco de retraso, repite sus saltos y pega a los enemigos que se le ponen cerca.
/// No recibe daño ni estorba. Usa el mismo Animator que Oru.
/// </summary>
public class Aliado : MonoBehaviour
{
    public float retraso = 0.75f;
    public float alcance = 2.4f;
    public int danio = 1;
    public float esperaTajo = 1.3f;
    public Transform modelo;
    public Animator animador;

    private struct Paso { public Vector3 sitio; public float dir, t; public bool aire; }

    private readonly Queue<Paso> pasos = new Queue<Paso>();
    private MovimientoJugador oru;
    private SaltoJugador salto;
    private float mira = 1f, siguiente;
    private Paso ultimo;
    private bool puesto;
    private static readonly int Corriendo = Animator.StringToHash("Corriendo"), EnAire = Animator.StringToHash("EnAire"), Tajo = Animator.StringToHash("Standing Melee Combo Attack Ver_ 3");

    void Start()
    {
        oru = FindAnyObjectByType<MovimientoJugador>();
        if (oru == null) return;
        salto = oru.GetComponent<SaltoJugador>();
        transform.position = oru.transform.position + Vector3.left * 1.6f;
    }

    void FixedUpdate()
    {
        if (oru == null) return;
        Paso p = new Paso { sitio = oru.transform.position, dir = oru.DireccionActual, t = Time.time, aire = !salto.EstaEnSuelo };
        // Parado no se apunta: así se queda un paso por detrás en vez de meterse encima
        if (!puesto || (p.sitio - ultimo.sitio).sqrMagnitude > 0.0004f || p.aire) { pasos.Enqueue(p); ultimo = p; puesto = true; }
    }

    void Update()
    {
        if (oru == null) return;
        Vector3 antes = transform.position, sitio = antes;
        bool aire = false;
        while (pasos.Count > 0 && Time.time - pasos.Peek().t > retraso)
        {
            Paso p = pasos.Dequeue();
            if (!p.aire && Mathf.Abs(p.sitio.x - oru.transform.position.x) < 1.3f && Mathf.Abs(p.sitio.y - oru.transform.position.y) < 0.4f) { pasos.Clear(); break; }
            sitio = p.sitio;
            mira = p.dir;
            aire = p.aire;
        }
        if ((sitio - antes).magnitude > 9f) antes = sitio;
        transform.position = Vector3.Lerp(antes, new Vector3(sitio.x, sitio.y, sitio.z + 0.55f), 1f - Mathf.Exp(-22f * Time.deltaTime));
        float v = (transform.position.x - antes.x) / Mathf.Max(0.001f, Time.deltaTime);

        if (animador != null)
        {
            animador.SetBool(Corriendo, Mathf.Abs(v) > 1.2f && !aire);
            animador.SetBool(EnAire, aire);
        }
        if (modelo != null) modelo.localRotation = Quaternion.Slerp(modelo.localRotation, Quaternion.Euler(0f, mira > 0f ? 90f : -90f, 0f), Time.deltaTime * 14f);
        if (Time.time > siguiente) Pegar();
    }

    void Pegar()
    {
        siguiente = Time.time + 0.15f;
        VidaEnemigo mejor = null;
        float d = alcance;
        foreach (Collider c in Physics.OverlapSphere(transform.position + Vector3.up * 0.9f, alcance, 1 << 8, QueryTriggerInteraction.Collide))
        {
            VidaEnemigo e = c.GetComponentInParent<VidaEnemigo>();
            if (e == null || e.protegido) continue;
            float k = Vector2.Distance(e.transform.position, transform.position);
            if (k < d) { d = k; mejor = e; }
        }
        if (mejor == null) return;
        siguiente = Time.time + esperaTajo;
        mira = Mathf.Sign(mejor.transform.position.x - transform.position.x);
        if (animador != null) animador.CrossFadeInFixedTime(Tajo, 0.05f);
        Efectos.Impacto(mejor.transform.position + Vector3.up * 0.4f, mira, false);
        mejor.RecibirDanio(danio);
    }
}
