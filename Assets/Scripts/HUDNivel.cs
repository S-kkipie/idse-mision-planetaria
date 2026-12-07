using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Interfaz del nivel, minimalista y en parte diegetica (vive en el mundo, alrededor de la nave):
//  - dos arcos holograficos rodean la nave: combustible (izquierda) e integridad (derecha);
//  - una brujula fina arriba marca el rumbo y el siguiente objetivo;
//  - ASTRA habla con subtitulos, sin paneles.
// Tambien: pausa (Esc), pantalla final y accesibilidad (F1 paleta, F2 texto grande, F3 modo lento).
public class HUDNivel : MonoBehaviour
{
    public NaveColisiones nave;
    public string titulo = "NIVEL 1 · MERCURIO";
    public string musica = "musica_mercurio";
    public float tonoMusica = 1f;

    static readonly string[] modos = { "Normal", "Protanopia / Deuteranopia", "Tritanopia", "Alto contraste" };
    // Por modo: muestra, combustible, obstaculo, aterrizaje, acento de la UI
    static readonly Color[,] paletas =
    {
        { new Color(0.2f,0.85f,0.4f), new Color(1f,0.8f,0.1f),  new Color(0.55f,0.42f,0.35f), new Color(0.2f,0.85f,0.3f), new Color(0.45f,0.9f,1f) },
        { new Color(0.15f,0.5f,1f),   new Color(1f,0.85f,0.2f), new Color(0.75f,0.4f,0.05f),  new Color(0.15f,0.5f,1f),   new Color(1f,0.85f,0.3f) },
        { new Color(0f,0.8f,0.8f),    new Color(1f,0.35f,0.65f),new Color(0.6f,0.15f,0.15f),  new Color(0f,0.8f,0.8f),    new Color(1f,0.45f,0.7f) },
        { Color.white,                Color.yellow,             Color.magenta,                 Color.cyan,                 Color.yellow },
    };

    readonly System.Collections.Generic.Dictionary<Renderer, (Color c, Texture t)> originales = new();
    readonly System.Collections.Generic.List<(Text t, int tam)> textos = new();
    readonly System.Collections.Generic.List<Graphic> acentos = new();
    Text txtCombustible, txtPuntaje, txtVelocidad, txtAstra, txtModo, txtFinTitulo, txtFinDetalle, txtObjetivo;
    Image arcoCombustible, arcoIntegridad, destello, marcaObjetivo;
    Image[] rombos;
    RectTransform[] marcasBrujula; Text[] letrasBrujula;
    CanvasGroup grupoAstra, grupoControles, grupoTitulo, grupoHolo;
    Transform holograma;
    GameObject panelPausa, panelFin;
    Rigidbody rbNave;
    Camera cam;
    int modo, choquesVistos;
    bool textoGrande, lento, pausado;
    float inicio;

    Color Acento => paletas[modo, 4];
    static readonly Color Blanco = new Color(1f, 1f, 1f, 0.92f), Tenue = new Color(1f, 1f, 1f, 0.5f);

