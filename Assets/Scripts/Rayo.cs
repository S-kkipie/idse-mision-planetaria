using UnityEngine;

// Rayo de las tormentas de Jupiter: se carga (la esfera brilla y parpadea como aviso)
// y luego cae una columna de luz. Si la nave esta dentro del radio, recibe un impacto.
public class Rayo : MonoBehaviour
{
    public float periodo = 6f, carga = 2f, duracion = 0.35f;
    public float radio = 9f, altura = 120f;
    public float fase;
    public Renderer aviso;      // esfera de aviso arriba
    public GameObject columna;  // columna de luz (se enciende al caer)
    public Light luz;

    NaveColisiones nave;
    bool golpeo;

    void Start()
    {
        nave = FindAnyObjectByType<NaveColisiones>();
        if (columna) columna.SetActive(false);
    }

    void Update()
    {
        float t = Mathf.Repeat(Time.time + fase, periodo);
        float inicioCarga = periodo - carga - duracion;
        bool cargando = t >= inicioCarga && t < periodo - duracion;
        bool cayendo = t >= periodo - duracion;

        if (aviso)
        {
            float brillo = cargando ? Mathf.PingPong(Time.time * 8f, 1f) : cayendo ? 1f : 0.1f;
            aviso.material.SetColor("_TintColor", new Color(0.6f, 0.8f, 1f, 0.15f + 0.6f * brillo));
        }
        // En HDRP la luz puntual va en candelas: se escala con el alcance para que ilumine como antes.
        if (luz) luz.intensity = (cayendo ? 8f : cargando ? 1.5f * Mathf.PingPong(Time.time * 8f, 1f) : 0f) * Mathf.PI * luz.range * luz.range / 50f;
        if (columna) columna.SetActive(cayendo);

        if (!cayendo) { golpeo = false; return; }
        if (golpeo || !nave) return;
        var d = nave.transform.position - transform.position;
        d.y = 0f;
        if (d.magnitude < radio && nave.transform.position.y < transform.position.y + altura)
        {
            golpeo = true;
            nave.Choque();
            nave.Decir("ASTRA: ¡Nos alcanzó un rayo! Fíjate en las esferas que parpadean: avisan dónde va a caer.");
        }
    }
}
