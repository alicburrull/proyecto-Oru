using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Exporta el juego con un clic: Herramientas > Exportar juego.
/// Antes de exportar pone el nombre, la empresa y el icono.
/// El resultado se guarda FUERA del proyecto, en la carpeta "Oru exportado" que está al lado.
/// </summary>
public static class ExportarJuego
{
    const string Nombre = "Oru, el último huevo";
    const string Empresa = "indierocadevs";
    const string Identificador = "com.indierocadevs.oru";
    const string RutaIcono = "Assets/Texturas/Marca/OruIcono.png";
    const string Ejecutable = "Oru"; // nombre del archivo, sin comas ni tildes para evitar problemas

    static string CarpetaProyecto => Directory.GetParent(Application.dataPath).FullName;
    static string CarpetaSalida => Path.Combine(Directory.GetParent(CarpetaProyecto).FullName, "Oru exportado");
    static string Registro => Path.Combine(CarpetaProyecto, "Logs", "ExportarJuego.txt");

    [MenuItem("Herramientas/Exportar juego/Para Mac", false, 1)]
    static void Mac()
    {
        Exportar(BuildTarget.StandaloneOSX, "Mac", Ejecutable + ".app");
    }

    [MenuItem("Herramientas/Exportar juego/Para Windows (.exe)", false, 2)]
    static void Windows()
    {
        Exportar(BuildTarget.StandaloneWindows64, "Windows", Ejecutable + ".exe");
    }

