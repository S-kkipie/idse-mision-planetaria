using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Interfaz del nivel: combustible, puntaje, choques, muestras, mensajes de ASTRA,
// pausa (Esc) y pantalla final. Aplica las opciones de accesibilidad del menu:
//  F1 = paleta de daltonismo, F2 = texto grande, F3 = modo lento.
public class HUDNivel : MonoBehaviour
{
    public NaveColisiones nave;
    public string titulo = "NIVEL 1 · MERCURIO";

    static readonly string[] modos = { "Normal", "Protanopia / Deuteranopia", "Tritanopia", "Alto contraste" };
    // Por modo: muestra, combustible, obstaculo, aterrizaje, acento de la UI
    static readonly Color[,] paletas =
    {
        { new Color(0.2f,0.85f,0.4f), new Color(1f,0.8f,0.1f),  new Color(0.55f,0.42f,0.35f), new Color(0.2f,0.85f,0.3f), new Color(1f,0.55f,0.15f) },
        { new Color(0.15f,0.5f,1f),   new Color(1f,0.85f,0.2f), new Color(0.75f,0.4f,0.05f),  new Color(0.15f,0.5f,1f),   new Color(0.2f,0.55f,1f) },
        { new Color(0f,0.8f,0.8f),    new Color(1f,0.35f,0.65f),new Color(0.6f,0.15f,0.15f),  new Color(0f,0.8f,0.8f),    new Color(1f,0.35f,0.6f) },
        { Color.white,                Color.yellow,             Color.magenta,                 Color.cyan,                 Color.yellow },
    };

    Font fuente;
    RectTransform barraCombustible;
    Text txtCombustible, txtPuntaje, txtMuestras, txtAstra, txtModo, txtFinTitulo, txtFinDetalle;
    Image[] iconosChoque;
    Image fondoAstra, rellenoBarra;
    GameObject panelPausa, panelFin;
    readonly System.Collections.Generic.List<(Text t, int tam)> textos = new();
    readonly System.Collections.Generic.List<Graphic> acentos = new();
    int modo;
    bool textoGrande, lento, pausado;

    Color Acento => paletas[modo, 4];

