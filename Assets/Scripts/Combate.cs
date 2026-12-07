using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Combate: la nave dispara (F, Ctrl izquierdo o clic izquierdo) y aparecen drones hostiles.
//  - Los drones siguen a la nave, le disparan y al final la embisten.
//  - Un disparo enemigo quema combustible; una embestida cuenta como choque (rubrica: -20%).
//  - Cada dron cae con 2 disparos y deja un poco de combustible.
// Se instala solo en cualquier escena que tenga una nave con NaveColisiones (los 8 planetas),
// asi no hay que regenerar las escenas. Todo se arma con primitivas en tiempo de ejecucion.
public class Combate : MonoBehaviour
{
    public const float DanoDisparo = 1f;        // combustible que quema un disparo enemigo
    public const float PremioDron = 0.5f;       // combustible que deja un dron destruido

    public static int Destruidos;
    public readonly List<DronEnemigo> drones = new();

    public NaveColisiones Nave { get; private set; }
    public Rigidbody Rb { get; private set; }
    public bool Es3D => Nave.Modo3D;
    // En 2.5D el origen de la nave esta en la base; en 3D, en el centro.
    public Vector3 Centro => Es3D ? transform.position : transform.TransformPoint(0, 1.6f, 0);
    public Vector3 Frente => Es3D ? transform.forward : transform.up;

    NaveControl control;
    AudioSource sonido;
    AudioClip laser;
    GUIStyle estilo;
    float sigDisparo, sigDron, ultimoAviso = -99f;
    bool avisado;
    int maxVivos;
    float intervalo;

    static bool suscrito;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Iniciar()
    {
        if (!suscrito) { suscrito = true; SceneManager.sceneLoaded += (_, _) => Instalar(); }
        Instalar();
    }

    static void Instalar()
    {
        // La prueba automatica (-recorrido) mueve la nave por codigo: sin drones para no alterarla.
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-recorrido") >= 0) return;
        var nave = FindFirstObjectByType<NaveColisiones>();
        if (nave && !nave.GetComponent<Combate>()) nave.gameObject.AddComponent<Combate>();
    }

    void Awake()
    {
        Nave = GetComponent<NaveColisiones>();
        control = GetComponent<NaveControl>();
        Rb = GetComponent<Rigidbody>();
        if (!(Retorno.Volviendo && Retorno.Escena == SceneManager.GetActiveScene().name)) Destruidos = 0;

        sonido = gameObject.AddComponent<AudioSource>();
        sonido.volume = 0.25f;
        laser = CrearLaser();
    }

    void Start()
    {
        // Mas planetas avanzados = mas drones y mas seguidos. Mercurio (tutorial) solo tiene uno a la vez.
        int n = Nave.numeroNivel;
        maxVivos = Es3D ? 3 : n <= 1 ? 1 : 2;
        intervalo = Mathf.Max(4f, 9f - n * 0.5f);
        sigDron = Time.time + 16f;
    }

    void Update()
    {
        if (Nave.Terminado || Nave.YendoARecarga || Time.timeScale == 0f) return;

        bool gatillo = Input.GetKey(KeyCode.F) || Input.GetKey(KeyCode.LeftControl) || Input.GetMouseButton(0);
        if (gatillo && control.Controlable && Time.time >= sigDisparo) Disparar();

        drones.RemoveAll(d => !d);
        if (Time.time >= sigDron && drones.Count < maxVivos)
        {
            sigDron = Time.time + intervalo;
            CrearDron();
        }
    }

    void Disparar()
    {
        sigDisparo = Time.time + 0.22f;
        Vector3 origen = Centro + Frente * 2.4f;
        // Ayuda de punteria: si hay un dron mas o menos al frente, el disparo lo persigue.
        Transform objetivo = null;
        float mejor = 25f, alcance = Es3D ? 130f : 45f;
        foreach (var d in drones)
        {
            if (!d) continue;
            Vector3 a = d.transform.position - origen;
            float ang = Vector3.Angle(Frente, a);
            if (a.magnitude < alcance && ang < mejor) { mejor = ang; objetivo = d.transform; }
        }
        Proyectil.Crear(this, origen, Frente, Es3D ? 90f : 30f, 1.6f, true, objetivo);
        sonido.pitch = Random.Range(0.92f, 1.08f);
        sonido.PlayOneShot(laser);
    }

