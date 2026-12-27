using UnityEngine;

/// <summary>Nube que se pisa: se puede subir a ella desde abajo, se hunde poco a poco y si Oru se queda se deshace un rato.</summary>
public class Nube : PlataformaMovil
{
    public float aguanta = 1.5f;
    public float vuelve = 2.2f;
    public Vector3 vaiven = Vector3.zero;
    public float segundosVaiven = 4f;
    public Transform dibujo;

    private Collider colision, jugador;
    private float encimaDesde = -1f, contacto = -10f, fueraHasta = -1f, tam = 1f, hundido;
    private Vector3 escala;

    protected override void Awake()
    {
        base.Awake();
        colision = GetComponent<Collider>();
        escala = dibujo.localScale;
        GameObject g = GameObject.FindGameObjectWithTag("Player");
        if (g != null) jugador = g.GetComponent<Collider>();
    }

    protected override Vector3 Destino(float t)
    {
        bool encima = Time.time - contacto < 0.12f;
        if (encima && encimaDesde < 0f) encimaDesde = Time.time;
        if (!encima && Time.time - contacto > 0.5f) encimaDesde = -1f;
        if (encimaDesde > 0f && Time.time - encimaDesde > aguanta && Time.time > fueraHasta)
        {
            fueraHasta = Time.time + vuelve;
            encimaDesde = -1f;
            Efectos.Salpicar(cuerpo.position, Color.white, 26, 4f, 0.4f);
        }
        bool fuera = Time.time < fueraHasta;
        tam = Mathf.MoveTowards(tam, fuera ? 0f : 1f, Time.fixedDeltaTime * (fuera ? 6f : 2.5f));
        // De un solo sentido: solo es sólida con Oru por encima
        colision.enabled = !fuera && tam > 0.6f && (jugador == null || jugador.bounds.min.y > cuerpo.position.y - 0.14f);
        hundido = Mathf.MoveTowards(hundido, encima ? 0.55f : 0f, Time.fixedDeltaTime * 0.55f);
        return origen + vaiven * Mathf.Sin(t * 2f * Mathf.PI / segundosVaiven + origen.y) + Vector3.up * (0.08f * Mathf.Sin(t * 1.1f + origen.x) - hundido);
    }

    void OnCollisionStay(Collision c)
    {
        if (c.gameObject.CompareTag("Player") && c.contactCount > 0 && c.GetContact(0).normal.y < -0.5f) contacto = Time.time;
    }

    void Update()
    {
        float r = 1f + 0.03f * Mathf.Sin(Time.time * 1.7f + origen.x), k = Mathf.SmoothStep(0f, 1f, tam);
        dibujo.localScale = Vector3.Scale(escala, new Vector3(k * r, k * (2f - r) * (1f - 0.3f * hundido), k));
    }
}
