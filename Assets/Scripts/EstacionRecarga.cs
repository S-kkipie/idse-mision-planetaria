using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Minijuego de la Estacion de recarga. Se llega aqui cuando la nave se queda sin combustible en un nivel.
// La nave vuela sola (modo flappy) por un tunel lleno de latas; al llegar al final vuelve al nivel,
// en el mismo punto donde se quedo, con el combustible recogido.
public class EstacionRecarga : MonoBehaviour
{
    public Transform nave;
    public float xFin = 330f;
    public float combustibleMinimo = 5f;
    public float duracion = 0f;        // > 0: version 3D, la recarga dura este tiempo
    public float radio = 190f;         // limite de la zona 3D
    public int latasTotales;

    public float Recolectado { get; private set; }
    public bool Terminada { get; private set; }

    Font fuente;
    Text txtCombustible, txtAstra, txtDistancia;
    RectTransform barra;
    float xInicio, tiempo;
    int latas;
    NaveControl control;
    bool En3D => duracion > 0f;

    void Start()
    {
        fuente = UIKit.Fuente;
        xInicio = nave.position.x;
        control = nave.GetComponent<NaveControl>();
        Time.timeScale = EstadoMision.Lento ? 0.5f : 1f;
        Construir();
        AudioJuego.Musica("musica_mercurio", true, 1.3f);
        if (!Retorno.Pendiente)
            Astra("ASTRA: Modo práctica de la Estación de recarga.");
        else
            Astra(En3D ? $"ASTRA: Estación de recarga ORBITAL. Tienes {duracion:0} segundos: sigue la espiral de latas alrededor de la estación. ¡Aquí el turbo es gratis!"
                       : "ASTRA: Estación de recarga ORBITAL. Space para subir, S para bajar. ¡Recoge las latas de combustible y evita los meteoritos!");
    }

    public void Sumar(float c)
    {
        Recolectado = Mathf.Max(0f, Recolectado + c);
        if (c > 0) latas++;
        if (c < 0) Astra($"ASTRA: ¡Un meteorito! Perdimos {-c:0.0} de combustible.");
    }

    void Update()
    {
        if (Terminada) return;
        tiempo += Time.deltaTime;
        float frac = En3D ? Mathf.Clamp01(tiempo / duracion) : Mathf.Clamp01((nave.position.x - xInicio) / (xFin - xInicio));
        barra.anchorMax = new Vector2(frac, 1f);
        txtCombustible.text = $"COMBUSTIBLE RECOGIDO  {Recolectado:0.0}";
        txtDistancia.text = En3D ? $"TIEMPO  {Mathf.Max(0f, duracion - tiempo):0} s        LATAS  {latas}/{latasTotales}" : $"RECORRIDO  {frac * 100f:0}%";
        bool fin = En3D ? tiempo >= duracion || (latasTotales > 0 && latas >= latasTotales) : nave.position.x >= xFin;
        if (fin) StartCoroutine(Volver());
    }

    void FixedUpdate()
    {
        if (!En3D || !control) return;
        float d = nave.position.magnitude;
        if (d > radio) control.AgregarEmpuje(-nave.position.normalized * Mathf.Min(60f, (d - radio) * 2f));
    }

    // Termina la recarga ahora (prueba automatica).
    public void TerminarYa() { if (!Terminada) StartCoroutine(Volver()); }

    IEnumerator Volver()
    {
        Terminada = true;
        nave.GetComponent<NaveControl>().Controlable = false;
        float traido = Mathf.Max(combustibleMinimo, Recolectado);
        Astra(Recolectado < combustibleMinimo
            ? $"ASTRA: La estación completa el tanque hasta {traido:0}. ¡Volvemos a la misión!"
            : $"ASTRA: ¡Excelente! Llevamos {traido:0.0} de combustible. ¡Volvemos a la misión!");
        AudioJuego.Efecto("sfx_aterrizaje");
        yield return new WaitForSecondsRealtime(2.5f);
        Time.timeScale = 1f;
        if (Retorno.Pendiente && Application.CanStreamedLevelBeLoaded(Retorno.Escena))
        {
            Retorno.CombustibleTraido = traido;
            Retorno.Volviendo = true;
            SceneManager.LoadScene(Retorno.Escena);
        }
        else SceneManager.LoadScene("Menu");
    }