    void CrearDron()
    {
        Vector3 offset = Es3D
            ? transform.forward * 70f + transform.right * Random.Range(-25f, 25f) + Vector3.up * Random.Range(-5f, 15f)
            : Nave.ModoFlappy
            ? new Vector3(28f, Random.Range(-2f, 4f), 0f)
            : new Vector3(Random.value < 0.5f ? -24f : 24f, Random.Range(2f, 7f), 0f);
        drones.Add(DronEnemigo.Crear(this, offset));
        if (!avisado)
        {
            avisado = true;
            Nave.Decir("ASTRA: ¡Drones hostiles! Dispara con F o clic izquierdo. Sus disparos queman combustible y si nos embisten cuenta como choque.");
        }
    }

    public void RecibirDisparo()
    {
        if (Nave.Terminado || Nave.YendoARecarga || Nave.Invulnerable) return;
        Nave.Consumir(DanoDisparo);
        AudioJuego.Efecto("sfx_choque", 0.4f);
        Destello(Centro, ColorEnemigo, 2.5f);
        if (Time.time - ultimoAviso > 10f)
        {
            ultimoAviso = Time.time;
            Nave.Decir($"ASTRA: ¡Nos dieron! El disparo quemó {DanoDisparo:0} de combustible. Derriba al dron con F o clic.");
        }
    }

    public void DronDestruido(DronEnemigo d)
    {
        drones.Remove(d);
        Destruidos++;
        Nave.Cargar(PremioDron);
        AudioJuego.Efecto("sfx_choque", 0.5f);
        AudioJuego.Efecto("sfx_combustible", 0.5f);
    }

    void OnGUI()
    {
        if (Nave.Terminado) return;
        float k = Screen.height / 1080f;
        estilo ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
        estilo.fontSize = Mathf.RoundToInt((EstadoMision.TextoGrande ? 28f : 22f) * k);
        string texto = $"DRONES DERRIBADOS  {Destruidos}     F / Clic: disparar";
        var r = new Rect(34 * k, 292 * k, 900 * k, 44 * k);
        estilo.normal.textColor = new Color(0, 0, 0, 0.8f);
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), texto, estilo);
        estilo.normal.textColor = Color.white;
        GUI.Label(r, texto, estilo);
    }

    // ---------- Utilidades visuales (sin assets: primitivas y un shader sin luz) ----------

    public static readonly Color ColorJugador = new(0.55f, 0.95f, 1f);
    public static readonly Color ColorEnemigo = new(1f, 0.25f, 0.4f);

    static Shader sombreador;
    static readonly Dictionary<Color, Material> materiales = new();

    public static Material NuevoMaterial(Color c)
    {
        if (!sombreador) sombreador = Shader.Find("Sprites/Default");
        if (!sombreador) sombreador = Shader.Find("Standard");
        return new Material(sombreador) { color = c };
    }

    public static Material Mat(Color c)
    {
        if (!materiales.TryGetValue(c, out var m) || !m) materiales[c] = m = NuevoMaterial(c);
        return m;
    }

    public static GameObject Pieza(PrimitiveType tipo, Transform padre, Vector3 pos, Vector3 escala, Color c)
    {
        var g = GameObject.CreatePrimitive(tipo);
        var col = g.GetComponent<Collider>();
        col.enabled = false; Destroy(col);          // el combate se resuelve por distancia, sin fisica
        g.transform.SetParent(padre, false);
        g.transform.localPosition = pos; g.transform.localScale = escala;
        var r = g.GetComponent<Renderer>();
        r.sharedMaterial = Mat(c);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return g;
    }

    public static void Destello(Vector3 pos, Color c, float tam)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        g.name = "Destello";
        var col = g.GetComponent<Collider>();
        col.enabled = false; Destroy(col);
        g.transform.position = pos;
        var r = g.GetComponent<Renderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        g.AddComponent<DestelloFx>().Iniciar(r, c, tam);
    }

    // Sonido del laser generado por codigo: un silbido corto que baja de tono.
    static AudioClip CrearLaser()
    {
        const int hz = 22050;
        int n = (int)(hz * 0.13f);
        var datos = new float[n];
        float fase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            fase += 2f * Mathf.PI * Mathf.Lerp(1500f, 380f, t) / hz;
            datos[i] = Mathf.Sign(Mathf.Sin(fase)) * 0.35f * (1f - t) * (1f - t) + Mathf.Sin(fase) * 0.4f * (1f - t);
        }
        var clip = AudioClip.Create("laser", n, 1, hz, false);
        clip.SetData(datos, 0);
        return clip;
    }
}

