using UnityEngine;

// Armas de la ODYSSEY-01 (herramientas para desactivar maquinas abandonadas). CombateNivel las anade a la nave.
//   Clic izquierdo o F : disparar          1 / 2 / 3 o rueda del raton : cambiar de arma          R : pulso de hackeo
//   1 PULSOS    : rapida y precisa; se calienta y, si llega al tope, hay que esperar a que enfrie.
//   2 DISPERSOR : cinco disparos en abanico, corto alcance.
//   3 LANZA     : se mantiene pulsado para cargar y se suelta: rayo que atraviesa a todos los enemigos de la linea.
//   R HACKEO    : onda que aturde y abre los blindajes durante unos segundos (tarda en recargar).
// Ninguna gasta combustible. En 2.5D se dispara hacia donde apunta la nave; en 3D hacia delante.
// En los dos casos hay una ayuda de punteria suave hacia el enemigo mas cercano a la mira.
public class Armas : MonoBehaviour
{
    public static readonly string[] Nombres = { "PULSOS", "DISPERSOR", "LANZA" };
    public const float EsperaHack = 7f;

    public int Arma { get; private set; }
    public float Calor { get; private set; }
    public float Carga { get; private set; }
    public bool Sobrecalentada { get; private set; }
    public float HackListo => Mathf.Clamp01(1f - (hackEn - Time.time) / EsperaHack);
    public Enemigo Objetivo { get; private set; }
    public Vector3 PuntoMira { get; private set; }
    public float TiempoCambio { get; private set; } = -9f;
    public float TiempoDisparo { get; private set; } = -9f;
    public float TiempoHack { get; private set; } = -9f;
    public int Disparos { get; private set; }

    NaveColisiones nave;
    NaveControl control;
    Vector3 origen, dir = Vector3.forward;
    float prox, hackEn, proxRueda, proxAuto, enfriarDesde;
    Light fogonazo;
    float fogonazoBase;
    bool avisoCalor;

    void Awake()
    {
        nave = GetComponent<NaveColisiones>();
        control = GetComponent<NaveControl>();
    }

    void Start()
    {
        var n = CombateNivel.Actual;
        fogonazo = FabricaCombate.Luz(transform, Vector3.zero, n ? n.ColJugador : Color.white, 14f, 3f);
        fogonazo.name = "Fogonazo";
        fogonazoBase = fogonazo.intensity;
        fogonazo.intensity = 0f;
        PuntoMira = transform.position + transform.forward * 30f;
    }

