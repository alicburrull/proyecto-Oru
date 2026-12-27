using UnityEngine;

/// <summary>
/// Habilidad del capítulo 5: con la cáscara encendida, el mundo se ve como era antes en un círculo alrededor de Oru.
/// Los objetos con Recuerdo preguntan aquí si les toca existir. La añade NivelCapitulo.
/// </summary>
[DefaultExecutionOrder(-42)]
public class Memoria : MonoBehaviour
{
    public static Memoria Actual { get; private set; }

    public float radio = 8f;
    [Tooltip("Metros de color que Oru lleva siempre encima")]
    public float radioReposo = 1.7f;

    /// <summary>Radio en metros de lo que se recuerda ahora mismo. 0 = nada.</summary>
    public float Radio { get; private set; }
    public Vector3 Centro => transform.position + Vector3.up * 1.1f;

    private static readonly int Global = Shader.PropertyToID("_OruRecuerdo");

    void Awake() { Actual = this; }

    void OnDestroy()
    {
        if (Actual == this) Actual = null;
        Shader.SetGlobalVector(Global, Vector4.zero);
    }

    void Update()
    {
        LuzCascara luz = LuzCascara.Actual;
        bool si = luz != null && luz.enabled && luz.Encendida;
        Radio = Mathf.MoveTowards(Radio, si ? radio : 0f, Time.deltaTime * (si ? 34f : 26f));
        Vector3 c = Centro;
        Shader.SetGlobalVector(Global, new Vector4(c.x, c.y, c.z, Radio));
        if (EfectoPantalla.Actual != null) EfectoPantalla.Actual.radioColor = Mathf.Max(radioReposo + 0.12f * Mathf.Sin(Time.time * 1.7f), Radio * 0.96f);
    }

    /// <summary>¿Llega el recuerdo a algún punto de esa caja?</summary>
    public static bool Alcanza(Bounds b, float margen = 0.6f)
    {
        if (Actual == null || Actual.Radio < 0.5f) return false;
        Vector3 c = Actual.Centro;
        c.z = b.center.z;
        float r = Mathf.Max(0.1f, Actual.Radio - margen);
        return b.SqrDistance(c) < r * r;
    }
}
