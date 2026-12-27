using UnityEngine;

/// <summary>
/// Base de todo lo que se mueve y Oru puede pisar: calcula su velocidad para que SaltoJugador
/// lo lleve encima. Los hijos deciden dónde tiene que estar en cada instante con Destino().
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public abstract class PlataformaMovil : MonoBehaviour
{
    public Vector3 Velocidad { get; private set; }

    protected Rigidbody cuerpo;
    protected Vector3 origen;

    protected virtual void Awake()
    {
        cuerpo = GetComponent<Rigidbody>();
        cuerpo.isKinematic = true;
        cuerpo.useGravity = false;
        cuerpo.interpolation = RigidbodyInterpolation.Interpolate;
        origen = transform.position;
    }

    protected virtual void FixedUpdate()
    {
        Vector3 destino = Destino(Time.fixedTime);
        Velocidad = (destino - cuerpo.position) / Time.fixedDeltaTime;
        cuerpo.MovePosition(destino);
        cuerpo.MoveRotation(Giro(Time.fixedTime));
    }

    protected abstract Vector3 Destino(float t);

    protected virtual Quaternion Giro(float t)
    {
        return Quaternion.identity;
    }
}
