using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;

public enum Accion { Izquierda, Derecha, Arriba, Abajo, Saltar, Atacar, Cargado, Cascara, Destello, Pausa }

/// <summary>
/// Único sitio que lee el teclado, el ratón y el mando. El resto del juego pregunta por acciones:
/// Entrada.Pulsada(Accion.Saltar), Entrada.Mantenida(Accion.Cascara), Entrada.Horizontal.
/// Cada acción tiene dos teclas (o botones del ratón) y un botón del mando, y se cambian en AJUSTES > CONTROLES.
/// Un control se guarda como texto: "k:J" tecla, "m:0" botón del ratón, "g:South" botón del mando.
/// </summary>
public static class Entrada
{
    public const int HUECOS = 3; // 0 y 1: teclado o ratón. 2: mando
    private const string CLAVE = "Oru_Control_";
    private const float ZONA_MUERTA = 0.4f;

    private static readonly string[,] deFabrica =
    {
        { "k:A", "k:LeftArrow", "" },
        { "k:D", "k:RightArrow", "" },
        { "k:W", "k:UpArrow", "" },
        { "k:S", "k:DownArrow", "" },
        { "k:Space", "", "g:South" },
        { "k:J", "m:0", "g:West" },
        { "k:K", "m:1", "g:North" },
        { "k:E", "k:LeftShift", "g:RightTrigger" },
        { "k:Q", "m:2", "g:RightShoulder" },
        { "k:Escape", "", "g:Start" }
    };

    // Los de siempre siguen funcionando aunque no salgan en la lista, mientras nadie use esa tecla para otra cosa
    private static readonly Dictionary<Accion, Key[]> deSiempre = new Dictionary<Accion, Key[]>
    {
        { Accion.Atacar, new[] { Key.Backspace } },
        { Accion.Cargado, new[] { Key.Enter, Key.NumpadEnter } },
        { Accion.Cascara, new[] { Key.RightShift } },
        { Accion.Pausa, new[] { Key.Escape } }
    };

    private static string[,] controles;
    private static bool mandoEnUso;

    /// <summary>Lo último que se ha tocado es un mando: los letreros enseñan sus botones.</summary>
    public static bool ConMando
    {
        get => mandoEnUso;
        private set
        {
            if (mandoEnUso == value) return;
            mandoEnUso = value;
            AlCambiar?.Invoke();
        }
    }

    /// <summary>Se ha cambiado un control o se ha pasado del teclado al mando.</summary>
    public static event System.Action AlCambiar;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        AlCambiar = null;
        mandoEnUso = false;
        controles = null;
        ultimaVibracion = -1f;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Arrancar()
    {
        GameObject g = new GameObject("Entrada");
        Object.DontDestroyOnLoad(g);
        g.AddComponent<Vigia>();
    }

    // =========================================================================
    // PREGUNTAS DEL JUEGO
    // =========================================================================

    public static bool Pulsada(Accion a) => Mirar(a, true);
    public static bool Mantenida(Accion a) => Mirar(a, false);

    /// <summary>-1, 0 o 1.</summary>
    public static float Horizontal
    {
        get
        {
            bool i = Mantenida(Accion.Izquierda), d = Mantenida(Accion.Derecha);
            return i == d ? 0f : i ? -1f : 1f;
        }
    }

    /// <summary>Cualquier tecla, clic o botón: para saltarse títulos y escenas.</summary>
    public static bool Cualquiera()
    {
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
        return BotonDeMando() != null;
    }

