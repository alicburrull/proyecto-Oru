using UnityEngine;

/// <summary>
/// Lo que no se mira, desaparece: esta plataforma solo existe mientras Oru mira hacia el lado que marca su ojo.
/// lado 1 = mirando a la derecha, -1 = a la izquierda, 0 = mientras Oru mire hacia donde está.
/// </summary>
[RequireComponent(typeof(Collider))]
public class SueloMirado : MonoBehaviour
{
    public int lado = 1;
    public float aguanta = 0.22f;
    public Renderer[] dibujos;
    [Tooltip("Pupila del ojo, para que se vea hacia dónde mira")]
    public Transform pupila;

    private Collider colision;
    private MovimientoJugador oru;
    private MaterialPropertyBlock bloque;
    private float ultima, ver = 1f;
    private static readonly int Ver = Shader.PropertyToID("_Ver");

    void Start()
    {
        colision = GetComponent<Collider>();
        bloque = new MaterialPropertyBlock();
        oru = FindAnyObjectByType<MovimientoJugador>();
        if (pupila != null) pupila.localPosition += new Vector3(0.10f * lado, 0f, 0f);
    }

    void Update()
    {
        if (oru == null) return;
        float quiere = lado != 0 ? lado : Mathf.Sign(transform.position.x - oru.transform.position.x);
        if (oru.DireccionActual * quiere > 0f) ultima = Time.time;
        bool si = Time.time - ultima < aguanta;
        if (colision.enabled != si) colision.enabled = si;
        ver = Mathf.MoveTowards(ver, oru.DireccionActual * quiere > 0f ? 1f : si ? 0.62f : 0f, Time.deltaTime * 7f);
        bloque.SetFloat(Ver, ver);
        foreach (Renderer r in dibujos) r.SetPropertyBlock(bloque);
    }
}
