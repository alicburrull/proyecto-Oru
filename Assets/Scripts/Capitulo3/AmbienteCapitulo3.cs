using UnityEngine;

/// <summary>
/// Ambiente de los niveles del bosque enterrado. Aquí no late nada: las venas del suelo son hongos
/// que se encienden cuando la luz de Oru les pasa cerca (lo hace el material con _OruFaro).
/// </summary>
public partial class AmbienteNivel
{
    void VestirCapitulo3(Camera cam, NivelCapitulo.Ambiente cual)
    {
        switch (cual)
        {
            case NivelCapitulo.Ambiente.Bosque: VestirBosque(cam); break;
            case NivelCapitulo.Ambiente.Tronco: VestirTronco(cam); break;
            case NivelCapitulo.Ambiente.Profundo: VestirProfundo(cam); break;
            case NivelCapitulo.Ambiente.Arbol: VestirArbol(cam); break;
            default: VestirCapitulos4a8(cam, cual); break;
        }
    }

    void VestirBosque(Camera cam)
    {
        PrepararCamara(cam, new Color(0.004f, 0.012f, 0.011f));
        CrearAcabado(0.95f, 0.75f, 0.32f, 0.16f);
        Esporas("Esporas", new Color(0.45f, 1f, 0.82f, 0.85f), 90, 14f, 0.35f, 0.15f);
        HojasQueCaen(new Color(0.55f, 0.62f, 0.30f, 0.9f));
        Niebla("Niebla", new Color(0.14f, 0.42f, 0.36f, 0.10f), 16, 2.6f);
    }

    void VestirTronco(Camera cam)
    {
        PrepararCamara(cam, new Color(0.012f, 0.007f, 0.003f));
        CrearAcabado(1f, 0.7f, 0.3f, 0.16f);
        Esporas("Serrin", new Color(1f, 0.78f, 0.40f, 0.75f), 110, 18f, 0.3f, -0.2f);
        Niebla("Polvo", new Color(0.50f, 0.30f, 0.14f, 0.08f), 14, 2.4f);
    }

    void VestirProfundo(Camera cam)
    {
        PrepararCamara(cam, new Color(0.006f, 0.005f, 0.014f));
        CrearAcabado(0.9f, 0.85f, 0.38f, 0.2f);
        Esporas("Esporas", new Color(0.74f, 0.62f, 1f, 0.85f), 100, 15f, 0.35f, 0.3f);
        Niebla("Niebla", new Color(0.24f, 0.20f, 0.52f, 0.10f), 16, 2.6f);
    }

    void VestirArbol(Camera cam)
    {
        PrepararCamara(cam, new Color(0.010f, 0.010f, 0.004f));
        CrearAcabado(0.95f, 0.8f, 0.3f, 0.14f);
        Esporas("Luciernagas", new Color(1f, 0.88f, 0.46f, 0.95f), 100, 15f, 0.55f, 0.1f);
        HojasQueCaen(new Color(0.72f, 0.60f, 0.24f, 0.9f));
        Niebla("Niebla", new Color(0.36f, 0.36f, 0.12f, 0.08f), 14, 2.4f);
    }

    void Esporas(string nombre, Color color, int cuantas, float porSegundo, float fuerza, float sube)
    {
        ParticleSystem p = CrearParticulas(nombre, cuantas, porSegundo, new Vector3(30f, 14f, 5f), new Vector3(0f, 0f, 1f),
            color, 0.03f, 0.11f, 4f, 8f, true, 1.7f);
        Flotar(p, fuerza, 0.28f);
        ParticleSystem.VelocityOverLifetimeModule v = p.velocityOverLifetime;
        v.enabled = true;
        v.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
        v.y = new ParticleSystem.MinMaxCurve(sube - 0.1f, sube + 0.1f);
        v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
    }

    void HojasQueCaen(Color color)
    {
        ParticleSystem p = CrearParticulas("Hojas", 26, 3f, new Vector3(32f, 1f, 5f), new Vector3(0f, 8f, 1.4f),
            color, 0.10f, 0.20f, 6f, 9f, false, 1f);
        ParticleSystem.MainModule m = p.main;
        m.gravityModifier = 0.045f;
        m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        Flotar(p, 0.9f, 0.35f);
        ParticleSystem.RotationOverLifetimeModule g = p.rotationOverLifetime;
        g.enabled = true;
        g.z = new ParticleSystem.MinMaxCurve(-2.4f, 2.4f);
    }
}
