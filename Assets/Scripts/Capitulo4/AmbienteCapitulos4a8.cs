using UnityEngine;

/// <summary>Ambiente de los niveles del capítulo 4 (y reparto de los siguientes): aire, niebla, acabado de la imagen y efecto de pantalla.</summary>
public partial class AmbienteNivel
{
    void VestirCapitulos4a8(Camera cam, NivelCapitulo.Ambiente cual)
    {
        switch (cual)
        {
            case NivelCapitulo.Ambiente.Playa:
                PrepararCamara(cam, new Color(0.003f, 0.012f, 0.014f));
                CrearAcabado(0.95f, 0.8f, 0.34f, 0.16f);
                Esporas("Rocio", new Color(0.55f, 1f, 0.94f, 0.7f), 80, 13f, 0.3f, 0.1f);
                Niebla("Bruma", new Color(0.16f, 0.46f, 0.46f, 0.09f), 16, 2.6f);
                EfectoPantalla.Asegurar().agua = true;
                break;
            case NivelCapitulo.Ambiente.Arrecife:
                PrepararCamara(cam, new Color(0.006f, 0.02f, 0.045f));
                CrearAcabado(0.95f, 0.8f, 0.28f, 0.2f);
                Esporas("Plancton", new Color(0.75f, 0.92f, 1f, 0.7f), 110, 18f, 0.3f, 0.18f);
                Niebla("Bruma", new Color(0.20f, 0.44f, 0.70f, 0.07f), 14, 2.4f);
                EfectoPantalla.Asegurar().agua = true;
                EfectoPantalla.Actual.tinteAgua = new Color(0.80f, 0.96f, 1.04f);
                break;
            case NivelCapitulo.Ambiente.Fosa:
                PrepararCamara(cam, new Color(0.001f, 0.004f, 0.009f));
                CrearAcabado(0.8f, 1f, 0.46f, 0.25f);
                Esporas("Nieve marina", new Color(0.55f, 0.85f, 1f, 0.6f), 130, 20f, 0.22f, -0.35f);
                Niebla("Turbio", new Color(0.05f, 0.16f, 0.28f, 0.10f), 14, 2.4f);
                EfectoPantalla.Asegurar().agua = true;
                EfectoPantalla.Actual.tinteAgua = new Color(0.86f, 0.98f, 1.06f);
                break;
            case NivelCapitulo.Ambiente.Mar:
                PrepararCamara(cam, new Color(0.007f, 0.005f, 0.017f));
                CrearAcabado(0.9f, 0.9f, 0.36f, 0.2f);
                Esporas("Plancton", new Color(0.76f, 0.66f, 1f, 0.8f), 110, 17f, 0.35f, 0.2f);
                Niebla("Bruma", new Color(0.24f, 0.18f, 0.52f, 0.09f), 16, 2.6f);
                EfectoPantalla.Asegurar().agua = true;
                EfectoPantalla.Actual.tinteAgua = new Color(0.9f, 0.92f, 1.08f);
                break;
            default:
                if (cual <= NivelCapitulo.Ambiente.Olvido) VestirCapitulo5(cam, cual);
                else VestirCapitulos6a8(cam, cual);
                break;
        }
    }

    partial void VestirCapitulos6a8(Camera cam, NivelCapitulo.Ambiente cual);
}
