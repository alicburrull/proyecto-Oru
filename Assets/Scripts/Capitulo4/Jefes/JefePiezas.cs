using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Base de los jefes de los capítulos 4 a 7. Están hechos de piezas sueltas que se mueven por código (no llevan huesos)
/// y usan el shader Oru/Criatura. Aquí está lo común: patas de dos tramos, brillo de las piezas, trozos que caen y final de capítulo.
/// </summary>
public abstract class JefePiezas : JefeSala
{
    [Header("Piezas")]
    [Tooltip("Profundidad a la que se mueve. Oru va por z = 0,5")]
    public float profundidad = 1.2f;
    [Tooltip("Zona donde le entran los golpes")]
    public BoxCollider zona;

    protected static readonly int Brillo = Shader.PropertyToID("_Brillo"), Oscurecer = Shader.PropertyToID("_Oscurecer"),
        Gris = Shader.PropertyToID("_Gris"), Disuelve = Shader.PropertyToID("_Disuelve");

    protected float mira = -1f;
    /// Tras un descuido deja un momento para apartarse: hasta entonces rozarlo no hace daño
    protected float tregua;

    protected float HaciaOru(float x) { return oru.position.x < x ? -1f : 1f; }

    protected static float Hacia(float valor, float quiere, float rapidez)
    {
        return Mathf.Lerp(valor, quiere, 1f - Mathf.Exp(-rapidez * Time.deltaTime));
    }

    protected void Pintar(Renderer r, int propiedad, float valor)
    {
        if (r == null) return;
        r.GetPropertyBlock(bloque);
        bloque.SetFloat(propiedad, valor);
        r.SetPropertyBlock(bloque);
    }

    protected void Pintar(Renderer[] rs, int propiedad, float valor)
    {
        foreach (Renderer r in rs) Pintar(r, propiedad, valor);
    }

    /// <summary>Espera esos segundos, o menos si "corta" dice que ya.</summary>
    protected IEnumerator Pausa(float segundos, System.Func<bool> corta = null)
    {
        for (float t = 0f; t < segundos && (corta == null || !corta()); t += Time.deltaTime) yield return null;
    }

    /// <summary>Deja la guardia abierta esos segundos o hasta que ya ha recibido bastante.</summary>
    protected IEnumerator Descuido(float segundos, System.Action<float> cada = null)
    {
        AbrirGuardia();
        for (float t = 0f; t < segundos && !Harto; t += Time.deltaTime)
        {
            cada?.Invoke(t);
            yield return null;
        }
        Vulnerable = false;
        tregua = Time.time + 1.1f;
    }

    /// <summary>Aparta a Oru cuando el jefe se levanta, sin hacerle daño.</summary>
    protected void Apartar(float x, float distancia, float fuerza = 10f)
    {
        if (oru == null || Mathf.Abs(oru.position.x - x) > distancia) return;
        movOru.AplicarEmpuje(new Vector3(HaciaOru(x) * fuerza, 5f, 0f), 0.3f, false);
    }

    /// <summary>Coloca un tramo de un metro (a lo largo de su x) para que vaya de "a" a "b".</summary>
    protected static void Hueso(Transform t, Vector3 a, Vector3 b, float grosor = 1f)
    {
        Vector3 d = b - a;
        float largo = d.magnitude;
        t.position = a;
        if (largo > 0.001f)
        {
            Vector3 z = Vector3.Cross(d, Vector3.up);
            if (z.sqrMagnitude < 0.0001f) z = Vector3.forward;
            t.rotation = Quaternion.LookRotation(z, Vector3.Cross(z, d));
        }
        t.localScale = new Vector3(largo, grosor, grosor);
    }

    /// <summary>Dónde va la rodilla de una pata de dos tramos.</summary>
    protected static Vector3 Rodilla(Vector3 a, Vector3 b, float l1, float l2, Vector3 hacia)
    {
        Vector3 d = b - a;
        float l = Mathf.Clamp(d.magnitude, 0.01f, (l1 + l2) * 0.999f);
        Vector3 e = d.normalized;
        float x = (l * l + l1 * l1 - l2 * l2) / (2f * l), h = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - x * x));
        Vector3 fuera = hacia - e * Vector3.Dot(hacia, e);
        return a + e * x + fuera.normalized * h;
    }

    /// <summary>Copia una pieza y la lanza como proyectil.</summary>
    protected Proyectil Lanzar(GameObject modelo, Vector3 desde, Vector2 velocidad, float gravedad, float radio, float gira = 200f)
    {
        GameObject g = Instantiate(modelo, desde, Quaternion.identity);
        g.SetActive(true);
        Proyectil p = g.GetComponent<Proyectil>();
        if (p == null) p = g.AddComponent<Proyectil>();
        p.Salir(velocidad, gravedad, radio, Suelo, gira, vidaOru, colOru);
        return p;
    }

    /// <summary>Las piezas se sueltan, caen, rebotan un poco y se deshacen.</summary>
    protected IEnumerator Desarmar(IList<Transform> piezas, float segundos, float fuerza = 5f)
    {
        int n = piezas.Count;
        Vector3[] v = new Vector3[n], w = new Vector3[n];
        Vector3 centro = Vector3.zero;
        foreach (Transform t in piezas) centro += t.position / n;
        for (int i = 0; i < n; i++)
        {
            Vector3 d = (piezas[i].position - centro).normalized;
            v[i] = new Vector3(d.x * fuerza + Random.Range(-1.5f, 1.5f), Random.Range(2f, 5.5f), d.z * 1.2f);
            w[i] = Random.onUnitSphere * Random.Range(40f, 150f);
        }
        for (float t = 0f; t < segundos; t += Time.deltaTime)
        {
            for (int i = 0; i < n; i++)
            {
                Transform p = piezas[i];
                v[i].y -= 17f * Time.deltaTime;
                p.position += v[i] * Time.deltaTime;
                p.Rotate(w[i] * Time.deltaTime, Space.World);
                if (p.position.y < Suelo + 0.45f && v[i].y < 0f)
                {
                    p.position = new Vector3(p.position.x, Suelo + 0.45f, p.position.z);
                    v[i] = new Vector3(v[i].x * 0.5f, v[i].y < -3f ? -v[i].y * 0.3f : 0f, v[i].z * 0.5f);
                    w[i] *= 0.45f;
                }
            }
            float k = Mathf.Clamp01((t / segundos - 0.45f) / 0.55f);
            if (k > 0f) PonerEnTodos(Disuelve, k);
            yield return null;
        }
        foreach (Transform t in piezas) t.gameObject.SetActive(false);
    }

    /// <summary>En el capítulo 5: cuánto color hay alrededor de Oru mientras dura un descuido. Sin argumento, lo de siempre.</summary>
    protected static void ColorCerca(float metros = 1.7f)
    {
        if (Memoria.Actual != null) Memoria.Actual.radioReposo = metros;
    }

    /// <summary>Se deshace entero, sin moverse.</summary>
    protected IEnumerator Deshacer(float segundos)
    {
        yield return Durante(segundos, t => PonerEnTodos(Disuelve, t));
        foreach (Renderer r in dibujos) if (r != null) r.enabled = false;
    }

    /// <summary>Se acaba el capítulo: título del siguiente y a su primera escena.</summary>
    protected static void Capitulo(int n)
    {
        TarjetaCapitulo.Mostrar(n, Progreso.NombreDe(n), Progreso.EscenaDe(n));
    }
}
