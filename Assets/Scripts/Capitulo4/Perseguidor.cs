using System.Collections;
using UnityEngine;

/// <summary>
/// Persecución: algo enorme va detrás de Oru por el camino que marcan los puntos. Tocarlo quita vida y lo empuja hacia delante.
/// Empieza cuando Oru entra en la caja (trigger) y se para al llegar al final. Va más deprisa si Oru se aleja demasiado.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class Perseguidor : MonoBehaviour
{
    public Transform bicho, mandibula;
    public Vector3[] camino;
    public float velocidad = 4.6f;
    public float velocidadMaxima = 8f;
    public float ventaja = 9f;
    public float radio = 2.6f;
    public int danio = 1;
    public float escalaBoca = 26f;
    public Light luz;

    public bool Persiguiendo { get; private set; }

    private Transform oru;
    private ColisionJugador vida;
    private MovimientoJugador movimiento;
    private bool usado;

    void Start()
    {
        GetComponent<BoxCollider>().isTrigger = true;
        bicho.gameObject.SetActive(false);
    }

    void OnTriggerEnter(Collider otro)
    {
        if (usado || !otro.CompareTag("Player")) return;
        usado = true;
        oru = otro.transform;
        vida = otro.GetComponentInParent<ColisionJugador>();
        movimiento = otro.GetComponent<MovimientoJugador>();
        StartCoroutine(Perseguir());
    }

    IEnumerator Perseguir()
    {
        Persiguiendo = true;
        bicho.position = camino[0];
        bicho.gameObject.SetActive(true);
        Efectos.Sacudir(0.6f);
        SonidosCapitulo.Tocar("anillo", 0.9f, 0.5f);
        float mira = 1f, siguiente = 0f, v = 0f;
        for (int i = 1; i < camino.Length; )
        {
            Vector3 d = camino[i] - bicho.position;
            float lejos = Vector2.Distance(oru.position, bicho.position);
            float quiere = vida.VidaActual > 0 ? Mathf.Min(velocidadMaxima, velocidad + Mathf.Max(0f, lejos - ventaja) * 0.8f) : 1f;
            v = Mathf.MoveTowards(v, quiere, 9f * Time.deltaTime);
            bicho.position = Vector3.MoveTowards(bicho.position, camino[i], v * Time.deltaTime);
            if (d.magnitude < 0.3f) i++;

            if (Mathf.Abs(d.x) > 0.5f) mira = Mathf.Sign(d.x);
            float baja = Mathf.Clamp(Mathf.Atan2(d.y, Mathf.Abs(d.x) + 0.01f) * Mathf.Rad2Deg, -80f, 80f);
            bicho.rotation = Quaternion.Slerp(bicho.rotation, Quaternion.Euler(0f, (mira > 0f ? 0f : 180f) + 7f * Mathf.Sin(Time.time * 7f), baja), Time.deltaTime * 3.5f);
            if (mandibula != null) mandibula.localRotation = Quaternion.Euler(0f, 0f, -escalaBoca * (0.65f + 0.35f * Mathf.Sin(Time.time * 6f)));
            if (Random.value < Time.deltaTime * 2.2f) Efectos.Sacudir(0.12f);

            if (lejos < radio && Time.time > siguiente && vida.VidaActual > 0)
            {
                siguiente = Time.time + 1.1f;
                Vector3 h = (camino[Mathf.Min(i, camino.Length - 1)] - bicho.position).normalized;
                vida.RecibirDanio(danio, bicho.position, 0f, 0f, 0.05f);
                if (vida.VidaActual > 0) movimiento.AplicarEmpuje(new Vector3(h.x * 12f, h.y * 10f + 2f, 0f), 0.35f);
            }
            yield return null;
        }

        // Al final del camino no cabe: se queda atascado, ruge y se va
        Persiguiendo = false;
        Efectos.Sacudir(0.7f);
        Efectos.Rotura(new Vector3(bicho.position.x, bicho.position.y, 0f), 3f);
        Vector3 atras = (camino[camino.Length - 2] - camino[camino.Length - 1]).normalized;
        for (float t = 0f; t < 3f; t += Time.deltaTime)
        {
            bicho.position += atras * (t * 2.4f * Time.deltaTime);
            yield return null;
        }
        bicho.gameObject.SetActive(false);
    }
}
