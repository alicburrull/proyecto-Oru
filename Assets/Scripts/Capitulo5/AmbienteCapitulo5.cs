using UnityEngine;

/// <summary>Ambiente de los niveles del capítulo 5: el mundo pierde el color, que solo queda alrededor de Oru.</summary>
public partial class AmbienteNivel
{
    void VestirCapitulo5(Camera cam, NivelCapitulo.Ambiente cual)
    {
        EfectoPantalla e = EfectoPantalla.Asegurar();
        switch (cual)
        {
            case NivelCapitulo.Ambiente.Gris:
                PrepararCamara(cam, new Color(0.03f, 0.035f, 0.04f));
                CrearAcabado(1.05f, 0.5f, 0.30f, 0.05f);
                Esporas("Ceniza", new Color(0.9f, 0.9f, 0.86f, 0.55f), 90, 14f, 0.3f, -0.25f);
                Niebla("Niebla", new Color(0.7f, 0.72f, 0.74f, 0.10f), 16, 2.6f);
                e.gris = 1f;
                e.contraste = 1.16f;
                break;
            case NivelCapitulo.Ambiente.Pueblo:
                PrepararCamara(cam, new Color(0.02f, 0.022f, 0.03f));
                CrearAcabado(1f, 0.7f, 0.34f, 0.1f);
                Esporas("Ceniza", new Color(0.8f, 0.84f, 0.95f, 0.5f), 80, 13f, 0.28f, -0.22f);
                Niebla("Niebla", new Color(0.46f, 0.5f, 0.6f, 0.10f), 18, 2.4f);
                e.gris = 0.94f;
                e.contraste = 1.14f;
                break;
            case NivelCapitulo.Ambiente.Papel:
                PrepararCamara(cam, new Color(0.93f, 0.92f, 0.89f));
                CrearAcabado(1.9f, 0.1f, 0.08f, 0.55f);
                e.gris = 0f;
                e.grano = 0f;
                RenderSettings.ambientLight = Color.white * 0.75f;
                foreach (BarraVidaHUD b in FindObjectsByType<BarraVidaHUD>(FindObjectsSortMode.None)) b.gameObject.SetActive(false);
                break;
            case NivelCapitulo.Ambiente.Olvido:
                PrepararCamara(cam, new Color(0.012f, 0.012f, 0.016f));
                CrearAcabado(0.95f, 0.8f, 0.42f, 0.1f);
                Esporas("Ceniza", new Color(0.9f, 0.9f, 1f, 0.6f), 110, 16f, 0.3f, -0.3f);
                Niebla("Niebla", new Color(0.42f, 0.44f, 0.5f, 0.10f), 18, 2.6f);
                e.gris = 1f;
                e.contraste = 1.2f;
                break;
        }
    }
}