// Dron hostil: se mantiene delante de la nave, se acerca poco a poco, dispara y al final embiste.
public class DronEnemigo : MonoBehaviour
{
    public float radio = 1.2f;

    Combate c;
    Vector3 offset;
    Transform aro;
    Renderer ojo;
    int vida = 2;
    float sigTiro, fase, golpeHasta;

    public static DronEnemigo Crear(Combate c, Vector3 offset)
    {
        var g = new GameObject("Dron hostil");
        float e = c.Es3D ? 2.4f : 1.3f;
        g.transform.position = c.Centro + offset * 1.35f;
        g.transform.localScale = Vector3.one * e;
        var d = g.AddComponent<DronEnemigo>();
        d.c = c; d.offset = offset; d.radio = 0.9f * e;
        d.fase = Random.value * 10f;
        d.sigTiro = Time.time + Random.Range(2f, 3.5f);

        Combate.Pieza(PrimitiveType.Sphere, g.transform, Vector3.zero, Vector3.one * 1.1f, new Color(0.22f, 0.1f, 0.3f));
        d.aro = Combate.Pieza(PrimitiveType.Cylinder, g.transform, Vector3.zero, new Vector3(1.9f, 0.06f, 1.9f), new Color(0.55f, 0.55f, 0.65f)).transform;
        d.ojo = Combate.Pieza(PrimitiveType.Sphere, g.transform, new Vector3(0, 0, 0.42f), Vector3.one * 0.5f, Combate.ColorEnemigo).GetComponent<Renderer>();
        // Dos "antenas" en cruz: silueta distinta a rocas y meteoritos (el color no es la unica pista).
        Combate.Pieza(PrimitiveType.Cube, g.transform, Vector3.zero, new Vector3(0.12f, 2.1f, 0.12f), Combate.ColorEnemigo);
        Combate.Pieza(PrimitiveType.Cube, g.transform, Vector3.zero, new Vector3(2.1f, 0.12f, 0.12f), Combate.ColorEnemigo);
        return d;
    }

    void Update()
    {
        if (!c) { Destroy(gameObject); return; }
        var nave = c.Nave;
        if (nave.Terminado || nave.YendoARecarga) return;
        float dt = Time.deltaTime;
        bool d3 = c.Es3D;

        // Se acerca cada vez mas hasta embestir.
        offset = Vector3.MoveTowards(offset, Vector3.zero, (d3 ? 5f : 2f) * dt);
        Vector3 vaiven = Vector3.up * Mathf.Sin(Time.time * 1.7f + fase) * (d3 ? 3f : 1.5f) * Mathf.Clamp01(offset.magnitude / 6f);
        Vector3 destino = c.Centro + offset + vaiven;
        var p = Vector3.MoveTowards(transform.position, destino, (d3 ? 38f : 15f) * dt);
        if (!d3) p.z = c.Centro.z;
        transform.position = p;

        Vector3 hacia = c.Centro - p;
        float dist = hacia.magnitude;
        if (dist > 0.01f) transform.rotation = Quaternion.LookRotation(hacia);
        aro.Rotate(0, 220f * dt, 0, Space.Self);
        ojo.sharedMaterial = Combate.Mat(Time.time < golpeHasta ? Color.white : Combate.ColorEnemigo);

        if (dist < radio + (d3 ? 1.6f : 1.1f))
        {
            nave.Choque();
            Combate.Destello(p, Combate.ColorEnemigo, radio * 4f);
            c.drones.Remove(this);
            Destroy(gameObject);
            return;
        }

        if (Time.time >= sigTiro && dist > 6f && dist < (d3 ? 75f : 32f))
        {
            sigTiro = Time.time + Random.Range(2.4f, 3.8f);
            float vel = d3 ? 45f : 13f;
            // En 3D apunta un poco por delante de la nave; girar o frenar basta para esquivarlo.
            Vector3 blanco = c.Centro + (d3 ? c.Rb.linearVelocity * (dist / vel) * 0.6f : Vector3.zero);
            Proyectil.Crear(c, p + hacia / dist * radio, (blanco - p).normalized, vel, d3 ? 3f : 4f, false, null);
        }
    }

