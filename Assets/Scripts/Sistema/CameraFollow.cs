using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform jugador;
    public Vector3 desplazamiento = new Vector3(0f, 2.5f, -10f);

    [Header("Límites opcionales de cámara")]
    public bool usarLimites = false;
    public float limiteMinX = -40f;
    public float limiteMaxX = 40f;

    [Header("Suavidad")]
    [Tooltip("Segundos que tarda en alcanzar a Oru. 0 = pegada a él, como antes.")]
    public float suavizadoHorizontal = 0.14f;
    public float suavizadoVertical = 0.12f;
    [Tooltip("Metros que se adelanta hacia donde corre Oru, para ver antes lo que viene")]
    public float adelanto = 2.7f;
    [Tooltip("Metros que se queda adelantada cuando Oru se para")]
    public float adelantoParado = 1.1f;
    public float suavizadoAdelanto = 0.75f;

    [Header("Pozos y subidas")]
    [Tooltip("Metros que baja la mirada cuando Oru cae deprisa, para ver dónde va a parar")]
    public float adelantoCaida = 0f;
    public bool usarLimitesY = false;
    public float limiteMinY = -100f;
    public float limiteMaxY = 100f;

    [Header("Temblor con los golpes fuertes")]
    public float temblorMaximo = 0.55f;

    // Si Oru aparece así de lejos de golpe, la cámara salta con él en vez de cruzar el nivel
    private const float DISTANCIA_SALTO = 15f;

    private static float temblor;

    private MovimientoJugador movimiento;
    private Vector3 posicion;
    private bool colocada;
    private float velX, velY, avance, velAvance, mirada, velMirada;
    private Rigidbody cuerpo;

    /// <summary>De 0 a 1. Los temblores no se suman: manda el más fuerte. Usar a través de Efectos.Sacudir.</summary>
    public static void Sacudir(float fuerza)
    {
        temblor = Mathf.Max(temblor, Mathf.Clamp01(fuerza));
    }

    void Start()
    {
        temblor = 0f;
        if (jugador == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) jugador = p.transform;
        }
        if (jugador == null) return;
        movimiento = jugador.GetComponent<MovimientoJugador>();
        cuerpo = jugador.GetComponent<Rigidbody>();
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (jugador == null || (dt <= 0f && colocada)) return;

        if (movimiento != null && movimiento.enabled && dt > 0f)
        {
            float metros = movimiento.QuiereMoverse ? adelanto : adelantoParado;
            avance = Mathf.SmoothDamp(avance, metros * movimiento.DireccionActual, ref velAvance, suavizadoAdelanto, Mathf.Infinity, dt);
        }

        if (adelantoCaida > 0f && cuerpo != null && dt > 0f)
        {
            float baja = Mathf.InverseLerp(5f, 12f, -cuerpo.linearVelocity.y) * adelantoCaida;
            mirada = Mathf.SmoothDamp(mirada, baja, ref velMirada, 0.3f, Mathf.Infinity, dt);
        }

        Vector3 destino = jugador.position + desplazamiento + Vector3.right * avance + Vector3.down * mirada;
        if (usarLimitesY)
        {
            destino.y = Mathf.Clamp(destino.y, limiteMinY, limiteMaxY);
        }
        if (usarLimites)
        {
            destino.x = Mathf.Clamp(destino.x, limiteMinX, limiteMaxX);
        }

        if (!colocada || Vector3.Distance(destino, posicion) > DISTANCIA_SALTO)
        {
            colocada = true;
            posicion = destino;
            velX = velY = 0f;
        }
        else
        {
            posicion.x = Mathf.SmoothDamp(posicion.x, destino.x, ref velX, suavizadoHorizontal, Mathf.Infinity, dt);
            posicion.y = Mathf.SmoothDamp(posicion.y, destino.y, ref velY, suavizadoVertical, Mathf.Infinity, dt);
            posicion.z = destino.z;
        }

        transform.position = posicion + Temblor();
    }

    Vector3 Temblor()
    {
        if (temblor <= 0f) return Vector3.zero;

        // Tiempo real: el temblor sigue vivo durante la pausa mínima de los golpes
        float t = Time.unscaledTime * 24f;
        float fuerza = temblor * temblor * temblorMaximo;
        temblor = Mathf.Max(0f, temblor - Time.unscaledDeltaTime * 1.9f);
        return new Vector3(Mathf.PerlinNoise(t, 3.7f) - 0.5f, Mathf.PerlinNoise(8.1f, t) - 0.5f, 0f) * (2f * fuerza);
    }
}
