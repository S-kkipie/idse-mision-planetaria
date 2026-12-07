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
    public string musica = "musica_mercurio";
    public float tonoMusica = 1f;

    static string[] modos => Accesibilidad.Modos;

    Font fuente;
    RectTransform barraCombustible;
    Text txtCombustible, txtPuntaje, txtMuestras, txtAstra, txtModo, txtFinTitulo, txtFinDetalle, txtProgreso;
    RectTransform barraProgreso;
    readonly System.Collections.Generic.Dictionary<Renderer, (Color c, Texture t)> originales = new();
    Image[] iconosChoque;
    Image fondoAstra, rellenoBarra;
    GameObject panelPausa, panelFin;
    readonly System.Collections.Generic.List<(Text t, int tam)> textos = new();
    readonly System.Collections.Generic.List<Graphic> acentos = new();
    int modo;
    float tiempoNarrado = -1f;
    Image[] leyendaIconos;
    GameObject quiz;
    Text txtPregunta;
    bool textoGrande, lento, pausado;

    Color Acento => Accesibilidad.De(modo, Accesibilidad.Acento);

    void Start()
    {
        fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        modo = Accesibilidad.Modo;
        textoGrande = EstadoMision.TextoGrande;
        lento = EstadoMision.Lento;
        Construir();
        AplicarAccesibilidad();
        nave.AlTerminar += MostrarFin;
        AudioJuego.Musica(AudioJuego.Clip(musica) ? musica : "musica_mercurio", true, tonoMusica);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1)) { modo = (modo + 1) % modos.Length; Accesibilidad.Modo = modo; AplicarAccesibilidad(); nave.Decir($"ASTRA: Paleta de color: {modos[modo]}."); }
        if (Input.GetKeyDown(KeyCode.F2)) { textoGrande = !textoGrande; PlayerPrefs.SetInt("textoGrande", textoGrande ? 1 : 0); AplicarAccesibilidad(); }
        if (Input.GetKeyDown(KeyCode.F3)) { lento = !lento; PlayerPrefs.SetInt("lento", lento ? 1 : 0); AplicarAccesibilidad(); nave.Decir($"ASTRA: Modo lento {(lento ? "activado" : "desactivado")}."); }
        if (Input.GetKeyDown(KeyCode.Escape) && !nave.Terminado) Pausar(!pausado);

        float frac = nave.CombustibleInicial > 0 ? nave.Combustible / nave.CombustibleInicial : 0f;
        barraCombustible.anchorMax = new Vector2(Mathf.Clamp01(frac), 1f);
        rellenoBarra.color = frac < 0.25f ? Color.Lerp(Color.red, Acento, Mathf.PingPong(Time.time * 3f, 1f)) : Acento;
        txtCombustible.text = $"COMBUSTIBLE  {nave.Combustible:0.0}";
        txtPuntaje.text = $"PUNTAJE  {nave.Puntaje:0}%";
        txtMuestras.text = $"MUESTRAS  {nave.Muestras}/{nave.muestrasNecesarias}";
        barraProgreso.anchorMax = new Vector2(nave.Progreso, 1f);
        txtProgreso.text = $"{(nave.Modo3D ? "MISIÓN" : "RECORRIDO")}  {nave.Progreso * 100f:0}%";
        for (int i = 0; i < iconosChoque.Length; i++)
            iconosChoque[i].color = i < nave.Choques ? new Color(0.9f, 0.15f, 0.15f) : new Color(1, 1, 1, 0.25f);

        if (nave.Modo3D) ActualizarIndicador();

        txtAstra.text = nave.MensajeAstra;
        if (nave.TiempoMensaje != tiempoNarrado) { tiempoNarrado = nave.TiempoMensaje; Narrador.Decir(nave.MensajeAstra); }
        float alfa = Mathf.Clamp01(1f - (Time.time - nave.TiempoMensaje - 7f));
        if (nave.Terminado) alfa = 0f;
        fondoAstra.color = new Color(0, 0, 0, 0.6f * alfa);
        txtAstra.color = new Color(1, 1, 1, alfa);
    }

    // ---------- Indicador de objetivo (niveles 3D) ----------
    // Marca la muestra mas cercana (o el anillo de regreso si ya estan todas). Si esta fuera de la pantalla,
    // una flecha en el borde indica hacia donde girar.
    RectTransform indicador, flecha;
    Text txtIndicador;
    Image imgIndicador;
    Camera cam;

    void ConstruirIndicador(Transform raiz)
    {
        cam = Camera.main;
        imgIndicador = Caja(raiz, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46, 46), Acento);
        indicador = imgIndicador.rectTransform;
        indicador.pivot = new Vector2(0.5f, 0.5f);
        indicador.localRotation = Quaternion.Euler(0, 0, 45);
        var hueco = Caja(indicador, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30), new Color(0, 0, 0, 0.55f));
        hueco.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        hueco.rectTransform.anchoredPosition = Vector2.zero;
        acentos.Add(imgIndicador);
        var f = Caja(raiz, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18, 54), Acento);
        flecha = f.rectTransform;
        flecha.pivot = new Vector2(0.5f, 0f);
        acentos.Add(f);
        txtIndicador = Texto(raiz, "", 22, Vector2.zero, new Vector2(320, 30), TextAnchor.MiddleCenter, false, new Vector2(0.5f, 0.5f));
    }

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

    void ActualizarIndicador()
    {
        var obj = nave.Terminado ? null : ObjetivoActual();
        bool ver = obj && cam;
        indicador.gameObject.SetActive(ver); flecha.gameObject.SetActive(ver); txtIndicador.gameObject.SetActive(ver);
        if (!ver) return;

        var canvas = (RectTransform)indicador.parent;
        Vector2 tam = canvas.rect.size;
        Vector3 sp = cam.WorldToViewportPoint(obj.position);
        bool detras = sp.z < 0f;
        if (detras) sp = new Vector3(1f - sp.x, 1f - sp.y, 0f);
        Vector2 v = new Vector2(sp.x - 0.5f, sp.y - 0.5f);
        bool enPantalla = !detras && Mathf.Abs(v.x) < 0.45f && Mathf.Abs(v.y) < 0.42f;
        if (!enPantalla)
        {
            if (v.sqrMagnitude < 1e-4f) v = Vector2.down;
            float k = Mathf.Min(0.45f / Mathf.Max(Mathf.Abs(v.x), 1e-4f), 0.40f / Mathf.Max(Mathf.Abs(v.y), 1e-4f));
            v *= k;
        }
        var pos = new Vector2(v.x * tam.x, v.y * tam.y);
        indicador.anchoredPosition = pos;
        flecha.gameObject.SetActive(!enPantalla);
        flecha.anchoredPosition = pos;
        flecha.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg - 90f);
        float dist = Vector3.Distance(obj.position, nave.transform.position);
        string nombre = obj.CompareTag("Meta") ? "ANILLO DE REGRESO" : "MUESTRA";
        txtIndicador.text = $"{nombre}  {dist:0} m";
        txtIndicador.rectTransform.anchoredPosition = pos + new Vector2(0, pos.y > tam.y * 0.3f ? -50 : 50);
        float pulso = 1f + 0.12f * Mathf.Sin(Time.time * 6f);
        indicador.localScale = Vector3.one * pulso;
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
        var ficha = nave.Gano ? Bitacora.De(nave.numeroNivel) : null;
        BotonesFin(ficha == null);
        quiz.SetActive(ficha != null);
        if (ficha != null)
        {
            // Pregunta de ASTRA: repasa lo aprendido en el planeta antes de volver a la base.
            txtPregunta.text = "PREGUNTA DE ASTRA\n" + ficha.pregunta;
            for (int i = 0; i < 3; i++)
                quiz.transform.Find("Opcion" + i).GetComponentInChildren<Text>().text = $"{(char)('A' + i)})  {ficha.opciones[i]}";
            Narrador.Decir(ficha.pregunta);
        }
        StartCoroutine(Seleccionar(panelFin));
    }

    void BotonesFin(bool ver)
    {
        panelFin.transform.Find("Continuar").gameObject.SetActive(ver && nave.Gano);
        panelFin.transform.Find("Reintentar").gameObject.SetActive(ver);
        panelFin.transform.Find("Menu").gameObject.SetActive(ver);
    }

    void Responder(int opcion)
    {
        var ficha = Bitacora.De(nave.numeroNivel);
        bool acerto = opcion == ficha.correcta;
        Bitacora.Responder(nave.numeroNivel, acerto);
        AudioJuego.Efecto(acerto ? "sfx_muestra" : "sfx_choque", acerto ? 1f : 0.3f);
        string resultado = acerto
            ? $"✔ ¡CORRECTO!  {ficha.explicacion}\n★ Insignia de explorador de {ficha.planeta} guardada en la bitácora."
            : $"✘ CASI.  La respuesta era: {ficha.opciones[ficha.correcta]}.\n{ficha.explicacion}";
        txtFinDetalle.text = $"Muestras: {nave.Muestras}/{nave.muestrasNecesarias}   ·   Puntaje: {nave.Puntaje:0}%   ·   Combustible sobrante: {nave.Combustible:0.0}\n\n{resultado}";
        Narrador.Decir((acerto ? "¡Correcto! " : "Casi. La respuesta era: " + ficha.opciones[ficha.correcta] + ". ") + ficha.explicacion);
        quiz.SetActive(false);
        BotonesFin(true);
        StartCoroutine(Seleccionar(panelFin));
    }

    // Leyenda de colores (arriba a la derecha): forma + nombre + color de la paleta activa.
    void ConstruirLeyenda(Transform raiz)
    {
        string[] nombres = { "MUESTRA", "COMBUSTIBLE", "PELIGRO", "LLEGADA" };
        leyendaIconos = new Image[nombres.Length];
        for (int i = 0; i < nombres.Length; i++)
        {
            float x = -30 - (nombres.Length - 1 - i) * 190f;
            var ic = Caja(raiz, new Vector2(1, 1), new Vector2(x - 150, -70), new Vector2(22, 22), Color.white);
            // Formas distintas: rombo (muestra), barra (combustible), cuadro (peligro), marco (llegada).
            if (i == 0) { ic.rectTransform.pivot = new Vector2(0.5f, 0.5f); ic.rectTransform.anchoredPosition += new Vector2(-11, -11); ic.rectTransform.localRotation = Quaternion.Euler(0, 0, 45); }
            if (i == 1) ic.rectTransform.sizeDelta = new Vector2(12, 24);
            if (i == 3)
            {
                var hueco = Caja(ic.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(12, 12), new Color(0, 0, 0, 0.9f));
                hueco.rectTransform.pivot = new Vector2(0.5f, 0.5f); hueco.rectTransform.anchoredPosition = Vector2.zero;
            }
            leyendaIconos[i] = ic;
            var t = Texto(raiz, nombres[i], 16, new Vector2(x, -68), new Vector2(140, 26), TextAnchor.UpperLeft, false, new Vector2(1, 1));
            t.color = new Color(1, 1, 1, 0.85f);
        }
    }

    void ActualizarLeyenda()
    {
        if (leyendaIconos == null) return;
        for (int i = 0; i < leyendaIconos.Length; i++) leyendaIconos[i].color = Accesibilidad.De(modo, i);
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
        Pintar("Muestra", Accesibilidad.De(modo, Accesibilidad.Muestra));
        Pintar("Combustible", Accesibilidad.De(modo, Accesibilidad.Combustible));
        Pintar("Obstaculo", Accesibilidad.De(modo, Accesibilidad.Peligro));
        Pintar("Aterrizaje", Accesibilidad.De(modo, Accesibilidad.Llegada));
        Pintar("Meta", Accesibilidad.De(modo, Accesibilidad.Llegada));
        ActualizarLeyenda();
        txtModo.text = $"F1 Color: {modos[modo]}   F2 Texto grande   F3 Lento: {(lento ? "Sí" : "No")}   Esc Pausa";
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
                if (!r.sharedMaterial.HasProperty("_Color"))
                {
                    // Faros de luz (shader aditivo): siguen la paleta para que se distingan de lejos.
                    if (r.sharedMaterial.HasProperty("_TintColor")) r.material.SetColor("_TintColor", new Color(c.r * 0.8f, c.g * 0.8f, c.b * 0.8f, r.name == "Halo" ? 0.05f : 0.10f));
                    continue;
                }
                // En modo Normal no se toca lo que nunca se pinto (asi las rocas siguen compartiendo material).
                if (modo == 0 && !recolectable && !originales.ContainsKey(r)) continue;
                var m = r.material;
                if (!originales.ContainsKey(r)) originales[r] = (m.color, m.mainTexture);
                if (modo == 0 && !recolectable) { m.color = originales[r].c; m.mainTexture = originales[r].t; continue; }
                m.color = c;
                if (!recolectable) m.mainTexture = null;
                if (recolectable && m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * 0.6f); }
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
        var estado = Caja(raiz, new Vector2(0, 1), new Vector2(30, -30), new Vector2(520, 250), new Color(0, 0, 0, 0.55f));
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
        txtProgreso = Texto(estado, "", 18, new Vector2(20, -192), new Vector2(480, 26), TextAnchor.UpperLeft);
        var fondoProg = Caja(estado, new Vector2(0, 1), new Vector2(20, -222), new Vector2(480, 10), new Color(1, 1, 1, 0.15f));
        var relleno2 = Caja(fondoProg, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.6f, 0.85f, 1f));
        barraProgreso = relleno2.rectTransform;
        barraProgreso.anchorMin = Vector2.zero; barraProgreso.anchorMax = new Vector2(0, 1);
        barraProgreso.offsetMin = barraProgreso.offsetMax = Vector2.zero;

        // Mensajes de ASTRA (abajo al centro)
        fondoAstra = Caja(raiz, new Vector2(0.5f, 0), new Vector2(-650, 70), new Vector2(1300, 110), new Color(0, 0, 0, 0.6f));
        txtAstra = Texto(fondoAstra, "", 26, new Vector2(30, -10), new Vector2(1240, 90), TextAnchor.MiddleLeft);

        // Ayuda de controles (abajo)
        txtModo = Texto(raiz, "", 18, new Vector2(0, 20), new Vector2(1800, 28), TextAnchor.MiddleCenter, false, new Vector2(0.5f, 0));
        txtModo.color = new Color(1, 1, 1, 0.6f);
        if (nave.Modo3D) ConstruirIndicador(raiz);
        var ctrl = Texto(raiz, nave.Modo3D ? "W / S: nariz arriba / abajo     A / D: girar     Space: turbo     Shift: frenar     Clic derecho o Q / E: cámara     Anillos triples: impulso"
                             : nave.ModoFlappy ? "Space / W: subir     S / ↓: bajar" : "Space / W: propulsor     A / D: girar", 20, new Vector2(-30, -30), new Vector2(1400, 30), TextAnchor.UpperRight, false, new Vector2(1, 1));
        ctrl.color = new Color(1, 1, 1, 0.7f);
        ConstruirLeyenda(raiz);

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
        txtFinDetalle = Texto(panelFin.transform, "", 28, new Vector2(0, 120), new Vector2(1500, 200), TextAnchor.MiddleCenter, false, new Vector2(0.5f, 0.5f));
        Boton(panelFin.transform, "Continuar", string.IsNullOrEmpty(nave.siguienteEscena) ? "VOLVER AL MENÚ" : "VOLVER A LA BASE ORBITAL", -130, () => nave.Continuar());
        Boton(panelFin.transform, "Reintentar", "REINTENTAR", -220, () => nave.Reintentar());
        Boton(panelFin.transform, "Menu", "MENÚ PRINCIPAL", -310, IrAlMenu);
        // Pregunta de ASTRA (solo al ganar)
        quiz = new GameObject("Quiz", typeof(RectTransform));
        var rq = (RectTransform)quiz.transform; rq.SetParent(panelFin.transform, false);
        rq.anchorMin = Vector2.zero; rq.anchorMax = Vector2.one; rq.offsetMin = rq.offsetMax = Vector2.zero;
        txtPregunta = Texto(quiz.transform, "", 30, new Vector2(0, -40), new Vector2(1400, 90), TextAnchor.MiddleCenter, true, new Vector2(0.5f, 0.5f));
        txtPregunta.fontStyle = FontStyle.Bold;
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            Boton(quiz.transform, "Opcion" + i, "", -140 - i * 84, () => Responder(k), 1100, 26);
        }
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

    void Boton(Transform padre, string nombre, string etiqueta, float y, UnityEngine.Events.UnityAction accion, float ancho = 560, int tamTexto = 30)
    {
        var img = Caja(padre, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(ancho, 70), Acento);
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
        var t = Texto(img.transform, etiqueta, tamTexto, Vector2.zero, new Vector2(ancho - 20, 70), TextAnchor.MiddleCenter, false, new Vector2(0.5f, 0.5f));
        t.fontStyle = FontStyle.Bold;
    }
}