    public void Recibir()
    {
        golpeHasta = Time.time + 0.12f;
        if (--vida > 0) { Combate.Destello(transform.position, Color.white, radio * 1.5f); return; }
        Combate.Destello(transform.position, Combate.ColorEnemigo, radio * 5f);
        c.DronDestruido(this);
        Destroy(gameObject);
    }
}

// Disparo. Los de la nave son capsulas celestes alargadas; los enemigos, cubos rosados que giran.
// No usa fisica: mira la distancia al blanco y un rayo contra el escenario.
public class Proyectil : MonoBehaviour
{
    Combate c;
    Vector3 dir;
    float vel, vida;
    bool delJugador;
    Transform objetivo, forma;

    public static void Crear(Combate c, Vector3 pos, Vector3 dir, float vel, float vida, bool delJugador, Transform objetivo)
    {
        var g = new GameObject(delJugador ? "Disparo" : "Disparo enemigo");
        g.transform.position = pos;
        var p = g.AddComponent<Proyectil>();
        p.c = c; p.dir = dir.normalized; p.vel = vel; p.vida = vida; p.delJugador = delJugador; p.objetivo = objetivo;
        float e = c.Es3D ? 1.8f : 1f;
        p.forma = delJugador
            ? Combate.Pieza(PrimitiveType.Capsule, g.transform, Vector3.zero, new Vector3(0.22f, 0.7f, 0.22f) * e, Combate.ColorJugador).transform
            : Combate.Pieza(PrimitiveType.Cube, g.transform, Vector3.zero, Vector3.one * 0.5f * e, Combate.ColorEnemigo).transform;
        if (delJugador) p.forma.localRotation = Quaternion.Euler(90, 0, 0);   // la capsula apunta hacia adelante
        g.transform.rotation = Quaternion.LookRotation(p.dir);
    }

    void Update()
    {
        if (!c) { Destroy(gameObject); return; }
        float dt = Time.deltaTime;
        if ((vida -= dt) <= 0f) { Destroy(gameObject); return; }

        Vector3 pos = transform.position;
        if (objetivo) dir = Vector3.RotateTowards(dir, (objetivo.position - pos).normalized, 200f * Mathf.Deg2Rad * dt, 0f);
        float paso = vel * dt;

        // Las rocas y el suelo detienen los disparos (el collider de la propia nave no cuenta).
        if (Physics.Raycast(pos, dir, out var h, paso, ~0, QueryTriggerInteraction.Ignore) && h.rigidbody != c.Rb)
        {
            Combate.Destello(h.point, delJugador ? Combate.ColorJugador : Combate.ColorEnemigo, 0.8f);
            Destroy(gameObject);
            return;
        }

        pos += dir * paso;
        transform.position = pos;
        transform.rotation = Quaternion.LookRotation(dir);
        if (!delJugador) forma.Rotate(300f * dt, 200f * dt, 0);

        if (delJugador)
        {
            foreach (var d in c.drones)
            {
                if (!d || Vector3.Distance(pos, d.transform.position) > d.radio + (c.Es3D ? 1.5f : 0.6f)) continue;
                d.Recibir();
                Destroy(gameObject);
                return;
            }
        }
        else if (Vector3.Distance(pos, c.Centro) < 1.7f)
        {
            c.RecibirDisparo();
            Destroy(gameObject);
        }
    }
}

// Esfera que crece y se desvanece (impactos y explosiones).
public class DestelloFx : MonoBehaviour
{
    Material mat;
    Color color;
    float tam, t;
    const float Duracion = 0.28f;

    public void Iniciar(Renderer r, Color c, float tamFinal)
    {
        color = c; tam = tamFinal;
        r.sharedMaterial = mat = Combate.NuevoMaterial(c);
        transform.localScale = Vector3.one * tam * 0.2f;
    }

    void Update()
    {
        t += Time.deltaTime / Duracion;
        if (t >= 1f) { Destroy(gameObject); return; }
        transform.localScale = Vector3.one * tam * Mathf.Lerp(0.2f, 1f, t);
        mat.color = new Color(color.r, color.g, color.b, 1f - t);
    }

    void OnDestroy() { if (mat) Destroy(mat); }
}
