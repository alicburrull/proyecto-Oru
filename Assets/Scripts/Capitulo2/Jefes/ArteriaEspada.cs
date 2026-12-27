using UnityEngine;

/// <summary>Zona de la arteria violeta: recibe los golpes de espada y se los pasa al corazón.</summary>
public class ArteriaEspada : MonoBehaviour, IDaniable
{
    public CorazonGusano corazon;

    public void RecibirDanio(int cantidad)
    {
        corazon.GolpeDeEspada();
    }
}
