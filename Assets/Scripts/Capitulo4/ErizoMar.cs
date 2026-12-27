using UnityEngine;

/// <summary>Erizo que flota con la marea o cuelga quieto en el agua. Pincha, y no se le puede hacer daño.</summary>
public class ErizoMar : MonoBehaviour
{
    [Tooltip("Sube y baja con la superficie; si no, se queda en su sitio")]
    public bool flota = true;
    public float minimo = -50f;
    public float vaiven = 0.25f;

    private Vector3 casa;

    void Start() { casa = transform.position; }

    void FixedUpdate()
    {
        float y = casa.y + Mathf.Sin(Time.time * 1.2f + casa.x) * vaiven;
        if (flota)
        {
            Marea m = Marea.En(casa.x, casa.y);
            if (m != null) y = Mathf.Max(minimo, m.Altura - 0.1f + Mathf.Sin(Time.time * 1.7f + casa.x) * 0.12f);
        }
        transform.position = new Vector3(casa.x, Mathf.MoveTowards(transform.position.y, y, 7f * Time.fixedDeltaTime), casa.z);
        transform.Rotate(0f, 0f, 14f * Time.fixedDeltaTime, Space.World);
    }
}
