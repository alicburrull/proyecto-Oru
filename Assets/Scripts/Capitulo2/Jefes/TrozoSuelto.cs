using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Un trozo arrancado al Indigesto: sale despedido, queda tumbado en el suelo y se puede pisar.
/// Cuando sube el ácido, flota; con Oru encima se va hundiendo poco a poco.
/// </summary>
public class TrozoSuelto : PlataformaMovil
{
    public static readonly List<TrozoSuelto> Todos = new List<TrozoSuelto>();
    public float Destino_x { get; private set; }

    private const float VUELO = 0.95f, HUNDE = 0.13f, MAXIMO = 0.55f;

    private Transform dibujo;
    private Quaternion giro0, giro1;
    private Vector3 desde, hasta;
    private Acido acido;
    private BoxCollider caja;
    private float nacio, alto, hundido, contacto = -10f;
    private bool puesto;

    /// <param name="charca">null si es solo decorado y no se puede pisar.</param>
    public static TrozoSuelto Crear(Transform pieza, Quaternion tumbado, Vector3 sitio, Acido charca)
    {
        // Se mide ya tumbado para saber cuánto ocupa
        Quaternion antes = pieza.rotation;
        Vector3 donde = pieza.position;
        pieza.SetParent(null, true);
        pieza.rotation = tumbado;
        Bounds b = Medir(pieza);
        Vector3 centro = b.center - pieza.position;
        pieza.rotation = antes;

        GameObject g = new GameObject("Trozo_" + pieza.name);
        g.tag = "Suelo";
        g.transform.position = donde;
        Rigidbody r = g.AddComponent<Rigidbody>();
        r.isKinematic = true;
        TrozoSuelto t = g.AddComponent<TrozoSuelto>();
        t.dibujo = pieza;
        t.alto = Mathf.Clamp(b.size.y * 0.8f, 0.7f, 2.2f);
        t.giro0 = antes;
        t.giro1 = tumbado;
        t.desde = donde;
        t.hasta = new Vector3(sitio.x, sitio.y + t.alto * 0.5f, sitio.z);
        t.Destino_x = sitio.x;
        t.acido = charca;
        t.nacio = Time.time;
        pieza.SetParent(g.transform, true);
        pieza.localPosition = Vector3.zero;
        t.desfase = -centro;
        if (charca != null)
        {
            t.caja = g.AddComponent<BoxCollider>();
            t.caja.size = new Vector3(Mathf.Max(2.7f, b.size.x * 0.86f), t.alto, 3f);
            t.caja.center = new Vector3(0f, 0f, 0.5f - sitio.z);
            t.caja.enabled = false;
            Todos.Add(t);
        }
        return t;
    }

    private Vector3 desfase;

    static Bounds Medir(Transform p)
    {
        Bounds b = new Bounds();
        bool hay = false;
        foreach (Renderer r in p.GetComponentsInChildren<Renderer>())
        {
            if (hay) b.Encapsulate(r.bounds); else { b = r.bounds; hay = true; }
        }
        return b;
    }

    void OnDestroy()
    {
        Todos.Remove(this);
    }

    protected override Vector3 Destino(float t)
    {
        float k = (Time.time - nacio) / VUELO;
        if (k < 1f)
        {
            dibujo.rotation = Quaternion.Slerp(giro0, giro1, k) * Quaternion.Euler(0f, 0f, 0f);
            dibujo.localPosition = desfase * Mathf.Clamp01(k);
            Vector3 p = Vector3.Lerp(desde, hasta, k);
            p.y += 4f * 3.6f * k * (1f - k);
            return p;
        }
        if (!puesto)
        {
            puesto = true;
            dibujo.rotation = giro1;
            dibujo.localPosition = desfase;
            if (caja != null) caja.enabled = true;
            Efectos.GolpeSuelo(new Vector3(hasta.x, hasta.y - alto * 0.5f, 0.3f), 1.4f);
        }

        if (acido == null) return hasta;
        bool encima = t - contacto < 0.12f;
        hundido = Mathf.Clamp(hundido + (encima ? HUNDE : -0.6f) * Time.fixedDeltaTime, 0f, MAXIMO);
        float flota = acido.Altura + 0.5f - alto * 0.5f - hundido + Mathf.Sin(t * 1.5f + hasta.x) * 0.06f;
        return new Vector3(hasta.x, Mathf.Max(hasta.y, flota), hasta.z);
    }

    protected override Quaternion Giro(float t)
    {
        bool flota = puesto && acido != null && transform.position.y > hasta.y + 0.05f;
        return Quaternion.Euler(0f, 0f, flota ? Mathf.Sin(t * 1.2f + hasta.x) * 2f : 0f);
    }

    void OnCollisionStay(Collision c)
    {
        if (c.gameObject.CompareTag("Player") && c.contactCount > 0 && c.GetContact(0).normal.y < -0.5f) contacto = Time.fixedTime;
    }
}
