using UnityEngine;

/// <summary>De qué está hecho un bloque. En la carne Oru puede clavar la espada; en el hueso no.</summary>
public class Superficie : MonoBehaviour
{
    public bool esCarne = true;
}

/// <summary>Algo que lanza a Oru hacia arriba cuando le cae encima con el golpe en picado (burbujas, setas...).</summary>
public interface IRebotable
{
    /// <returns>Velocidad hacia arriba que recibe Oru.</returns>
    float AlRebotar();
}
