using UnityEngine;

/// <summary>
/// Trozo de suelo (sin dibujo) de la lengua del gusano. Sube, baja y se inclina con la ola;
/// el dibujo lo ondula LenguaGusano con la misma cuenta.
/// </summary>
public class TramoLengua : PlataformaMovil
{
    private LenguaGusano lengua;

    protected override void Awake()
    {
        base.Awake();
        lengua = GetComponentInParent<LenguaGusano>();
    }

    protected override Vector3 Destino(float t)
    {
        return origen + Vector3.up * lengua.Altura(origen.x, t);
    }

    protected override Quaternion Giro(float t)
    {
        return Quaternion.Euler(0f, 0f, Mathf.Atan(lengua.Pendiente(origen.x, t)) * Mathf.Rad2Deg);
    }
}
