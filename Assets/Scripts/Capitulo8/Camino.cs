using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// El camino de vuelta (capítulo 8): un nivel hecho de trozos de los capítulos anteriores. Según por dónde va Oru,
/// funde los fondos y la luz de un tramo con los del siguiente, y la cáscara se va quedando sin fuerza.
/// </summary>
public class Camino : MonoBehaviour
{
    [System.Serializable]
    public class Tramo
    {
        public string nombre;
        public float hasta;
        public Transform fondo;
        public Color ambiente = Color.gray, sol = Color.white;
        public float solFuerza = 1f;
        public Color negro = Color.black;
    }

    public Tramo[] tramos;
    public Light sol;
    public float metrosFundido = 9f;
    [Tooltip("Radio y segundos de la cáscara al empezar y al acabar")]
    public Vector2 radioLuz = new Vector2(6.2f, 1.2f), segundosLuz = new Vector2(5.5f, 0.6f);

    private Transform oru;
    private SpriteRenderer[][] capas;
    private Camera camara;
    private float inicio, final;

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) oru = p.transform;
        camara = Camera.main;
        inicio = oru != null ? oru.position.x : 0f;
        final = tramos[tramos.Length - 1].hasta - 25f;
    }

    void LateUpdate()
    {
        if (oru == null) return;
        if (capas == null)
        {
            // ParallaxLayer ha hecho ya sus copias
            if (Time.timeSinceLevelLoad < 0.05f) return;
            capas = new SpriteRenderer[tramos.Length][];
            for (int i = 0; i < tramos.Length; i++) capas[i] = tramos[i].fondo.GetComponentsInChildren<SpriteRenderer>(true);
        }

        float x = camara != null ? camara.transform.position.x : oru.position.x, desde = -1000f, suma = 0f, fuerza = 0f;
        Color amb = Color.clear, luz = Color.clear, negro = Color.clear;
        for (int i = 0; i < tramos.Length; i++)
        {
            Tramo t = tramos[i];
            float hasta = i == tramos.Length - 1 ? 10000f : t.hasta;
            float k = Mathf.Clamp01((x - desde) / metrosFundido + 0.5f) * Mathf.Clamp01((hasta - x) / metrosFundido + 0.5f);
            desde = hasta;
            // El de abajo se queda entero para que en el cruce no se vea el negro de la cámara
            bool ve = k > 0f;
            if (t.fondo.gameObject.activeSelf != ve) t.fondo.gameObject.SetActive(ve);
            if (!ve) continue;
            bool entra = x < hasta - metrosFundido && k < 1f;
            foreach (SpriteRenderer r in capas[i])
            {
                Color c = r.color;
                c.a = entra ? k : 1f;
                r.color = c;
                r.sortingOrder = (r.sortingOrder % 100) + (entra ? 5 : 0);
            }
            suma += k;
            amb += t.ambiente * k;
            luz += t.sol * k;
            negro += t.negro * k;
            fuerza += t.solFuerza * k;
        }
        if (suma > 0f)
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = amb / suma;
            if (camara != null) camara.backgroundColor = negro / suma;
            if (sol != null) { sol.color = luz / suma; sol.intensity = fuerza / suma; }
        }

        LuzCascara l = LuzCascara.Actual;
        if (l == null) return;
        float q = Mathf.InverseLerp(inicio, final, oru.position.x);
        l.radio = Mathf.Lerp(radioLuz.x, radioLuz.y, q);
        l.segundosEncendida = Mathf.Lerp(segundosLuz.x, segundosLuz.y, q);
        l.color = Color.Lerp(new Color(1f, 0.80f, 0.46f), new Color(0.75f, 0.5f, 0.4f), q);
    }
}
