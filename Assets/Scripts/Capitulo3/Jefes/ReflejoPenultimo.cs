using System.Collections;
using UnityEngine;

/// <summary>Copia de sombra de El Penúltimo: espera su turno, cruza corriendo dando un tajo y se va. La luz la deshace.</summary>
public class ReflejoPenultimo : MonoBehaviour
{
    public Transform modelo;
    public Animator animador;
    public float velocidad = 12.5f;

    private const string TAJO = "Standing Melee Combo Attack Ver_ 3";
    private static readonly int Corriendo = Animator.StringToHash("Corriendo");
    private Transform oru;
    private ColisionJugador vida;
    private Collider colOru;
    private Vector2 p;
    private float dir, nace;
    private bool yendose;
    private LuzCascara oida;

    public void Salir(Vector2 donde, float fondo, Transform hacia, ColisionJugador v, float espera)
    {
        p = donde;
        oru = hacia;
        vida = v;
        colOru = hacia.GetComponent<Collider>();
        dir = oru.position.x < p.x ? -1f : 1f;
        nace = Time.time;
        transform.position = new Vector3(p.x, p.y, fondo);
        modelo.localRotation = Quaternion.Euler(0f, dir > 0f ? 90f : -90f, 0f);
        oida = LuzCascara.Actual;
        if (oida != null) oida.AlDestellar += AlDestellar;
        StartCoroutine(Atacar(espera));
    }

    void OnDestroy()
    {
        if (oida != null) oida.AlDestellar -= AlDestellar;
    }

    void AlDestellar(Vector3 desde, float radio)
    {
        if (Vector2.Distance(desde, p + Vector2.up * 2f) < radio + 1f) Deshacer();
    }

    public void Deshacer()
    {
        if (yendose) return;
        yendose = true;
        Efectos.Salpicar(new Vector3(p.x, p.y + 1.9f, 0.6f), new Color(0.35f, 0.16f, 0.6f), 26, 5f, 0.5f);
        Destroy(gameObject);
    }

    IEnumerator Atacar(float espera)
    {
        yield return new WaitForSeconds(espera);
        dir = oru.position.x < p.x ? -1f : 1f;
        animador.SetBool(Corriendo, true);
        bool tajo = false;
        for (float t = 0f; t < 1.7f; t += Time.deltaTime)
        {
            p.x += dir * velocidad * Time.deltaTime;
            float d = (oru.position.x - p.x) * dir;
            if (!tajo && d < 4.2f)
            {
                tajo = true;
                animador.CrossFadeInFixedTime(TAJO, 0.05f);
            }
            if (tajo && vida.VidaActual > 0)
            {
                Bounds b = colOru.bounds;
                if (Mathf.Abs(b.center.x - (p.x + dir * 1.3f)) < b.extents.x + 1.3f && b.min.y < p.y + 3f) vida.RecibirDanio(1, new Vector3(p.x, p.y + 1.5f, 0f), 8f, 5.5f, 0.3f);
            }
            if (tajo && d < -5f) break;
            yield return null;
        }
        Deshacer();
    }

    void Update()
    {
        if (oru == null) return;
        // Parpadea al salir para que se vea que es humo
        transform.position = new Vector3(p.x + Mathf.Sin(Time.time * 31f) * 0.03f, p.y, transform.position.z);
        modelo.localRotation = Quaternion.Slerp(modelo.localRotation, Quaternion.Euler(0f, dir > 0f ? 90f : -90f, 0f), Time.deltaTime * 14f);
        if (Time.time - nace > 0.3f && FocoLuz.En(p + Vector2.up * 2f, 1f)) Deshacer();
    }
}