    void Start()
    {
        fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        modo = EstadoMision.Paleta % modos.Length;
        textoGrande = EstadoMision.TextoGrande;
        lento = EstadoMision.Lento;
        Construir();
        AplicarAccesibilidad();
        nave.AlTerminar += MostrarFin;
        AudioJuego.Musica("musica_mercurio");
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1)) { modo = (modo + 1) % modos.Length; PlayerPrefs.SetInt("paleta", modo); AplicarAccesibilidad(); nave.Decir($"ASTRA: Paleta de color: {modos[modo]}."); }
        if (Input.GetKeyDown(KeyCode.F2)) { textoGrande = !textoGrande; PlayerPrefs.SetInt("textoGrande", textoGrande ? 1 : 0); AplicarAccesibilidad(); }
        if (Input.GetKeyDown(KeyCode.F3)) { lento = !lento; PlayerPrefs.SetInt("lento", lento ? 1 : 0); AplicarAccesibilidad(); nave.Decir($"ASTRA: Modo lento {(lento ? "activado" : "desactivado")}."); }
        if (Input.GetKeyDown(KeyCode.Escape) && !nave.Terminado) Pausar(!pausado);

        float frac = nave.CombustibleInicial > 0 ? nave.Combustible / nave.CombustibleInicial : 0f;
        barraCombustible.anchorMax = new Vector2(Mathf.Clamp01(frac), 1f);
        rellenoBarra.color = frac < 0.25f ? Color.Lerp(Color.red, Acento, Mathf.PingPong(Time.time * 3f, 1f)) : Acento;
        txtCombustible.text = $"COMBUSTIBLE  {nave.Combustible:0.0}";
        txtPuntaje.text = $"PUNTAJE  {nave.Puntaje:0}%";
        txtMuestras.text = $"MUESTRAS  {nave.Muestras}/{nave.muestrasNecesarias}";
        for (int i = 0; i < iconosChoque.Length; i++)
            iconosChoque[i].color = i < nave.Choques ? new Color(0.9f, 0.15f, 0.15f) : new Color(1, 1, 1, 0.25f);

        txtAstra.text = nave.MensajeAstra;
        float alfa = Mathf.Clamp01(1f - (Time.time - nave.TiempoMensaje - 7f));
        if (nave.Terminado) alfa = 0f;
        fondoAstra.color = new Color(0, 0, 0, 0.6f * alfa);
        txtAstra.color = new Color(1, 1, 1, alfa);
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
        txtFinTitulo.text = nave.Gano ? "¡MISIÓN CUMPLIDA!" : "MISIÓN FALLIDA";
        txtFinDetalle.text = nave.Gano
            ? $"Muestras: {nave.Muestras}/{nave.muestrasNecesarias}   ·   Puntaje: {nave.Puntaje:0}%   ·   Choques: {nave.Choques}/{EstadoMision.ChoquesMaximos}\n" +
              $"Combustible sobrante para el siguiente nivel: {nave.Combustible:0.0}\n\n{nave.MensajeAstra}"
            : nave.MensajeAstra;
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
        foreach (var g in acentos) if (g) g.color = Acento;
        Pintar("Muestra", paletas[modo, 0]);
        Pintar("Combustible", paletas[modo, 1]);
        Pintar("Obstaculo", paletas[modo, 2]);
        Pintar("Aterrizaje", paletas[modo, 3]);
        txtModo.text = $"F1 Color: {modos[modo]}   F2 Texto grande   F3 Lento: {(lento ? "Sí" : "No")}   Esc Pausa";
    }

    static void Pintar(string tag, Color c)
    {
        foreach (var go in GameObject.FindGameObjectsWithTag(tag))
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                r.material.color = c;
                if ((tag == "Muestra" || tag == "Combustible") && r.material.HasProperty("_EmissionColor")) { r.material.EnableKeyword("_EMISSION"); r.material.SetColor("_EmissionColor", c * 0.6f); }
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

        // Panel de estado (arriba a la izquierda)
        var estado = Caja(raiz, new Vector2(0, 1), new Vector2(30, -30), new Vector2(520, 200), new Color(0, 0, 0, 0.55f));
        Texto(estado, titulo, 26, new Vector2(20, -14), new Vector2(480, 34), TextAnchor.UpperLeft, true).fontStyle = FontStyle.Bold;
        txtCombustible = Texto(estado, "", 22, new Vector2(20, -54), new Vector2(480, 28), TextAnchor.UpperLeft);
        var fondoBarra = Caja(estado, new Vector2(0, 1), new Vector2(20, -84), new Vector2(480, 18), new Color(1, 1, 1, 0.15f));
        var relleno = Caja(fondoBarra, Vector2.zero, Vector2.zero, Vector2.zero, Acento);
        barraCombustible = relleno.rectTransform;
        barraCombustible.anchorMin = Vector2.zero; barraCombustible.anchorMax = Vector2.one;
        barraCombustible.offsetMin = barraCombustible.offsetMax = Vector2.zero;
        rellenoBarra = relleno;
        txtPuntaje = Texto(estado, "", 22, new Vector2(20, -112), new Vector2(240, 28), TextAnchor.UpperLeft);
        txtMuestras = Texto(estado, "", 22, new Vector2(270, -112), new Vector2(240, 28), TextAnchor.UpperLeft);
        Texto(estado, "CHOQUES", 18, new Vector2(20, -154), new Vector2(120, 26), TextAnchor.UpperLeft);
        iconosChoque = new Image[EstadoMision.ChoquesMaximos];
        for (int i = 0; i < iconosChoque.Length; i++)
            iconosChoque[i] = Caja(estado, new Vector2(0, 1), new Vector2(140 + i * 34, -154), new Vector2(24, 24), Color.white);

        // Mensajes de ASTRA (abajo al centro)
        fondoAstra = Caja(raiz, new Vector2(0.5f, 0), new Vector2(-650, 70), new Vector2(1300, 110), new Color(0, 0, 0, 0.6f));
        txtAstra = Texto(fondoAstra, "", 26, new Vector2(30, -10), new Vector2(1240, 90), TextAnchor.MiddleLeft);

        // Ayuda de controles (abajo)
        txtModo = Texto(raiz, "", 18, new Vector2(0, 20), new Vector2(1800, 28), TextAnchor.MiddleCenter, false, new Vector2(0.5f, 0));
        txtModo.color = new Color(1, 1, 1, 0.6f);
        var ctrl = Texto(raiz, "Space / W: propulsor     A / D: girar", 20, new Vector2(-30, -30), new Vector2(600, 30), TextAnchor.UpperRight, false, new Vector2(1, 1));
        ctrl.color = new Color(1, 1, 1, 0.7f);

        // Pausa
        panelPausa = Pantalla(raiz, "Pausa");
        Texto(panelPausa.transform, "PAUSA", 64, new Vector2(0, 200), new Vector2(800, 90), TextAnchor.MiddleCenter, true, new Vector2(0.5f, 0.5f)).fontStyle = FontStyle.Bold;
        Boton(panelPausa.transform, "Continuar", "CONTINUAR", 40, () => Pausar(false));
        Boton(panelPausa.transform, "Reintentar", "REINICIAR NIVEL", -50, () => { Time.timeScale = 1f; nave.Reintentar(); });
        Boton(panelPausa.transform, "Menu", "MENÚ PRINCIPAL", -140, IrAlMenu);
        panelPausa.SetActive(false);

        // Fin del nivel
        panelFin = Pantalla(raiz, "Fin");
        txtFinTitulo = Texto(panelFin.transform, "", 72, new Vector2(0, 260), new Vector2(1400, 100), TextAnchor.MiddleCenter, true, new Vector2(0.5f, 0.5f));
        txtFinTitulo.fontStyle = FontStyle.Bold;
        txtFinDetalle = Texto(panelFin.transform, "", 28, new Vector2(0, 110), new Vector2(1400, 200), TextAnchor.MiddleCenter, false, new Vector2(0.5f, 0.5f));
        Boton(panelFin.transform, "Continuar", "SIGUIENTE PLANETA", -60, () => nave.Continuar());
        Boton(panelFin.transform, "Reintentar", "REINTENTAR", -150, () => nave.Reintentar());
        Boton(panelFin.transform, "Menu", "MENÚ PRINCIPAL", -240, IrAlMenu);
        panelFin.SetActive(false);
    }

    void IrAlMenu() { Time.timeScale = 1f; SceneManager.LoadScene("Menu"); }

    GameObject Pantalla(Transform padre, string nombre)
    {
        var img = Caja(padre, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.01f, 0.01f, 0.05f, 0.85f));
        img.name = nombre;
        var rt = img.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        img.raycastTarget = true;
        return img.gameObject;
    }

    Image Caja(Transform padre, Vector2 ancla, Vector2 pos, Vector2 tam, Color color)
    {
        var go = new GameObject("Caja", typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        rt.anchorMin = rt.anchorMax = ancla;
        rt.pivot = new Vector2(ancla.x == 1 ? 1 : 0, ancla.y == 1 ? 1 : 0);
        rt.anchoredPosition = pos; rt.sizeDelta = tam;
        var img = go.GetComponent<Image>();
        img.color = color; img.raycastTarget = false;
        return img;
    }

    Image Caja(Image padre, Vector2 a, Vector2 p, Vector2 t, Color c) => Caja(padre.transform, a, p, t, c);

    Text Texto(Transform padre, string s, int tam, Vector2 pos, Vector2 caja, TextAnchor alin, bool acento = false, Vector2? ancla = null)
    {
        var go = new GameObject("Texto", typeof(RectTransform), typeof(Text), typeof(Outline));
        var rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        var a = ancla ?? new Vector2(0, 1);
        rt.anchorMin = rt.anchorMax = a;
        rt.pivot = a.x == 0.5f && a.y == 0.5f ? new Vector2(0.5f, 0.5f) : new Vector2(a.x, a.y == 0 ? 0 : 1);
        if (a == new Vector2(0.5f, 0)) rt.pivot = new Vector2(0.5f, 0);
        rt.anchoredPosition = pos; rt.sizeDelta = caja;
        var t = go.GetComponent<Text>();
        t.font = fuente; t.text = s; t.fontSize = tam; t.alignment = alin; t.color = Color.white;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
        go.GetComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);
        textos.Add((t, tam));
        if (acento) acentos.Add(t);
        return t;
    }

    Text Texto(Image padre, string s, int tam, Vector2 pos, Vector2 caja, TextAnchor alin, bool acento = false, Vector2? ancla = null)
        => Texto(padre.transform, s, tam, pos, caja, alin, acento, ancla);

    void Boton(Transform padre, string nombre, string etiqueta, float y, UnityEngine.Events.UnityAction accion)
    {
        var img = Caja(padre, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560, 70), Acento);
        img.name = nombre;
        img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        img.rectTransform.anchoredPosition = new Vector2(0, y);
        img.raycastTarget = true;
        acentos.Add(img);
        var b = img.gameObject.AddComponent<Button>();
        var c = b.colors;
        c.normalColor = new Color(1, 1, 1, 0.35f); c.highlightedColor = new Color(1, 1, 1, 0.75f);
        c.selectedColor = new Color(1, 1, 1, 0.9f); c.pressedColor = Color.white; c.disabledColor = c.normalColor;
        b.colors = c;
        b.onClick.AddListener(accion);
        var t = Texto(img.transform, etiqueta, 30, Vector2.zero, new Vector2(560, 70), TextAnchor.MiddleCenter, false, new Vector2(0.5f, 0.5f));
        t.fontStyle = FontStyle.Bold;
    }
}
