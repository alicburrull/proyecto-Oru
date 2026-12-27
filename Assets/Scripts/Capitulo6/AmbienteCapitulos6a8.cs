using UnityEngine;

/// <summary>Ambiente de los niveles de los capítulos 6 (dentro de la Gran Madre), 7 (al aire libre) y 8 (el camino de vuelta).</summary>
public partial class AmbienteNivel
{
    partial void VestirCapitulos6a8(Camera cam, NivelCapitulo.Ambiente cual)
    {
        switch (cual)
        {
            case NivelCapitulo.Ambiente.Venas:
                PrepararCamara(cam, new Color(0.03f, 0.005f, 0.007f));
                CrearAcabado(0.9f, 0.9f, 0.34f, 0.12f);
                Esporas("Motas", new Color(1f, 0.62f, 0.36f, 0.8f), 90, 16f, 0.36f, 0.25f);
                Niebla("Vaho", new Color(0.8f, 0.2f, 0.14f, 0.08f), 16, 2.4f);
                break;
            case NivelCapitulo.Ambiente.Pulmones:
                PrepararCamara(cam, new Color(0.03f, 0.012f, 0.026f));
                CrearAcabado(0.95f, 0.8f, 0.30f, 0.14f);
                Esporas("Motas", new Color(1f, 0.86f, 0.92f, 0.7f), 110, 18f, 0.3f, 0.3f);
                Niebla("Vaho", new Color(0.9f, 0.6f, 0.74f, 0.08f), 18, 2.8f);
                break;
            case NivelCapitulo.Ambiente.CorazonMadre:
                PrepararCamara(cam, new Color(0.035f, 0.012f, 0.004f));
                CrearAcabado(0.85f, 1.1f, 0.36f, 0.14f);
                Esporas("Chispas", new Color(1f, 0.78f, 0.36f, 0.9f), 110, 18f, 0.34f, 0.4f);
                Niebla("Vaho", new Color(1f, 0.46f, 0.16f, 0.08f), 16, 2.6f);
                break;
            case NivelCapitulo.Ambiente.Temblor:
                PrepararCamara(cam, new Color(0.45f, 0.66f, 0.80f));
                CrearAcabado(1.35f, 0.45f, 0.18f, 0.38f);
                Esporas("Polen", new Color(1f, 0.95f, 0.7f, 0.6f), 80, 14f, 0.3f, 0.3f);
                break;
            case NivelCapitulo.Ambiente.Espalda:
                PrepararCamara(cam, new Color(0.45f, 0.70f, 0.80f));
                CrearAcabado(1.35f, 0.45f, 0.18f, 0.38f);
                Esporas("Hojas", new Color(0.8f, 1f, 0.6f, 0.6f), 60, 12f, 0.4f, -0.4f);
                break;
            case NivelCapitulo.Ambiente.Nubes:
                PrepararCamara(cam, new Color(0.38f, 0.62f, 0.90f));
                CrearAcabado(1.45f, 0.4f, 0.14f, 0.40f);
                Niebla("Jirones", new Color(1f, 1f, 1f, 0.10f), 14, 3f);
                break;
            case NivelCapitulo.Ambiente.Camino:
                PrepararCamara(cam, new Color(0.02f, 0.03f, 0.04f));
                CrearAcabado(1.1f, 0.65f, 0.24f, 0.2f);
                Esporas("Luciernagas", new Color(1f, 0.92f, 0.62f, 0.8f), 110, 18f, 0.32f, 0.2f);
                break;
            case NivelCapitulo.Ambiente.NidoFinal:
                PrepararCamara(cam, new Color(0.02f, 0.014f, 0.022f));
                CrearAcabado(0.9f, 1f, 0.38f, 0.1f);
                Esporas("Luciernagas", new Color(1f, 0.86f, 0.52f, 0.9f), 100, 16f, 0.34f, 0.25f);
                Niebla("Bruma", new Color(0.5f, 0.38f, 0.5f, 0.07f), 14, 2.4f);
                break;
        }
    }
}
