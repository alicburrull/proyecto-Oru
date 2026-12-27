using UnityEngine;

/// <summary>Válvula de una vena: se abre con unos latidos y se cierra con los siguientes. Los grupos 0 y 1 van al revés.</summary>
public class ValvulaLatido : MonoBehaviour
{
    [Range(0, 1)] public int grupo = 0;
    public Transform hojaArriba, hojaAbajo;
    public Collider cierre;
    public Light luz;

    private float abierta;

    void Update()
    {
        PulsoMadre p = PulsoMadre.Actual;
        if (p == null) return;
        bool abre = p.Numero % 2 == grupo;
        abierta = Mathf.MoveTowards(abierta, abre ? 1f : 0f, Time.deltaTime * (abre ? 5f : 3.2f));
        float k = Mathf.SmoothStep(0f, 1f, abierta), t = abre ? 0f : 3f * p.Fuerza * Mathf.Sin(Time.time * 40f);
        hojaArriba.localRotation = Quaternion.Euler(0f, 0f, 84f * k + t);
        hojaAbajo.localRotation = Quaternion.Euler(0f, 0f, -84f * k - t);
        cierre.enabled = abierta < 0.55f;
        if (luz != null) luz.color = Color.Lerp(new Color(1f, 0.25f, 0.15f), new Color(1f, 0.85f, 0.4f), k);
    }
}
