using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Una masa de agua donde se puede nadar. Puede estar quieta, subir y bajar sola o hacer caso a la cáscara:
/// mientras Oru la tiene encendida el agua sube, y al apagarla baja.
/// El objeto se coloca en la superficie, en el centro. "baja" y "alta" son alturas del mundo.
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
[DefaultExecutionOrder(-30)]
public class Marea : MonoBehaviour
{
    public enum Modo { Quieta, Sola, Cascara, Mandada }

    public static readonly List<Marea> Todas = new List<Marea>();

    public Modo modo = Modo.Quieta;
    public float ancho = 40f;
    [Tooltip("Metros de agua por debajo de la marea baja")]
    public float hondo = 6f;
    public float baja = 0f;
    public float alta = 5f;

    [Header("Cuando va sola")]
    public float segundosQuieta = 3.6f;
    public float segundosMovimiento = 3.2f;

    [Header("Cuando la mueve la cáscara")]
    public float velocidadSube = 3.4f;
    public float velocidadBaja = 2.8f;

    /// <summary>Hasta dónde la quiere quien la manda (un jefe): 0 = marea baja, 1 = marea alta. Solo en modo Mandada.</summary>
    [System.NonSerialized] public float Orden;

    public float Altura => transform.position.y;
    public float Velocidad { get; private set; }
    public float Desde => transform.position.x - ancho * 0.5f;
    public float Hasta => transform.position.x + ancho * 0.5f;
    /// <summary>0 con marea baja, 1 con marea alta.</summary>
    public float Llena => alta > baja ? Mathf.InverseLerp(baja, alta, Altura) : 1f;

    private Mesh malla;
    private Transform oru;
    private bool subia;

    void OnEnable() { Todas.Add(this); }
    void OnDisable() { Todas.Remove(this); }

    void Awake()
    {
        malla = MallaAgua.Crear(ancho, hondo + Mathf.Max(0f, alta - baja));
        GetComponent<MeshFilter>().sharedMesh = malla;
        if (modo != Modo.Quieta) Colocar(baja);
    }

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) oru = p.transform;
    }

    void OnDestroy()
    {
        if (malla != null) Destroy(malla);
    }

    /// <summary>La masa de agua que hay en esa vertical, esté o no cubierto el punto.</summary>
    public static Marea En(float x, float y)
    {
        Marea mejor = null;
        foreach (Marea m in Todas)
        {
            if (x < m.Desde || x > m.Hasta || y < m.baja - m.hondo || y > m.alta + 14f) continue;
            if (mejor == null || Mathf.Abs(m.Altura - y) < Mathf.Abs(mejor.Altura - y)) mejor = m;
        }
        return mejor;
    }

    public static bool Cubre(Vector3 p, float margen = 0f)
    {
        Marea m = En(p.x, p.y);
        return m != null && p.y < m.Altura - margen;
    }

    void FixedUpdate()
    {
        float y = Altura, destino = y, v = 0f;
        if (modo == Modo.Sola)
        {
            float ciclo = 2f * (segundosQuieta + segundosMovimiento);
            float t = Mathf.Repeat(Time.timeSinceLevelLoad, ciclo);
            float k = t < segundosQuieta ? 0f
                : t < segundosQuieta + segundosMovimiento ? (t - segundosQuieta) / segundosMovimiento
                : t < 2f * segundosQuieta + segundosMovimiento ? 1f
                : 1f - (t - 2f * segundosQuieta - segundosMovimiento) / segundosMovimiento;
            destino = Mathf.Lerp(baja, alta, Mathf.SmoothStep(0f, 1f, k));
            v = 100f;
        }
        else if (modo == Modo.Cascara)
        {
            LuzCascara luz = LuzCascara.Actual;
            bool sube = luz != null && luz.Encendida && oru != null && oru.position.x > Desde - 9f && oru.position.x < Hasta + 9f;
            destino = sube ? alta : baja;
            v = sube ? velocidadSube : velocidadBaja;
            if (sube != subia)
            {
                subia = sube;
                if (Mathf.Abs(destino - y) > 1f) Efectos.Sacudir(0.12f);
            }
        }
        else if (modo == Modo.Mandada)
        {
            destino = Mathf.Lerp(baja, alta, Orden);
            v = destino > y ? velocidadSube : velocidadBaja;
        }
        else return;

        // Arranca y frena sin tirones
        float falta = destino - y;
        float quiere = Mathf.Clamp(falta * 3f, -v, v);
        Velocidad = modo == Modo.Sola ? falta / Time.fixedDeltaTime : Mathf.MoveTowards(Velocidad, quiere, 9f * Time.fixedDeltaTime);
        Colocar(y + Velocidad * Time.fixedDeltaTime);
    }

    void Colocar(float y)
    {
        Vector3 p = transform.position;
        p.y = y;
        transform.position = p;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.7f);
        Gizmos.DrawWireCube(new Vector3(transform.position.x, (alta + baja) * 0.5f, 0.5f), new Vector3(ancho, Mathf.Max(0.1f, alta - baja), 3f));
        Gizmos.DrawWireCube(new Vector3(transform.position.x, baja - hondo * 0.5f, 0.5f), new Vector3(ancho, hondo, 3f));
    }
}
