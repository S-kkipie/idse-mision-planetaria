using UnityEngine;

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
    static float nieblaBase = -1f;
    static Color colorBase;
    static bool fogBase;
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
        if (dentro++ == 0)
        {
            nieblaBase = RenderSettings.fogDensity; colorBase = RenderSettings.fogColor; fogBase = RenderSettings.fog;
        }
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = colorNiebla;
        RenderSettings.fogDensity = Mathf.Max(RenderSettings.fogDensity, niebla);
    }

    void OnTriggerStay(Collider c)
    {
        var control = c.GetComponent<NaveControl>();
        if (control) control.AgregarEmpuje(DireccionActual() * fuerza);
    }

    void OnTriggerExit(Collider c)
    {
        if (niebla <= 0f || !c.GetComponent<NaveColisiones>()) return;
        if (--dentro <= 0)
        {
            dentro = 0;
            RenderSettings.fog = fogBase; RenderSettings.fogDensity = nieblaBase; RenderSettings.fogColor = colorBase;
        }
    }

    void OnDestroy() { dentro = 0; }

    // Las particulas de polvo (hijas) se mueven en la direccion del viento.
    void Update()
    {
        if (!rafagas) return;
        var ps = GetComponentInChildren<ParticleSystem>();
        if (!ps) return;
        var vel = ps.velocityOverLifetime;
        var d = DireccionActual() * fuerza * 0.8f;
        vel.x = d.x; vel.y = d.y; vel.z = d.z;
    }
}
