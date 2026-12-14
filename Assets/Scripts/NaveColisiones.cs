using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Reglas del nivel. Tags:
//  ColisionSegura (plataforma de despegue, limites), Aterrizaje (plataforma de llegada, nivel clasico),
//  Meta (anillo de llegada, niveles flappy), Combustible y Muestra (triggers que se recogen),
//  cualquier otro = obstaculo.
// Si la nave se queda sin combustible viaja a la Estacion de recarga y luego vuelve al mismo punto.
public class NaveColisiones : MonoBehaviour
{
    [Header("Nivel")]
    public int numeroNivel = 1;
    public string nombrePlaneta = "Mercurio";
    public int muestrasNecesarias = 3;
    public float consumoPorSegundo = 0.25f;
    public float recargaCombustible = 3f;
    public string siguienteEscena = "";
    public float xInicio = 0f, xMeta = 130f;   // para la barra de progreso y la vuelta extra (2.5D)
    [Tooltip("Mecanica especial del planeta, ASTRA la explica al empezar")]
    [TextArea] public string mecanica = "";

    [Header("Mapa abierto (3D)")]
    public Vector3 centroMapa;
    public float radioMapa = 230f, alturaMaxima = 130f, alturaMinima = -1000f;

    [Header("ASTRA")]
    [TextArea] public string[] datosPlaneta =
    {
        "Mercurio es el planeta más cercano al Sol y el más pequeño del sistema solar.",
        "Casi no tiene atmósfera: de día llega a 430 °C y de noche baja a -180 °C.",
        "Un año en Mercurio dura solo 88 días terrestres. Su gravedad es el 38% de la de la Tierra.",
    };
    [TextArea] public string mensajeVictoria = "";

    public float Combustible { get; private set; }
    public float CombustibleInicial { get; private set; }
    public int Muestras { get; private set; }
    public int Choques { get; private set; }
    public float Puntaje => EstadoMision.Puntaje;
    public string MensajeAstra { get; private set; }
    public float TiempoMensaje { get; private set; }
    public bool Terminado { get; private set; }
    public bool Gano { get; private set; }
    public bool YendoARecarga { get; private set; }
    public bool ModoFlappy => control && control.modo == ModoNave.Flappy;
    public bool Modo3D => control && control.modo == ModoNave.Libre3D;
    public float Progreso => Modo3D
        ? (Terminado && Gano ? 1f : 0.9f * Muestras / Mathf.Max(1, muestrasNecesarias))
        : Mathf.Clamp01((transform.position.x - xInicio) / Mathf.Max(1f, xMeta - xInicio));

    public event System.Action AlTerminar;

    NaveControl control;
    Rigidbody rb;
    float invulnerableHasta, puntajeAlIniciar, avisoLimite = -99f;
    bool despego;
    readonly List<string> recogidos = new();

    void Awake()
    {
        control = GetComponent<NaveControl>();
        rb = GetComponent<Rigidbody>();
    }

    void Start()
    {
        string escena = SceneManager.GetActiveScene().name;
        if (Retorno.Volviendo && Retorno.Escena == escena) Restaurar();
        else
        {
            Retorno.Limpiar();
            puntajeAlIniciar = EstadoMision.Puntaje;
            CombustibleInicial = Combustible = EstadoMision.CombustibleBase + EstadoMision.CombustibleAcumulado;
            Decir(Modo3D
                ? $"ASTRA: Bienvenido a {nombrePlaneta}. W/S suben y bajan la nariz, A/D giran, Space es turbo. Sigue el indicador: {muestrasNecesarias} muestras y luego el anillo de llegada."
                : ModoFlappy
                ? $"ASTRA: Bienvenido a {nombrePlaneta}. Pulsa Space para subir y S para bajar. Recoge {muestrasNecesarias} muestras y cruza el anillo de llegada."
                : $"ASTRA: Bienvenido a {nombrePlaneta}. Recoge {muestrasNecesarias} muestras y aterriza en la plataforma de llegada.");
            if (!string.IsNullOrEmpty(mecanica)) Invoke(nameof(AvisoMecanica), 8f);
        }
    }

    void AvisoMecanica() { if (!Terminado && !YendoARecarga) Decir("ASTRA: " + mecanica); }

