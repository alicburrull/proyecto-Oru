using UnityEngine;

/// <summary>Zona de una arteria del corazón. Con el golpe en picado rebota; con la espada, avisa al corazón.</summary>
public class ArteriaPicado : MonoBehaviour, IRebotable
{
    public CorazonGusano corazon;

    public float AlRebotar()
    {
        return corazon.GolpeEnPicado();
    }
}
