using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Menu principal de MISION PLANETARIA. Construye toda la interfaz por codigo:
// poner este script en un GameObject vacio de la escena "Menu" y darle Play.
// Paneles: Principal, Historia (guion + TIF), Opciones (accesibilidad), Creditos.
// Se navega con mouse o con teclado (flechas + Enter, Esc para volver).
public class MenuPrincipal : MonoBehaviour
{
    [Header("Escena del Nivel 1 (agregarla en File > Build Profiles)")]
    public string escenaNivel1 = "Nivel1_Mercurio";

    [Header("Creditos: nombres completos de los autores (4 a 5)")]
    public string curso = "Ingeniería de Software - Desarrollo de Videojuegos";
    public string[] autores = {
        "Nombre Apellido Apellido 1",
        "Nombre Apellido Apellido 2",
        "Nombre Apellido Apellido 3",
        "Nombre Apellido Apellido 4",
        "Nombre Apellido Apellido 5",
    };
    public string docente = "Docente del curso";
    public string anio = "2026";

    static string[] modosColor => Accesibilidad.Modos;

    Font fuente;
    Transform canvas;
    GameObject panelPrincipal, panelHistoria, panelOpciones, panelCreditos, panelNiveles, panelBitacora;
    GameObject panelActual;
    RectTransform rodilloCreditos;
    readonly System.Collections.Generic.List<Text> textos = new();
    readonly System.Collections.Generic.List<Image> acentuables = new();

    int Paleta { get => Accesibilidad.Modo; set => Accesibilidad.Modo = value; }
    bool TextoGrande { get => PlayerPrefs.GetInt("textoGrande", 0) == 1; set => PlayerPrefs.SetInt("textoGrande", value ? 1 : 0); }
    bool Narracion { get => Accesibilidad.Narracion; set => Accesibilidad.Narracion = value; }
    bool Lento { get => PlayerPrefs.GetInt("lento", 0) == 1; set => PlayerPrefs.SetInt("lento", value ? 1 : 0); }
    Color Acento => Accesibilidad.De(Accesibilidad.Acento);

    void Start()
    {
        Time.timeScale = 1f;
        AudioJuego.Musica("musica_menu");
        fuente = UIKit.Fuente;
        CrearCanvas();
        CrearFondoEstrellado();
        panelPrincipal = CrearPanelPrincipal();
        panelHistoria = CrearPanelHistoria();
        panelOpciones = CrearPanelOpciones();
        panelCreditos = CrearPanelCreditos();
        panelNiveles = CrearPanelNiveles();
        panelBitacora = CrearPanelBitacora();
        Mostrar(panelPrincipal);
        AplicarAccesibilidad();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && panelActual != panelPrincipal) Mostrar(panelPrincipal);

