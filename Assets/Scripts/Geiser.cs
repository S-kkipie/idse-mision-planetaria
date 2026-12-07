using UnityEngine;

// Geiser volcanico de Venus: burbujea (aviso), luego lanza una columna de lava hacia arriba.
// Solo durante la erupcion la columna es solida (obstaculo).
public class Geiser : MonoBehaviour
{
    public float periodo = 5f, aviso = 1.4f, erupcion = 1.6f;
    public float fase;
    public float altura = 16f;
    public Transform columna;        // cilindro con collider (tag Obstaculo)
    public ParticleSystem burbujas;

    Collider col;
    float anchoColumna;

    void Start()
    {
        col = columna.GetComponent<Collider>();
        anchoColumna = columna.localScale.x;
    }

    void Update()
    {
        float t = Mathf.Repeat(Time.time + fase, periodo);
        bool avisando = t >= periodo - erupcion - aviso && t < periodo - erupcion;
        bool erupcionando = t >= periodo - erupcion;

        if (burbujas)
        {
            var em = burbujas.emission;
            em.rateOverTime = avisando ? 60f : erupcionando ? 120f : 6f;
        }
        float h = 0.01f;
        if (erupcionando)
        {
            float k = (t - (periodo - erupcion)) / erupcion;
            h = altura * Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI) + 0.01f;
        }
        columna.localScale = new Vector3(anchoColumna, h * 0.5f, anchoColumna);
        columna.localPosition = new Vector3(0, h * 0.5f, 0);
        col.enabled = h > 1f;
        columna.gameObject.GetComponent<Renderer>().enabled = h > 0.2f;
    }
}
