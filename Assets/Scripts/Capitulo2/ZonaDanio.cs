using UnityEngine;

/// <summary>Pinchos, espinas de hueso... Hace daño a Oru al tocarlo y lo aparta.</summary>
[RequireComponent(typeof(Collider))]
public class ZonaDanio : MonoBehaviour
{
    public int danio = 1;
    public float empujeX = 5f;
    public float empujeY = 7.5f;

    void OnTriggerEnter(Collider otro) { Tocar(otro); }
    void OnTriggerStay(Collider otro) { Tocar(otro); }

    void Tocar(Collider otro)
    {
        if (!otro.CompareTag("Player")) return;
        otro.GetComponentInParent<ColisionJugador>()?.RecibirDanio(danio, transform.position, empujeX, empujeY, 0.22f);
    }
}