    static bool Mirar(Accion a, bool ahora)
    {
        Cargar();
        for (int h = 0; h < HUECOS; h++)
        {
            ButtonControl b = Boton(controles[(int)a, h]);
            if (b != null && (ahora ? b.wasPressedThisFrame : b.isPressed)) return true;
        }

        Keyboard k = Keyboard.current;
        if (k != null && deSiempre.TryGetValue(a, out Key[] viejas))
        {
            foreach (Key v in viejas)
            {
                if ((ahora ? k[v].wasPressedThisFrame : k[v].isPressed) && QuienUsa("k:" + v) == null) return true;
            }
        }

        // Las direcciones del mando son siempre la palanca izquierda y la cruceta
        Gamepad g = Gamepad.current;
        if (g == null || a > Accion.Abajo) return false;
        Vector2 p = g.leftStick.ReadValue();
        switch (a)
        {
            case Accion.Izquierda: return ahora ? g.dpad.left.wasPressedThisFrame || g.leftStick.left.wasPressedThisFrame : g.dpad.left.isPressed || p.x < -ZONA_MUERTA;
            case Accion.Derecha: return ahora ? g.dpad.right.wasPressedThisFrame || g.leftStick.right.wasPressedThisFrame : g.dpad.right.isPressed || p.x > ZONA_MUERTA;
            case Accion.Arriba: return ahora ? g.dpad.up.wasPressedThisFrame || g.leftStick.up.wasPressedThisFrame : g.dpad.up.isPressed || p.y > ZONA_MUERTA + 0.15f;
            default: return ahora ? g.dpad.down.wasPressedThisFrame || g.leftStick.down.wasPressedThisFrame : g.dpad.down.isPressed || p.y < -ZONA_MUERTA - 0.15f;
        }
    }

    static ButtonControl Boton(string control)
    {
        if (string.IsNullOrEmpty(control)) return null;
        string que = control.Substring(2);
        switch (control[0])
        {
            case 'k':
                return Keyboard.current != null && System.Enum.TryParse(que, out Key k) && k != Key.None ? Keyboard.current[k] : null;
            case 'm':
                if (Mouse.current == null) return null;
                switch (que)
                {
                    case "0": return Mouse.current.leftButton;
                    case "1": return Mouse.current.rightButton;
                    case "2": return Mouse.current.middleButton;
                    case "3": return Mouse.current.backButton;
                    default: return Mouse.current.forwardButton;
                }
            default:
                return Gamepad.current != null && System.Enum.TryParse(que, out GamepadButton b) ? Gamepad.current[b] : null;
        }
    }

    // =========================================================================
    // CAMBIAR CONTROLES
    // =========================================================================

    static void Cargar()
    {
        if (controles != null) return;
        int n = deFabrica.GetLength(0);
        controles = new string[n, HUECOS];
        for (int a = 0; a < n; a++)
        {
            for (int h = 0; h < HUECOS; h++) controles[a, h] = PlayerPrefs.GetString(CLAVE + (Accion)a + h, deFabrica[a, h]);
        }
    }

    public static string Control(Accion a, int hueco)
    {
        Cargar();
        return controles[(int)a, hueco];
    }

    /// <summary>El que ya lo tenía se queda sin él: nunca hay dos acciones con el mismo control.</summary>
    public static void Asignar(Accion a, int hueco, string control)
    {
        Cargar();
        string antes = controles[(int)a, hueco];
        for (int o = 0; o < controles.GetLength(0) && control != ""; o++)
        {
            for (int h = 0; h < HUECOS; h++)
            {
                if (controles[o, h] == control) Guardar((Accion)o, h, antes != "" && (h == 2) == (hueco == 2) ? antes : "");
            }
        }
        Guardar(a, hueco, control);
        PlayerPrefs.Save();
        AlCambiar?.Invoke();
    }

    public static void DeFabrica()
    {
        Cargar();
        for (int a = 0; a < controles.GetLength(0); a++)
        {
            for (int h = 0; h < HUECOS; h++)
            {
                PlayerPrefs.DeleteKey(CLAVE + (Accion)a + h);
                controles[a, h] = deFabrica[a, h];
            }
        }
        PlayerPrefs.Save();
        AlCambiar?.Invoke();
    }

    static void Guardar(Accion a, int hueco, string control)
    {
        controles[(int)a, hueco] = control;
        PlayerPrefs.SetString(CLAVE + a + hueco, control);
    }

