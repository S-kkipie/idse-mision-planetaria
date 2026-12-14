using UnityEngine;
using UnityEngine.UI;

// Interfaz del combate, con el mismo estilo minimalista del HUD del nivel (UIKit):
//   - abajo a la derecha: arma activa (1 2 3), calor, carga de la lanza y pulso de hackeo;
//   - arriba al centro: nombre y vida del jefe, con sus fases y el estado del blindaje;
//   - una mira que sigue el punto al que se dispara y se cierra sobre el blanco fijado.
// Todo se anima (aparicion, latidos, barra "fantasma" del dano) y usa la paleta de accesibilidad.
public class HUDCombate : MonoBehaviour
{
    CombateNivel n;
    Armas armas;
    RectTransform lienzo;
    CanvasGroup grupo, grupoJefe, grupoAyuda, grupoCarga;
    Text[] txtArmas;
    Text txtCalor, txtActivos, txtJefe, txtEstadoJefe, txtHack;
    Image calorRelleno, cargaRelleno, anilloHack, rombosHack, mira, miraPunto, jefeRelleno, jefeFantasma;
    RectTransform jefeCaja, bloqueArmas;
    Jefe jefe;
    Camera cam;
    float fantasma = 1f, verJefe, inicio, fraccionVista = 1f;
    string nombreJefe = "";
    bool jefeCaido;

    const float AnchoBarra = 300f, AnchoJefe = 560f;
    static readonly Color Blanco = new Color(1f, 1f, 1f, 0.92f), Tenue = new Color(1f, 1f, 1f, 0.5f), Fondo = new Color(1f, 1f, 1f, 0.16f);

    Color Acento => Accesibilidad.De(Accesibilidad.Acento);

    void Start()
    {
        n = CombateNivel.Actual;
        if (!n) { enabled = false; return; }
        armas = n.ArmasNave;
        jefe = n.jefe;
        if (jefe) nombreJefe = jefe.nombreJefe;
        cam = Camera.main;
        inicio = Time.unscaledTime;
        Construir();
    }

    Text Tx(Transform padre, string s, int tam, Vector2 ancla, Vector2 pivote, Vector2 pos, Vector2 caja, TextAnchor alin, Color color, bool negrita = false)
    {
        int t = Mathf.RoundToInt(tam * (EstadoMision.TextoGrande ? 1.3f : 1f));
        var tx = UIKit.Texto(padre, s, t, ancla, pivote, pos, caja, alin, color, negrita);
        tx.horizontalOverflow = HorizontalWrapMode.Overflow;
        return tx;
    }

