using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Apunta en un archivo del propio ordenador qué pasa mientras alguien prueba el juego: cuánto tarda en cada nivel y en cada
/// jefe, qué le quita vida y dónde muere. Viene APAGADO y no manda nada a ningún sitio.
/// Se enciende y se apaga con F9 en el menú principal, o desde Herramientas > Registro de pruebas en Unity.
/// </summary>
public class RegistroPruebas : MonoBehaviour
{
    private const string Clave = "Oru_Registro_Pruebas";

    public static bool Encendido
    {
        get => PlayerPrefs.GetInt(Clave, 0) == 1;
        set { PlayerPrefs.SetInt(Clave, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static string Archivo => Path.Combine(Application.persistentDataPath, "pruebas_oru.csv");

    private static RegistroPruebas instancia;
    private static string sesion = "", jefe = "";
    private static float empiezaNivel, empiezaJefe, avisoHasta;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Nacer()
    {
        if (instancia != null) return;
        sesion = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        jefe = "";
        avisoHasta = 0f;
        instancia = new GameObject("RegistroPruebas").AddComponent<RegistroPruebas>();
        DontDestroyOnLoad(instancia.gameObject);
        SceneManager.sceneLoaded -= AlCargar;
        SceneManager.sceneLoaded += AlCargar;
        AlCargar(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void AlCargar(Scene escena, LoadSceneMode modo)
    {
        empiezaNivel = Time.time;
        jefe = "";
        Apuntar("entra", "");
    }

    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.f9Key.wasPressedThisFrame) return;
        if (SceneManager.GetActiveScene().name != "MenuPrincipal") return;
        Encendido = !Encendido;
        avisoHasta = Time.unscaledTime + 4f;
        // El menú se vuelve a montar: mientras está encendido se puede elegir cualquier capítulo
        SceneManager.LoadScene("MenuPrincipal");
    }

    void OnGUI()
    {
        if (Time.unscaledTime > avisoHasta) return;
        float k = Screen.height / 720f;
        GUIStyle s = new GUIStyle(GUI.skin.box) { fontSize = Mathf.RoundToInt(17f * k), alignment = TextAnchor.MiddleCenter, wordWrap = true };
        s.normal.textColor = Color.white;
        GUI.Box(new Rect(Screen.width * 0.5f - 300f * k, 14f * k, 600f * k, 64f * k), Encendido ? "Registro de pruebas ENCENDIDO. Todos los capítulos abiertos.\n" + Archivo : "Registro de pruebas apagado", s);
    }

    // ---------------------------------------------------------------- Lo que avisan los demás

    public static void EmpiezaJefe(string nombre)
    {
        if (jefe == nombre) return;
        jefe = nombre;
        empiezaJefe = Time.time;
        Apuntar("empieza jefe", nombre);
    }

    public static void JefeVencido()
    {
        if (jefe != "") Apuntar("vence jefe", jefe, Time.time - empiezaJefe);
        jefe = "";
    }

    public static void Golpe(ColisionJugador oru, int cantidad, Vector3 origen)
    {
        if (!Encendido) return;
        Apuntar(oru.VidaActual <= 0 ? "muere" : "golpe", Culpable(oru, origen) + (cantidad > 1 ? " x" + cantidad : ""), jefe != "" ? Time.time - empiezaJefe : -1f);
    }

    public static void CaidaAlVacio() { Apuntar("muere", "caída", jefe != "" ? Time.time - empiezaJefe : -1f); }
    public static void NivelAcabado() { Apuntar("acaba nivel", "", Time.time - empiezaNivel); }

    /// <summary>Qué le ha dado: el ataque del jefe, o el enemigo o la trampa que tenga más cerca.</summary>
    static string Culpable(ColisionJugador oru, Vector3 origen)
    {
        JefeSala j = jefe != "" ? FindAnyObjectByType<JefeSala>() : null;
        if (j != null && !j.Vencido) return jefe + ": " + j.Haciendo;
        string mejor = jefe;
        float cerca = 4f;
        Transform yo = oru.transform;
        foreach (Collider c in Physics.OverlapSphere(origen, 2.5f, ~0, QueryTriggerInteraction.Collide))
        {
            if (c.transform.IsChildOf(yo) || c.CompareTag("Suelo") || c.GetComponent<PistaHabilidad>() != null || c.GetComponent<VientoZona>() != null) continue;
            float d = Vector3.Distance(c.ClosestPointOnBounds(yo.position), yo.position);
            // Si hay un enemigo cerca, lo normal es que haya sido él
            if (c.GetComponentInParent<VidaEnemigo>() != null) d *= 0.4f;
            if (d < cerca) { cerca = d; mejor = c.attachedRigidbody != null ? c.attachedRigidbody.name : c.name; mejor = mejor.Replace("(Clone)", "").Trim(); }
        }
        return mejor == "" ? "?" : mejor;
    }

    static void Apuntar(string suceso, string detalle, float segundos = -1f)
    {
        if (!Encendido) return;
        CultureInfo c = CultureInfo.InvariantCulture;
        GameObject oru = GameObject.FindGameObjectWithTag("Player");
        Vector3 p = oru != null ? oru.transform.position : Vector3.zero;
        StringBuilder s = new StringBuilder();
        try
        {
            if (!File.Exists(Archivo)) s.AppendLine("sesion;hora;nivel;suceso;detalle;segundos;segundos_en_nivel;x;y");
            s.Append(sesion).Append(';').Append(DateTime.Now.ToString("HH:mm:ss")).Append(';').Append(SceneManager.GetActiveScene().name).Append(';').Append(suceso).Append(';').Append(detalle.Replace(';', ',')).Append(';')
             .Append(segundos >= 0f ? segundos.ToString("F1", c) : "").Append(';').Append((Time.time - empiezaNivel).ToString("F1", c)).Append(';').Append(p.x.ToString("F1", c)).Append(';').Append(p.y.ToString("F1", c)).AppendLine();
            File.AppendAllText(Archivo, s.ToString());
        }
        catch (IOException) { } // Si el archivo está abierto en otro programa, se pierde esa línea y ya está
    }
}