    static Accion? QuienUsa(string control)
    {
        for (int a = 0; a < controles.GetLength(0); a++)
        {
            for (int h = 0; h < HUECOS; h++) if (controles[a, h] == control) return (Accion)a;
        }
        return null;
    }

    /// <summary>Lo que se acaba de pulsar, para la pantalla de CONTROLES. Nada si todavía no se ha pulsado.</summary>
    public static string Escuchar(bool mando)
    {
        if (mando)
        {
            string b = BotonDeMando();
            return b != null ? "g:" + b : null;
        }
        Keyboard k = Keyboard.current;
        if (k != null)
        {
            foreach (KeyControl t in k.allKeys)
            {
                if (t != null && t.wasPressedThisFrame && t.keyCode != Key.None && t.keyCode != Key.IMESelected) return "k:" + t.keyCode;
            }
        }
        Mouse m = Mouse.current;
        if (m == null) return null;
        if (m.leftButton.wasPressedThisFrame) return "m:0";
        if (m.rightButton.wasPressedThisFrame) return "m:1";
        if (m.middleButton.wasPressedThisFrame) return "m:2";
        if (m.backButton.wasPressedThisFrame) return "m:3";
        return m.forwardButton.wasPressedThisFrame ? "m:4" : null;
    }

    // Con nombre propio: en GamepadButton cada botón tiene varios nombres (South, A, Cross) y el texto que sale es cualquiera
    private static readonly string[] botones =
    {
        "South", "West", "North", "East", "LeftShoulder", "RightShoulder", "LeftTrigger", "RightTrigger", "LeftStick", "RightStick", "Start", "Select"
    };

    static string BotonDeMando()
    {
        if (Gamepad.current == null) return null;
        foreach (string b in botones) if (Boton("g:" + b).wasPressedThisFrame) return b;
        return null;
    }

    /// <summary>Atrás en los menús: Escape o el botón derecho del mando (B, Círculo).</summary>
    public static bool Volver => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame
        || Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame;

    /// <summary>Se está moviendo por el menú con flechas, tabulador, palanca o cruceta.</summary>
    public static bool NavegaPorMenu
    {
        get
        {
            Keyboard k = Keyboard.current;
            if (k != null && (k.downArrowKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame)) return true;
            Gamepad g = Gamepad.current;
            return g != null && (g.dpad.ReadValue() != Vector2.zero || g.leftStick.ReadValue().sqrMagnitude > 0.25f);
        }
    }

