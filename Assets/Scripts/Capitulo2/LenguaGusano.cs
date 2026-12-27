using UnityEngine;

/// <summary>
/// La lengua entera: mueve los vértices del dibujo en forma de ola. Los hijos con TramoLengua son el suelo que se pisa.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
public class LenguaGusano : MonoBehaviour
{
    public float altura = 0.55f;
    public float segundosPorOla = 3.6f;
    [Tooltip("Metros entre una cresta y la siguiente")]
    public float largoOla = 15f;
    [Tooltip("Metros sin ola en cada punta, para que no haya escalón con el suelo")]
    public float puntaQuieta = 4f;

    private Mesh malla;
    private Vector3[] reposo, puntos, normalesReposo, normales;
    private float inicio, fin;

    void Awake()
    {
        MeshFilter filtro = GetComponent<MeshFilter>();
        Bounds b = filtro.sharedMesh.bounds;
        inicio = transform.position.x + b.min.x;
        fin = transform.position.x + b.max.x;

        malla = Instantiate(filtro.sharedMesh);
        malla.MarkDynamic();
        filtro.sharedMesh = malla;
        reposo = malla.vertices;
        normalesReposo = malla.normals;
        puntos = malla.vertices;
        normales = malla.normals;
        b.Expand(new Vector3(0f, altura * 3f, 0f));
        malla.bounds = b;
    }

    void OnDestroy()
    {
        if (malla != null) Destroy(malla);
    }

    float Peso(float x)
    {
        return Mathf.Clamp01(Mathf.Min(x - inicio, fin - x) / puntaQuieta);
    }

    public float Altura(float x, float t)
    {
        return Mathf.Sin((t / segundosPorOla - x / largoOla) * Mathf.PI * 2f) * altura * Peso(x);
    }

    public float Pendiente(float x, float t)
    {
        return (Altura(x + 0.5f, t) - Altura(x - 0.5f, t));
    }

    void LateUpdate()
    {
        float t = Time.time, x0 = transform.position.x, ultimaX = float.NaN, y = 0f, m = 0f;
        for (int i = 0; i < reposo.Length; i++)
        {
            Vector3 p = reposo[i];
            if (p.x != ultimaX)
            {
                ultimaX = p.x;
                y = Altura(x0 + p.x, t);
                m = Pendiente(x0 + p.x, t);
            }
            p.y += y;
            puntos[i] = p;
            Vector3 n = normalesReposo[i];
            normales[i] = new Vector3(n.x - n.y * m, n.y, n.z);
        }
        malla.SetVertices(puntos);
        malla.SetNormals(normales);
    }
}
