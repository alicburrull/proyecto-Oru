using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Lista de todos los sonidos del juego para escucharlos uno a uno y encenderlos o apagarlos.
/// Funciona también en Play: el cambio se nota al momento.
/// </summary>
public class VentanaSonidos : EditorWindow
{
    private const string RUTA = "Assets/Sounds/Resources/ListaSonidos.asset";
    private static readonly string[] Filtros = { "Todos", "Solo los nuevos", "Solo los encendidos" };

    private ListaSonidos lista;
    private Vector2 posicion;
    private int filtro;
    private GUIStyle normal, gris;

    [MenuItem("Herramientas/Sonidos del juego")]
    static void Abrir()
    {
        VentanaSonidos v = GetWindow<VentanaSonidos>("Sonidos del juego");
        v.minSize = new Vector2(640f, 360f);
    }

    void OnEnable()
    {
        lista = AssetDatabase.LoadAssetAtPath<ListaSonidos>(RUTA);
    }

    void OnDisable()
    {
        Escuchar(null);
    }

    void OnGUI()
    {
        if (lista == null)
        {
            EditorGUILayout.HelpBox("No encuentro " + RUTA, MessageType.Warning);
            return;
        }
        if (normal == null)
        {
            normal = new GUIStyle(EditorStyles.label) { wordWrap = true };
            gris = new GUIStyle(EditorStyles.miniLabel) { wordWrap = true };
        }

        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        {
            if (GUILayout.Button("Silenciar todo", EditorStyles.toolbarButton, GUILayout.Width(100f))) Todos(false);
            if (GUILayout.Button("Encender todo", EditorStyles.toolbarButton, GUILayout.Width(100f))) Todos(true);
            if (GUILayout.Button("Parar", EditorStyles.toolbarButton, GUILayout.Width(60f))) Escuchar(null);
            GUILayout.FlexibleSpace();
            filtro = EditorGUILayout.Popup(filtro, Filtros, EditorStyles.toolbarPopup, GUILayout.Width(140f));
        }

        posicion = EditorGUILayout.BeginScrollView(posicion);
        string grupo = null;
        foreach (ListaSonidos.Entrada e in lista.sonidos)
        {
            if (filtro == 1 && !e.nuevo || filtro == 2 && !e.suena) continue;
            if (e.grupo != grupo)
            {
                grupo = e.grupo;
                EditorGUILayout.Space(6f);
                EditorGUILayout.LabelField(grupo, EditorStyles.boldLabel);
            }
            Fila(e);
        }
        EditorGUILayout.EndScrollView();
    }

    void Fila(ListaSonidos.Entrada e)
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            bool suena = EditorGUILayout.Toggle(e.suena, GUILayout.Width(18f));
            if (suena != e.suena)
            {
                Undo.RecordObject(lista, "Encender o apagar sonido");
                e.suena = suena;
                Guardar();
            }
            using (new EditorGUI.DisabledScope(e.clip == null))
            {
                if (GUILayout.Button("Oír", GUILayout.Width(40f))) Escuchar(e.clip);
            }
            using (new EditorGUILayout.VerticalScope())
            {
                EditorGUILayout.LabelField(e.queEs + (e.nuevo ? "  (nuevo)" : ""), normal);
                EditorGUILayout.LabelField(e.cuandoSuena + "  ·  " + (e.clip != null ? e.clip.name : "hecho por código"), gris);
            }
        }
    }

    void Todos(bool suena)
    {
        Undo.RecordObject(lista, suena ? "Encender todos los sonidos" : "Silenciar todos los sonidos");
        foreach (ListaSonidos.Entrada e in lista.sonidos) e.suena = suena;
        Guardar();
    }

    void Guardar()
    {
        EditorUtility.SetDirty(lista);
        AssetDatabase.SaveAssetIfDirty(lista);
    }

    // Unity no tiene una forma pública de escuchar un clip en el editor: se usa la misma que el Inspector
    static void Escuchar(AudioClip clip)
    {
        Type util = typeof(AudioImporter).Assembly.GetType("UnityEditor.AudioUtil");
        if (util == null) return;
        const BindingFlags CUALES = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        util.GetMethod("StopAllPreviewClips", CUALES)?.Invoke(null, null);
        if (clip == null) return;

        MethodInfo tocar = util.GetMethod("PlayPreviewClip", CUALES, null, new[] { typeof(AudioClip), typeof(int), typeof(bool) }, null);
        if (tocar != null) tocar.Invoke(null, new object[] { clip, 0, false });
        else Debug.LogWarning("Esta versión de Unity no deja escuchar el clip desde aquí: selecciónalo en la carpeta Sounds.");
    }
}
