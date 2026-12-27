using UnityEngine;

/// <summary>
/// Algo que solo existe en el pasado (se ve y se pisa mientras lo alcanza la luz de la cáscara) o solo en el presente
/// (escombros que desaparecen al recordar cómo era el sitio). El dibujo lo recorta el shader Oru/Recuerdo.
/// </summary>
public class Recuerdo : MonoBehaviour
{
    [Tooltip("Al revés: está en el presente y desaparece al recordar")]
    public bool delPresente = false;
    [Tooltip("Segundos que aguanta después de irse la luz")]
    public float aguanta = 0.12f;
    public Collider[] colisiones;

    public bool Existe { get; private set; }

    private Bounds caja;
    private float ultima = -10f;

    void Start()
    {
        if (colisiones == null || colisiones.Length == 0) colisiones = GetComponents<Collider>();
        caja = colisiones[0].bounds;
        foreach (Collider c in colisiones) caja.Encapsulate(c.bounds);
        Poner(delPresente);
    }

    void FixedUpdate()
    {
        if (Memoria.Alcanza(caja)) ultima = Time.time;
        bool recordado = Time.time - ultima < aguanta;
        if (recordado != delPresente != Existe) Poner(recordado != delPresente);
    }

    void Poner(bool si)
    {
        Existe = si;
        foreach (Collider c in colisiones) c.enabled = si;
    }
}
