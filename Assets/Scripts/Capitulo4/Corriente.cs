using UnityEngine;

/// <summary>Corriente de agua: empuja a Oru mientras nada dentro de la caja. Las rayas que se ven van a su misma velocidad.</summary>
[RequireComponent(typeof(BoxCollider))]
public class Corriente : MonoBehaviour
{
    public Vector2 velocidad = new Vector2(5f, 0f);
    [Tooltip("Segundos encendida y apagada. Con 0 no para nunca")]
    public float segundosOn = 0f;
    public float segundosOff = 0f;
    public ParticleSystem rayas;

    public bool Encendida { get; private set; } = true;

    private ParticleSystem.EmissionModule emision;
    private float ritmo;

    void Start()
    {
        GetComponent<BoxCollider>().isTrigger = true;
        if (rayas == null) return;
        emision = rayas.emission;
        ritmo = emision.rateOverTime.constant;
    }

    void Update()
    {
        if (segundosOn <= 0f) return;
        bool on = Mathf.Repeat(Time.timeSinceLevelLoad, segundosOn + segundosOff) < segundosOn;
        if (on == Encendida) return;
        Encendida = on;
        if (rayas != null) emision.rateOverTime = on ? ritmo : 0f;
    }

    void OnTriggerStay(Collider otro)
    {
        if (!Encendida || !otro.CompareTag("Player")) return;
        if (Nadar.Actual != null && Nadar.Actual.Dentro) Nadar.Actual.Empujar(velocidad);
    }
}