    /// <summary>Aceptar con teclado o mando, no con el ratón.</summary>
    public static bool AceptaSinRaton => Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame)
        || Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame;

    // =========================================================================
    // NOMBRES PARA LOS LETREROS
    // =========================================================================

    /// <summary>El nombre del control que toca enseñar ahora mismo, según se juegue con teclado o con mando.</summary>
    public static string Nombre(Accion a)
    {
        Cargar();
        if (ConMando) return a <= Accion.Abajo ? NombreDireccion(a) : NombreDe(controles[(int)a, 2]);
        string c = controles[(int)a, 0] != "" ? controles[(int)a, 0] : controles[(int)a, 1];
        return NombreDe(c);
    }

    static string NombreDireccion(Accion a)
    {
        switch (a)
        {
            case Accion.Izquierda: return "←";
            case Accion.Derecha: return "→";
            case Accion.Arriba: return "↑";
            default: return "↓";
        }
    }

    public static string NombreDe(string control)
    {
        if (string.IsNullOrEmpty(control)) return "—";
        string que = control.Substring(2);
        bool ingles = Textos.Ingles;
        if (control[0] == 'm')
        {
            switch (que)
            {
                case "0": return ingles ? "left click" : "clic izquierdo";
                case "1": return ingles ? "right click" : "clic derecho";
                case "2": return ingles ? "middle click" : "clic central";
                default: return (ingles ? "mouse " : "ratón ") + (int.Parse(que) + 1);
            }
        }
        if (control[0] == 'g') return NombreBoton(que);

        switch (que)
        {
            case "Space": return ingles ? "Space" : "Espacio";
            case "Escape": return ingles ? "Esc" : "Escape";
            case "Backspace": return ingles ? "Backspace" : "Retroceso";
            case "Enter": return ingles ? "Enter" : "Intro";
            case "LeftShift": return ingles ? "Left Shift" : "Mayús izq.";
            case "RightShift": return ingles ? "Right Shift" : "Mayús dcha.";
            case "LeftCtrl": return ingles ? "Left Ctrl" : "Ctrl izq.";
            case "RightCtrl": return ingles ? "Right Ctrl" : "Ctrl dcha.";
            case "LeftAlt": return "Alt";
            case "RightAlt": return "Alt Gr";
            case "Tab": return ingles ? "Tab" : "Tabulador";
            case "LeftArrow": return "←";
            case "RightArrow": return "→";
            case "UpArrow": return "↑";
            case "DownArrow": return "↓";
        }
        // Las letras y los signos, como están pintados en el teclado de cada uno
        if (Keyboard.current != null && System.Enum.TryParse(que, out Key k) && k != Key.None)
        {
            string pintado = Keyboard.current[k].displayName;
            if (!string.IsNullOrEmpty(pintado)) return pintado.Length == 1 ? pintado.ToUpper() : pintado;
        }
        return que;
    }

    static string NombreBoton(string que)
    {
        bool sony = Gamepad.current != null && (Gamepad.current is UnityEngine.InputSystem.DualShock.DualShockGamepad);
        bool ingles = Textos.Ingles;
        switch (que)
        {
            case "South": return sony ? (ingles ? "Cross" : "Cruz") : "A";
            case "East": return sony ? (ingles ? "Circle" : "Círculo") : "B";
            case "West": return sony ? (ingles ? "Square" : "Cuadrado") : "X";
            case "North": return sony ? (ingles ? "Triangle" : "Triángulo") : "Y";
            case "LeftShoulder": return sony ? "L1" : "LB";
            case "RightShoulder": return sony ? "R1" : "RB";
            case "LeftTrigger": return sony ? "L2" : "LT";
            case "RightTrigger": return sony ? "R2" : "RT";
            case "LeftStick": return "L3";
            case "RightStick": return "R3";
            case "Start": return sony ? "Options" : "Start";
            case "Select": return sony ? "Share" : "Select";
        }
        return que;
    }

    // =========================================================================
    // VIBRACIÓN
    // =========================================================================

    private static float finVibracion, ultimaVibracion = -1f;

    /// <summary>Un golpe corto en el mando. Fuerza de 0 a 1.</summary>
    public static void Vibrar(float fuerza, float segundos = 0.14f)
    {
        if (!ConMando || Gamepad.current == null || !GestorAjustes.AsegurarInstancia().Vibracion) return;
        if (Time.unscaledTime < finVibracion && fuerza < ultimaVibracion) return;
        ultimaVibracion = fuerza;
        finVibracion = Time.unscaledTime + segundos;
        Gamepad.current.SetMotorSpeeds(Mathf.Clamp01(fuerza) * 0.7f, Mathf.Clamp01(fuerza) * 0.5f);
    }

    /// <summary>Mira qué se está usando y apaga la vibración a su hora.</summary>
    private class Vigia : MonoBehaviour
    {
        void Update()
        {
            Gamepad g = Gamepad.current;
            if (g != null && (BotonDeMando() != null || g.leftStick.ReadValue().sqrMagnitude > 0.3f || g.dpad.ReadValue().sqrMagnitude > 0.3f)) ConMando = true;
            else if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame || Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame || g == null) ConMando = false;

            if (ultimaVibracion >= 0f && (Time.unscaledTime > finVibracion || MenuPausa.EstaPausado)) Parar();
        }

        static void Parar()
        {
            ultimaVibracion = -1f;
            if (Gamepad.current != null) Gamepad.current.ResetHaptics();
        }

        void OnDisable()
        {
            Parar();
        }
    }
}
