using UnityEngine;

// Efecto breve que se destruye solo: cambia de tamano y apaga su luz, su linea o su material.
public class EfectoTemporal : MonoBehaviour
{
    public float duracion = 0.4f;
    public Vector3 escalaIni = Vector3.one, escalaFin = Vector3.one;
    public Light luz;
    public LineRenderer linea;
    public Material material;            // si se indica, su alfa baja hasta 0
    public string propColor = "_BaseColor";
    public bool destruirMaterial;

    float t0, luz0, ancho0;
    Color c0;
    bool conColor;

    void Start()
    {
        t0 = Time.time;
        if (luz) luz0 = luz.intensity;
        if (linea) ancho0 = linea.widthMultiplier;
        conColor = material && material.HasProperty(propColor);
        if (conColor) c0 = material.GetColor(propColor);
        transform.localScale = escalaIni;
    }

    void Update()
    {
        float u = Mathf.Clamp01((Time.time - t0) / Mathf.Max(0.01f, duracion));
        float k = 1f - u;
        transform.localScale = Vector3.Lerp(escalaIni, escalaFin, 1f - k * k);
        if (luz) luz.intensity = luz0 * k * k;
        if (linea) linea.widthMultiplier = ancho0 * k;
        if (conColor) { var c = c0; c.a = c0.a * k; material.SetColor(propColor, c); }
        if (u >= 1f) Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (destruirMaterial && material) Destroy(material);
    }
}
