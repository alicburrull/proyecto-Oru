using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>Enciende el registro de pruebas y lo resume: por cada jefe y nivel, intentos, tiempo y qué quita más vida.</summary>
public static class RegistroPruebasMenu
{
    private const string Encender = "Herramientas/Registro de pruebas/Encendido";

    [MenuItem(Encender, priority = 200)]
    static void Alternar() { RegistroPruebas.Encendido = !RegistroPruebas.Encendido; }

    [MenuItem(Encender, true)]
    static bool Marca() { Menu.SetChecked(Encender, RegistroPruebas.Encendido); return true; }

    [MenuItem("Herramientas/Registro de pruebas/Resumen en la consola", priority = 201)]
    static void Resumen()
    {
        if (!File.Exists(RegistroPruebas.Archivo)) { Debug.Log("Todavía no hay registro: " + RegistroPruebas.Archivo); return; }
        Debug.Log(Resumir(File.ReadAllLines(RegistroPruebas.Archivo)));
    }

    [MenuItem("Herramientas/Registro de pruebas/Abrir la carpeta", priority = 202)]
    static void Abrir() { EditorUtility.RevealInFinder(File.Exists(RegistroPruebas.Archivo) ? RegistroPruebas.Archivo : Application.persistentDataPath); }

    public static string Resumir(string[] lineas)
    {
        List<string[]> f = lineas.Skip(1).Select(l => l.Split(';')).Where(l => l.Length >= 9).ToList();
        StringBuilder s = new StringBuilder("REGISTRO DE PRUEBAS: " + f.Select(l => l[0]).Distinct().Count() + " sesiones\n");
        s.AppendLine("\nJEFES (intentos, victorias, tiempo medio al vencerlo, ataques que más quitan)");
        foreach (string j in f.Where(l => l[3] == "empieza jefe").Select(l => l[4]).Distinct())
        {
            List<float> t = f.Where(l => l[3] == "vence jefe" && l[4] == j).Select(l => Numero(l[5])).ToList();
            s.AppendLine("  " + j + ": " + f.Count(l => l[3] == "empieza jefe" && l[4] == j) + " intentos, " + t.Count + " victorias" + (t.Count > 0 ? ", " + t.Average().ToString("F0") + " s" : "") + Peores(f.Where(l => l[4].StartsWith(j + ": ")).Select(l => l[4].Substring(j.Length + 2))));
        }
        s.AppendLine("\nNIVELES (entradas, muertes, tiempo medio al acabarlo, lo que más quita)");
        foreach (string n in f.Select(l => l[2]).Distinct().Where(n => n != "MenuPrincipal"))
        {
            List<float> t = f.Where(l => l[2] == n && l[3] == "acaba nivel").Select(l => Numero(l[5])).ToList();
            s.AppendLine("  " + n + ": " + f.Count(l => l[2] == n && l[3] == "entra") + " entradas, " + f.Count(l => l[2] == n && l[3] == "muere") + " muertes" + (t.Count > 0 ? ", " + t.Average().ToString("F0") + " s" : "") + Peores(f.Where(l => l[2] == n && (l[3] == "golpe" || l[3] == "muere")).Select(l => l[4])));
        }
        return s.ToString();
    }

    static float Numero(string s) { return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float n) ? n : 0f; }

    static string Peores(IEnumerable<string> q)
    {
        string r = string.Join(", ", q.GroupBy(x => x).OrderByDescending(g => g.Count()).Take(4).Select(g => g.Key + " " + g.Count()));
        return r == "" ? "" : " | " + r;
    }
}
