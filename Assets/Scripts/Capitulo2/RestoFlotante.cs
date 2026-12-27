using UnityEngine;

/// <summary>Algo que se tragó el gusano y flota en el ácido. Con Oru encima se va hundiendo; sin él, vuelve a subir.</summary>
public class RestoFlotante : PlataformaMovil
{
    public Acido acido;
    [Tooltip("Metros por segundo que se hunde con el peso de Oru")]
    public float velocidadHundirse = 0.55f;
    public float hundimientoMaximo = 2.2f;
    [Tooltip("Lo que asoma del ácido en reposo")]
    public float asoma = 0.45f;

    private float hundido, ladeo, ultimoContacto = -10f, contactoX;

    protected override Vector3 Destino(float t)
    {
        bool encima = t - ultimoContacto < 0.12f;
        hundido = Mathf.Clamp(hundido + (encima ? velocidadHundirse : -1.1f) * Time.fixedDeltaTime, 0f, hundimientoMaximo);
        ladeo = Mathf.Lerp(ladeo, encima ? Mathf.Clamp((origen.x - contactoX) * 4f, -6f, 6f) : 0f, Time.fixedDeltaTime * 3f);

        float nivel = acido != null ? acido.Altura : origen.y - asoma;
        float vaiven = Mathf.Sin(t * 1.4f + origen.x) * 0.09f;
        return new Vector3(origen.x, nivel + asoma - hundido + vaiven, origen.z);
    }

    protected override Quaternion Giro(float t)
    {
        return Quaternion.Euler(0f, 0f, ladeo + Mathf.Sin(t * 1.1f + origen.x * 2f) * 1.6f);
    }

    void OnCollisionStay(Collision c)
    {
        if (!c.gameObject.CompareTag("Player") || c.contactCount == 0 || c.GetContact(0).normal.y > -0.5f) return;
        if (Time.fixedTime - ultimoContacto > 0.3f)
        {
            Efectos.Salpicar(new Vector3(origen.x, transform.position.y - 0.4f, -0.4f), new Color(0.75f, 1f, 0.25f), 8, 3f, 0.22f, true);
        }
        ultimoContacto = Time.fixedTime;
        contactoX = c.transform.position.x;
    }
}
