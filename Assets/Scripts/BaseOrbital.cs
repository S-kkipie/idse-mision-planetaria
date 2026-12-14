using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Base orbital ODYSSEY: el mundo central de la mision. Se vuela libremente entre los portales
// de los planetas; cada planeta completado abre el siguiente. Aqui no se gasta combustible.
public class BaseOrbital : MonoBehaviour
{
    public Transform nave;
    public float radio = 260f;

    PortalPlaneta[] portales;
    Text[] etiquetas;
    Text txtAstra, txtEstado;
    Canvas canvas;
    Font fuente;
    NaveControl control;
    bool saliendo;
    float avisoHasta;

    void Start()
    {
        fuente = UIKit.Fuente;
        Time.timeScale = EstadoMision.Lento ? 0.5f : 1f;
        control = nave.GetComponent<NaveControl>();
        portales = FindObjectsByType<PortalPlaneta>(FindObjectsSortMode.None);
        System.Array.Sort(portales, (a, b) => a.numero.CompareTo(b.numero));
        Construir();
        AudioJuego.Musica("musica_mercurio", true, 0.8f);

        int p = Mathf.Min(EstadoMision.Progreso, portales.Length);
        bool fin = EstadoMision.Progreso > portales.Length;
        Decir(fin ? "ASTRA: ¡Misión completa! Puedes volver a visitar cualquier planeta."
            : p == 1 ? "ASTRA: Bienvenido a la Base orbital ODYSSEY. Vuela hacia el portal de MERCURIO para empezar la misión."
            : $"ASTRA: ¡Portal de {portales[p - 1].nombre} abierto! Crúzalo cuando estés listo. El combustible que sobró viaja contigo.", 9f);

        // La nave aparece mirando al siguiente portal abierto.
        var destino = portales[p - 1].transform.position - nave.position; destino.y = 0;
        if (destino.sqrMagnitude > 1f) control.Orientar(Quaternion.LookRotation(destino).eulerAngles.y, 0f);
    }

    public void Entrar(PortalPlaneta portal)
    {
        if (saliendo) return;
        if (!portal.Abierto)
        {
            Decir($"ASTRA: El portal de {portal.nombre} sigue cerrado. Completa antes {portales[EstadoMision.Progreso - 1].nombre}.", 4f);
            AudioJuego.Efecto("sfx_choque", 0.3f);
            return;
        }
        StartCoroutine(Viajar(portal));
    }

    IEnumerator Viajar(PortalPlaneta portal)
    {
        saliendo = true;
        Decir($"ASTRA: Rumbo a {portal.nombre}. ¡Buen vuelo, piloto!", 9f);
        AudioJuego.Efecto("sfx_aterrizaje");
        control.Impulsar(2f);
        yield return new WaitForSecondsRealtime(1.1f);
        Time.timeScale = 1f;
        Retorno.Limpiar();
        SceneManager.LoadScene(portal.escena);
    }