    void Restaurar()
    {
        Retorno.Volviendo = Retorno.Pendiente = false;
        puntajeAlIniciar = Retorno.PuntajeAlIniciar;
        Choques = Retorno.Choques;
        Muestras = Retorno.Muestras;
        recogidos.AddRange(Retorno.Recogidos);
        var raiz = GameObject.Find("Recolectables");
        if (raiz)
            foreach (var nombre in Retorno.Recogidos)
            {
                var t = raiz.transform.Find(nombre);
                if (t) Destroy(t.gameObject);
            }
        Combustible = Retorno.CombustibleTraido;
        CombustibleInicial = Mathf.Max(Retorno.CombustibleInicial, Combustible);
        transform.position = rb.position = Retorno.Posicion;
        if (Modo3D) control.Orientar(Retorno.Yaw, 0f);
        else if (!ModoFlappy) transform.rotation = rb.rotation = Quaternion.identity;
        despego = true;
        invulnerableHasta = Time.time + 2.5f;
        Decir($"ASTRA: Tanque recargado con {Combustible:0.0} de combustible. ¡Seguimos donde nos quedamos!");
    }

    void Update()
    {
        if (Terminado || YendoARecarga) return;
        // El combustible baja con el tiempo desde que la nave despega.
        if (!despego && (rb.linearVelocity.sqrMagnitude > 0.5f || ModoFlappy)) despego = true;
        if (despego) Consumir(consumoPorSegundo * Time.deltaTime);

        if (Combustible <= 0f && !(EnAterrizaje() && Muestras >= muestrasNecesarias))
            StartCoroutine(IrARecarga());
        if (!Modo3D && transform.position.y < -30f)
            Fin(false, "ASTRA: Perdimos la nave. Reintentemos la misión.");
        if (Modo3D) VigilarLimites();
    }

    // Mapa abierto 3D: si la nave se aleja demasiado, ASTRA la empuja de vuelta hacia la zona de la mision.
    void VigilarLimites()
    {
        if (FueraDelMapa() && Time.time - avisoLimite > 6f)
        {
            avisoLimite = Time.time;
            Decir("ASTRA: Nos salimos de la zona de la misión. Te devuelvo al área de exploración.");
        }
    }

    bool FueraDelMapa()
    {
        var p = transform.position;
        return Vector3.Distance(p, new Vector3(centroMapa.x, p.y, centroMapa.z)) > radioMapa || p.y > alturaMaxima || p.y < alturaMinima;
    }

    void FixedUpdate()
    {
        if (Modo3D && !Terminado && !YendoARecarga && FueraDelMapa())
            control.AgregarEmpuje((centroMapa + Vector3.up * (alturaMaxima * 0.4f) - transform.position).normalized * 30f);
    }

    public void Consumir(float cantidad) => Combustible = Mathf.Max(0f, Combustible - cantidad);

    IEnumerator IrARecarga()
    {
        YendoARecarga = true;
        control.Controlable = false;
        Retorno.Pendiente = true;
        Retorno.Volviendo = false;
        Retorno.Escena = SceneManager.GetActiveScene().name;
        Retorno.Posicion = rb.position;
        Retorno.Yaw = control.Yaw;
        Retorno.Choques = Choques;
        Retorno.Muestras = Muestras;
        Retorno.PuntajeAlIniciar = puntajeAlIniciar;
        Retorno.CombustibleInicial = CombustibleInicial;
        Retorno.Recogidos.Clear();
        foreach (var r in recogidos) Retorno.Recogidos.Add(r);
        rb.isKinematic = true; // la nave queda flotando mientras llega la ayuda
        Decir("ASTRA: ¡Tanque vacío! Activando el salto a la Estación de recarga. Recoge todo el combustible que puedas.");
        AudioJuego.Efecto("sfx_combustible", 0.6f);
        yield return new WaitForSecondsRealtime(2.5f);
        SceneManager.LoadScene(EstadoMision.EscenaRecarga);
    }

    public void Decir(string texto) { MensajeAstra = texto; TiempoMensaje = Time.time; }

