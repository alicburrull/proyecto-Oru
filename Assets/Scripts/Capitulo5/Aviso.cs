using UnityEngine;

/// <summary>Letrero de habilidad que se lanza desde código, sin zona: Aviso.Mostrar("TÍTULO", "texto", 5f).</summary>
public static class Aviso
{
    public static void Mostrar(string titulo, string texto, float segundos)
    {
        GameObject oru = GameObject.FindGameObjectWithTag("Player");
        if (oru == null) return;
        GameObject g = new GameObject("Aviso " + titulo);
        g.transform.position = oru.transform.position;
        BoxCollider c = g.AddComponent<BoxCollider>();
        c.isTrigger = true;
        c.size = new Vector3(400f, 400f, 6f);
        PistaHabilidad p = g.AddComponent<PistaHabilidad>();
        p.titulo = titulo;
        p.texto = texto;
        p.segundosMaximo = segundos;
        Object.Destroy(g, segundos + 1.5f);
    }
}
