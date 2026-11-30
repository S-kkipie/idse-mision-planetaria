using UnityEngine;
using UnityEngine.SceneManagement;

// Reglas del nivel. Tags:
//  ColisionSegura (plataforma de despegue y suelo), Aterrizaje (plataforma de llegada),
//  Combustible y Muestra (triggers que se recogen), cualquier otro = obstaculo.
public class NaveColisiones : MonoBehaviour
{
    [Header("Nivel")]
    public string nombrePlaneta = "Mercurio";
    public int muestrasNecesarias = 3;
    public float consumoPorSegundo = 0.25f;
    public float recargaCombustible = 3f;
    public string siguienteEscena = "";

    [Header("ASTRA")]
    [TextArea] public string[] datosPlaneta =
    {
        "Mercurio es el planeta más cercano al Sol y el más pequeño del sistema solar.",
        "Casi no tiene atmósfera: de día llega a 430 °C y de noche baja a -180 °C.",
        "Un año en Mercurio dura solo 88 días terrestres. Su gravedad es el 38% de la de la Tierra.",
    };

    public float Combustible { get; private set; }
    public float CombustibleInicial { get; private set; }
    public int Muestras { get; private set; }
    public int Choques { get; private set; }
    public float Puntaje => EstadoMision.Puntaje;
    public string MensajeAstra { get; private set; }
    public float TiempoMensaje { get; private set; }
    public bool Terminado { get; private set; }
    public bool Gano { get; private set; }

    public event System.Action AlTerminar;

    NaveControl control;
    Rigidbody rb;
    float invulnerableHasta, puntajeAlIniciar;
    bool despego;

    void Start()
    {
        control = GetComponent<NaveControl>();
        rb = GetComponent<Rigidbody>();
        puntajeAlIniciar = EstadoMision.Puntaje;
        CombustibleInicial = Combustible = EstadoMision.CombustibleBase + EstadoMision.CombustibleAcumulado;
        Decir($"ASTRA: Bienvenido a {nombrePlaneta}. Recoge {muestrasNecesarias} muestras y aterriza en la plataforma verde.");
    }

    void Update()
    {
        if (Terminado) return;
        // El combustible baja con el tiempo desde que la nave despega.
        if (!despego && rb.linearVelocity.sqrMagnitude > 0.5f) despego = true;
        if (despego) Combustible = Mathf.Max(0f, Combustible - consumoPorSegundo * Time.deltaTime);

        if (Combustible <= 0f && rb.linearVelocity.sqrMagnitude < 0.05f && !EnAterrizaje())
            Fin(false, "ASTRA: Nos quedamos sin combustible. La misión no pudo completarse.");
        if (transform.position.y < -30f)
            Fin(false, "ASTRA: Perdimos la nave. Reintentemos la misión.");
    }

    public void Decir(string texto) { MensajeAstra = texto; TiempoMensaje = Time.time; }

    void OnTriggerEnter(Collider c)
    {
        if (Terminado) return;
        if (c.CompareTag("Combustible"))
        {
            Combustible += recargaCombustible;
            AudioJuego.Efecto("sfx_combustible");
            Decir($"ASTRA: +{recargaCombustible:0} de combustible.");
            Destroy(c.gameObject);
        }
        else if (c.CompareTag("Muestra"))
        {
            string dato = datosPlaneta.Length > 0 ? datosPlaneta[Muestras % datosPlaneta.Length] : "";
            Muestras++;
            AudioJuego.Efecto("sfx_muestra");
            Decir($"ASTRA: Muestra {Muestras}/{muestrasNecesarias}. {dato}");
            Destroy(c.gameObject);
            if (Muestras == muestrasNecesarias) Invoke(nameof(AvisoAterrizar), 4f);
        }
    }

    void AvisoAterrizar()
    {
        if (!Terminado) Decir("ASTRA: ¡Tenemos todas las muestras! Aterriza en la plataforma verde.");
    }

    void OnCollisionEnter(Collision c)
    {
        if (Terminado) return;
        switch (c.gameObject.tag)
        {
            case "ColisionSegura":
                break;
            case "Aterrizaje":
                if (Muestras < muestrasNecesarias)
                    Decir($"ASTRA: Faltan muestras ({Muestras}/{muestrasNecesarias}). No podemos aterrizar todavía.");
                break;
            default:
                Choque();
                break;
        }
    }

    void OnCollisionStay(Collision c)
    {
        // Aterrizaje valido: sobre la plataforma de llegada, casi quieta y derecha.
        if (Terminado || !c.gameObject.CompareTag("Aterrizaje") || Muestras < muestrasNecesarias) return;
        if (rb.linearVelocity.magnitude < 0.6f && Vector3.Angle(transform.up, Vector3.up) < 25f)
            Fin(true, $"ASTRA: ¡Aterrizaje perfecto! Las muestras de {nombrePlaneta} ya van camino a la Tierra.");
    }

    void Choque()
    {
        if (Time.time < invulnerableHasta) return;
        invulnerableHasta = Time.time + 1.2f;
        Choques++;
        EstadoMision.Puntaje -= EstadoMision.PenalizacionChoque;
        AudioJuego.Efecto("sfx_choque");
        if (Choques >= EstadoMision.ChoquesMaximos || EstadoMision.Puntaje <= 0f)
            Fin(false, "ASTRA: Daños críticos en la nave tras 5 impactos. Misión fallida.");
        else
            Decir($"ASTRA: ¡Impacto! Puntaje {EstadoMision.Puntaje:0}%. Quedan {EstadoMision.ChoquesMaximos - Choques} choques antes de perder la nave.");
    }

    bool EnAterrizaje() => Physics.Raycast(transform.position, Vector3.down, out var h, 3f) && h.collider.CompareTag("Aterrizaje");

    void Fin(bool gano, string mensaje)
    {
        Terminado = true;
        Gano = gano;
        control.Controlable = false;
        Decir(mensaje);
        if (gano) EstadoMision.CombustibleAcumulado = Combustible; // el sobrante pasa al siguiente nivel
        AudioJuego.Efecto(gano ? "sfx_aterrizaje" : "sfx_choque");
        AudioJuego.Musica(gano ? "musica_victoria" : "musica_derrota", false);
        AlTerminar?.Invoke();
    }

    public void Reintentar()
    {
        EstadoMision.Puntaje = puntajeAlIniciar;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void Continuar()
    {
        if (!string.IsNullOrEmpty(siguienteEscena) && Application.CanStreamedLevelBeLoaded(siguienteEscena))
            SceneManager.LoadScene(siguienteEscena);
        else
            SceneManager.LoadScene("Menu");
    }
}