    // Abre la versión de Mac ya exportada. Lo que pase dentro queda en Logs/JuegoExportado.txt
    [MenuItem("Herramientas/Exportar juego/Probar la versión de Mac", false, 3)]
    static void ProbarMac()
    {
        string app = Path.Combine(CarpetaSalida, "Mac", Ejecutable + ".app");
        if (!Directory.Exists(app))
        {
            EditorUtility.DisplayDialog("Exportar juego", "Primero exporta la versión de Mac.", "Vale");
            return;
        }
        string log = Path.Combine(CarpetaProyecto, "Logs", "JuegoExportado.txt");
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("/usr/bin/open",
            "-n \"" + app + "\" --args -logFile \"" + log + "\"") { UseShellExecute = false });
    }

    [MenuItem("Herramientas/Exportar juego/Solo poner nombre e icono", false, 20)]
    static void Preparar()
    {
        PonerDatos();
        Debug.Log("[Exportar] Nombre, empresa e icono puestos.");
    }

    [MenuItem("Herramientas/Exportar juego/Abrir la carpeta", false, 21)]
    static void Abrir()
    {
        Directory.CreateDirectory(CarpetaSalida);
        EditorUtility.RevealInFinder(CarpetaSalida);
    }

    static void PonerDatos()
    {
        var importador = AssetImporter.GetAtPath(RutaIcono) as TextureImporter;
        if (importador != null && (importador.textureCompression != TextureImporterCompression.Uncompressed || !importador.alphaIsTransparency || importador.mipmapEnabled))
        {
            importador.textureCompression = TextureImporterCompression.Uncompressed;
            importador.alphaIsTransparency = true;
            importador.mipmapEnabled = false;
            importador.npotScale = TextureImporterNPOTScale.None;
            importador.SaveAndReimport();
        }

        PlayerSettings.companyName = Empresa;
        PlayerSettings.productName = Nombre;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, Identificador);

        var icono = AssetDatabase.LoadAssetAtPath<Texture2D>(RutaIcono);
        if (icono != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icono }, IconKind.Any);
        else Debug.LogWarning("[Exportar] No encuentro el icono en " + RutaIcono);

        AssetDatabase.SaveAssets();
    }

    static void Exportar(BuildTarget destino, string carpeta, string archivo)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Exportar juego", "Para el juego (botón Play) antes de exportar.", "Vale");
            return;
        }
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, destino))
        {
            Anotar("FALTA EL MÓDULO de " + carpeta);
            EditorUtility.DisplayDialog("Exportar juego",
                "Falta el módulo de " + carpeta + ".\n\nEn Unity Hub: Installs > esta versión > Manage > Add modules > " + carpeta + " Build Support (Mono).\n\nDespués cierra y abre Unity.", "Vale");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Anotar("EN MARCHA " + carpeta);
        try
        {
            PonerDatos();

            // Se vacía la exportación anterior de esta plataforma para que no se mezclen archivos viejos
            string salida = Path.Combine(CarpetaSalida, carpeta);
            if (Directory.Exists(salida)) Directory.Delete(salida, true);
            Directory.CreateDirectory(salida);
            string[] escenas = EditorBuildSettings.scenes.Where(e => e.enabled).Select(e => e.path).ToArray();

            BuildReport informe = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = escenas,
                locationPathName = Path.Combine(salida, archivo),
                targetGroup = BuildTargetGroup.Standalone,
                target = destino,
                options = BuildOptions.None
            });

            BuildSummary r = informe.summary;
            // Unity puede decir "Succeeded" aunque haya errores (pasa si el módulo se instaló con Unity abierto)
            bool bien = r.result == BuildResult.Succeeded && r.totalErrors == 0 && (File.Exists(r.outputPath) || Directory.Exists(r.outputPath));
            var texto = new StringBuilder();
            texto.AppendLine((bien ? "CORRECTO " : "FALLO ") + carpeta);
            texto.AppendLine("Resultado: " + r.result + " | errores: " + r.totalErrors + " | avisos: " + r.totalWarnings);
            texto.AppendLine("Escenas: " + escenas.Length + " | tamaño: " + (r.totalSize / 1048576f).ToString("0") + " MB | tiempo: " + r.totalTime);
            texto.AppendLine("Archivo: " + r.outputPath);
            foreach (BuildStep paso in informe.steps)
                foreach (BuildStepMessage m in paso.messages)
                    if (m.type == LogType.Error || m.type == LogType.Exception)
                        texto.AppendLine("ERROR (" + paso.name + "): " + m.content);

            if (bien && destino == BuildTarget.StandaloneWindows64)
                texto.AppendLine("ZIP para compartir: " + Comprimir(salida));
            if (bien)
                texto.AppendLine("Contenido: " + string.Join(", ", Directory.GetFileSystemEntries(salida).Select(Path.GetFileName)));

            Anotar(texto.ToString());
            Debug.Log("[Exportar] " + texto);
            if (bien) EditorUtility.RevealInFinder(r.outputPath);
            else EditorUtility.DisplayDialog("Exportar juego", "No se ha podido exportar. Los errores están en la consola y en Logs/ExportarJuego.txt.", "Vale");
        }
        catch (Exception e)
        {
            Anotar("FALLO " + carpeta + "\n" + e);
            Debug.LogException(e);
        }
        EditorApplication.delayCall += VolverAlSistema;
    }

    // Exportar para otro sistema deja el editor en esa plataforma: se vuelve a la del ordenador que se está usando
    static void VolverAlSistema()
    {
        BuildTarget propio = Application.platform == RuntimePlatform.WindowsEditor ? BuildTarget.StandaloneWindows64 : BuildTarget.StandaloneOSX;
        if (EditorUserBuildSettings.activeBuildTarget != propio)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, propio);
    }

    // En Windows el .exe necesita los archivos que lo acompañan: se junta todo en un ZIP para poder enviarlo
    static string Comprimir(string carpeta)
    {
        foreach (string d in Directory.GetDirectories(carpeta))
            if (d.EndsWith("_DoNotShip") || d.EndsWith("_BackUpThisFolder_ButDontShipItWithYourGame")) Directory.Delete(d, true);
        string zip = Path.Combine(CarpetaSalida, Ejecutable + "_Windows.zip");
        if (File.Exists(zip)) File.Delete(zip);
        ZipFile.CreateFromDirectory(carpeta, zip);
        return zip;
    }

    static void Anotar(string texto)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Registro));
        File.WriteAllText(Registro, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\n" + texto + "\n");
    }
}