        if (panelActual == panelCreditos && rodilloCreditos)
        {
            rodilloCreditos.anchoredPosition += Vector2.up * 60f * Time.unscaledDeltaTime;
            if (rodilloCreditos.anchoredPosition.y > rodilloCreditos.sizeDelta.y + 700f)
                rodilloCreditos.anchoredPosition = new Vector2(0, -500f);
        }
    }

    // ---------- Paneles ----------

    GameObject CrearPanelPrincipal()
    {
        var p = Panel("Principal");
        // Columna a la izquierda; la nave y la Tierra quedan a la vista a la derecha.
        var tituloJuego = Izq(Texto(p, UIKit.Espaciar("MISIÓN", 3), 92, new Vector2(ColX + 576, 300), FontStyle.Normal, false, new Vector2(1200, 120)));
        tituloJuego.font = UIKit.FuenteFina;
        var titulo2 = Izq(Texto(p, UIKit.Espaciar("PLANETARIA", 3), 92, new Vector2(ColX + 576, 196), FontStyle.Normal, false, new Vector2(1200, 120)));
        titulo2.font = UIKit.FuenteFina;
        var raya = NuevaImagen(p.transform, "Raya", Acento);
        raya.rectTransform.sizeDelta = new Vector2(64, 3); raya.rectTransform.anchoredPosition = new Vector2(ColX + 8, 118);
        acentuables.Add(raya);
        Izq(Texto(p, UIKit.Espaciar("EXPLORADORES DEL SISTEMA SOLAR", 2), 17, new Vector2(ColX + 576, 86), FontStyle.Normal, false, new Vector2(1200, 30))).color = new Color(1, 1, 1, 0.75f);

        float y = -10;
        Boton(p, "NUEVA MISIÓN", y, Jugar);
        if (EstadoMision.Progreso > 1) Boton(p, "CONTINUAR MISIÓN", y -= 58, Continuar);
        Boton(p, "ELEGIR PLANETA", y -= 58, () => Mostrar(panelNiveles));
        Boton(p, "BITÁCORA CIENTÍFICA", y -= 58, () => Mostrar(panelBitacora));
        Boton(p, "HISTORIA", y -= 58, () => Mostrar(panelHistoria));
        Boton(p, "ACCESIBILIDAD", y -= 58, () => Mostrar(panelOpciones));
        Boton(p, "CRÉDITOS", y -= 58, () => Mostrar(panelCreditos));
        Boton(p, "SALIR", y -= 58, Salir);

        Izq(Texto(p, "ODYSSEY-01   ·   AÑO 2150", 14, new Vector2(ColX + 576, -470), FontStyle.Normal, false, new Vector2(1200, 26))).color = new Color(1, 1, 1, 0.45f);
        var ayuda = Texto(p, "↑ ↓  ELEGIR      ENTER  ACEPTAR      ESC  VOLVER", 14, new Vector2(520, -470), FontStyle.Normal, false, new Vector2(760, 26));
        ayuda.alignment = TextAnchor.MiddleRight; ayuda.color = new Color(1, 1, 1, 0.45f);
        return p;
    }

    const float ColX = -800f;   // borde izquierdo de la columna del menu (referencia 1920 x 1080)

    static Text Izq(Text t) { t.alignment = TextAnchor.MiddleLeft; t.horizontalOverflow = HorizontalWrapMode.Overflow; return t; }

    // Titulo de un panel secundario: letra fina, arriba a la izquierda.
    Text Titulo(GameObject p, string s)
    {
        var t = Izq(Texto(p, UIKit.Espaciar(s, 3), 58, new Vector2(ColX + 576, 400), FontStyle.Normal, false, new Vector2(1200, 90)));
        t.font = UIKit.FuenteFina;
        var raya = NuevaImagen(p.transform, "Raya", Acento);
        raya.rectTransform.sizeDelta = new Vector2(64, 3); raya.rectTransform.anchoredPosition = new Vector2(ColX + 8, 346);
        acentuables.Add(raya);
        return t;
    }

    // Selector de planeta: permite entrar directo a cualquier nivel (cada uno empieza con puntaje 100% y combustible 10).
    public static readonly (string escena, string nombre)[] Niveles =
    {
        ("Nivel1_Mercurio", "1 · MERCURIO"),
        ("Nivel2_Venus",    "2 · VENUS"),
        ("Nivel3_Marte",    "3 · MARTE"),
        ("Nivel4_Jupiter",  "4 · JÚPITER"),
        ("Nivel5_Saturno",  "5 · SATURNO"),
        ("Nivel6_Urano",    "6 · URANO"),
        ("Nivel7_Neptuno",  "7 · NEPTUNO"),
        ("Nivel8_Tierra",   "8 · TIERRA  (final)"),
    };

    GameObject CrearPanelNiveles()
    {
        var p = Panel("Niveles");
        Titulo(p, "ELEGIR PLANETA");
        float y = 280;
        foreach (var (escena, nombre) in Niveles)
        {
            string e = escena;
            Boton(p, nombre, y, () => CargarNivel(e));
            y -= 58;
        }
        Boton(p, "PRÁCTICA · ESTACIÓN DE RECARGA", y, () => CargarNivel(EstadoMision.EscenaRecarga));
        Boton(p, "VOLVER", -400, () => Mostrar(panelPrincipal));
        return p;
    }

    // Bitacora cientifica: lo aprendido en cada planeta visitado y las insignias ganadas al responder a ASTRA.
    GameObject CrearPanelBitacora()
    {
        var p = Panel("Bitacora");
        Texto(p, "BITÁCORA CIENTÍFICA", 56, new Vector2(0, 450), FontStyle.Bold, true);
        Texto(p, $"Insignias de explorador: {Bitacora.Insignias}/{Bitacora.Fichas.Length}   ·   Se ganan respondiendo la pregunta de ASTRA al completar cada planeta.",
              22, new Vector2(0, 390)).color = new Color(1, 1, 1, 0.7f);
        float y = 320;
        for (int i = 0; i < Bitacora.Fichas.Length; i++)
        {
            var f = Bitacora.Fichas[i];
            bool visitado = EstadoMision.Progreso > i + 1;
            string marca = Bitacora.Insignia(i + 1) ? "★ " : visitado ? "✔ " : "";
            var nombre = Texto(p, $"{marca}{i + 1} · {f.planeta.ToUpper()}", 26, new Vector2(-560, y), FontStyle.Bold, true, new Vector2(360, 76));
            nombre.alignment = TextAnchor.MiddleLeft;
            var dato = Texto(p, visitado ? f.resumen : "Sin explorar todavía. Completa el planeta para registrar sus datos.", 21, new Vector2(170, y), FontStyle.Normal, false, new Vector2(1100, 76));
            dato.alignment = TextAnchor.MiddleLeft;
            if (!visitado) dato.color = new Color(1, 1, 1, 0.45f);
            y -= 82;
        }
        Boton(p, "VOLVER", -440, () => Mostrar(panelPrincipal));
        return p;
    }

    void CargarNivel(string escena)
    {
        EstadoMision.NuevaMision();
        if (Application.CanStreamedLevelBeLoaded(escena)) SceneManager.LoadScene(escena);
        else Debug.LogWarning($"Agrega la escena '{escena}' en File > Build Profiles > Scene List.");
    }

    GameObject CrearPanelHistoria()
    {
        var p = Panel("Historia");
        Titulo(p, "LA MISIÓN");
        var cuerpo = Texto(p,
            "En el año 2150 la humanidad ya puede viajar entre planetas, pero todavía no conoce bien su propio vecindario. " +
            "La organización espacial terrestre envía a la nave científica ODYSSEY-01 a recorrer el sistema solar.\n\n" +
            "Tú eres el piloto. Visitarás Mercurio, Venus, Marte, Júpiter, Saturno, Urano y Neptuno, esquivarás obstáculos, " +
            "cuidarás el combustible y recogerás una muestra de cada planeta para enviarla a la Tierra.\n\n" +
            "ASTRA, la inteligencia artificial de la nave, te contará lo que la ciencia sabe de cada planeta cuando recojas sus muestras. " +
            "Al final volverás a casa para aterrizar y entregar todo lo aprendido.\n\n" +
            "Esta misión es para todos: el juego incluye paletas para personas con daltonismo, texto grande, narración de ASTRA " +
            "y un modo lento, para que nadie se quede en tierra.",
            25, new Vector2(ColX + 526, 0), FontStyle.Normal, false, new Vector2(1100, 600));
        cuerpo.alignment = TextAnchor.UpperLeft;
        Boton(p, "VOLVER", -400, () => Mostrar(panelPrincipal));
        return p;
    }

    GameObject CrearPanelOpciones()
    {
        var p = Panel("Opciones");
        Titulo(p, "ACCESIBILIDAD");
        Izq(Texto(p, "Los cambios se guardan y se aplican en todos los niveles.", 20, new Vector2(ColX + 576, 300), FontStyle.Normal, false, new Vector2(1200, 30))).color = new Color(1, 1, 1, 0.6f);

        var muestra = Texto(p, "", 20, new Vector2(ColX + 526, -100), FontStyle.Normal, false, new Vector2(1100, 120));
        muestra.alignment = TextAnchor.UpperLeft; muestra.color = new Color(1, 1, 1, 0.7f);
        // Leyenda: asi se vera cada cosa en los niveles con la paleta elegida.
        string[] cosas = { "◆ MUESTRA", "▮ COMBUSTIBLE", "■ PELIGRO", "◯ LLEGADA" };
        var leyenda = new Image[cosas.Length];
        for (int i = 0; i < cosas.Length; i++)
        {
            float x = ColX + 96 + i * 250;
            leyenda[i] = NuevaImagen(p.transform, "Muestra de color", Color.white);
            leyenda[i].rectTransform.sizeDelta = new Vector2(210, 8);
            leyenda[i].rectTransform.anchoredPosition = new Vector2(x, -232);
            Texto(p, cosas[i], 15, new Vector2(x, -258), FontStyle.Bold, false, new Vector2(230, 26)).color = new Color(1, 1, 1, 0.75f);
        }
        Button bColor = null, bTexto = null, bVoz = null, bLento = null;
        bColor = Boton(p, "", 220, () => { Paleta = (Paleta + 1) % modosColor.Length; Refrescar(); });
        bTexto = Boton(p, "", 162, () => { TextoGrande = !TextoGrande; Refrescar(); });
        bVoz = Boton(p, "", 104, () => { Narracion = !Narracion; Refrescar(); });
        bLento = Boton(p, "", 46, () => { Lento = !Lento; Refrescar(); });

        Boton(p, "VOLVER", -400, () => Mostrar(panelPrincipal));

        void Refrescar()
        {
            PlayerPrefs.Save();
            Etiqueta(bColor, $"Paleta de color: {modosColor[Paleta]}");
            Etiqueta(bTexto, $"Texto grande: {(TextoGrande ? "Sí" : "No")}");
            Etiqueta(bVoz, $"Narración de ASTRA: {(Narracion ? "Sí" : "No")}");
            Etiqueta(bLento, $"Modo lento (50%): {(Lento ? "Sí" : "No")}");
            muestra.text = Accesibilidad.Descripcion[Paleta] + "\nMuestras, combustible y peligros también se distinguen por su forma, su texto y su sonido.";
            for (int i = 0; i < leyenda.Length; i++) leyenda[i].color = Accesibilidad.De(i);
            if (Narracion) Narrador.Decir("Paleta " + modosColor[Paleta]);
            AplicarAccesibilidad();
        }
        Refrescar();
        return p;
    }

    GameObject CrearPanelCreditos()
    {
        var p = Panel("Creditos");
        var mascara = new GameObject("Mascara", typeof(RectTransform), typeof(RectMask2D));
        var rm = (RectTransform)mascara.transform;
        rm.SetParent(p.transform, false);
        rm.anchorMin = rm.anchorMax = new Vector2(0.5f, 0.5f);
        rm.sizeDelta = new Vector2(1400, 760);
        rm.anchoredPosition = new Vector2(0, 40);

        var rodillo = new GameObject("Rodillo", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        rodilloCreditos = (RectTransform)rodillo.transform;
        rodilloCreditos.SetParent(rm, false);
        rodilloCreditos.anchorMin = rodilloCreditos.anchorMax = new Vector2(0.5f, 1f);
        rodilloCreditos.pivot = new Vector2(0.5f, 1f);
        rodilloCreditos.sizeDelta = new Vector2(1400, 0);
        var vl = rodillo.GetComponent<VerticalLayoutGroup>();
        vl.childAlignment = TextAnchor.UpperCenter; vl.spacing = 14;
        vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = false;
        rodillo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        void Linea(string t, int tam, bool acento = false, FontStyle fs = FontStyle.Normal)
        {
            var tx = Texto(rodilloCreditos, t, tam, Vector2.zero, fs, acento);
            tx.gameObject.AddComponent<LayoutElement>().preferredHeight = tam * 1.5f;
        }

        Linea("MISIÓN PLANETARIA", 64, true, FontStyle.Bold);
        Linea("Exploradores del Sistema Solar", 30);
        Linea("", 30);
        Linea("DESARROLLADO POR", 30, true, FontStyle.Bold);
        foreach (var a in autores) Linea(a, 34);
        Linea("", 30);
        Linea("DOCENTE", 30, true, FontStyle.Bold);
        Linea(docente, 30);
        Linea("", 30);
        Linea("CURSO", 30, true, FontStyle.Bold);
        Linea(curso, 28);
        Linea("", 30);
        Linea("PERSONAJES", 30, true, FontStyle.Bold);
        Linea("Piloto de la ODYSSEY-01: tú", 28);
        Linea("ASTRA: inteligencia artificial de la nave", 28);
        Linea("", 30);
        Linea("RESPONSABILIDAD SOCIAL", 30, true, FontStyle.Bold);
        Linea("Inclusión: paletas para protanopia, deuteranopia y tritanopia, alto contraste,", 26);
        Linea("texto grande, narración por voz de ASTRA y modo lento", 26);
        Linea("Educación: datos reales de los ocho planetas, preguntas de ASTRA y bitácora científica", 26);
        Linea("", 30);
        Linea("RECURSOS", 30, true, FontStyle.Bold);
        Linea("Motor: Unity 6", 26);
        Linea("Texturas y rocas 3D: Poly Haven (polyhaven.com), licencia CC0", 26);
        Linea("Sonido de propulsión: \"Rocket Boost Engine Loop\" por qubodup (Freesound)", 26);
        Linea("", 30);
        Linea($"Universidad Nacional de San Agustín de Arequipa · {anio}", 26);
        Linea("Gracias por jugar", 34, true, FontStyle.Bold);

        Boton(p, "VOLVER", -400, () => Mostrar(panelPrincipal));
        return p;
    }

    // ---------- Acciones ----------

    // Acceso publico a los paneles: "Principal", "Historia", "Opciones", "Creditos".
    public void MostrarPanel(string nombre)
    {
        var panel = nombre switch
        {
            "Historia" => panelHistoria,
            "Opciones" => panelOpciones,
            "Creditos" => panelCreditos,
            "Niveles" => panelNiveles,
            "Bitacora" => panelBitacora,
            _ => panelPrincipal,
        };
        Mostrar(panel);
    }

    void Mostrar(GameObject panel)
    {
        foreach (var g in new[] { panelPrincipal, panelHistoria, panelOpciones, panelCreditos, panelNiveles, panelBitacora })
            if (g) g.SetActive(g == panel);
        panelActual = panel;
        if (panel == panelCreditos && rodilloCreditos) rodilloCreditos.anchoredPosition = new Vector2(0, -500f);
        var primero = panel.GetComponentInChildren<Button>();
        if (primero) StartCoroutine(Seleccionar(primero.gameObject));
    }

    IEnumerator Seleccionar(GameObject g)
    {
        yield return null;
        EventSystem.current.SetSelectedGameObject(g);
    }

    void Jugar()
    {
        // Rubrica: puntaje 100% y combustible 10 al iniciar el Nivel 1.
        EstadoMision.NuevaMision();
        EstadoMision.Progreso = 1;
        if (Application.CanStreamedLevelBeLoaded(EstadoMision.EscenaBase)) SceneManager.LoadScene(EstadoMision.EscenaBase);
        else if (Application.CanStreamedLevelBeLoaded(escenaNivel1)) SceneManager.LoadScene(escenaNivel1);
        else Debug.LogWarning($"Agrega la escena '{escenaNivel1}' en File > Build Profiles > Scene List.");
    }

    // Vuelve a la Base orbital con los planetas ya completados.
    void Continuar()
    {
        Retorno.Limpiar();
        if (Application.CanStreamedLevelBeLoaded(EstadoMision.EscenaBase)) SceneManager.LoadScene(EstadoMision.EscenaBase);
    }

    void Salir()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void AplicarAccesibilidad()
    {
        float escala = TextoGrande ? 1.25f : 1f;
        foreach (var t in textos)
        {
            if (!t) continue;
            var baseTam = t.GetComponent<TamBase>();
            t.fontSize = Mathf.RoundToInt(baseTam.valor * escala);
            if (baseTam.acento) t.color = Acento;
        }
        foreach (var i in acentuables) if (i) i.color = Acento;
    }

    // ---------- Construccion de UI ----------

    void CrearCanvas()
    {
        var go = new GameObject("CanvasMenu", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var cs = go.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.matchWidthOrHeight = 0.5f;
        canvas = go.transform;

        if (!FindAnyObjectByType<EventSystem>())
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    void CrearFondoEstrellado()
    {
        // El fondo es la escena 3D (la nave en orbita). Un velo oscuro mantiene el texto legible.
        var fondo = NuevaImagen(canvas, "Fondo", new Color(0.01f, 0.02f, 0.05f, 0.12f));
        Estirar(fondo.rectTransform);
        var abajo = NuevaImagen(fondo.transform, "Degradado", new Color(0f, 0.01f, 0.03f, 0.75f));
        abajo.sprite = UIKit.Degradado();
        Estirar(abajo.rectTransform);
        abajo.rectTransform.anchorMax = new Vector2(1f, 0.4f);
        var lado = NuevaImagen(fondo.transform, "Sombra lateral", new Color(0f, 0.008f, 0.02f, 0.86f));
        lado.sprite = UIKit.DegradadoH();
        Estirar(lado.rectTransform);
        lado.rectTransform.anchorMax = new Vector2(0.62f, 1f);
    }

    GameObject Panel(string nombre)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(canvas, false);
        Estirar(rt);
        return go;
    }

    Text Texto(Transform padre, string contenido, int tam, Vector2 pos, FontStyle estilo = FontStyle.Normal,
               bool acento = false, Vector2? caja = null)
    {
        var go = new GameObject("Texto", typeof(RectTransform), typeof(Text), typeof(TamBase));
        var rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        rt.sizeDelta = caja ?? new Vector2(1600, tam * 1.6f);
        rt.anchoredPosition = pos;
        var t = go.GetComponent<Text>();
        t.font = fuente; t.text = contenido; t.fontSize = tam; t.fontStyle = estilo;
        t.alignment = TextAnchor.MiddleCenter; t.color = acento ? Acento : Color.white;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var tb = go.GetComponent<TamBase>(); tb.valor = tam; tb.acento = acento;
        textos.Add(t);
        return t;
    }

    Text Texto(GameObject padre, string c, int tam, Vector2 pos, FontStyle e = FontStyle.Normal,
               bool acento = false, Vector2? caja = null) => Texto(padre.transform, c, tam, pos, e, acento, caja);

    Button Boton(GameObject padre, string etiqueta, float y, UnityEngine.Events.UnityAction accion)
    {
        var b = UIKit.BotonLinea(padre.transform, "Boton", etiqueta, new Vector2(ColX + 290, y), new Vector2(680, 46), accion, 22, true);
        var t = b.transform.Find("Etiqueta").GetComponent<Text>();
        var tb = t.gameObject.AddComponent<TamBase>(); tb.valor = 22; tb.acento = false;
        acentuables.Add(b.transform.Find("Resalte").GetComponent<Image>());
        textos.Add(t);
        return b;
    }

    static void Etiqueta(Button b, string texto) => b.transform.Find("Etiqueta").GetComponent<Text>().text = UIKit.Espaciar(texto);

    static Image NuevaImagen(Transform padre, string nombre, Color color)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(padre, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = nombre == "Boton";
        return img;
    }

    static void Estirar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static Sprite CirculoSprite()
    {
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        float r = n / 2f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(r - d)));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
    }
}
