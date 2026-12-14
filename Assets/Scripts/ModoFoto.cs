using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.UI;

// Modo foto (F4): congela el juego, oculta la interfaz y activa el PATH TRACING de HDRP.
// El path tracing calcula la luz como en el cine (todos los rebotes, sombras y reflejos exactos),
// pero necesita acumular muchas muestras con la imagen quieta: por eso solo se usa en pausa.
// Durante el vuelo el juego usa trazado de rayos hibrido (iluminacion global, reflejos y sombras RTX).
public class ModoFoto : MonoBehaviour
{
    bool activo;
    float escalaAnterior = 1f;
    PathTracing pt;
    Canvas[] ocultos;
    GameObject aviso;
    float desde;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F4)) Cambiar(!activo);
        if (activo && Input.GetKeyDown(KeyCode.Space)) Cambiar(false);
        if (activo && aviso) aviso.GetComponent<CanvasGroup>().alpha = Mathf.Clamp01(4f - (Time.unscaledTime - desde));
    }

    void Cambiar(bool on)
    {
        if (on && Time.timeScale == 0f) return;   // ya en pausa o en la pantalla final
        if (!pt)
            foreach (var v in FindObjectsByType<Volume>(FindObjectsSortMode.None))
                if (v.isGlobal && v.profile.TryGet(out PathTracing p)) { pt = p; break; }
        if (!pt) return;
        activo = on;
        pt.enable.Override(on);
        if (on)
        {
            escalaAnterior = Time.timeScale; Time.timeScale = 0f;
            ocultos = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            foreach (var c in ocultos) c.enabled = false;
            Avisar();
        }
        else
        {
            Time.timeScale = escalaAnterior;
            if (ocultos != null) foreach (var c in ocultos) if (c) c.enabled = true;
            if (aviso) Destroy(aviso);
        }
    }

    void Avisar()
    {
        desde = Time.unscaledTime;
        aviso = new GameObject("Aviso modo foto", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        aviso.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var cs = aviso.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080);
        UIKit.Texto(aviso.transform, UIKit.Espaciar("MODO FOTO  ·  PATH TRACING", 2) + "\nLa imagen se limpia sola en unos segundos.  F4 o ESPACIO para volver.", 16,
                    new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(1200, 60), TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.85f));
    }

    void OnDestroy() { if (activo) Time.timeScale = escalaAnterior; }
}