    void OnTriggerEnter(Collider c)
    {
        if (Terminado || YendoARecarga) return;
        if (c.CompareTag("Combustible"))
        {
            Combustible += recargaCombustible;
            CombustibleInicial = Mathf.Max(CombustibleInicial, Combustible);
            AudioJuego.Efecto("sfx_combustible");
            Decir($"ASTRA: +{recargaCombustible:0} de combustible.");
            recogidos.Add(c.name);
            Destroy(c.gameObject);
        }
        else if (c.CompareTag("Muestra"))
        {
            string dato = datosPlaneta.Length > 0 ? datosPlaneta[Muestras % datosPlaneta.Length] : "";
            Muestras++;
            AudioJuego.Efecto("sfx_muestra");
            Decir($"ASTRA: Muestra {Muestras}/{muestrasNecesarias}. {dato}");
            recogidos.Add(c.name);
            Destroy(c.gameObject);
            if (Muestras == muestrasNecesarias) Invoke(nameof(AvisoAterrizar), 5f);
        }
        else if (c.CompareTag("Meta"))
        {
            if (Muestras >= muestrasNecesarias && LlegadaBloqueada)
            {
                if (!Modo3D) StartCoroutine(VueltaExtra("ASTRA: " + motivoBloqueo + " Damos otra vuelta para intentarlo de nuevo."));
                else if (Time.time - avisoLimite > 4f) { avisoLimite = Time.time; Decir("ASTRA: " + motivoBloqueo); }
            }
            else if (Muestras >= muestrasNecesarias)
                Fin(true, string.IsNullOrEmpty(mensajeVictoria)
                    ? $"ASTRA: ¡Lo logramos! Las muestras de {nombrePlaneta} ya van camino a la Tierra."
                    : mensajeVictoria);
            else if (Modo3D)
            {
                if (Time.time - avisoLimite > 4f) { avisoLimite = Time.time; Decir($"ASTRA: Faltan muestras ({Muestras}/{muestrasNecesarias}). Sigue el indicador para encontrarlas."); }
            }
            else
                StartCoroutine(VueltaExtra());
        }
    }

    // Cruzar el anillo sin todas las muestras: la nave da otra vuelta desde el inicio (lo recogido se conserva).
    IEnumerator VueltaExtra(string mensaje = null)
    {
        Decir(mensaje ?? $"ASTRA: Faltan muestras ({Muestras}/{muestrasNecesarias}). Damos otra vuelta al planeta para buscarlas.");
        invulnerableHasta = Time.time + 3f;
        yield return new WaitForFixedUpdate();
        var p = rb.position; p.x = xInicio + 2f;
        rb.position = transform.position = p;
    }

    void AvisoAterrizar()
    {
        if (!Terminado) Decir(Modo3D
            ? "ASTRA: ¡Tenemos todas las muestras! El indicador ahora marca el anillo de regreso."
            : ModoFlappy
            ? "ASTRA: ¡Tenemos todas las muestras! Cruza el anillo de llegada al final del recorrido."
            : "ASTRA: ¡Tenemos todas las muestras! Aterriza en la plataforma de llegada.");
    }

    void OnCollisionEnter(Collision c)
    {
        if (Terminado || YendoARecarga) return;
        switch (c.gameObject.tag)
        {
            case "ColisionSegura":
                break;
            case "Aterrizaje":
                if (Muestras < muestrasNecesarias)
                    Decir($"ASTRA: Faltan muestras ({Muestras}/{muestrasNecesarias}). No podemos aterrizar todavía.");
                else if (LlegadaBloqueada)
                    Decir("ASTRA: " + motivoBloqueo);
                break;
            default:
                var normal = c.contactCount > 0 ? c.GetContact(0).normal : Vector3.up;
                bool golpeReal = !Invulnerable;
                Choque();
                if (Modo3D)
                {
                    control.Rebotar(normal);
                    if (c.gameObject.name != "Suelo") StartCoroutine(Atravesar(c.collider, false));
                }
                else if (ModoFlappy)
                {
                    // Desde arriba (suelo, techo de una roca) rebota; de frente la atraviesa tras el impacto.
                    if (Mathf.Abs(normal.y) > 0.6f || c.gameObject.name == "Suelo") control.Rebotar(normal);
                    else StartCoroutine(Atravesar(c.collider, golpeReal));
                }
                break;
        }
    }

    IEnumerator Atravesar(Collider otro, bool rebote)
    {
        var mio = GetComponent<Collider>();
        Physics.IgnoreCollision(mio, otro, true);
        if (rebote) control.Rebotar(Vector3.up);
        yield return new WaitForSeconds(1.5f);
        if (otro && mio) Physics.IgnoreCollision(mio, otro, false);
    }

