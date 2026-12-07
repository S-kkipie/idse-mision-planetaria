using UnityEngine;

// Opciones de inclusion compartidas por el menu, los niveles, la Base orbital y la recarga.
// Paletas pensadas para cada tipo de daltonismo (basadas en la paleta Okabe-Ito, segura para daltonicos):
//  - Protanopia / Deuteranopia (no distinguen rojo de verde): solo se usa el eje azul <-> amarillo y la luminosidad.
//  - Tritanopia (no distinguen azul de amarillo): se usa el eje rojo/rosado <-> turquesa.
// El color nunca es la unica pista: cada cosa tiene ademas su forma, su texto y su sonido.
public static class Accesibilidad
{
    public const int Muestra = 0, Combustible = 1, Peligro = 2, Llegada = 3, Acento = 4;

    public static readonly string[] Modos = { "Normal", "Protanopia", "Deuteranopia", "Tritanopia", "Alto contraste" };

    public static readonly string[] Descripcion =
    {
        "Colores originales del juego.",
        "Para quien no percibe el rojo: sin rojos ni verdes; todo se distingue por azul, amarillo y claridad.",
        "Para quien no percibe el verde: sin rojos ni verdes; azules y amarillos bien separados.",
        "Para quien no percibe el azul: sin azules ni amarillos; se usan turquesa, rosado y rojo oscuro.",
        "Blanco, amarillo, magenta y celeste puros sobre fondo oscuro, para baja visión.",
    };

    // Por modo: muestra, combustible, peligro (obstaculos), llegada (anillo / plataforma), acento de la interfaz.
    static readonly Color[,] colores =
    {
        { new Color(0.2f, 0.85f, 0.4f),   new Color(1f, 0.8f, 0.1f),     new Color(0.55f, 0.42f, 0.35f), new Color(0.2f, 0.85f, 0.3f),  new Color(1f, 0.55f, 0.15f) },
        { new Color(0.1f, 0.45f, 1f),     new Color(0.95f, 0.9f, 0.25f), new Color(0.5f, 0.27f, 0.02f),  new Color(0.6f, 0.85f, 1f),    new Color(0.25f, 0.6f, 1f) },
        { new Color(0.25f, 0.55f, 1f),    new Color(1f, 0.85f, 0.2f),    new Color(0.75f, 0.4f, 0.05f),  new Color(0.7f, 0.9f, 1f),     new Color(0.35f, 0.7f, 1f) },
        { new Color(0f, 0.8f, 0.8f),      new Color(1f, 0.35f, 0.65f),   new Color(0.6f, 0.15f, 0.15f),  new Color(0.75f, 1f, 1f),      new Color(1f, 0.35f, 0.6f) },
        { Color.white,                    Color.yellow,                  Color.magenta,                  Color.cyan,                    Color.yellow },
    };

    public static int Modo
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt("paleta", 0), 0, Modos.Length - 1);
        set { PlayerPrefs.SetInt("paleta", (value % Modos.Length + Modos.Length) % Modos.Length); PlayerPrefs.Save(); }
    }

    public static Color De(int cosa) => colores[Modo, cosa];
    public static Color De(int modo, int cosa) => colores[modo, cosa];

    public static bool Narracion
    {
        get => PlayerPrefs.GetInt("narracion", 1) == 1;
        set { PlayerPrefs.SetInt("narracion", value ? 1 : 0); PlayerPrefs.Save(); if (!value) Narrador.Callar(); }
    }
}

// Voz de ASTRA: lee en voz alta sus mensajes con el sintetizador de voz de Windows.
// Sirve a quien no puede leer el texto con comodidad (baja vision, dislexia, ninos pequenos).
// Usa un proceso oculto de PowerShell (System.Speech) que recibe las frases por su entrada estandar;
// si el equipo no lo permite o no hay voces instaladas, simplemente no habla: el texto sigue en pantalla.
public static class Narrador
{
    static System.Diagnostics.Process proceso;
    static bool intentado;

    const string Guion =
        "Add-Type -AssemblyName System.Speech; $s = New-Object System.Speech.Synthesis.SpeechSynthesizer; " +
        "$v = $s.GetInstalledVoices() | Where-Object { $_.VoiceInfo.Culture.Name -like 'es*' } | Select-Object -First 1; " +
        "if ($v) { $s.SelectVoice($v.VoiceInfo.Name) }; $s.Rate = 1; " +
        "while (($l = [Console]::In.ReadLine()) -ne $null) { $s.SpeakAsyncCancelAll(); " +
        "if ($l) { [void]$s.SpeakAsync([Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($l))) } }";

    static bool Listo()
    {
        if (proceso != null && !proceso.HasExited) return true;
        if (intentado) return false;
        intentado = true;
        // En la prueba automatica (-recorrido) no se habla.
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-recorrido") >= 0) return false;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        try
        {
            proceso = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = "-NoProfile -NonInteractive -WindowStyle Hidden -Command \"" + Guion + "\"",
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true,
            });
            Application.quitting += Cerrar;
            Debug.Log("NARRADOR listo");
            return true;
        }
        catch (System.Exception e) { Debug.Log("NARRADOR no disponible: " + e.Message); proceso = null; }
#endif
        return false;
    }

    static void Enviar(string linea)
    {
        try { proceso.StandardInput.WriteLine(linea); proceso.StandardInput.Flush(); }
        catch (System.Exception e) { Debug.Log("NARRADOR: " + e.Message); proceso = null; }
    }

    // Lee el texto (corta lo que estuviera diciendo). No bloquea el juego.
    public static void Decir(string texto)
    {
        if (!Accesibilidad.Narracion || string.IsNullOrEmpty(texto) || !Listo()) return;
        if (texto.StartsWith("ASTRA: ")) texto = texto.Substring(7);
        texto = texto.Replace("\n", ". ").Replace("★", "").Replace("✔", "").Replace("✘", "").Replace("·", ",");
        Enviar(System.Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(texto)));
    }

    public static void Callar() { if (proceso != null && !proceso.HasExited) Enviar(""); }

    static void Cerrar()
    {
        try { if (proceso != null && !proceso.HasExited) { proceso.StandardInput.Close(); if (!proceso.WaitForExit(300)) proceso.Kill(); } } catch { }
        proceso = null;
    }
}