    string ultimoDicho;
    void Astra(string s)
    {
        if (txtAstra) txtAstra.text = s;
        if (s != ultimoDicho) { ultimoDicho = s; Narrador.Decir(s); }
    }

    void Construir()
    {
        var cv = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cv.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var cs = cv.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.matchWidthOrHeight = 0.5f;
        if (!FindAnyObjectByType<EventSystem>()) new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        float k = EstadoMision.TextoGrande ? 1.3f : 1f;

        var panel = Caja(cv.transform, new Vector2(0, 1), new Vector2(30, -30), new Vector2(600, 170), new Color(0, 0, 0, 0.55f));
        var titulo = Texto(panel.transform, "ESTACIÓN DE RECARGA", (int)(28 * k), new Vector2(20, -14), new Vector2(560, 36));
        titulo.text = UIKit.Espaciar("ESTACIÓN DE RECARGA", 2); titulo.font = UIKit.FuenteFina; titulo.color = new Color(1, 1, 1, 0.92f);
        txtCombustible = Texto(panel.transform, "", (int)(24 * k), new Vector2(20, -58), new Vector2(560, 30));
        txtDistancia = Texto(panel.transform, "", (int)(22 * k), new Vector2(20, -96), new Vector2(560, 30));
        var fondo = Caja(panel.transform, new Vector2(0, 1), new Vector2(20, -136), new Vector2(560, 3), new Color(1, 1, 1, 0.2f));
        var relleno = Caja(fondo.transform, Vector2.zero, Vector2.zero, Vector2.zero, new Color(1f, 0.8f, 0.1f));
        barra = relleno.rectTransform;
        barra.anchorMin = Vector2.zero; barra.anchorMax = new Vector2(0, 1);
        barra.offsetMin = barra.offsetMax = Vector2.zero;

        var fondoAstra = Caja(cv.transform, new Vector2(0.5f, 0), new Vector2(-550, 40), new Vector2(1100, 96), new Color(0, 0, 0, 0.6f));
        txtAstra = Texto(fondoAstra.transform, "", (int)(24 * k), new Vector2(30, -8), new Vector2(1040, 80));
        txtAstra.alignment = TextAnchor.MiddleLeft;

        var ayuda = Texto(cv.transform, En3D ? "W / S: nariz     A / D: girar     Space: turbo gratis     Clic derecho o Q / E: cámara" : "Space / W: subir     S / ↓: bajar", (int)(20 * k), new Vector2(-30, -30), new Vector2(1100, 30));
        var rt = ayuda.rectTransform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1, 1);
        ayuda.alignment = TextAnchor.UpperRight; ayuda.color = new Color(1, 1, 1, 0.7f);
    }

    Image Caja(Transform padre, Vector2 ancla, Vector2 pos, Vector2 tam, Color color)
    {
        var go = new GameObject("Caja", typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        rt.anchorMin = rt.anchorMax = ancla;
        rt.pivot = new Vector2(ancla.x == 1 ? 1 : (ancla.x == 0.5f ? 0 : 0), ancla.y == 1 ? 1 : 0);
        rt.anchoredPosition = pos; rt.sizeDelta = tam;
        var img = go.GetComponent<Image>();
        img.color = color.r + color.g + color.b < 0.1f ? Color.clear : color; img.raycastTarget = false;   // sin cajas oscuras
        return img;
    }

    Text Texto(Transform padre, string s, int tam, Vector2 pos, Vector2 caja)
    {
        var go = new GameObject("Texto", typeof(RectTransform), typeof(Text), typeof(Shadow));
        var rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = pos; rt.sizeDelta = caja;
        var t = go.GetComponent<Text>();
        t.font = fuente; t.text = s; t.fontSize = tam; t.color = Color.white;
        t.alignment = TextAnchor.UpperLeft;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
        go.GetComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.75f);
        return t;
    }
}
