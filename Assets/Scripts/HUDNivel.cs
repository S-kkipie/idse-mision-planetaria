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

    static string[] modos => Accesibilidad.Modos;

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
    // Animaciones
    NaveControl control;
    RectTransform brujula, tituloGrande, anilloMarcas;
    RectTransform[] barrasVoz;
    CanvasGroup grupoBrujula;
    Image tituloLinea, onda;
    Image[] marcas, lineas;
    float pulsoMuestra, pulsoComb, sacudida, combAnterior = -1f, ondaT = 1f, giroMarcas, nivelTurbo, letras, inclinacion;
    int muestrasVistas = -1;
    string msjVisto = "";
    Color ondaColor;
    float tiempoNarrado = -1f;
    Image[] leyendaIconos;
    GameObject quiz;
    Text txtPregunta;
    bool textoGrande, lento, pausado;
    float inicio;

    Color Acento => Accesibilidad.De(modo, Accesibilidad.Acento);
    static readonly Color Blanco = new Color(1f, 1f, 1f, 0.92f), Tenue = new Color(1f, 1f, 1f, 0.5f);

    void Start()
    {
        rbNave = nave.GetComponent<Rigidbody>();
        control = nave.GetComponent<NaveControl>();
        cam = Camera.main;
        inicio = Time.unscaledTime;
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
            rombos[i].color = i < nave.Muestras ? Accesibilidad.De(modo, Accesibilidad.Muestra) : new Color(1, 1, 1, 0.22f);
        if (nave.Choques != choquesVistos) { choquesVistos = nave.Choques; destello.color = new Color(1f, 0.1f, 0.05f, 0.4f); sacudida = 1f; }
        if (destello.color.a > 0f) { var dc = destello.color; dc.a = Mathf.MoveTowards(dc.a, 0f, Time.unscaledDeltaTime * 0.8f); destello.color = dc; }

        ActualizarBrujula();

        // --- Subtitulos de ASTRA
        string msj = nave.MensajeAstra ?? "";
        if (nave.TiempoMensaje != tiempoNarrado) { tiempoNarrado = nave.TiempoMensaje; Narrador.Decir(msj); }
        string limpio = msj.StartsWith("ASTRA: ") ? msj.Substring(7) : msj;
        if (limpio != msjVisto) { msjVisto = limpio; letras = 0f; }
        letras += Time.unscaledDeltaTime * 60f;
        int nL = Mathf.Min(limpio.Length, (int)letras);
        // El resto del texto va transparente: asi el parrafo no salta mientras se escribe.
        txtAstra.text = nL >= limpio.Length ? limpio : limpio.Substring(0, nL) + "<color=#00000000>" + limpio.Substring(nL) + "</color>";
        float alfa = Mathf.Clamp01(1f - (Time.time - nave.TiempoMensaje - 7f));
        if (nave.Terminado || msj.Length == 0) alfa = 0f;
        grupoAstra.alpha = alfa;

        float t = Time.unscaledTime - inicio;
        grupoControles.alpha = Mathf.Clamp01(16f - t) * 0.8f;
        grupoTitulo.alpha = Mathf.Clamp01(t * 1.2f) * Mathf.Clamp01(5.5f - t);
        Animar(t, bajo);
    }

    void LateUpdate()
    {
        if (!cam || !holograma) return;
        // El holograma sigue a la nave, mira a la camara, se enciende con un rebote, respira,
        // se ladea con el movimiento y tiembla al chocar.
        float ahora = Time.unscaledTime, t = ahora - inicio;
        Vector3 temblor = sacudida > 0f ? (cam.transform.right * Mathf.Sin(ahora * 71f) + cam.transform.up * Mathf.Cos(ahora * 53f)) * (0.25f * sacudida) : Vector3.zero;
        holograma.position = nave.transform.position + temblor;
        float lado = rbNave ? Mathf.Clamp(Vector3.Dot(rbNave.linearVelocity, cam.transform.right) * 0.7f, -10f, 10f) : 0f;
        inclinacion = Mathf.Lerp(inclinacion, lado, Time.unscaledDeltaTime * 4f);
        holograma.rotation = cam.transform.rotation * Quaternion.Euler(0, inclinacion * 1.3f, -inclinacion * 0.5f);
        float arranque = Rebote((t - 0.25f) / 0.9f);
        holograma.localScale = Vector3.one * (0.0105f * Mathf.Max(0.001f, arranque) * (1f + 0.06f * pulsoMuestra + 0.04f * pulsoComb + 0.012f * Mathf.Sin(ahora * 1.7f)));
    }

    // ---------- Animaciones: el HUD arranca, respira y reacciona a lo que pasa ----------

    static float Rebote(float x)
    {
        x = Mathf.Clamp01(x);
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }

    static float Suave(float x) { x = Mathf.Clamp01(x); return 1f - Mathf.Pow(1f - x, 3f); }

    void LanzarOnda(Color c) { ondaT = 0f; ondaColor = c; }

    void Fundir(GameObject panel)
    {
        if (!panel.activeSelf) return;
        var cg = panel.GetComponent<CanvasGroup>();
        cg.alpha = Mathf.MoveTowards(cg.alpha, 1f, Time.unscaledDeltaTime * 3.5f);
        panel.transform.localScale = Vector3.one * Mathf.Lerp(1.05f, 1f, Suave(cg.alpha));
    }

    void Animar(float t, bool bajo)
    {
        float dt = Time.unscaledDeltaTime, ahora = Time.unscaledTime;

        // --- Eventos: muestra recogida, combustible recogido
        if (muestrasVistas < 0 || t < 1f) muestrasVistas = nave.Muestras;
        if (nave.Muestras != muestrasVistas)
        {
            if (nave.Muestras > muestrasVistas) { pulsoMuestra = 1f; LanzarOnda(Accesibilidad.De(modo, Accesibilidad.Muestra)); }
            muestrasVistas = nave.Muestras;
        }
        if (combAnterior >= 0f && t > 1f && nave.Combustible > combAnterior + 0.4f) { pulsoComb = 1f; LanzarOnda(Accesibilidad.De(modo, Accesibilidad.Combustible)); }
        combAnterior = nave.Combustible;
        pulsoMuestra = Mathf.MoveTowards(pulsoMuestra, 0f, dt * 1.6f);
        pulsoComb = Mathf.MoveTowards(pulsoComb, 0f, dt * 1.8f);
        sacudida = Mathf.MoveTowards(sacudida, 0f, dt * 2.2f);

        // --- Brujula: baja desde arriba al empezar
        float eb = Suave((t - 0.5f) / 0.9f);
        brujula.anchoredPosition = new Vector2(0, Mathf.Lerp(30f, -50f, eb));
        grupoBrujula.alpha = nave.Terminado ? 0f : eb;

        // --- Rombos de muestras: el recien ganado salta y gira; el siguiente late
        for (int i = 0; i < rombos.Length; i++)
        {
            var rt = rombos[i].rectTransform;
            bool tiene = i < nave.Muestras;
            float s = 1f;
            if (tiene && i == nave.Muestras - 1) s += 1.4f * pulsoMuestra;
            else if (!tiene && i == nave.Muestras) s += 0.14f * Mathf.Sin(ahora * 3.5f);
            rt.localScale = Vector3.one * (s * Suave((t - 0.7f - i * 0.12f) / 0.5f));
            rt.localRotation = Quaternion.Euler(0, 0, tiene && i == nave.Muestras - 1 ? pulsoMuestra * 360f : 0f);
        }

        // --- Titulo del planeta: entra agrandado y su linea se despliega
        tituloGrande.localScale = Vector3.one * Mathf.Lerp(1.14f, 1f, Suave(t / 2.4f));
        tituloLinea.rectTransform.sizeDelta = new Vector2(240f * Suave((t - 0.5f) / 1.2f), 2);

        // --- Valores del holograma
        txtCombustible.rectTransform.localScale = Vector3.one * (1f + 0.45f * pulsoComb + (bajo ? 0.07f * Mathf.Sin(ahora * 8f) : 0f));
        if (pulsoComb > 0f) arcoCombustible.color = Color.Lerp(arcoCombustible.color, Color.white, pulsoComb);
        if (sacudida > 0f)
        {
            arcoIntegridad.color = Color.Lerp(arcoIntegridad.color, UIKit.Peligro, sacudida);
            txtPuntaje.rectTransform.localScale = Vector3.one * (1f + 0.35f * sacudida);
        }
        else txtPuntaje.rectTransform.localScale = Vector3.one;

        // --- Corona de marcas y turbo
        float vel = rbNave ? rbNave.linearVelocity.magnitude : 0f;
        bool turbo = control && (control.Turbo || control.Impulsado);
        nivelTurbo = Mathf.MoveTowards(nivelTurbo, turbo ? 1f : 0f, dt * 3f);
        giroMarcas += dt * (8f + vel * 1.8f);
        anilloMarcas.localRotation = Quaternion.Euler(0, 0, -giroMarcas);
        for (int i = 0; i < marcas.Length; i++)
        {
            var c = Color.Lerp(Color.white, Acento, nivelTurbo);
            c.a = 0.1f + 0.3f * nivelTurbo + 0.07f * Mathf.Sin(ahora * 2f + i * 0.7f);
            marcas[i].color = c;
        }
        txtVelocidad.color = Color.Lerp(Tenue, Acento, nivelTurbo);
        txtVelocidad.rectTransform.localScale = Vector3.one * (1f + 0.3f * nivelTurbo);

        // --- Onda
        if (ondaT < 1f)
        {
            ondaT += dt / 0.75f;
            onda.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(380f, 1100f, Suave(ondaT));
            var c = ondaColor; c.a = Mathf.Clamp01(1f - ondaT) * 0.9f; onda.color = c;
        }
        else onda.color = Color.clear;

        // --- Lineas de velocidad
        for (int i = 0; i < lineas.Length; i++)
        {
            float fase = Mathf.Repeat(ahora * (1.5f + (i % 5) * 0.4f) + i * 0.37f, 1f);
            float ang = (i * (360f / lineas.Length) + 7f) * Mathf.Deg2Rad;
            float r = Mathf.Lerp(430f, 1150f, fase * fase);
            var rt = lineas[i].rectTransform;
            rt.anchoredPosition = new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r * 0.62f);
            rt.sizeDelta = new Vector2(Mathf.Lerp(30f, 300f, fase), 2f);
            lineas[i].color = new Color(1, 1, 1, nivelTurbo * 0.4f * Mathf.Sin(fase * Mathf.PI));
        }

        // --- Barras de voz de ASTRA
        bool hablando = grupoAstra.alpha > 0.05f && (letras < msjVisto.Length || Time.time - nave.TiempoMensaje < 2.5f);
        for (int i = 0; i < barrasVoz.Length; i++)
        {
            float alto = hablando ? 4f + 13f * Mathf.Abs(Mathf.Sin(ahora * (7f + i * 1.9f) + i * 1.3f)) : 3f;
            barrasVoz[i].sizeDelta = new Vector2(2f, Mathf.Lerp(barrasVoz[i].sizeDelta.y, alto, dt * 18f));
        }

        Fundir(panelPausa); Fundir(panelFin);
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
        if (p) panelPausa.GetComponent<CanvasGroup>().alpha = 0f;
        Time.timeScale = p ? 0f : (lento ? 0.5f : 1f);
        if (p) StartCoroutine(Seleccionar(panelPausa));
    }

    void MostrarFin()
    {
        panelFin.SetActive(true);
        panelFin.GetComponent<CanvasGroup>().alpha = 0f;
        txtFinTitulo.text = UIKit.Espaciar(nave.Gano ? "MISIÓN CUMPLIDA" : "MISIÓN FALLIDA", 3);
        txtFinTitulo.color = nave.Gano ? Blanco : UIKit.Peligro;
        string msj = nave.MensajeAstra ?? "";
        txtFinDetalle.text = nave.Gano
            ? $"MUESTRAS  {nave.Muestras}/{nave.muestrasNecesarias}      PUNTAJE  {nave.Puntaje:0}%      CHOQUES  {nave.Choques}/{EstadoMision.ChoquesMaximos}      COMBUSTIBLE SOBRANTE  {nave.Combustible:0.0}\n\n{msj}"
            : msj;
        var ficha = nave.Gano ? Bitacora.De(nave.numeroNivel) : null;
        BotonesFin(ficha == null);
        quiz.SetActive(ficha != null);
        if (ficha != null)
        {
            // Pregunta de ASTRA: repasa lo aprendido en el planeta antes de volver a la base.
            txtPregunta.text = ficha.pregunta;
            for (int i = 0; i < 3; i++)
                quiz.transform.Find("Opcion" + i).GetComponentInChildren<Text>().text = $"{(char)('A' + i)}   {ficha.opciones[i]}";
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
        txtFinDetalle.text = $"MUESTRAS  {nave.Muestras}/{nave.muestrasNecesarias}      PUNTAJE  {nave.Puntaje:0}%      COMBUSTIBLE SOBRANTE  {nave.Combustible:0.0}\n\n{resultado}";
        Narrador.Decir((acerto ? "¡Correcto! " : "Casi. La respuesta era: " + ficha.opciones[ficha.correcta] + ". ") + ficha.explicacion);
        quiz.SetActive(false);
        BotonesFin(true);
        StartCoroutine(Seleccionar(panelFin));
    }

    // Leyenda de colores (arriba a la derecha): forma + nombre + color de la paleta activa.
    void ConstruirLeyenda(Transform raiz)
    {
        string[] nombres = { "MUESTRA", "COMBUSTIBLE", "PELIGRO", "LLEGADA" };
        Sprite[] formas = { UIKit.Rombo(48), null, UIKit.Disco(32), UIKit.RomboHueco(48, 6f) };
        Vector2 esquina = new Vector2(1, 1), medio = new Vector2(0.5f, 0.5f);
        leyendaIconos = new Image[nombres.Length];
        for (int i = 0; i < nombres.Length; i++)
        {
            float y = -46 - i * 24f;
            // Formas distintas: rombo (muestra), barra (combustible), disco (peligro), rombo hueco (llegada).
            leyendaIconos[i] = UIKit.Panel(raiz, esquina, medio, new Vector2(-48, y), i == 1 ? new Vector2(7, 14) : new Vector2(13, 13), Color.white, formas[i]);
            Tx(raiz, UIKit.Espaciar(nombres[i], 1), 12, esquina, new Vector2(1, 0.5f), new Vector2(-66, y), new Vector2(220, 18), TextAnchor.MiddleRight, Tenue, true);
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
        foreach (var g in acentos) if (g) { var c = Acento; c.a = g.color.a; g.color = c; }
        Pintar("Muestra", Accesibilidad.De(modo, Accesibilidad.Muestra));
        Pintar("Combustible", Accesibilidad.De(modo, Accesibilidad.Combustible));
        Pintar("Obstaculo", Accesibilidad.De(modo, Accesibilidad.Peligro));
        Pintar("Aterrizaje", Accesibilidad.De(modo, Accesibilidad.Llegada));
        Pintar("Meta", Accesibilidad.De(modo, Accesibilidad.Llegada));
        ActualizarLeyenda();
        txtModo.text = $"F1  COLOR: {modos[modo].ToUpper()}      F2  TEXTO GRANDE      F3  LENTO: {(lento ? "SÍ" : "NO")}      F4  FOTO (PATH TRACING)      ESC  PAUSA";
    }

    // En modo Normal los obstaculos y plataformas conservan sus texturas reales;
    // en los modos de daltonismo se pintan de un color plano bien distinguible.
    void Pintar(string tag, Color c)
    {
        bool recolectable = tag == "Muestra" || tag == "Combustible";
        foreach (var go in GameObject.FindGameObjectsWithTag(tag))
        {
            // Las luces reales (brillo y faro) tambien siguen la paleta.
            if (recolectable || tag == "Meta") foreach (var l in go.GetComponentsInChildren<Light>()) l.color = c;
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
                if (tag == "Meta" && r.sharedMaterial.HasProperty("_UnlitColor") && !r.sharedMaterial.HasProperty("_BaseColor"))
                {
                    // Holograma de la meta: sigue la paleta de accesibilidad.
                    float alfa = r.sharedMaterial.GetColor("_UnlitColor").a;
                    r.material.SetColor("_UnlitColor", new Color(c.r * 0.6f, c.g * 0.6f, c.b * 0.6f, alfa));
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
                if (recolectable) m.SetColor("_EmissiveColor", c.linear * (tag == "Muestra" ? 0.45f : 1.1f));
            }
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

        // Lineas de velocidad: aparecen en los bordes con el turbo y los anillos de impulso.
        lineas = new Image[nave.Modo3D ? 22 : 0];
        for (int i = 0; i < lineas.Length; i++)
        {
            lineas[i] = UIKit.Panel(raiz, centro, centro, Vector2.zero, new Vector2(100, 2), Color.clear);
            lineas[i].rectTransform.localRotation = Quaternion.Euler(0, 0, i * (360f / lineas.Length) + 7f);
        }

        // --- Brujula (arriba al centro): una linea, marcas cada 15 grados y el objetivo
        var bru = new GameObject("Brujula", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
        brujula = bru; grupoBrujula = bru.GetComponent<CanvasGroup>();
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
        tituloGrande = grande.rectTransform;
        tituloLinea = UIKit.Panel(tit.transform, centro, centro, new Vector2(0, -42), new Vector2(120, 2), Acento);
        acentos.Add(tituloLinea);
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
        // Barras de voz: se mueven mientras ASTRA habla.
        barrasVoz = new RectTransform[5];
        for (int i = 0; i < barrasVoz.Length; i++)
        {
            var barra = UIKit.Panel(sub.transform, abajo, centro, new Vector2(44 + i * 5, 152), new Vector2(2, 4), Acento);
            acentos.Add(barra); barrasVoz[i] = barra.rectTransform;
        }

        // --- Ayudas pequenas en las esquinas de abajo
        var ctrl = Tx(raiz, nave.Modo3D ? "W S  NARIZ      A D  GIRAR      ESPACIO  TURBO      SHIFT  FRENAR      Q E  CÁMARA"
                          : nave.ModoFlappy ? "ESPACIO / W  SUBIR      S  BAJAR" : "ESPACIO / W  PROPULSOR      A D  GIRAR", 13, bi, bi, new Vector2(40, 30), new Vector2(900, 20), TextAnchor.LowerLeft, Tenue, true);
        grupoControles = ctrl.gameObject.AddComponent<CanvasGroup>();
        txtModo = Tx(raiz, "", 13, bd, bd, new Vector2(-40, 30), new Vector2(900, 20), TextAnchor.LowerRight, new Color(1, 1, 1, 0.38f), true);

        ConstruirHolograma();
        ConstruirLeyenda(raiz);

        // --- Pausa
        panelPausa = Pantalla(raiz, "Pausa");
        Tx(panelPausa.transform, UIKit.Espaciar("PAUSA", 3), 64, centro, centro, new Vector2(0, 230), new Vector2(900, 90), TextAnchor.MiddleCenter, Blanco).font = UIKit.FuenteFina;
        acentos.Add(UIKit.Panel(panelPausa.transform, centro, centro, new Vector2(0, 176), new Vector2(120, 2), Acento));
        Tx(panelPausa.transform, "W / S  nariz arriba y abajo     ·     A / D  girar     ·     ESPACIO  turbo     ·     SHIFT  frenar     ·     Q / E o clic derecho  cámara\nLos anillos azules dan impulso gratis", 16,
           centro, centro, new Vector2(0, 124), new Vector2(1300, 50), TextAnchor.MiddleCenter, Tenue).gameObject.SetActive(nave.Modo3D);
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
        // Pregunta de ASTRA (solo al ganar)
        quiz = new GameObject("Quiz", typeof(RectTransform));
        var rq = (RectTransform)quiz.transform; rq.SetParent(panelFin.transform, false);
        rq.anchorMin = Vector2.zero; rq.anchorMax = Vector2.one; rq.offsetMin = rq.offsetMax = Vector2.zero;
        Tx(quiz.transform, UIKit.Espaciar("PREGUNTA DE ASTRA", 2), 14, centro, centro, new Vector2(0, 18), new Vector2(600, 20), TextAnchor.MiddleCenter, Acento, true, true);
        txtPregunta = Tx(quiz.transform, "", 26, centro, centro, new Vector2(0, -28), new Vector2(1300, 60), TextAnchor.MiddleCenter, Blanco);
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            Boton(quiz.transform, "Opcion" + i, "", -100 - i * 62, () => Responder(k), 980, 19);
        }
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

        // Corona de marcas que gira alrededor de la nave (mas rapido cuanto mas rapido se vuela).
        anilloMarcas = new GameObject("Marcas", typeof(RectTransform)).GetComponent<RectTransform>();
        anilloMarcas.SetParent(holograma, false); anilloMarcas.sizeDelta = Vector2.zero;
        marcas = new Image[36];
        for (int i = 0; i < marcas.Length; i++)
        {
            float a = i * 10f * Mathf.Deg2Rad;
            marcas[i] = UIKit.Panel(anilloMarcas, centro, centro, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 352f, new Vector2(i % 3 == 0 ? 18 : 8, 2), new Color(1, 1, 1, 0.15f));
            marcas[i].rectTransform.localRotation = Quaternion.Euler(0, 0, i * 10f);
        }
        // Onda que se expande al recoger una muestra o combustible.
        onda = UIKit.Panel(holograma, centro, centro, Vector2.zero, new Vector2(380, 380), Color.clear, anillo);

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
        img.gameObject.AddComponent<CanvasGroup>();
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

    void Boton(Transform padre, string nombre, string etiqueta, float y, UnityEngine.Events.UnityAction accion, float ancho = 460, int tamTexto = 20)
    {
        var b = UIKit.BotonLinea(padre, nombre, etiqueta, new Vector2(0, y), new Vector2(ancho, 54), accion, tamTexto);
        textos.Add((b.GetComponentInChildren<Text>(), tamTexto));
    }
}
