using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Zona (trigger) que empuja a la nave: tormentas de polvo en Marte, vientos supersonicos en Neptuno.
// Con rafagas, la direccion gira con el tiempo. Con niebla, baja la visibilidad mientras la nave esta dentro.
public class ZonaViento : MonoBehaviour
{
    public Vector3 direccion = Vector3.right;
    public float fuerza = 18f;
    public bool rafagas;
    public float velocidadRafaga = 0.4f;
    public float niebla = 0f;              // densidad extra de niebla dentro de la zona
    public Color colorNiebla = new Color(0.8f, 0.5f, 0.3f);
    [TextArea] public string aviso = "";

    static int dentro;
    // La niebla de la tormenta es un Volume global propio que se funde encima del de la escena.
    static Volume volumen;
    static Fog fog;
    static float objetivo;
    static int cuadro = -1;
    float ultimoAviso = -99f;

    Vector3 DireccionActual()
    {
        if (!rafagas) return direccion.normalized;
        float a = Time.time * velocidadRafaga + transform.position.x * 0.01f;
        return Quaternion.AngleAxis(Mathf.Sin(a) * 90f, Vector3.up) * direccion.normalized;
    }

    void OnTriggerEnter(Collider c)
    {
        var nave = c.GetComponent<NaveColisiones>();
        if (!nave) return;
        if (!string.IsNullOrEmpty(aviso) && Time.time - ultimoAviso > 10f) { ultimoAviso = Time.time; nave.Decir(aviso); }
        if (niebla <= 0f) return;
        dentro++;
        if (!volumen)
        {
            volumen = new GameObject("Niebla de tormenta").AddComponent<Volume>();
            volumen.isGlobal = true; volumen.priority = 10f; volumen.weight = 0f;
            var perfil = ScriptableObject.CreateInstance<VolumeProfile>();
            volumen.profile = perfil;
            fog = perfil.Add<Fog>(false);
        }
        fog.enabled.Override(true);
        fog.colorMode.Override(FogColorMode.ConstantColor);
        fog.color.Override(colorNiebla.linear);
        fog.albedo.Override(colorNiebla);
        fog.meanFreePath.Override(1.6f / niebla);
        fog.maxFogDistance.Override(3000f);
        fog.baseHeight.Override(350f); fog.maximumHeight.Override(1600f);
        fog.enableVolumetricFog.Override(true);
        objetivo = 1f;
    }

    void OnTriggerStay(Collider c)
    {
        var control = c.GetComponent<NaveControl>();
        if (control) control.AgregarEmpuje(DireccionActual() * fuerza);
    }

    void OnTriggerExit(Collider c)
    {
        if (niebla <= 0f || !c.GetComponent<NaveColisiones>()) return;
        if (--dentro <= 0) { dentro = 0; objetivo = 0f; }
    }

    void OnDestroy() { dentro = 0; objetivo = 0f; }

    // Las particulas de polvo (hijas) se mueven en la direccion del viento.
    void Update()
    {
        if (volumen && cuadro != Time.frameCount)
        {
            cuadro = Time.frameCount;
            volumen.weight = Mathf.MoveTowards(volumen.weight, objetivo, Time.deltaTime * 0.9f);
        }
        if (!rafagas) return;
        var ps = GetComponentInChildren<ParticleSystem>();
        if (!ps) return;
        var vel = ps.velocityOverLifetime;
        var d = DireccionActual() * fuerza * 0.8f;
        vel.x = d.x; vel.y = d.y; vel.z = d.z;
    }
}
