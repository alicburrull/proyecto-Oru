using UnityEngine;

/// <summary>
/// Ambiente de los niveles del gusano: partículas, color, resplandor y la claridad que acompaña a Oru.
/// Se elige con el campo "ambiente" de NivelCapitulo. El decorado de estos niveles sí está puesto en la escena.
/// </summary>
public partial class AmbienteNivel
{
    private bool lateSolo;
    private static readonly int Latido = Shader.PropertyToID("_OruLatido");

    void VestirCapitulo2(Camera cam, NivelCapitulo.Ambiente cual)
    {
        switch (cual)
        {
            case NivelCapitulo.Ambiente.Garganta: VestirGarganta(cam); break;
            case NivelCapitulo.Ambiente.Estomago: VestirEstomago(cam); break;
            case NivelCapitulo.Ambiente.Nido: VestirNido(cam); break;
            default: VestirCapitulo3(cam, cual); break;
        }
    }

    void VestirGarganta(Camera cam)
    {
        PrepararCamara(cam, new Color(0.02f, 0.004f, 0.006f));
        CrearAcabado(1f, 0.55f, 0.3f, 0.15f);
        luzJugador = CrearLuz(new Color(1f, 0.80f, 0.66f), 9f, 8f, Vector3.zero).transform;
        lateSolo = true;

        // Gotas de saliva que caen y motas que flotan en el aliento
        ParticleSystem gotas = CrearParticulas("Gotas", 40, 7, new Vector3(26f, 1f, 4f), new Vector3(0f, 7f, 1.5f),
            new Color(1f, 0.75f, 0.68f, 0.7f), 0.04f, 0.09f, 1.2f, 1.9f, false, 1.2f);
        ParticleSystem.MainModule caida = gotas.main;
        caida.gravityModifier = 0.75f;
        ParticleSystemRenderer dibujo = gotas.GetComponent<ParticleSystemRenderer>();
        dibujo.renderMode = ParticleSystemRenderMode.Stretch;
        dibujo.velocityScale = 0.06f;
        dibujo.lengthScale = 1.4f;

        ParticleSystem motas = CrearParticulas("Aliento", 90, 16, new Vector3(28f, 12f, 5f), new Vector3(0f, 0f, 1f),
            new Color(1f, 0.55f, 0.35f, 0.8f), 0.03f, 0.10f, 4f, 8f, true, 1.6f);
        Flotar(motas, 0.45f, 0.3f);
        Niebla("Vaho", new Color(0.55f, 0.13f, 0.12f, 0.10f), 14, 2.4f);
    }

    void VestirEstomago(Camera cam)
    {
        PrepararCamara(cam, new Color(0.008f, 0.016f, 0.004f));
        CrearAcabado(1f, 0.6f, 0.3f, 0.12f);
        luzJugador = CrearLuz(new Color(0.95f, 1f, 0.72f), 9f, 8f, Vector3.zero).transform;
        lateSolo = true;

        ParticleSystem burbujas = CrearParticulas("Burbujitas", 110, 22, new Vector3(28f, 10f, 5f), new Vector3(0f, -3f, 1f),
            new Color(0.75f, 1f, 0.35f, 0.85f), 0.04f, 0.13f, 3f, 6f, true, 1.5f);
        Viento(burbujas, -0.2f, 0.2f);
        ParticleSystem.VelocityOverLifetimeModule sube = burbujas.velocityOverLifetime;
        sube.y = new ParticleSystem.MinMaxCurve(0.6f, 1.5f);
        Niebla("Vapor", new Color(0.35f, 0.55f, 0.12f, 0.10f), 16, 2.8f);
    }

    void VestirNido(Camera cam)
    {
        PrepararCamara(cam, new Color(0.006f, 0.004f, 0.014f));
        CrearAcabado(0.9f, 0.85f, 0.38f, 0.2f);

        ParticleSystem polen = CrearParticulas("Polen", 80, 13, new Vector3(28f, 12f, 5f), new Vector3(0f, 0f, 1f),
            new Color(1f, 0.76f, 0.42f, 0.8f), 0.03f, 0.09f, 5f, 9f, true, 1.5f);
        Flotar(polen, 0.3f, 0.25f);
    }

    static void Flotar(ParticleSystem p, float fuerza, float frecuencia)
    {
        ParticleSystem.NoiseModule ruido = p.noise;
        ruido.enabled = true;
        ruido.strength = fuerza;
        ruido.frequency = frecuencia;
    }

    void Niebla(string nombre, Color color, int cuantas, float porSegundo)
    {
        ParticleSystem p = CrearParticulas(nombre, cuantas, porSegundo, new Vector3(34f, 14f, 1f), new Vector3(0f, -1f, 3.6f),
            color, 5f, 10f, 5f, 8f, false, 1f);
        Viento(p, -0.5f, 0.5f);
    }

    /// <summary>En la garganta y el estómago el corazón se nota de lejos: las venas laten despacio y sin ruido.</summary>
    void LatirDeFondo()
    {
        if (!lateSolo || (LatidoCorazon.Actual != null && LatidoCorazon.Actual.isActiveAndEnabled)) return;
        float t = Mathf.Repeat(Time.time, 2.9f);
        float golpe = Mathf.Exp(-t / 0.4f) + 0.6f * (t > 0.28f ? Mathf.Exp(-(t - 0.28f) / 0.4f) : 0f);
        Shader.SetGlobalFloat(Latido, Mathf.Clamp01(golpe) * Mathf.Clamp01(t / 0.07f) * 0.55f);
    }
}
