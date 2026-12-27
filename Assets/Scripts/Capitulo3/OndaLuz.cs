using UnityEngine;

/// <summary>Aro de luz que se abre desde un punto: el destello de la cáscara.</summary>
[RequireComponent(typeof(LineRenderer))]
public class OndaLuz : MonoBehaviour
{
    private const int Puntos = 72;

    private LineRenderer linea;
    private Vector3 centro;
    private float radio, reloj = 9f, dura = 0.42f;
    private Color color;
    private Material material;

    public static OndaLuz Crear()
    {
        OndaLuz o = new GameObject("OndaLuz", typeof(LineRenderer)).AddComponent<OndaLuz>();
        LineRenderer l = o.linea = o.GetComponent<LineRenderer>();
        l.positionCount = Puntos;
        l.loop = true;
        l.useWorldSpace = true;
        l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        l.sharedMaterial = o.material = Efectos.CrearMaterialParticula(1f, 2.2f);
        l.enabled = false;
        return o;
    }

    void OnDestroy()
    {
        if (material != null) Destroy(material);
    }

    public void Lanzar(Vector3 desde, float alcance, Color c, float segundos = 0.42f)
    {
        centro = desde;
        radio = alcance;
        color = c;
        dura = segundos;
        reloj = 0f;
        linea.enabled = true;
        Mover();
    }

    void Update()
    {
        if (!linea.enabled) return;
        reloj += Time.deltaTime / dura;
        if (reloj >= 1f)
        {
            linea.enabled = false;
            return;
        }
        Mover();
    }

    void Mover()
    {
        float t = Mathf.Clamp01(reloj), r = radio * (1f - (1f - t) * (1f - t) * (1f - t));
        for (int i = 0; i < Puntos; i++)
        {
            float a = i * Mathf.PI * 2f / Puntos;
            linea.SetPosition(i, new Vector3(centro.x + Mathf.Cos(a) * r, centro.y + Mathf.Sin(a) * r, 0.2f));
        }
        linea.widthMultiplier = Mathf.Lerp(1.5f, 0.12f, t);
        Color c = color;
        c.a = (1f - t) * 0.85f;
        linea.startColor = linea.endColor = c;
    }
}