    void FixedUpdate()
    {
        // Limite suave de la zona: empuja la nave de vuelta hacia la base.
        float d = nave.position.magnitude;
        if (d > radio) control.AgregarEmpuje(-nave.position.normalized * Mathf.Min(60f, (d - radio) * 2f));
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && !saliendo) { Time.timeScale = 1f; SceneManager.LoadScene("Menu"); }
        if (Time.unscaledTime > avisoHasta && !saliendo)
        {
            // Sin mensaje activo: indica el portal mas cercano.
            PortalPlaneta cerca = null; float mejor = 70f;
            foreach (var p in portales) { float d = Vector3.Distance(p.transform.position, nave.position); if (d < mejor) { mejor = d; cerca = p; } }
            txtAstra.text = cerca ? $"PORTAL {cerca.numero} · {cerca.nombre}  —  {(cerca.Completado ? "completado, puedes repetirlo" : cerca.Abierto ? "abierto: ¡crúzalo!" : "cerrado")}"
                                  : "Vuela hacia un portal para viajar a su planeta.";
        }
    }

    void LateUpdate()
    {
        var cam = Camera.main;
        if (!cam) return;
        float escala = canvas.scaleFactor;
        for (int i = 0; i < portales.Length; i++)
        {
            var p = portales[i];
            var s = cam.WorldToScreenPoint(p.transform.position + Vector3.up * 19f);
            bool visible = s.z > 0f;
            etiquetas[i].enabled = visible;
            if (!visible) continue;
            etiquetas[i].rectTransform.anchoredPosition = new Vector2(s.x, s.y) / escala;
            etiquetas[i].text = $"{p.numero} · {p.nombre}\n{(p.Completado ? (Bitacora.Insignia(p.numero) ? "★ COMPLETADO" : "✔ COMPLETADO") : p.Abierto ? "▶ ABIERTO" : "✖ CERRADO")}";
            etiquetas[i].color = p.Completado ? Accesibilidad.De(Accesibilidad.Combustible) : p.Abierto ? Accesibilidad.De(Accesibilidad.Llegada) : new Color(1f, 1f, 1f, 0.45f);
        }
    }

    public void Decir(string s, float segundos)
    {
        if (txtAstra) txtAstra.text = s;
        Narrador.Decir(s);
        avisoHasta = Time.unscaledTime + segundos;
    }

    void Construir()
    {
        var cv = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler));
        canvas = cv.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var cs = cv.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.matchWidthOrHeight = 0.5f;
        float k = EstadoMision.TextoGrande ? 1.3f : 1f;

        etiquetas = new Text[portales.Length];
        for (int i = 0; i < portales.Length; i++)
        {
            etiquetas[i] = Texto(cv.transform, "", (int)(24 * k), Vector2.zero, Vector2.zero, new Vector2(420, 70), TextAnchor.MiddleCenter);
            etiquetas[i].rectTransform.pivot = new Vector2(0.5f, 0f);
            etiquetas[i].fontStyle = FontStyle.Bold;
        }

        var panel = Caja(cv.transform, new Vector2(0, 1), new Vector2(36, -32), new Vector2(800, 116));
        var titulo = Texto(panel.transform, "BASE ORBITAL ODYSSEY", (int)(24 * k), new Vector2(0, 1), new Vector2(20, -14), new Vector2(1000, 40), TextAnchor.UpperLeft);
        titulo.horizontalOverflow = HorizontalWrapMode.Overflow;
        titulo.text = UIKit.Espaciar("BASE ORBITAL ODYSSEY", 2); titulo.font = UIKit.FuenteFina; titulo.color = new Color(1, 1, 1, 0.92f);
        int hechos = Mathf.Clamp(EstadoMision.Progreso - 1, 0, portales.Length);
        txtEstado = Texto(panel.transform, $"PLANETAS  {hechos}/{portales.Length}      PUNTAJE  {EstadoMision.Puntaje:0}%      RESERVA  {EstadoMision.CombustibleAcumulado:0.0}      INSIGNIAS  {Bitacora.Insignias}/{Bitacora.Fichas.Length}",
                          (int)(16 * k), new Vector2(0, 1), new Vector2(20, -66), new Vector2(760, 34), TextAnchor.UpperLeft);

        var fondoAstra = Caja(cv.transform, new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(1100, 96));
        fondoAstra.rectTransform.pivot = new Vector2(0.5f, 0);
        txtAstra = Texto(fondoAstra.transform, "", (int)(26 * k), new Vector2(0, 1), new Vector2(30, -8), new Vector2(1040, 80), TextAnchor.MiddleCenter);

        var ayuda = Texto(cv.transform, "W / S  nariz    ·    A / D  girar    ·    ESPACIO  turbo    ·    SHIFT  frenar    ·    Q / E  cámara    ·    ESC  menú",
                          (int)(13 * k), new Vector2(1, 1), new Vector2(-36, -36), new Vector2(1200, 30), TextAnchor.UpperRight);
        ayuda.rectTransform.pivot = new Vector2(1, 1);
        ayuda.color = new Color(1, 1, 1, 0.7f);
    }

    Image Caja(Transform padre, Vector2 ancla, Vector2 pos, Vector2 tam)
    {
        var go = new GameObject("Caja", typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        rt.anchorMin = rt.anchorMax = ancla; rt.pivot = new Vector2(0, ancla.y);
        rt.anchoredPosition = pos; rt.sizeDelta = tam;
        var img = go.GetComponent<Image>();
        img.color = Color.clear; img.raycastTarget = false;   // sin cajas: solo texto sobre la escena
        return img;
    }

    Text Texto(Transform padre, string s, int tam, Vector2 ancla, Vector2 pos, Vector2 caja, TextAnchor alineacion)
    {
        var go = new GameObject("Texto", typeof(RectTransform), typeof(Text), typeof(Shadow));
        var rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        rt.anchorMin = rt.anchorMax = ancla; rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = pos; rt.sizeDelta = caja;
        var t = go.GetComponent<Text>();
        t.font = fuente; t.text = s; t.fontSize = tam; t.color = Color.white; t.alignment = alineacion;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
        go.GetComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.75f);
        return t;
    }
}