    void Update()
    {
        var n = CombateNivel.Actual;
        if (!n || !nave) return;
        float dt = Time.deltaTime, t = Time.time;
        if (dt <= 0f) return;

        if (fogonazo) fogonazo.intensity = Mathf.MoveTowards(fogonazo.intensity, 0f, fogonazoBase * 9f * dt);
        if (t >= enfriarDesde) Calor = Mathf.MoveTowards(Calor, 0f, 0.45f * dt);
        if (Sobrecalentada && Calor <= 0.2f) Sobrecalentada = false;

        bool puede = control && control.Controlable && !nave.Terminado && !nave.YendoARecarga;
        if (!puede) { Carga = 0f; Objetivo = null; return; }

        Apuntar(n);
        if (n.Automatico) { Auto(n); return; }

        // Cambio de arma.
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) Cambiar(n, 0);
        if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) Cambiar(n, 1);
        if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) Cambiar(n, 2);
        float rueda = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(rueda) > 0.01f && Time.unscaledTime >= proxRueda)
        {
            proxRueda = Time.unscaledTime + 0.18f;
            Cambiar(n, (Arma + (rueda > 0f ? 1 : Nombres.Length - 1)) % Nombres.Length);
        }

        // Pulso de hackeo.
        if (Input.GetKeyDown(KeyCode.R) && t >= hackEn)
        {
            hackEn = t + EsperaHack;
            TiempoHack = t;
            int tocados = n.PulsoHackeo(transform.position, n.Plano ? 42f : 70f, 6f);
            if (tocados == 0) nave.Decir("ASTRA: Pulso de hackeo lanzado, pero no había ninguna máquina dentro del alcance. Acércate más.");
        }

        bool gatillo = Input.GetMouseButton(0) || Input.GetKey(KeyCode.F);
        switch (Arma)
        {
            case 0:
                if (gatillo && t >= prox && !Sobrecalentada)
                {
                    prox = t + 0.16f;
                    n.Disparar(false, origen, dir, n.Plano ? 55f : 150f, 8f, 0.35f, n.Plano ? 1.1f : 1.3f, n.Plano ? 0.8f : 1.2f);
                    Calentar(n, 0.07f);
                    Fogonazo(n, n.sDisparo, 0.3f);
                }
                break;
            case 1:
                if (gatillo && t >= prox && !Sobrecalentada)
                {
                    prox = t + 0.75f;
                    for (int i = 0; i < 5; i++)
                    {
                        Vector3 d;
                        if (n.Plano) d = Quaternion.AngleAxis((i - 2) * 7f, Vector3.forward) * dir;
                        else if (i == 0) d = dir;
                        else d = Quaternion.AngleAxis(i % 2 == 0 ? 4.5f : -4.5f, i <= 2 ? transform.up : transform.right) * dir;
                        n.Disparar(false, origen, d, n.Plano ? 46f : 120f, 6f, 0.4f, n.Plano ? 0.9f : 0.95f, n.Plano ? 0.65f : 1f);
                    }
                    Calentar(n, 0.28f);
                    Fogonazo(n, n.sDispersor, 0.45f);
                    SacudidaCamara.Sacudir(0.05f);
                }
                break;
            default:
                if (gatillo && !Sobrecalentada)
                    Carga = Mathf.MoveTowards(Carga, 1f, dt / 1.1f);
                else if (Carga > 0f)
                {
                    if (Carga >= 0.25f && !Sobrecalentada)
                    {
                        n.RayoJugador(origen, dir, n.Plano ? 70f : 220f, Mathf.Lerp(25f, 90f, Carga), Mathf.Lerp(0.5f, 1.3f, Carga) * (n.Plano ? 0.7f : 1f));
                        Calentar(n, 0.45f);
                        Fogonazo(n, n.sLanza, 0.55f);
                        SacudidaCamara.Sacudir(0.08f + 0.12f * Carga);
                    }
                    Carga = 0f;
                }
                break;
        }
    }

    void Cambiar(CombateNivel n, int arma)
    {
        if (arma == Arma) return;
        Arma = arma;
        Carga = 0f;
        TiempoCambio = Time.time;
        prox = Mathf.Max(prox, Time.time + 0.15f);
        n.Sonar(n.sCambio, 0.5f);
    }

    void Calentar(CombateNivel n, float cuanto)
    {
        Disparos++;
        TiempoDisparo = Time.time;
        enfriarDesde = Time.time + 0.35f;
        Calor = Mathf.Clamp01(Calor + cuanto);
        if (Calor >= 1f && !Sobrecalentada)
        {
            Sobrecalentada = true;
            n.Sonar(n.sCalor, 0.7f);
            if (!avisoCalor)
            {
                avisoCalor = true;
                nave.Decir("ASTRA: Armas sobrecalentadas. Suelta el gatillo unos segundos para que enfríen; disparar en ráfagas cortas lo evita.");
            }
        }
    }

    void Fogonazo(CombateNivel n, AudioClip clip, float volumen)
    {
        if (fogonazo)
        {
            fogonazo.color = n.ColJugador;
            fogonazo.transform.position = origen;
            fogonazo.intensity = fogonazoBase;
        }
        n.Sonar(clip, volumen);
    }

    float VelBala(CombateNivel n) => Arma == 2 ? 100000f : Arma == 1 ? (n.Plano ? 46f : 120f) : (n.Plano ? 55f : 150f);
    float Alcance(CombateNivel n) => Arma == 2 ? (n.Plano ? 70f : 220f) : Arma == 1 ? (n.Plano ? 40f : 110f) : (n.Plano ? 60f : 190f);

    // Direccion de disparo y ayuda de punteria.
    void Apuntar(CombateNivel n)
    {
        bool plano = n.Plano;
        Vector3 frente = plano ? transform.up : transform.forward;
        if (plano)
        {
            frente.z = 0f;
            if (frente.sqrMagnitude < 0.01f) frente = Vector3.right;
            frente.Normalize();
        }
        origen = transform.position + frente * (plano ? 1.9f : 2.6f);

        float cono = plano ? 20f : 8f, alcance = Alcance(n);
        Enemigo mejor = null;
        float aMejor = cono;
        for (int i = 0; i < Enemigo.Vivos.Count; i++)
        {
            var e = Enemigo.Vivos[i];
            if (!e || e.Muerto) continue;
            var p = e.PuntoMira - origen;
            if (plano) p.z = 0f;
            float d = p.magnitude;
            if (d > alcance || d < 0.5f) continue;
            // Los blancos grandes o cercanos son mas faciles de fijar.
            float a = Vector3.Angle(frente, p) - Mathf.Atan2(e.radio, d) * Mathf.Rad2Deg * 0.6f;
            if (a < aMejor) { aMejor = a; mejor = e; }
        }
        Objetivo = mejor;
        if (mejor)
        {
            var p = mejor.PuntoMira;
            float tiempoVuelo = Vector3.Distance(p, origen) / VelBala(n);
            p += Vector3.ClampMagnitude(mejor.Velocidad, 30f) * tiempoVuelo;
            var d = p - origen;
            if (plano) d.z = 0f;
            dir = d.sqrMagnitude > 0.001f ? d.normalized : frente;
            PuntoMira = p;
        }
        else
        {
            dir = frente;
            PuntoMira = origen + frente * (plano ? 14f : 60f);
        }
    }

    // Prueba automatica (-recorrido): dispara sola a la maquina mas cercana para ejercitar el sistema.
    void Auto(CombateNivel n)
    {
        if (Time.time < proxAuto) return;
        proxAuto = Time.time + 0.18f;
        Enemigo mejor = null;
        float dMejor = 260f * 260f;
        for (int i = 0; i < Enemigo.Vivos.Count; i++)
        {
            var e = Enemigo.Vivos[i];
            if (!e || e.Muerto || e is Jefe) continue;
            float d = (e.Centro - transform.position).sqrMagnitude;
            if (d < dMejor) { dMejor = d; mejor = e; }
        }
        if (!mejor || dMejor < 9f) return;
        var hacia = (mejor.Centro - transform.position).normalized;
        n.Disparar(false, transform.position + hacia * 2.6f, hacia, 220f, 8f, 0.6f, 1.4f, 1f);
        Disparos++;
        TiempoDisparo = Time.time;
    }
}
