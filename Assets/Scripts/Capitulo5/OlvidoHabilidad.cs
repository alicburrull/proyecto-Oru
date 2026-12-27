using UnityEngine;

/// <summary>
/// Oru olvida una habilidad al empezar el nivel y la recupera al tocar este trozo de cáscara.
/// Va en un objeto con un trigger; el nivel la pierde desde el primer momento.
/// </summary>
[RequireComponent(typeof(Collider))]
public class OlvidoHabilidad : MonoBehaviour
{
    public enum Cual { DobleSalto, Espada, Cascara }

    public Cual cual = Cual.DobleSalto;
    public string titulo = "ORU HA OLVIDADO EL DOBLE SALTO";
    public string recuperado = "Vuelve a pulsar Espacio en el aire.";
    public Transform dibujo;
    public Light luz;

    private GameObject oru;
    private Vector3 casa;
    private bool hecho;

    void Start()
    {
        GetComponent<Collider>().isTrigger = true;
        casa = dibujo.localPosition;
        oru = GameObject.FindGameObjectWithTag("Player");
        if (oru != null) Poner(false);
    }

    void Poner(bool si)
    {
        switch (cual)
        {
            case Cual.DobleSalto:
                oru.GetComponent<SaltoJugador>().maxSaltos = si ? 2 : 1;
                break;
            case Cual.Espada:
                oru.GetComponent<AtaqueJugador>().enabled = si;
                foreach (Behaviour b in new Behaviour[] { oru.GetComponent<GolpePicado>(), oru.GetComponent<ClavarEspada>() }) if (b != null) b.enabled = si;
                break;
            case Cual.Cascara:
                if (LuzCascara.Actual != null) LuzCascara.Actual.enabled = si;
                break;
        }
    }

    void OnTriggerEnter(Collider otro)
    {
        if (hecho || oru == null || !otro.CompareTag("Player")) return;
        hecho = true;
        Poner(true);
        Efectos.Sacudir(0.35f);
        Efectos.Salpicar(dibujo.position, new Color(1f, 0.82f, 0.45f), 50, 8f, 0.3f, true);
        OndaLuz onda = OndaLuz.Crear();
        onda.Lanzar(dibujo.position, 12f, new Color(1f, 0.8f, 0.46f));
        SonidosCapitulo.Tocar("latido", 1f, 1.5f);
        Aviso.Mostrar("ORU LO RECUERDA", recuperado, 5f);
        dibujo.gameObject.SetActive(false);
        if (luz != null) luz.enabled = false;
    }

    void Update()
    {
        if (hecho) return;
        dibujo.localPosition = casa + Vector3.up * (0.16f * Mathf.Sin(Time.time * 1.8f));
        dibujo.Rotate(0f, 46f * Time.deltaTime, 0f, Space.World);
        if (luz != null) luz.intensity = 16f + 8f * Mathf.Sin(Time.time * 2.6f);
    }
}