    void OnCollisionStay(Collision c)
    {
        // Aterrizaje valido: sobre la plataforma de llegada, casi quieta y derecha.
        if (Terminado || YendoARecarga || !c.gameObject.CompareTag("Aterrizaje") || Muestras < muestrasNecesarias || LlegadaBloqueada) return;
        if (rb.linearVelocity.magnitude < 0.6f && Vector3.Angle(transform.up, Vector3.up) < 25f)
            Fin(true, string.IsNullOrEmpty(mensajeVictoria)
                ? $"ASTRA: ¡Aterrizaje perfecto! Las muestras de {nombrePlaneta} ya van camino a la Tierra."
                : mensajeVictoria);
    }

    public void Choque()
    {
        if (Terminado || Time.time < invulnerableHasta) return;
        invulnerableHasta = Time.time + 1.2f;
        Choques++;
        EstadoMision.Puntaje -= EstadoMision.PenalizacionChoque;
        AudioJuego.Efecto("sfx_choque");
        if (Choques >= EstadoMision.ChoquesMaximos || EstadoMision.Puntaje <= 0f)
            Fin(false, "ASTRA: Daños críticos en la nave tras 5 impactos. Misión fallida.");
        else
            Decir($"ASTRA: ¡Impacto! Puntaje {EstadoMision.Puntaje:0}%. Quedan {EstadoMision.ChoquesMaximos - Choques} choques antes de perder la nave.");
    }

    public bool Invulnerable => Time.time < invulnerableHasta;

    // Combate: mientras el jefe del planeta siga activo, la llegada (anillo o plataforma) esta bloqueada.
    public bool LlegadaBloqueada { get; private set; }
    string motivoBloqueo = "";
    public void BloquearLlegada(string motivo) { LlegadaBloqueada = true; motivoBloqueo = motivo; }
    public void DesbloquearLlegada() => LlegadaBloqueada = false;
    // Combustible reciclado de las maquinas desactivadas.
    public void Recargar(float cantidad) { Combustible += cantidad; CombustibleInicial = Mathf.Max(CombustibleInicial, Combustible); }
    public void HacerInvulnerable(float segundos) => invulnerableHasta = Mathf.Max(invulnerableHasta, Time.time + segundos);

    bool EnAterrizaje() => Physics.Raycast(transform.position, Vector3.down, out var h, 3f) && h.collider.CompareTag("Aterrizaje");

    void Fin(bool gano, string mensaje)
    {
        if (Terminado) return;
        Terminado = true;
        Gano = gano;
        if (gano) EstadoMision.Completar(numeroNivel);
        control.Controlable = false;
        Decir(mensaje);
        Retorno.Limpiar();
        if (gano) EstadoMision.CombustibleAcumulado = Combustible; // el sobrante pasa al siguiente nivel
        AudioJuego.Efecto(gano ? "sfx_aterrizaje" : "sfx_choque");
        AudioJuego.Musica(gano ? "musica_victoria" : "musica_derrota", false);
        if (ModoFlappy && gano) StartCoroutine(Planear());
        AlTerminar?.Invoke();
    }

    // Al ganar en modo flappy la nave se detiene suavemente en vez de caer.
    IEnumerator Planear()
    {
        rb.useGravity = false;
        while (rb.linearVelocity.sqrMagnitude > 0.01f)
        {
            rb.linearVelocity = Vector3.MoveTowards(rb.linearVelocity, Vector3.zero, 12f * Time.deltaTime);
            yield return null;
        }
    }

    public void Reintentar()
    {
        Time.timeScale = 1f;
        Retorno.Limpiar();
        EstadoMision.Puntaje = puntajeAlIniciar;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void Continuar()
    {
        Time.timeScale = 1f;
        // Tras cada planeta se vuelve a la Base orbital, donde se abre el portal del siguiente.
        if (!string.IsNullOrEmpty(siguienteEscena) && Application.CanStreamedLevelBeLoaded(EstadoMision.EscenaBase))
            SceneManager.LoadScene(EstadoMision.EscenaBase);
        else if (!string.IsNullOrEmpty(siguienteEscena) && Application.CanStreamedLevelBeLoaded(siguienteEscena))
            SceneManager.LoadScene(siguienteEscena);
        else
            SceneManager.LoadScene("Menu");
    }
}
