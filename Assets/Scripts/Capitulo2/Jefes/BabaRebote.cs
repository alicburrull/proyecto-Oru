using UnityEngine;

/// <summary>Zona de la baba del Indigesto: el golpe en picado rebota en ella y arranca lo que haya encima.</summary>
public class BabaRebote : MonoBehaviour, IRebotable
{
    public Indigesto jefe;

    public float AlRebotar()
    {
        return jefe.GolpeDesdeArriba();
    }
}
