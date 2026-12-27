using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>La boca del gusano: al llegar, escupe a Oru hacia la luz, todo se va a blanco y empieza el capítulo siguiente.</summary>
[RequireComponent(typeof(Collider))]
public class BocaGusano : MonoBehaviour
{
    public int capituloSiguiente = 3;
    public string tituloSiguiente = "RAÍCES";
    public string escenaSiguiente = "";
    public Vector2 impulso = new Vector2(19f, 12f);

    private bool usada;

    void OnTriggerEnter(Collider otro)
    {
        if (usada || !otro.CompareTag("Player")) return;
        ColisionJugador vida = otro.GetComponentInParent<ColisionJugador>();
        if (vida == null || vida.VidaActual <= 0) return;
        usada = true;
        if (Logros.TramoLimpio) Logros.Desbloquear("limpio");
        StartCoroutine(Escupir(vida));
    }

    IEnumerator Escupir(ColisionJugador vida)
    {
        vida.Proteger(30f);
        CameraFollow cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        if (cam != null) cam.enabled = false;
        MovimientoJugador mov = vida.GetComponent<MovimientoJugador>();
        SaltoJugador salto = vida.GetComponent<SaltoJugador>();
        salto.Suspendido = true;
        mov.AplicarEmpuje(new Vector3(impulso.x, impulso.y, 0f), 6f);
        Efectos.Sacudir(1f);
        for (int i = 0; i < 5; i++) Efectos.Salpicar(transform.position + new Vector3(-2f, i * 0.8f - 1f, 0f), new Color(1f, 0.7f, 0.6f), 14, 9f, 0.5f);

        Image blanco = Velo();
        for (float t = 0f; t < 1.5f; t += Time.deltaTime)
        {
            blanco.color = new Color(1f, 0.97f, 0.90f, Mathf.Clamp01((t - 0.25f) / 0.9f));
            yield return null;
        }
        blanco.color = new Color(1f, 0.97f, 0.90f, 1f);
        vida.GetComponent<Rigidbody>().isKinematic = true;
        if (escenaSiguiente != "" && Application.CanStreamedLevelBeLoaded(escenaSiguiente)) TarjetaCapitulo.Mostrar(capituloSiguiente, tituloSiguiente, escenaSiguiente);
        else TarjetaCapitulo.Continuara(capituloSiguiente - 1);
    }

    Image Velo()
    {
        Canvas c = new GameObject("VeloBlanco").AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 390;
        Image i = MenuPrincipalController.CrearRect("Blanco", c.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).AddComponent<Image>();
        i.color = Color.clear;
        i.raycastTarget = false;
        return i;
    }
}