    // Barra fina: fondo + relleno que crece desde la izquierda (se cambia su ancho).
    Image Barra(Transform padre, Vector2 ancla, Vector2 pivote, Vector2 pos, float ancho, float alto, out Image fondo)
    {
        fondo = UIKit.Panel(padre, ancla, pivote, pos, new Vector2(ancho, alto), Fondo);
        var relleno = UIKit.Panel(fondo.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0f, alto), Color.white);
        return relleno;
    }

    void Construir()
    {
        var cv = new GameObject("HUD Combate", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        var canvas = cv.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -1;   // por debajo de la pausa y la pantalla final del HUD del nivel
        var cs = cv.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.matchWidthOrHeight = 0.5f;
        grupo = cv.GetComponent<CanvasGroup>();
        grupo.interactable = false; grupo.blocksRaycasts = false; grupo.alpha = 0f;
        lienzo = (RectTransform)cv.transform;
        Vector2 bd = new Vector2(1, 0), bi = Vector2.zero, centro = new Vector2(0.5f, 0.5f), arriba = new Vector2(0.5f, 1f);

        // ---------- Mira ----------
        mira = UIKit.Panel(lienzo, centro, centro, Vector2.zero, new Vector2(30, 30), Tenue, UIKit.RomboHueco(48, 4f));
        miraPunto = UIKit.Panel(mira.transform, centro, centro, Vector2.zero, new Vector2(5, 5), Blanco, UIKit.Disco(32));

        // ---------- Armas (abajo a la derecha) ----------
        var bloque = new GameObject("Armas", typeof(RectTransform));
        bloqueArmas = (RectTransform)bloque.transform;
        bloqueArmas.SetParent(lienzo, false);
        bloqueArmas.anchorMin = bloqueArmas.anchorMax = bd; bloqueArmas.pivot = bd;
        bloqueArmas.anchoredPosition = new Vector2(-40, 62); bloqueArmas.sizeDelta = new Vector2(520, 110);

        txtArmas = new Text[Armas.Nombres.Length];
        float[] xs = { -250f, -112f, 0f };
        float[] anchos = { 120f, 150f, 110f };
        for (int i = 0; i < txtArmas.Length; i++)
            txtArmas[i] = Tx(bloqueArmas, UIKit.Espaciar($"{i + 1}  {Armas.Nombres[i]}"), 13, bd, bd, new Vector2(xs[i], 62), new Vector2(anchos[i], 20), TextAnchor.MiddleRight, Tenue, true);

        calorRelleno = Barra(bloqueArmas, bd, new Vector2(1f, 0.5f), new Vector2(0, 46), AnchoBarra, 3f, out _);
        txtCalor = Tx(bloqueArmas, UIKit.Espaciar("CALOR"), 11, bd, new Vector2(1f, 0.5f), new Vector2(-AnchoBarra - 12, 46), new Vector2(200, 16), TextAnchor.MiddleRight, Tenue, true);

        var carga = new GameObject("Carga", typeof(RectTransform), typeof(CanvasGroup));
        var rc = (RectTransform)carga.transform;
        rc.SetParent(bloqueArmas, false);
        rc.anchorMin = rc.anchorMax = bd; rc.pivot = bd; rc.anchoredPosition = Vector2.zero; rc.sizeDelta = new Vector2(520, 40);
        grupoCarga = carga.GetComponent<CanvasGroup>(); grupoCarga.alpha = 0f;
        cargaRelleno = Barra(rc, bd, new Vector2(1f, 0.5f), new Vector2(0, 30), AnchoBarra, 3f, out _);
        Tx(rc, UIKit.Espaciar("CARGA"), 11, bd, new Vector2(1f, 0.5f), new Vector2(-AnchoBarra - 12, 30), new Vector2(200, 16), TextAnchor.MiddleRight, Tenue, true);

        txtActivos = Tx(bloqueArmas, "", 11, bd, new Vector2(1f, 0.5f), new Vector2(0, 88), new Vector2(400, 16), TextAnchor.MiddleRight, Tenue, true);

        // Pulso de hackeo: un anillo que se llena mientras recarga, con la tecla dentro.
        var posHack = new Vector2(-AnchoBarra - 150, 50);
        UIKit.Panel(bloqueArmas, bd, centro, posHack, new Vector2(46, 46), Fondo, UIKit.Anillo(96, 6f));
        anilloHack = UIKit.Panel(bloqueArmas, bd, centro, posHack, new Vector2(46, 46), Color.white, UIKit.Anillo(96, 6f));
        anilloHack.type = Image.Type.Filled; anilloHack.fillMethod = Image.FillMethod.Radial360;
        anilloHack.fillOrigin = (int)Image.Origin360.Top; anilloHack.fillClockwise = true;
        rombosHack = UIKit.Panel(bloqueArmas, bd, centro, posHack, new Vector2(12, 12), Color.white, UIKit.Rombo(48));
        txtHack = Tx(bloqueArmas, UIKit.Espaciar("R  HACKEO"), 11, bd, centro, posHack + new Vector2(0, -36), new Vector2(160, 16), TextAnchor.MiddleCenter, Tenue, true);

        // ---------- Jefe (arriba al centro) ----------
        var caja = new GameObject("Jefe", typeof(RectTransform), typeof(CanvasGroup));
        jefeCaja = (RectTransform)caja.transform;
        jefeCaja.SetParent(lienzo, false);
        jefeCaja.anchorMin = jefeCaja.anchorMax = arriba; jefeCaja.pivot = arriba;
        jefeCaja.anchoredPosition = new Vector2(0, -150); jefeCaja.sizeDelta = new Vector2(AnchoJefe, 70);
        grupoJefe = caja.GetComponent<CanvasGroup>(); grupoJefe.alpha = 0f;
        txtJefe = Tx(jefeCaja, "", 16, arriba, arriba, new Vector2(0, 0), new Vector2(900, 24), TextAnchor.MiddleCenter, Blanco, true);
        var fondoJefe = UIKit.Panel(jefeCaja, arriba, new Vector2(0.5f, 0.5f), new Vector2(0, -36), new Vector2(AnchoJefe, 5f), Fondo);
        jefeFantasma = UIKit.Panel(fondoJefe.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(AnchoJefe, 5f), new Color(1f, 1f, 1f, 0.6f));
        jefeRelleno = UIKit.Panel(fondoJefe.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(AnchoJefe, 5f), Color.white);
        // Marcas de fase (a un tercio y a dos tercios de la vida).
        for (int i = 1; i <= 2; i++)
            UIKit.Panel(fondoJefe.transform, new Vector2(i / 3f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2f, 13f), new Color(1f, 1f, 1f, 0.75f));
        txtEstadoJefe = Tx(jefeCaja, "", 12, arriba, arriba, new Vector2(0, -48), new Vector2(900, 18), TextAnchor.MiddleCenter, Tenue, true);

        // ---------- Ayuda de controles (abajo a la izquierda; se apaga sola) ----------
        var ayuda = Tx(lienzo, "CLIC IZQ / F  DISPARAR      1 2 3 / RUEDA  ARMA      R  HACKEO", 13, bi, bi, new Vector2(40, 54), new Vector2(900, 20), TextAnchor.LowerLeft, Tenue, true);
        grupoAyuda = ayuda.gameObject.AddComponent<CanvasGroup>();
    }

    void Update()
    {
        if (!n || !n.Nave || !lienzo) return;
        float dt = Time.unscaledDeltaTime, t = Time.unscaledTime;
        var nave = n.Nave;
        bool visible = !nave.Terminado && !nave.YendoARecarga && Time.timeScale > 0f;
        grupo.alpha = Mathf.MoveTowards(grupo.alpha, visible ? 1f : 0f, dt * 3f);
        grupoAyuda.alpha = Mathf.Clamp01(20f - (t - inicio)) * 0.8f;
        var acento = Acento;

        ActualizarArmas(dt, t, acento);
        ActualizarMira(dt, t, acento);
        ActualizarJefe(dt, t, acento);
    }

    void ActualizarArmas(float dt, float t, Color acento)
    {
        if (!armas) { armas = n.ArmasNave; if (!armas) return; }
        // Arma activa: resaltada y con un pequeno "salto" al cambiar.
        float salto = Mathf.Clamp01(1f - (Time.time - armas.TiempoCambio) / 0.25f);
        for (int i = 0; i < txtArmas.Length; i++)
        {
            bool activa = i == armas.Arma;
            txtArmas[i].color = Color.Lerp(txtArmas[i].color, activa ? acento : Tenue, dt * 12f);
            txtArmas[i].rectTransform.localScale = Vector3.one * (activa ? 1.08f + 0.3f * salto : 1f);
        }

        // Calor: la barra se llena; al sobrecalentarse parpadea con el color de peligro.
        float ancho = Mathf.Lerp(calorRelleno.rectTransform.sizeDelta.x, AnchoBarra * armas.Calor, dt * 14f);
        calorRelleno.rectTransform.sizeDelta = new Vector2(ancho, 3f);
        bool alto = armas.Sobrecalentada || armas.Calor > 0.8f;
        var colCalor = armas.Sobrecalentada ? Color.Lerp(UIKit.Peligro, Blanco, Mathf.PingPong(t * 5f, 1f)) : alto ? UIKit.Peligro : Blanco;
        calorRelleno.color = colCalor;
        txtCalor.text = UIKit.Espaciar(armas.Sobrecalentada ? "ENFRIANDO" : "CALOR");
        txtCalor.color = armas.Sobrecalentada ? colCalor : Tenue;

        // Carga de la lanza: solo se ve con el arma 3.
        grupoCarga.alpha = Mathf.MoveTowards(grupoCarga.alpha, armas.Arma == 2 ? 1f : 0f, dt * 6f);
        cargaRelleno.rectTransform.sizeDelta = new Vector2(AnchoBarra * armas.Carga, 3f);
        cargaRelleno.color = armas.Carga >= 0.99f ? Color.Lerp(acento, Blanco, Mathf.PingPong(t * 6f, 1f)) : acento;

        // Hackeo: el anillo se llena; cuando esta listo late.
        float listo = armas.HackListo;
        anilloHack.fillAmount = listo;
        var colHack = n.ColHack;
        anilloHack.color = listo >= 1f ? colHack : new Color(colHack.r, colHack.g, colHack.b, 0.55f);
        float late = listo >= 1f ? 1f + 0.12f * Mathf.Sin(t * 4f) : 0.8f;
        float onda = Mathf.Clamp01(1f - (Time.time - armas.TiempoHack) / 0.4f);
        rombosHack.rectTransform.localScale = Vector3.one * (late + onda * 1.6f);
        rombosHack.color = listo >= 1f ? colHack : Tenue;
        txtHack.color = listo >= 1f ? Blanco : Tenue;

        txtActivos.text = n.Activos > 0 ? UIKit.Espaciar($"MÁQUINAS ACTIVAS  {n.Activos}") : UIKit.Espaciar("ZONA LIMPIA");

        // Retroceso: el bloque baja un instante con cada disparo.
        float retroceso = Mathf.Clamp01(1f - (Time.time - armas.TiempoDisparo) / 0.1f);
        bloqueArmas.anchoredPosition = new Vector2(-40, 62 - 4f * retroceso);
    }

    void ActualizarMira(float dt, float t, Color acento)
    {
        if (!cam) cam = Camera.main;
        if (!cam || !armas) { mira.enabled = false; miraPunto.enabled = false; return; }
        var sp = cam.WorldToScreenPoint(armas.PuntoMira);
        bool delante = sp.z > 0f;
        mira.enabled = miraPunto.enabled = delante;
        if (!delante) return;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(lienzo, sp, null, out var local))
            mira.rectTransform.anchoredPosition = Vector2.Lerp(mira.rectTransform.anchoredPosition, local, dt * 22f);
        bool fijado = armas.Objetivo;
        float impacto = Mathf.Clamp01(1f - (Time.time - n.TiempoImpacto) / 0.18f);
        float tam = (fijado ? 0.8f + 0.08f * Mathf.Sin(t * 10f) : 1.15f) + impacto * 0.5f;
        mira.rectTransform.localScale = Vector3.Lerp(mira.rectTransform.localScale, Vector3.one * tam, dt * 16f);
        mira.rectTransform.localRotation = Quaternion.Euler(0, 0, fijado ? 0f : t * 25f);
        mira.color = impacto > 0f ? (n.ImpactoDebil ? n.ColNucleo : Blanco) : fijado ? acento : Tenue;
        miraPunto.color = fijado ? acento : Blanco;
    }

    void ActualizarJefe(float dt, float t, Color acento)
    {
        bool vivo = jefe && !jefe.Muerto;
        if (jefe && jefe.Muerto) jefeCaido = true;
        if (!vivo && !jefeCaido && !jefe && nombreJefe.Length > 0 && EstadoCombate.JefeDerrotado) jefeCaido = true;
        bool mostrar = vivo && jefe.Despierto;
        verJefe = Mathf.MoveTowards(verJefe, mostrar ? 1f : 0f, dt * (mostrar ? 1.6f : 0.7f));
        grupoJefe.alpha = verJefe;
        if (verJefe <= 0f) return;

        // Aparicion: la barra se abre desde el centro; al recibir dano tiembla un poco.
        float abrir = 1f - (1f - verJefe) * (1f - verJefe);
        float golpe = Mathf.Clamp01(1f - (Time.time - n.TiempoGolpeJefe) / 0.2f);
        jefeCaja.localScale = new Vector3(Mathf.Lerp(0.2f, 1f, abrir), 1f, 1f);
        jefeCaja.anchoredPosition = new Vector2(Mathf.Sin(t * 70f) * 5f * golpe, -150f + Mathf.Cos(t * 55f) * 2f * golpe);

        float fraccion = vivo ? jefe.Fraccion : 0f;
        fraccionVista = Mathf.Lerp(fraccionVista, fraccion, dt * 12f);
        // La barra "fantasma" baja despacio: deja ver cuanto dano se acaba de hacer.
        if (fantasma < fraccion) fantasma = fraccion;
        if (golpe <= 0f) fantasma = Mathf.MoveTowards(fantasma, fraccion, dt * 0.35f);
        jefeRelleno.rectTransform.sizeDelta = new Vector2(AnchoJefe * fraccionVista, 5f);
        jefeFantasma.rectTransform.sizeDelta = new Vector2(AnchoJefe * fantasma, 5f);

        var colVida = n.ColPeligro;
        if (fraccion < 0.33f) colVida = Color.Lerp(colVida, Blanco, Mathf.PingPong(t * 3f, 0.6f));
        jefeRelleno.color = Color.Lerp(colVida, Color.white, golpe * 0.7f);

        txtJefe.text = UIKit.Espaciar(nombreJefe.ToUpper(), 2);
        if (!vivo) { txtEstadoJefe.text = UIKit.Espaciar("DESACTIVADA"); txtEstadoJefe.color = Tenue; return; }
        if (jefe.Hackeado)
        {
            txtEstadoJefe.text = UIKit.Espaciar("NÚCLEO EXPUESTO  ·  ¡DISPARA AHORA!");
            txtEstadoJefe.color = Color.Lerp(n.ColNucleo, Blanco, Mathf.PingPong(t * 4f, 1f));
        }
        else if (jefe.TieneBlindaje)
        {
            txtEstadoJefe.text = UIKit.Espaciar($"FASE {jefe.Fase}  ·  BLINDAJE ACTIVO  ·  R  PARA HACKEAR");
            txtEstadoJefe.color = Tenue;
        }
        else
        {
            txtEstadoJefe.text = UIKit.Espaciar($"FASE {jefe.Fase}  ·  APUNTA AL NÚCLEO");
            txtEstadoJefe.color = Tenue;
        }
    }
}
