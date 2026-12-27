using UnityEngine;

/// <summary>
/// Oscurece un nivel entero durante una pelea: el sol, el ambiente, las luces de las paredes y los fondos.
/// Se crea con Penumbra.Tomar() y se usa con Poner(0 = como estaba, 1 = casi a oscuras). Con valores negativos aclara.
/// </summary>
public class Penumbra
{
    private Light sol;
    private float solAntes;
    private Color ambiente;
    private Light[] luces;
    private float[] fuerzas;
    private SpriteRenderer[] fondos;
    private Color[] tintes;

    public static Penumbra Tomar()
    {
        Penumbra p = new Penumbra { sol = RenderSettings.sun, ambiente = RenderSettings.ambientLight };
        p.solAntes = p.sol != null ? p.sol.intensity : 0f;
        GameObject g = GameObject.Find("Luces");
        p.luces = g != null ? g.GetComponentsInChildren<Light>() : new Light[0];
        p.fuerzas = new float[p.luces.Length];
        for (int i = 0; i < p.fuerzas.Length; i++) p.fuerzas[i] = p.luces[i].intensity;

        System.Collections.Generic.List<SpriteRenderer> l = new System.Collections.Generic.List<SpriteRenderer>();
        foreach (ParallaxLayer f in Object.FindObjectsByType<ParallaxLayer>(FindObjectsSortMode.None)) l.AddRange(f.GetComponentsInChildren<SpriteRenderer>());
        p.fondos = l.ToArray();
        p.tintes = new Color[p.fondos.Length];
        for (int i = 0; i < p.tintes.Length; i++) p.tintes[i] = p.fondos[i].color;
        return p;
    }

    public void Poner(float t)
    {
        if (sol != null) sol.intensity = solAntes * (1f - 0.7f * t);
        RenderSettings.ambientLight = ambiente * (1f - 0.5f * t);
        for (int i = 0; i < luces.Length; i++) if (luces[i] != null) luces[i].intensity = fuerzas[i] * (1f - 0.65f * t);
        float k = Mathf.Max(0f, 1f - 0.58f * t);
        for (int i = 0; i < fondos.Length; i++)
        {
            if (fondos[i] == null) continue;
            Color c = tintes[i];
            fondos[i].color = new Color(c.r * k, c.g * k, c.b * k, c.a);
        }
    }
}