    void Start()
    {
        rbNave = nave.GetComponent<Rigidbody>();
        cam = Camera.main;
        inicio = Time.unscaledTime;
        modo = EstadoMision.Paleta % modos.Length;
        textoGrande = EstadoMision.TextoGrande;
        lento = EstadoMision.Lento;
        Construir();
        AplicarAccesibilidad();
        nave.AlTerminar += MostrarFin;
        AudioJuego.Musica(AudioJuego.Clip(musica) ? musica : "musica_mercurio", true, tonoMusica);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1)) { modo = (modo + 1) % modos.Length; PlayerPrefs.SetInt("paleta", modo); AplicarAccesibilidad(); nave.Decir($"ASTRA: Paleta de color: {modos[modo]}."); }
        if (Input.GetKeyDown(KeyCode.F2)) { textoGrande = !textoGrande; PlayerPrefs.SetInt("textoGrande", textoGrande ? 1 : 0); AplicarAccesibilidad(); }
        if (Input.GetKeyDown(KeyCode.F3)) { lento = !lento; PlayerPrefs.SetInt("lento", lento ? 1 : 0); AplicarAccesibilidad(); nave.Decir($"ASTRA: Modo lento {(lento ? "activado" : "desactivado")}."); }
        if (Input.GetKeyDown(KeyCode.Escape) && !nave.Terminado) Pausar(!pausado);

        // --- Holograma de la nave
        float frac = nave.CombustibleInicial > 0 ? Mathf.Clamp01(nave.Combustible / nave.CombustibleInicial) : 0f;
        bool bajo = frac < 0.25f;
        arcoCombustible.fillAmount = Mathf.Lerp(arcoCombustible.fillAmount, frac * 0.4f, Time.unscaledDeltaTime * 8f);
        arcoCombustible.color = bajo ? Color.Lerp(UIKit.Peligro, Acento, Mathf.PingPong(Time.time * 3f, 1f)) : Acento;
        txtCombustible.text = $"{nave.Combustible:0.0}";
        txtCombustible.color = bajo ? UIKit.Peligro : Blanco;
        float entero = 1f - nave.Choques / (float)EstadoMision.ChoquesMaximos;
        arcoIntegridad.fillAmount = Mathf.Lerp(arcoIntegridad.fillAmount, entero * 0.4f, Time.unscaledDeltaTime * 8f);
        arcoIntegridad.color = entero <= 0.41f ? UIKit.Peligro : Blanco;
        txtPuntaje.text = $"{nave.Puntaje:0}%";
        txtVelocidad.text = $"{(rbNave ? rbNave.linearVelocity.magnitude : 0f):0} m/s";
        grupoHolo.alpha = Mathf.MoveTowards(grupoHolo.alpha, nave.Terminado || pausado ? 0f : 0.9f, Time.unscaledDeltaTime * 3f);

        for (int i = 0; i < rombos.Length; i++)
            rombos[i].color = i < nave.Muestras ? paletas[modo, 0] : new Color(1, 1, 1, 0.22f);
        if (nave.Choques != choquesVistos) { choquesVistos = nave.Choques; destello.color = new Color(1f, 0.1f, 0.05f, 0.4f); }
        if (destello.color.a > 0f) { var dc = destello.color; dc.a = Mathf.MoveTowards(dc.a, 0f, Time.unscaledDeltaTime * 0.8f); destello.color = dc; }

        ActualizarBrujula();

        // --- Subtitulos de ASTRA
        string msj = nave.MensajeAstra ?? "";
        txtAstra.text = msj.StartsWith("ASTRA: ") ? msj.Substring(7) : msj;
        float alfa = Mathf.Clamp01(1f - (Time.time - nave.TiempoMensaje - 7f));
        if (nave.Terminado || msj.Length == 0) alfa = 0f;
        grupoAstra.alpha = alfa;

        float t = Time.unscaledTime - inicio;
        grupoControles.alpha = Mathf.Clamp01(16f - t) * 0.8f;
        grupoTitulo.alpha = Mathf.Clamp01(t * 1.2f) * Mathf.Clamp01(5.5f - t);
    }

    void LateUpdate()
    {
        if (!cam || !holograma) return;
        // El holograma sigue a la nave y siempre mira a la camara.
        holograma.position = nave.transform.position;
        holograma.rotation = cam.transform.rotation;
    }

    // ---------- Brujula y objetivo ----------

    Transform ObjetivoActual()
    {
        string tag = nave.Muestras < nave.muestrasNecesarias ? "Muestra" : "Meta";
        Transform mejor = null; float dMin = float.MaxValue;
        foreach (var go in GameObject.FindGameObjectsWithTag(tag))
        {
            float d = (go.transform.position - nave.transform.position).sqrMagnitude;
            if (d < dMin) { dMin = d; mejor = go.transform; }
        }
        return mejor;
    }

    const float AnchoBrujula = 380f, CampoBrujula = 70f;   // media anchura en px y medio campo en grados

    void ActualizarBrujula()
    {
        if (!cam) return;
        float rumbo = cam.transform.eulerAngles.y;
        for (int i = 0; i < marcasBrujula.Length; i++)
        {
            float d = Mathf.DeltaAngle(rumbo, i * 15f);
            bool ver = Mathf.Abs(d) < CampoBrujula;
            marcasBrujula[i].gameObject.SetActive(ver);
            if (!ver) continue;
            marcasBrujula[i].anchoredPosition = new Vector2(d / CampoBrujula * AnchoBrujula, 0);
            float borde = Mathf.Clamp01((1f - Mathf.Abs(d) / CampoBrujula) * 3f);
            var img = marcasBrujula[i].GetComponent<Image>();
            img.color = new Color(1, 1, 1, (i % 6 == 0 ? 0.9f : 0.45f) * borde);
            if (i % 6 == 0) letrasBrujula[i / 6].color = new Color(1, 1, 1, 0.9f * borde);
        }

        var obj = nave.Terminado ? null : ObjetivoActual();
        marcaObjetivo.gameObject.SetActive(obj);
        txtObjetivo.gameObject.SetActive(obj);
        if (!obj) return;
        var hacia = obj.position - nave.transform.position;
        float dObj = Mathf.DeltaAngle(rumbo, Mathf.Atan2(hacia.x, hacia.z) * Mathf.Rad2Deg);
        float x = Mathf.Clamp(dObj / CampoBrujula, -1f, 1f) * AnchoBrujula;
        marcaObjetivo.rectTransform.anchoredPosition = new Vector2(x, -14);
        marcaObjetivo.rectTransform.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(Time.unscaledTime * 5f));
        float altura = obj.position.y - nave.transform.position.y;
        string vertical = altura > 6f ? "  ▲" : altura < -6f ? "  ▼" : "";
        string izq = dObj < -CampoBrujula ? "‹  " : "", der = dObj > CampoBrujula ? "  ›" : "";
        txtObjetivo.text = $"{izq}{(obj.CompareTag("Meta") ? "ANILLO DE REGRESO" : "MUESTRA")}   {hacia.magnitude:0} m{vertical}{der}";
        txtObjetivo.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(x, -AnchoBrujula + 90, AnchoBrujula - 90), -34);
    }

    void Pausar(bool p)
    {
        pausado = p;
        panelPausa.SetActive(p);
        Time.timeScale = p ? 0f : (lento ? 0.5f : 1f);
        if (p) StartCoroutine(Seleccionar(panelPausa));
    }

    void MostrarFin()
    {
        panelFin.SetActive(true);
        txtFinTitulo.text = UIKit.Espaciar(nave.Gano ? "MISIÓN CUMPLIDA" : "MISIÓN FALLIDA", 3);
        txtFinTitulo.color = nave.Gano ? Blanco : UIKit.Peligro;
        string msj = nave.MensajeAstra ?? "";
        txtFinDetalle.text = nave.Gano
            ? $"MUESTRAS  {nave.Muestras}/{nave.muestrasNecesarias}      PUNTAJE  {nave.Puntaje:0}%      CHOQUES  {nave.Choques}/{EstadoMision.ChoquesMaximos}      COMBUSTIBLE SOBRANTE  {nave.Combustible:0.0}\n\n{msj}"
            : msj;
        panelFin.transform.Find("Continuar").gameObject.SetActive(nave.Gano);
        StartCoroutine(Seleccionar(panelFin));
    }

    IEnumerator Seleccionar(GameObject panel)
    {
        yield return null;
        var b = panel.GetComponentInChildren<Button>();
        if (b) EventSystem.current.SetSelectedGameObject(b.gameObject);
    }

    void AplicarAccesibilidad()
    {
        PlayerPrefs.Save();
        if (!pausado) Time.timeScale = lento ? 0.5f : 1f;
        foreach (var (t, tam) in textos) if (t) t.fontSize = Mathf.RoundToInt(tam * (textoGrande ? 1.3f : 1f));
        foreach (var g in acentos) if (g) { var c = Acento; c.a = g.color.a; g.color = c; }
        Pintar("Muestra", paletas[modo, 0]);
        Pintar("Combustible", paletas[modo, 1]);
        Pintar("Obstaculo", paletas[modo, 2]);
        Pintar("Aterrizaje", paletas[modo, 3]);
        Pintar("Meta", paletas[modo, 3]);
        txtModo.text = $"F1  COLOR: {modos[modo].ToUpper()}      F2  TEXTO GRANDE      F3  LENTO: {(lento ? "SÍ" : "NO")}      ESC  PAUSA";
    }

    // En modo Normal los obstaculos y plataformas conservan sus texturas reales;
    // en los modos de daltonismo se pintan de un color plano bien distinguible.
    void Pintar(string tag, Color c)
    {
        bool recolectable = tag == "Muestra" || tag == "Combustible";
        foreach (var go in GameObject.FindGameObjectsWithTag(tag))
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                if (!r.sharedMaterial) continue;
                if (r.sharedMaterial.HasProperty("_TintColor"))
                {
                    // Faros de luz (shader aditivo): siguen la paleta para que se distingan de lejos.
                    r.material.SetColor("_TintColor", new Color(c.r * 0.8f, c.g * 0.8f, c.b * 0.8f, r.name == "Halo" ? 0.014f : r.name == "Portal" ? 0.006f : 0.028f));
                    continue;
                }
                if (!r.sharedMaterial.HasProperty("_BaseColor")) continue;
                // Las piezas metalicas (armazon del anillo, bidon) no se pintan: solo lo que emite luz.
                if ((recolectable || tag == "Meta") && r.sharedMaterial.GetColor("_EmissiveColor").maxColorComponent < 0.01f) continue;
                // En modo Normal no se toca lo que nunca se pinto (asi las rocas siguen compartiendo material).
                if (modo == 0 && !recolectable && !originales.ContainsKey(r)) continue;
                var m = r.material;
                if (!originales.ContainsKey(r)) originales[r] = (m.color, m.mainTexture);
                if (modo == 0 && !recolectable) { m.color = originales[r].c; m.mainTexture = originales[r].t; continue; }
                m.color = c;
                if (!recolectable) m.mainTexture = null;
                if (recolectable) m.SetColor("_EmissiveColor", c.linear * 2.4f);
            }
    }

    // ---------- Construccion ----------

    void Construir()
    {
        var cv = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cv.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var cs = cv.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.matchWidthOrHeight = 0.5f;
        var raiz = cv.transform;
        if (!FindAnyObjectByType<EventSystem>()) new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        Vector2 bi = Vector2.zero, bd = new Vector2(1, 0), centro = new Vector2(0.5f, 0.5f), arriba = new Vector2(0.5f, 1), abajo = new Vector2(0.5f, 0);

        // Destello rojo al chocar.
        destello = UIKit.Panel(raiz, bi, bi, Vector2.zero, Vector2.zero, new Color(1, 0, 0, 0));
        UIKit.Estirar(destello.rectTransform);

        // --- Brujula (arriba al centro): una linea, marcas cada 15 grados y el objetivo
        var bru = new GameObject("Brujula", typeof(RectTransform)).GetComponent<RectTransform>();
        bru.SetParent(raiz, false);
        bru.anchorMin = bru.anchorMax = arriba; bru.pivot = arriba; bru.anchoredPosition = new Vector2(0, -50); bru.sizeDelta = new Vector2(AnchoBrujula * 2, 40);
        UIKit.Panel(bru, arriba, arriba, new Vector2(0, -14), new Vector2(AnchoBrujula * 2, 1.5f), new Color(1, 1, 1, 0.28f));
        marcasBrujula = new RectTransform[24]; letrasBrujula = new Text[4];
        string[] puntos = { "N", "E", "S", "O" };
        for (int i = 0; i < 24; i++)
        {
            bool cardinal = i % 6 == 0;
            var m = UIKit.Panel(bru, arriba, arriba, Vector2.zero, new Vector2(1.5f, cardinal ? 14 : 7), Color.white);
            marcasBrujula[i] = m.rectTransform;
            if (cardinal) letrasBrujula[i / 6] = Tx(m.transform, puntos[i / 6], 15, arriba, new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(40, 20), TextAnchor.LowerCenter, Blanco, true);
        }
        marcaObjetivo = UIKit.Panel(bru, arriba, centro, Vector2.zero, new Vector2(16, 16), Acento, UIKit.Rombo(48));
        acentos.Add(marcaObjetivo);
        txtObjetivo = Tx(bru, "", 15, arriba, arriba, new Vector2(0, -34), new Vector2(420, 22), TextAnchor.UpperCenter, Blanco, true);

        // --- Muestras: una fila de rombos pequenos bajo la brujula
        int total = Mathf.Max(1, nave.muestrasNecesarias);
        rombos = new Image[total];
        for (int i = 0; i < total; i++)
            rombos[i] = UIKit.Panel(raiz, arriba, centro, new Vector2((i - (total - 1) / 2f) * 24f, -124), new Vector2(13, 13), Color.white, UIKit.Rombo(48));

        // --- Nombre del planeta: aparece al empezar y se desvanece
        string[] partes = titulo.Split('·');
        var tit = new GameObject("Titulo", typeof(RectTransform), typeof(CanvasGroup));
        tit.transform.SetParent(raiz, false);
        ((RectTransform)tit.transform).anchorMin = ((RectTransform)tit.transform).anchorMax = new Vector2(0.5f, 0.7f);
        grupoTitulo = tit.GetComponent<CanvasGroup>(); grupoTitulo.alpha = 0f;
        var grande = Tx(tit.transform, UIKit.Espaciar((partes.Length > 1 ? partes[1] : partes[0]).Trim(), 3), 84, centro, centro, new Vector2(0, 20), new Vector2(1600, 110), TextAnchor.MiddleCenter, Blanco);
        grande.font = UIKit.FuenteFina;
        acentos.Add(UIKit.Panel(tit.transform, centro, centro, new Vector2(0, -42), new Vector2(120, 2), Acento));
        Tx(tit.transform, UIKit.Espaciar($"{partes[0].Trim()}   ·   GRAVEDAD {Physics.gravity.magnitude:0.0} m/s²", 1), 17, centro, centro, new Vector2(0, -66), new Vector2(1200, 26), TextAnchor.MiddleCenter, Tenue, true);

        // --- Subtitulos de ASTRA (abajo al centro, sin panel: solo un sombreado suave)
        var sub = UIKit.Panel(raiz, bi, bi, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.55f), UIKit.Degradado());
        sub.rectTransform.anchorMin = Vector2.zero; sub.rectTransform.anchorMax = new Vector2(1, 0.24f);
        sub.rectTransform.offsetMin = sub.rectTransform.offsetMax = Vector2.zero;
        grupoAstra = sub.gameObject.AddComponent<CanvasGroup>();
        Tx(sub.transform, UIKit.Espaciar("ASTRA", 2), 13, abajo, abajo, new Vector2(0, 152), new Vector2(300, 18), TextAnchor.MiddleCenter, Acento, true, true);
        txtAstra = Tx(sub.transform, "", 23, abajo, abajo, new Vector2(0, 70), new Vector2(1050, 74), TextAnchor.UpperCenter, Blanco);
        txtAstra.resizeTextForBestFit = true; txtAstra.resizeTextMinSize = 16; txtAstra.resizeTextMaxSize = 23;
        txtAstra.verticalOverflow = VerticalWrapMode.Truncate;

        // --- Ayudas pequenas en las esquinas de abajo
        var ctrl = Tx(raiz, "W S  NARIZ      A D  GIRAR      ESPACIO  TURBO      SHIFT  FRENAR      Q E  CÁMARA", 13, bi, bi, new Vector2(40, 30), new Vector2(900, 20), TextAnchor.LowerLeft, Tenue, true);
        grupoControles = ctrl.gameObject.AddComponent<CanvasGroup>();
        txtModo = Tx(raiz, "", 13, bd, bd, new Vector2(-40, 30), new Vector2(900, 20), TextAnchor.LowerRight, new Color(1, 1, 1, 0.38f), true);

        ConstruirHolograma();

        // --- Pausa
        panelPausa = Pantalla(raiz, "Pausa");
        Tx(panelPausa.transform, UIKit.Espaciar("PAUSA", 3), 64, centro, centro, new Vector2(0, 230), new Vector2(900, 90), TextAnchor.MiddleCenter, Blanco).font = UIKit.FuenteFina;
        acentos.Add(UIKit.Panel(panelPausa.transform, centro, centro, new Vector2(0, 176), new Vector2(120, 2), Acento));
        Tx(panelPausa.transform, "W / S  nariz arriba y abajo     ·     A / D  girar     ·     ESPACIO  turbo     ·     SHIFT  frenar     ·     Q / E o clic derecho  cámara\nLos anillos azules dan impulso gratis", 16,
           centro, centro, new Vector2(0, 124), new Vector2(1300, 50), TextAnchor.MiddleCenter, Tenue);
        Boton(panelPausa.transform, "Continuar", "CONTINUAR", 30, () => Pausar(false));
        Boton(panelPausa.transform, "Reintentar", "REINICIAR NIVEL", -40, () => { Time.timeScale = 1f; nave.Reintentar(); });
        Boton(panelPausa.transform, "Menu", "MENÚ PRINCIPAL", -110, IrAlMenu);
        panelPausa.SetActive(false);

        // --- Fin del nivel
        panelFin = Pantalla(raiz, "Fin");
        txtFinTitulo = Tx(panelFin.transform, "", 64, centro, centro, new Vector2(0, 250), new Vector2(1500, 90), TextAnchor.MiddleCenter, Blanco);
        txtFinTitulo.font = UIKit.FuenteFina;
        acentos.Add(UIKit.Panel(panelFin.transform, centro, centro, new Vector2(0, 196), new Vector2(120, 2), Acento));
        txtFinDetalle = Tx(panelFin.transform, "", 20, centro, centro, new Vector2(0, 100), new Vector2(1300, 150), TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.8f));
        Boton(panelFin.transform, "Continuar", string.IsNullOrEmpty(nave.siguienteEscena) ? "VOLVER AL MENÚ" : "VOLVER A LA BASE ORBITAL", -40, () => nave.Continuar());
        Boton(panelFin.transform, "Reintentar", "REINTENTAR", -110, () => nave.Reintentar());
        Boton(panelFin.transform, "Menu", "MENÚ PRINCIPAL", -180, IrAlMenu);
        panelFin.SetActive(false);
    }

    // Holograma en el mundo: dos arcos finos alrededor de la nave, como parentesis.
    // Izquierda = combustible, derecha = integridad del casco. Debajo, la velocidad.
    void ConstruirHolograma()
    {
        var go = new GameObject("Holograma de la nave", typeof(Canvas), typeof(CanvasGroup));
        holograma = go.transform;
        go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        ((RectTransform)holograma).sizeDelta = new Vector2(1000, 1000);
        holograma.localScale = Vector3.one * 0.0105f;
        grupoHolo = go.GetComponent<CanvasGroup>(); grupoHolo.alpha = 0f;
        Vector2 centro = new Vector2(0.5f, 0.5f);
        var anillo = UIKit.Anillo(512, 5f);

        Image Arco(bool izquierda, Color color)
        {
            var img = UIKit.Panel(holograma, centro, centro, Vector2.zero, new Vector2(620, 620), color, anillo);
            img.type = Image.Type.Filled; img.fillMethod = Image.FillMethod.Radial360;
            img.fillOrigin = (int)Image.Origin360.Bottom; img.fillClockwise = izquierda;
            img.fillAmount = 0.4f;
            img.rectTransform.localRotation = Quaternion.Euler(0, 0, izquierda ? -18f : 18f);
            return img;
        }
        Arco(true, new Color(1, 1, 1, 0.13f));
        Arco(false, new Color(1, 1, 1, 0.13f));
        arcoCombustible = Arco(true, Acento);
        arcoIntegridad = Arco(false, Blanco);

        // Rotulos en los extremos de abajo de cada arco y velocidad bajo la nave.
        Tx(holograma, UIKit.Espaciar("COMBUSTIBLE", 1), 15, centro, new Vector2(1, 0.5f), new Vector2(-150, -318), new Vector2(240, 20), TextAnchor.MiddleRight, Tenue, true);
        txtCombustible = Tx(holograma, "", 34, centro, new Vector2(1, 0.5f), new Vector2(-150, -288), new Vector2(240, 40), TextAnchor.MiddleRight, Blanco);
        Tx(holograma, UIKit.Espaciar("INTEGRIDAD", 1), 15, centro, new Vector2(0, 0.5f), new Vector2(150, -318), new Vector2(240, 20), TextAnchor.MiddleLeft, Tenue, true);
        txtPuntaje = Tx(holograma, "", 34, centro, new Vector2(0, 0.5f), new Vector2(150, -288), new Vector2(240, 40), TextAnchor.MiddleLeft, Blanco);
        txtVelocidad = Tx(holograma, "", 18, centro, centro, new Vector2(0, -306), new Vector2(200, 24), TextAnchor.MiddleCenter, Tenue, true);
        foreach (var t in holograma.GetComponentsInChildren<Text>()) { var s = t.GetComponent<Shadow>(); if (s) s.enabled = false; }
    }

    void IrAlMenu() { Time.timeScale = 1f; SceneManager.LoadScene("Menu"); }

    GameObject Pantalla(Transform padre, string nombre)
    {
        var img = UIKit.Panel(padre, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.004f, 0.008f, 0.02f, 0.86f));
        img.name = nombre;
        UIKit.Estirar(img.rectTransform);
        img.raycastTarget = true;
        return img.gameObject;
    }

    // Texto que se registra para "texto grande" (F2) y, si es acento, para la paleta de color (F1).
    Text Tx(Transform padre, string s, int tam, Vector2 ancla, Vector2 pivote, Vector2 pos, Vector2 caja, TextAnchor alin, Color color, bool negrita = false, bool acento = false)
    {
        var t = UIKit.Texto(padre, s, tam, ancla, pivote, pos, caja, alin, color, negrita);
        textos.Add((t, tam));
        if (acento) acentos.Add(t);
        return t;
    }

    void Boton(Transform padre, string nombre, string etiqueta, float y, UnityEngine.Events.UnityAction accion)
    {
        var b = UIKit.BotonLinea(padre, nombre, etiqueta, new Vector2(0, y), new Vector2(460, 54), accion);
        textos.Add((b.GetComponentInChildren<Text>(), 20));
    }
}
