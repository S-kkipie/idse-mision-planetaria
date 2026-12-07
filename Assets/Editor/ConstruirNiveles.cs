using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Genera las 8 escenas de nivel y la Estacion de recarga.
// Todos son de vuelo libre en 3D, con camara en tercera persona; se entra a ellos desde la Base orbital.
//  1 Mercurio  3D: crateres y rocas estaticas, base cientifica (tutorial)
//  2 Venus     3D: mar de lava, volcanes, geiseres y nubes de acido
//  3 Marte     3D vuelo libre: tormentas de polvo y lluvia de meteoritos
//  4 Jupiter   3D: remolinos que atraen, rayos, fragmentos de tormenta en movimiento
//  5 Saturno   3D: dentro de los anillos, cinturones de hielo que giran
//  6 Urano     3D: gravedad de lado (eje inclinado), bloques de hielo y corrientes
//  7 Neptuno   3D: vientos supersonicos con rafagas, Gran Mancha Oscura
//  8 Tierra    3D: reentrada entre basura espacial y llegada a la base
public static class ConstruirNiveles
{
    public static readonly string[] Escenas =
    {
        "Nivel1_Mercurio", "Nivel2_Venus", "Nivel3_Marte", "Nivel4_Jupiter",
        "Nivel5_Saturno", "Nivel6_Urano", "Nivel7_Neptuno", "Nivel8_Tierra",
    };
    public static string Ruta(string escena) => $"Assets/Scenes/{escena}.unity";

    [MenuItem("Mision Planetaria/Regenerar todos los niveles")]
    public static void ConstruirTodo()
    {
        Kit.PrepararAssets();
        Mercurio(); Venus(); Marte(); Jupiter(); Saturno(); Urano(); Neptuno(); Tierra(); Recarga(); BaseOrbital();
        AssetDatabase.SaveAssets();
    }

    // ---------- Contexto comun ----------

    class Ctx
    {
        public UnityEngine.SceneManagement.Scene escena;
        public Transform nivel, obs, items, fondo;
        public Light luz;
        public GameObject nave;
        public NaveColisiones reglas;
        public NaveControl control;
        public PlanetaAmbiente amb;
        public HUDNivel hud;
        public Camera cam;
        public System.Random rnd;
        public float R(float a, float b) => Mathf.Lerp(a, b, (float)rnd.NextDouble());
    }

    static Ctx Nuevo(int semilla, Vector3 sol)
    {
        var c = new Ctx { escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single), rnd = new System.Random(semilla) };
        c.luz = Kit.Sol(sol);
        c.fondo = Kit.Grupo("Fondo"); c.nivel = Kit.Grupo("Nivel");
        c.obs = Kit.Grupo("Obstaculos"); c.items = Kit.Grupo("Recolectables");
        return c;
    }

    static void Jugador(Ctx c, ModoNave modo, Vector3 pos, float yaw, int numero, string planeta, int muestras, string siguiente,
                        string[] datos, string mecanica)
    {
        c.nave = Kit.Nave(pos, modo, yaw);
        c.reglas = c.nave.AddComponent<NaveColisiones>();
        c.reglas.numeroNivel = numero; c.reglas.nombrePlaneta = planeta; c.reglas.muestrasNecesarias = muestras;
        c.reglas.siguienteEscena = siguiente; c.reglas.datosPlaneta = datos; c.reglas.mecanica = mecanica;
        c.control = c.nave.AddComponent<NaveControl>();
        c.control.modo = modo;
        switch (modo)
        {
            case ModoNave.Clasico:
                c.cam = Kit.Camara(new Vector3(pos.x, 6, -32), 50, 1500);
                c.cam.gameObject.AddComponent<CamaraSeguir>().objetivo = c.nave.transform;
                break;
            case ModoNave.Flappy:
                c.cam = Kit.Camara(new Vector3(pos.x + 10, 15, -40), 50, 1500);
                var seg = c.cam.gameObject.AddComponent<CamaraSeguir>();
                seg.objetivo = c.nave.transform; seg.seguirY = false; seg.yFija = 15f; seg.adelantoX = 10f;
                seg.desplazamiento = new Vector3(0, 0, -40);
                break;
            default:
                var adelante = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                c.cam = Kit.Camara(pos - adelante * 13f + Vector3.up * 4.5f, 62, 2800);
                c.cam.transform.rotation = Quaternion.LookRotation(adelante);
                c.cam.gameObject.AddComponent<CamaraPersecucion>().objetivo = c.nave.transform;
                break;
        }
    }

    static void Ambiente(Ctx c, Material cielo, float gravedad, Color colorSol, float intensidad, Color ambiente, string titulo, float tono,
                         bool niebla = false, Color? colorNiebla = null, float densidad = 0f)
    {
        var sistema = new GameObject("Sistema");
        c.amb = sistema.AddComponent<PlanetaAmbiente>();
        c.amb.skyboxPlaneta = cielo; c.amb.luzSol = c.luz; c.amb.gravedad = gravedad;
        c.amb.colorSol = colorSol; c.amb.intensidadSol = intensidad; c.amb.luzAmbiente = ambiente;
        c.amb.niebla = niebla; c.amb.colorNiebla = colorNiebla ?? Color.gray; c.amb.densidadNiebla = densidad;
        c.hud = sistema.AddComponent<HUDNivel>();
        c.hud.nave = c.reglas; c.hud.titulo = titulo; c.hud.tonoMusica = tono;
        RenderSettings.skybox = cielo;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = ambiente;
        RenderSettings.fog = niebla;
        if (niebla) { RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogColor = c.amb.colorNiebla; RenderSettings.fogDensity = densidad; }
        c.luz.color = colorSol; c.luz.intensity = intensidad;
    }

    static void Guardar(Ctx c, string escena)
    {
        EditorSceneManager.SaveScene(c.escena, Ruta(escena));
        Debug.Log("NIVEL_GENERADO " + escena);
    }

    static Material CieloEspacio(string nombre) => Kit.Cielo(nombre, Color.black, new Color(0.01f, 0.01f, 0.02f), 0f, 0.2f, false);

    // Sol visible como esfera (solo en cielos sin atmosfera): se coloca en la direccion de la luz.
    static void DiscoSol(Ctx c, float distancia, float tam)
    {
        var p = -c.luz.transform.forward * distancia;
        var s = Kit.Pieza(PrimitiveType.Sphere, "Sol", c.fondo, p, Vector3.one * tam, Kit.Unlit("Sol", new Color(1f, 0.95f, 0.75f)));
        s.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var h = Kit.Pieza(PrimitiveType.Sphere, "Corona solar", c.fondo, p, Vector3.one * tam * 1.5f, Kit.Aditivo("Corona", new Color(1f, 0.8f, 0.45f, 0.12f)));
        h.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // ---------- Ruta de los niveles 3D ----------

    class Mapa3D
    {
        public Vector3 inicio, meta;
        public float yaw;
        public Vector3[] muestras, combustibles, tramos;   // tramos: puntos intermedios entre objetivos (para colocar peligros)
        public Vector3[] medios;                            // punto medio de cada tramo
        public Vector3[] lados;                             // direccion perpendicular de cada tramo
        public List<Vector3> extras = new();                // zonas que deben quedar libres de rocas (bases, modelos)
        public IEnumerable<Vector3> Objetivos() { yield return inicio; foreach (var m in muestras) yield return m; yield return meta; foreach (var f in combustibles) yield return f; foreach (var e in extras) yield return e; }
    }

    static readonly Vector2[] rutaBase = { new(-60, -90), new(-140, 10), new(-50, 120), new(90, 130), new(140, -10) };
    static readonly Vector2 metaBase = new(40, -120), inicioBase = new(0, -200);

    static Vector3 EnMapa(Vector2 p, float grados, bool espejo)
        => Quaternion.Euler(0, grados, 0) * new Vector3(espejo ? -p.x : p.x, 0, p.y);

    // Coloca el inicio, las muestras y la meta formando un circuito alrededor del mapa, a cierta altura sobre el suelo.
    static Mapa3D Trazar(float grados, bool espejo, Func<float, float, float> suelo, float[] alturas, float alturaMeta, float alturaInicio)
    {
        var m = new Mapa3D { yaw = grados };
        Vector3 Poner(Vector2 p, float alto) { var v = EnMapa(p, grados, espejo); v.y = suelo(v.x, v.z) + alto; return v; }
        m.inicio = Poner(inicioBase, alturaInicio);
        int n = alturas.Length;
        m.muestras = new Vector3[n];
        for (int i = 0; i < n; i++) m.muestras[i] = Poner(rutaBase[Mathf.RoundToInt(i * (rutaBase.Length - 1f) / Mathf.Max(1, n - 1))], alturas[i]);
        m.meta = Poner(metaBase, alturaMeta);

        var ruta = new List<Vector3> { m.inicio }; ruta.AddRange(m.muestras); ruta.Add(m.meta);
        var tramos = new List<Vector3>(); var medios = new List<Vector3>(); var lados = new List<Vector3>(); var comb = new List<Vector3>();
        for (int i = 0; i + 1 < ruta.Count; i++)
        {
            Vector3 a = ruta[i], b = ruta[i + 1];
            var dir = b - a; dir.y = 0; dir.Normalize();
            var lado = Vector3.Cross(Vector3.up, dir);
            tramos.Add(Vector3.Lerp(a, b, 0.33f)); tramos.Add(Vector3.Lerp(a, b, 0.67f));
            medios.Add(Vector3.Lerp(a, b, 0.5f)); lados.Add(lado);
            if (i == 0 && n == rutaBase.Length) continue; // el primer tramo va sin combustible
            var f = Vector3.Lerp(a, b, 0.5f) + lado * (i % 2 == 0 ? 14f : -14f);
            f.y = Mathf.Max(f.y, suelo(f.x, f.z) + 8f);
            comb.Add(f);
        }
        m.tramos = tramos.ToArray(); m.medios = medios.ToArray(); m.lados = lados.ToArray(); m.combustibles = comb.ToArray();
        return m;
    }

    // Anillos de impulso a mitad de cada tramo (menos en los tramos indicados, donde hay un remolino).
    static void PonerImpulsos(Ctx c, Mapa3D m, Func<float, float, float> suelo, params int[] sinImpulso)
    {
        var g = Kit.Grupo("Anillos de impulso", c.nivel);
        for (int i = 0; i < m.medios.Length; i++)
        {
            if (Array.IndexOf(sinImpulso, i) >= 0) continue;
            var p = m.medios[i];
            p.y = Mathf.Max(p.y, suelo(p.x, p.z) + 12f);
            var dir = Vector3.Cross(m.lados[i], Vector3.up);
            Kit.AnilloImpulso(g, p, Quaternion.LookRotation(dir).eulerAngles.y);
        }
    }

    static void PonerObjetivos(Ctx c, Mapa3D m, float radioAnillo = 9f)
    {
        for (int i = 0; i < m.muestras.Length; i++) Kit.Muestra(c.items, $"Muestra {i + 1}", m.muestras[i], true);
        for (int i = 0; i < m.combustibles.Length; i++) Kit.Combustible(c.items, $"Combustible {i + 1}", m.combustibles[i], true);
        var ultimo = m.muestras[m.muestras.Length - 1];
        var haciaMeta = m.meta - ultimo; haciaMeta.y = 0;
        Kit.Anillo(c.nivel, m.meta, radioAnillo, Quaternion.LookRotation(haciaMeta).eulerAngles.y, true);
    }

    static bool Despejado(Mapa3D m, Vector3 p, float margen)
    {
        foreach (var o in m.Objetivos())
            if (new Vector2(o.x - p.x, o.z - p.z).magnitude < margen) return false;
        return true;
    }

    // Rocas sueltas por todo el mapa, medio enterradas, sin tapar los objetivos.
    static void Esparcir(Ctx c, Mapa3D m, int n, float radio, Func<float, float, float> suelo, Material mat, float tMin, float tMax)
    {
        var g = Kit.Grupo("Rocas", c.obs);
        int puestas = 0, intentos = 0;
        while (puestas < n && intentos++ < n * 20)
        {
            float a = c.R(0, Mathf.PI * 2f), r = Mathf.Sqrt(c.R(0, 1)) * radio;
            var p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
            if (!Despejado(m, p, 20f)) continue;
            float s = c.R(tMin, tMax);
            var tam = new Vector3(s * c.R(0.8f, 1.4f), s * c.R(0.6f, 1.1f), s * c.R(0.8f, 1.4f));
            p.y = suelo(p.x, p.z) + tam.y * 0.2f;
            Kit.Roca("Roca", g, p, tam, mat, "Obstaculo", puestas, new Vector3(c.R(-15, 15), c.R(0, 360), c.R(-15, 15)));
            puestas++;
        }
    }

    // Agujas de roca altas junto a la ruta: obligan a maniobrar.
    static void Agujas(Ctx c, Mapa3D m, Func<float, float, float> suelo, Material mat, float altoMin, float altoMax)
    {
        var g = Kit.Grupo("Agujas", c.obs);
        for (int i = 0; i < m.tramos.Length; i++)
        {
            var lado = m.lados[i / 2];
            var p = m.tramos[i] + lado * c.R(5f, 13f) * (i % 2 == 0 ? 1f : -1f);
            if (!Despejado(m, p, 18f)) continue;
            var tam = new Vector3(c.R(8, 12), c.R(altoMin, altoMax), c.R(8, 12));
            p.y = suelo(p.x, p.z) + tam.y * 0.42f;
            Kit.Roca("Aguja de roca", g, p, tam, mat, "Obstaculo", i, new Vector3(c.R(-6, 6), c.R(0, 360), c.R(-6, 6)));
        }
    }

    static void Moviles(Ctx c, Mapa3D m, int porTramo, Material mat, float tMin, float tMax, Vector3 ampMin, Vector3 ampMax, float vMin, float vMax, string nombre)
    {
        var g = Kit.Grupo(nombre + "s", c.obs);
        int k = 0;
        for (int i = 1; i < m.tramos.Length; i++) // el primer punto se deja libre: es la zona de salida
            for (int j = 0; j < porTramo; j++)
            {
                var lado = m.lados[i / 2];
                var p = m.tramos[i] + lado * c.R(-22f, 22f) + Vector3.up * c.R(-8f, 10f);
                if (!Despejado(m, p, 16f)) continue;
                float s = c.R(tMin, tMax);
                var amp = new Vector3(c.R(ampMin.x, ampMax.x), c.R(ampMin.y, ampMax.y), c.R(ampMin.z, ampMax.z));
                Kit.RocaMovil(nombre, g, p, new Vector3(s, s * c.R(0.7f, 1f), s * c.R(0.8f, 1.2f)), mat, k, amp, c.R(vMin, vMax), k * 1.7f);
                k++;
            }
    }

    static void Reglas3D(Ctx c, float radio, float altoMax, float altoMin = -1000f)
    {
        c.reglas.centroMapa = Vector3.zero; c.reglas.radioMapa = radio;
        c.reglas.alturaMaxima = altoMax; c.reglas.alturaMinima = altoMin;
    }

    // =====================================================================
    // NIVEL 1 · MERCURIO (2.5D, vista lateral: despegar, recoger muestras y aterrizar. Solo obstaculos fijos)
    // =====================================================================
    static void Mercurio()
    {
        var c = Nuevo(88, new Vector3(35, -30, 0));
        const float largo = 130f;
        var mSuelo = Kit.Tex("Suelo_Mercurio", "moon_01", new Color(0.82f, 0.8f, 0.78f), Vector2.one, 0.05f);
        var roca = Kit.Tex("Roca_Mercurio", "moon_rock_01", new Color(0.95f, 0.85f, 0.78f), Vector2.one);
        var metal = Kit.Tex("Metal_Base", "metal_plate", new Color(0.8f, 0.82f, 0.88f), new Vector2(3, 2), 0.5f);

        // Cielo sin atmosfera: estrellas y un Sol enorme (desde Mercurio se ve casi tres veces mas grande).
        Kit.Estrellas(c.fondo, 320, false, 88);
        var sol = Kit.Pieza(PrimitiveType.Sphere, "Sol gigante", c.fondo, new Vector3(250, 150, 900), Vector3.one * 240, Kit.Unlit("Sol", new Color(1f, 0.95f, 0.75f)));
        sol.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var corona = Kit.Pieza(PrimitiveType.Sphere, "Corona solar", c.fondo, new Vector3(250, 150, 905), Vector3.one * 360, Kit.Aditivo("Corona", new Color(1f, 0.8f, 0.45f, 0.12f)));
        corona.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Terreno: el carril de vuelo (z = 0) es llano; detras hay crateres y sierras que dan profundidad.
        var origen = new Vector3(65, 0, 60);
        var crateresFondo = new (float x, float z, float r)[] { (15, 46, 20), (72, 70, 30), (118, 44, 17), (160, 90, 34), (-25, 85, 26), (100, 120, 28) };
        var crateresCarril = new[] { 34f, 114f };
        Func<float, float, float> suelo = (lx, lz) =>
        {
            float x = lx + origen.x, z = lz + origen.z;
            float lejos = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(9, 42, z));
            float h = lejos * (3f + 20f * Mathf.Pow(Kit.Fbm(x, z, 0.012f, 4, 1f), 1.4f)) + Mathf.SmoothStep(0, 1, Mathf.InverseLerp(95, 200, z)) * 60f;
            foreach (var k in crateresFondo)
            {
                float d = new Vector2(x - k.x, z - k.z).magnitude / k.r;
                if (d > 1.6f) continue;
                h -= k.r * 0.22f * Mathf.Clamp01(1f - d * d) * lejos;
                h += k.r * 0.14f * Mathf.Exp(-Mathf.Pow((d - 1f) / 0.16f, 2f)) * lejos;
            }
            foreach (float cx in crateresCarril)   // crateres de impacto en el propio carril
            {
                float d = new Vector2(x - cx, z).magnitude / 6f;
                if (d < 1f) h -= 2.4f * (1f - d * d);
            }
            return h;
        };
        var terreno = Kit.Grupo("Terreno", c.nivel); terreno.localPosition = origen;
        Kit.Terreno("Terreno_Mercurio", terreno, 430, 150, suelo, mSuelo, 20f, "ColisionSegura");
        float Alto(float x, float z) => suelo(x - origen.x, z - origen.z);

        // Limites invisibles del nivel.
        foreach (var (nombre, pos, tam) in new[] { ("Limite izquierdo", new Vector3(-14, 25, 0), new Vector3(2, 60, 10)),
                                                   ("Limite derecho", new Vector3(largo + 16, 25, 0), new Vector3(2, 60, 10)),
                                                   ("Techo", new Vector3(largo / 2f, 46, 0), new Vector3(largo + 40, 2, 10)) })
            Kit.Solido(PrimitiveType.Cube, nombre, c.nivel, pos, tam, metal, "ColisionSegura").GetComponent<Renderer>().enabled = false;

        // Plataformas de despegue y de llegada.
        Kit.Solido(PrimitiveType.Cube, "Plataforma de despegue", c.nivel, new Vector3(0, 0.5f, 0), new Vector3(7, 1, 7), metal, "ColisionSegura");
        Kit.Solido(PrimitiveType.Cube, "Plataforma de llegada", c.nivel, new Vector3(largo, 0.5f, 0), new Vector3(9, 1, 7),
                   Kit.Emisivo("Plataforma_Llegada", new Color(0.2f, 0.85f, 0.3f), 0.5f), "Aterrizaje");
        foreach (float dx in new[] { -5.2f, 5.2f })
            Kit.Pieza(PrimitiveType.Cylinder, "Baliza de llegada", c.nivel, new Vector3(largo + dx, 2.2f, 3.2f), new Vector3(0.3f, 2.2f, 0.3f), metal);

        // Obstaculos: todos fijos (rubrica: los obstaculos en movimiento empiezan en los niveles superiores).
        Kit.Roca("Pilar de roca", c.obs, new Vector3(16, 5f, 0), new Vector3(4.5f, 10.5f, 6), roca, "Obstaculo", 0, new Vector3(0, 30, 4));
        foreach (float cx in crateresCarril)
        {
            Kit.Roca("Borde del cráter", c.obs, new Vector3(cx - 6.6f, 0.9f, 0), new Vector3(4, 3.6f, 6), roca, "Obstaculo", 1, new Vector3(0, 80, 0));
            Kit.Roca("Borde del cráter", c.obs, new Vector3(cx + 6.6f, 0.9f, 0), new Vector3(4, 3.6f, 6), roca, "Obstaculo", 2, new Vector3(0, 200, 0));
        }
        Kit.Roca("Roca baja", c.obs, new Vector3(56, 3f, 0), new Vector3(8, 6.5f, 6), roca, "Obstaculo", 2, new Vector3(0, 140, 0));
        Kit.Roca("Roca redonda", c.obs, new Vector3(74, 4.5f, 0), new Vector3(9, 10, 7), roca, "Obstaculo", 1, new Vector3(0, 250, 0));
        Kit.Roca("Aguja alta", c.obs, new Vector3(90, 8.5f, 0), new Vector3(4.5f, 18, 6), roca, "Obstaculo", 0, new Vector3(0, 100, -7));
        Kit.Roca("Peñasco", c.obs, new Vector3(104, 3.5f, 0), new Vector3(6, 8, 6), roca, "Obstaculo", 2, new Vector3(0, 20, 5));

        var muestras = new[] { new Vector3(25, 3.2f, 0), new Vector3(56, 10.5f, 0), new Vector3(104, 12f, 0) };
        var combustibles = new[] { new Vector3(42, 12, 0), new Vector3(82, 16, 0) };
        for (int i = 0; i < muestras.Length; i++) Kit.Muestra(c.items, $"Muestra {i + 1}", muestras[i], false);
        for (int i = 0; i < combustibles.Length; i++) Kit.Combustible(c.items, $"Combustible {i + 1}", combustibles[i], false);

        // Al fondo: base cientifica, rover y rocas sueltas (decorado, sin colision).
        Kit.Modelo("lunar_habitat", "Base científica", c.fondo, new Vector3(84, Alto(84, 46) + 2.6f, 46), 200, 0.8f, false);
        Kit.Modelo("pressurized_rover", "Rover presurizado", c.fondo, new Vector3(40, Alto(40, 26) + 2.2f, 26), 60, 1.2f, false);
        for (int i = 0; i < 46; i++)
        {
            float x = c.R(-40, largo + 50), z = c.R(12, 110), s = c.R(1.2f, 7f);
            Kit.Roca("Roca del fondo", c.fondo, new Vector3(x, Alto(x, z) + s * 0.25f, z), new Vector3(s * c.R(0.8f, 1.4f), s * c.R(0.6f, 1.1f), s), roca, "Untagged", i, new Vector3(c.R(-12, 12), c.R(0, 360), 0), false);
        }

        Jugador(c, ModoNave.Clasico, new Vector3(0, 1.05f, 0), 0, 1, "Mercurio", 3, "Nivel2_Venus", new[]
        {
            "Mercurio es el planeta más cercano al Sol y el más pequeño del sistema solar.",
            "Casi no tiene atmósfera: de día llega a 430 °C y de noche baja a -180 °C.",
            "Un año en Mercurio dura solo 88 días terrestres. Su gravedad es el 38% de la de la Tierra.",
        }, "Sin atmósfera nada frena a los meteoritos: por eso Mercurio está lleno de cráteres. Aquí nada se mueve: practica el despegue y el aterrizaje.");
        c.reglas.xInicio = 0; c.reglas.xMeta = largo;
        var seg = c.cam.GetComponent<CamaraSeguir>(); seg.minX = -2; seg.maxX = largo + 2;
        Ambiente(c, CieloEspacio("Skybox_Mercurio"), 3.7f, new Color(1f, 0.97f, 0.9f), 1.35f, new Color(0.3f, 0.29f, 0.32f), "NIVEL 1 · MERCURIO", 1f);
        Guardar(c, "Nivel1_Mercurio");
    }

    // =====================================================================
    // NIVEL 2 · VENUS (2.5D, vista lateral: la nave avanza sola sobre el mar de lava. Solo obstaculos fijos)
    // =====================================================================
    static void Venus()
    {
        var c = Nuevo(224, new Vector3(40, -25, 0));
        const float largo = 240f, lavaY = 1.5f;
        var niebla = new Color(0.85f, 0.55f, 0.25f);
        var mSuelo = Kit.Tex("Suelo_Venus", "burned_ground_01", new Color(1f, 0.78f, 0.6f), Vector2.one, 0.05f);
        var roca = Kit.Tex("Roca_Venus", "volcanic_rock_tiles", new Color(0.85f, 0.6f, 0.45f), new Vector2(1.5f, 1.5f));
        var lava = Kit.Emisivo("Lava", new Color(1f, 0.3f, 0.03f), 1.0f);
        var acido = Kit.Translucido("Nube_Acida", new Color(0.95f, 0.9f, 0.2f, 0.5f));

        // Paisaje del fondo: volcanes detras del carril de vuelo; por delante todo queda bajo la lava.
        var origen = new Vector3(120, 0, 130);
        var volcanes = new (float x, float z, float r, float alto)[] { (40, 80, 46, 58), (150, 105, 58, 78), (255, 75, 42, 52), (-40, 110, 48, 56), (330, 120, 50, 60) };
        Func<float, float, float> suelo = (lx, lz) =>
        {
            float x = lx + origen.x, z = lz + origen.z;
            float lejos = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(14, 46, z));
            float h = -4f + lejos * (4f + 24f * Mathf.Pow(Kit.Fbm(x, z, 0.011f, 4, 2f), 1.3f)) + Mathf.SmoothStep(0, 1, Mathf.InverseLerp(150, 260, z)) * 70f;
            foreach (var k in volcanes)
            {
                float d = new Vector2(x - k.x, z - k.z).magnitude / k.r;
                if (d >= 1f) continue;
                h += k.alto * Mathf.Pow(1f - d, 1.5f);
                if (d < 0.24f) h -= k.alto * 0.34f * (1f - d / 0.24f);
            }
            return h;
        };
        var terreno = Kit.Grupo("Terreno", c.nivel); terreno.localPosition = origen;
        Kit.Terreno("Terreno_Venus", terreno, 560, 150, suelo, mSuelo, 18f, "ColisionSegura");
        float Alto(float x, float z) => suelo(x - origen.x, z - origen.z);
        foreach (var k in volcanes)
        {
            float y = Alto(k.x, k.z);
            Kit.Pieza(PrimitiveType.Sphere, "Lava del cráter", c.fondo, new Vector3(k.x, y + 2f, k.z), new Vector3(k.r * 0.4f, 5f, k.r * 0.4f), lava);
            var luz = new GameObject("Resplandor del volcán").AddComponent<Light>();
            luz.transform.SetParent(c.fondo, false); luz.transform.localPosition = new Vector3(k.x, y + 14f, k.z);
            luz.type = LightType.Point; luz.color = new Color(1f, 0.4f, 0.1f); luz.range = k.r * 1.4f; luz.intensity = 3f;
        }

        // Mar de lava: tocarlo es un choque (la nave rebota hacia arriba).
        Kit.Solido(PrimitiveType.Cube, "Mar de lava", c.obs, new Vector3(origen.x, lavaY - 1f, 60), new Vector3(760, 2, 520), lava, "Obstaculo")
           .GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Kit.Solido(PrimitiveType.Cube, "Techo", c.nivel, new Vector3(largo / 2f, 44, 0), new Vector3(largo + 80, 2, 10), roca, "ColisionSegura").GetComponent<Renderer>().enabled = false;

        // Techo de nubes de acido sulfurico: no golpean, pero corroen el tanque mientras la nave esta dentro.
        var nubes = Kit.Grupo("Nubes de ácido", c.obs);
        int n = 0;
        for (float x = -20; x <= largo + 30; x += 22f)
            Kit.NubeAcida(nubes, new Vector3(x, 36f + c.R(-1.5f, 1.5f), 0), new Vector3(27, 9, 10), acido, n++);
        // Bancos de nubes que cuelgan del techo y estrechan el paso.
        foreach (var (x, y, alto) in new[] { (54f, 25f, 13f), (102f, 26f, 11f), (150f, 22f, 16f), (196f, 26.5f, 10f) })
            Kit.NubeAcida(nubes, new Vector3(x, y, 0), new Vector3(17, alto, 10), acido, n++);

        // Agujas de roca volcanica que salen de la lava: todas fijas.
        var agujas = Kit.Grupo("Agujas volcánicas", c.obs);
        var alturas = new (float x, float alto)[] { (30, 10), (78, 15), (102, 8), (126, 16), (172, 11), (196, 9), (220, 14) };
        for (int i = 0; i < alturas.Length; i++)
        {
            var (x, alto) = alturas[i];
            Kit.Roca("Aguja volcánica", agujas, new Vector3(x, lavaY + alto / 2f - 1.5f, 0), new Vector3(c.R(6.5f, 8f), alto + 3f, 7), roca, "Obstaculo", i, new Vector3(0, c.R(0, 360), c.R(-5, 5)));
        }

        var muestras = new[] { new Vector3(54, 10, 0), new Vector3(102, 14.5f, 0), new Vector3(150, 7.5f, 0), new Vector3(196, 15.5f, 0) };
        var combustibles = new[] { new Vector3(78, 24, 0), new Vector3(126, 25, 0), new Vector3(172, 19.5f, 0) };
        for (int i = 0; i < muestras.Length; i++) Kit.Muestra(c.items, $"Muestra {i + 1}", muestras[i], false);
        for (int i = 0; i < combustibles.Length; i++) Kit.Combustible(c.items, $"Combustible {i + 1}", combustibles[i], false);
        Kit.Anillo(c.nivel, new Vector3(largo, 17, 0), 9f, 90f, false);

        // Rocas sueltas en las laderas del fondo.
        for (int i = 0; i < 40; i++)
        {
            float x = c.R(-60, largo + 80), z = c.R(36, 130), s = c.R(1.5f, 8f), y = Alto(x, z);
            if (y < lavaY + 0.5f) continue;
            Kit.Roca("Roca del fondo", c.fondo, new Vector3(x, y + s * 0.25f, z), new Vector3(s * c.R(0.8f, 1.4f), s * c.R(0.6f, 1.2f), s), roca, "Untagged", i, new Vector3(c.R(-12, 12), c.R(0, 360), 0), false);
        }

        Jugador(c, ModoNave.Flappy, new Vector3(0, 16, 0), 0, 2, "Venus", 4, "Nivel3_Marte", new[]
        {
            "Venus es el planeta más caliente: unos 465 °C, más que Mercurio, por el efecto invernadero de su atmósfera de CO2.",
            "Sus nubes son de ácido sulfúrico y la presión en la superficie es 92 veces la de la Tierra.",
            "Venus gira al revés que casi todos los planetas, y un día suyo dura más que su año.",
            "Tiene miles de volcanes y hay indicios de que algunos siguen activos.",
        }, "Venus está cubierto de volcanes. Pasa entre las agujas de roca y las nubes: son ácido y corroen el tanque. No toques el mar de lava.");
        c.reglas.xInicio = 0; c.reglas.xMeta = largo;
        var seg = c.cam.GetComponent<CamaraSeguir>(); seg.minX = -10; seg.maxX = largo + 6;
        Ambiente(c, Kit.CieloDegradado("Cielo_Venus", new Color(0.72f, 0.46f, 0.18f), niebla, new Color(0.4f, 0.22f, 0.1f), Color.white, 0f),
                 8.87f, new Color(1f, 0.8f, 0.55f), 1.0f, new Color(0.45f, 0.32f, 0.22f), "NIVEL 2 · VENUS", 0.9f, true, niebla, 0.0042f);
        Guardar(c, "Nivel2_Venus");
    }

    // =====================================================================
    // NIVEL 3 · MARTE (3D)
    // =====================================================================
    static void Marte()
    {
        var c = Nuevo(303, new Vector3(38, -40, 0));
        var baseMarte = new Vector3(112, 0, -168);
        Func<float, float, float> suelo = (x, z) =>
        {
            float r = Mathf.Sqrt(x * x + z * z);
            float h = 44f * Mathf.Pow(Kit.Fbm(x, z, 0.007f, 4, 3f), 1.6f);
            h += Mathf.SmoothStep(0, 1, Mathf.InverseLerp(215, 340, r)) * 90f; // sierras que cierran el valle
            float db = new Vector2(x - baseMarte.x, z - baseMarte.z).magnitude;
            return Mathf.Lerp(14f, h, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(34, 64, db))); // explanada del habitat
        };
        var mSuelo = Kit.Tex("Suelo_Marte", "red_sand", new Color(1f, 0.82f, 0.7f), Vector2.one, 0.05f);
        var roca = Kit.Tex("Roca_Marte", "rock_face_03", new Color(0.95f, 0.6f, 0.45f), new Vector2(2, 2));
        var meteoro = Kit.Tex("Meteorito", "moon_rock_05", new Color(0.5f, 0.38f, 0.33f), Vector2.one, 0.3f);
        meteoro.EnableKeyword("_EMISSION"); meteoro.SetColor("_EmissionColor", new Color(0.9f, 0.3f, 0.05f));
        var estela = Kit.Aditivo("Estela_Meteorito", new Color(1f, 0.5f, 0.1f, 0.6f));
        var luna = Kit.Tex("Luna_Roca", "moon_rock_03", new Color(0.7f, 0.66f, 0.62f), Vector2.one);
        var polvo = new Color(0.8f, 0.52f, 0.34f);

        Kit.Terreno("Terreno_Marte", c.nivel, 860, 150, suelo, mSuelo, 18f);
        var m = Trazar(0, false, suelo, new[] { 16f, 24f, 12f, 30f, 18f }, 22f, 30f);
        m.extras.Add(baseMarte); m.extras.Add(baseMarte + new Vector3(-26, 0, 20));
        PonerObjetivos(c, m);
        PonerImpulsos(c, m, suelo);
        // Habitat marciano y rover Perseverance (modelos NASA) junto al anillo de regreso.
        Kit.Modelo("mars_habitat", "Hábitat marciano", c.nivel, new Vector3(baseMarte.x, 14f + 2.8f, baseMarte.z), 150, 1f);
        Kit.Modelo("perseverance", "Rover Perseverance", c.nivel, new Vector3(baseMarte.x - 26, 14f, baseMarte.z + 20), 215, 2.6f);
        Esparcir(c, m, 55, 215, suelo, roca, 4, 13);
        Agujas(c, m, suelo, roca, 34, 58);

        string avisoPolvo = "ASTRA: ¡Tormenta de polvo! El viento nos empuja y casi no se ve. Guíate por el indicador.";
        foreach (int t in new[] { 2, 4 })
        {
            var p = m.medios[t]; p.y = suelo(p.x, p.z) + 30f;
            Kit.Viento(c.obs, "Tormenta de polvo", p, new Vector3(95, 64, 95), m.lados[t] * (t == 2 ? 1 : -1), 15f, false, 0.02f, polvo, avisoPolvo);
        }
        var lluvia = Kit.Grupo("Lluvia de meteoritos", c.obs);
        int k = 0;
        foreach (int i in new[] { 2, 4 })
        {
            var centro = m.muestras[i];
            float piso = suelo(centro.x, centro.z);
            for (int j = 0; j < 6; j++)
                Kit.MeteoritoCayendo("Meteorito", lluvia, centro + new Vector3(c.R(-38, 38), c.R(20, 110), c.R(-38, 38)), c.R(3f, 5f), meteoro, estela, k++,
                                     new Vector3(-4, -17, 3), piso + 120f, piso - 3f, centro.x - 38, centro.x + 38, centro.z - 38, centro.z + 38);
        }
        Kit.Roca("Fobos", c.fondo, new Vector3(320, 300, 560), new Vector3(70, 55, 60), luna, "Untagged", 0, new Vector3(20, 30, 0), false);
        Kit.Roca("Deimos", c.fondo, new Vector3(-380, 340, 420), new Vector3(32, 26, 28), luna, "Untagged", 1, new Vector3(0, 80, 40), false);

        Jugador(c, ModoNave.Libre3D, m.inicio, m.yaw, 3, "Marte", 5, "Nivel4_Jupiter", new[]
        {
            "Marte es rojo por el óxido de hierro de su suelo: literalmente está oxidado.",
            "El Monte Olimpo, en Marte, es el volcán más alto del sistema solar: unos 22 km.",
            "Marte tiene dos lunas pequeñas con forma de papa: Fobos y Deimos. Mira al cielo.",
            "Sus tormentas de polvo pueden cubrir todo el planeta durante semanas.",
            "Hay hielo de agua en sus polos y bajo el suelo. Su gravedad es el 38% de la terrestre.",
        }, "La atmósfera de Marte es muy fina: los meteoritos casi no se frenan y las tormentas de polvo empujan la nave. Mira las estelas de fuego.");
        Reglas3D(c, 232, 135);
        Ambiente(c, Kit.CieloDegradado("Cielo_Marte", new Color(0.6f, 0.43f, 0.36f), polvo, new Color(0.45f, 0.26f, 0.16f), new Color(1f, 0.95f, 0.85f), 0.0007f),
                 3.71f, new Color(1f, 0.86f, 0.72f), 1.25f, new Color(0.42f, 0.32f, 0.27f), "NIVEL 3 · MARTE", 1.06f, true, polvo, 0.0026f);
        Guardar(c, "Nivel3_Marte");
    }

    // Suelo de nubes de los gigantes gaseosos: una capa ondulada que hace de "piso" (no hay superficie solida).
    static Func<float, float, float> CapaDeNubes(Ctx c, string nombre, Color tinte, float semilla)
    {
        Func<float, float, float> suelo = (x, z) => 7f * Kit.Fbm(x, z, 0.012f, 3, semilla);
        var mat = Kit.Tex(nombre, "snow_02", tinte, Vector2.one, 0f);
        Kit.Terreno("Capa_" + nombre, c.nivel, 1500, 110, suelo, mat, 55f);
        return suelo;
    }

    // =====================================================================
    // NIVEL 4 · JUPITER (3D)
    // =====================================================================
    static void Jupiter()
    {
        var c = Nuevo(404, new Vector3(42, 60, 0));
        var niebla = new Color(0.8f, 0.58f, 0.38f);
        var suelo = CapaDeNubes(c, "Nubes_Jupiter", new Color(0.98f, 0.72f, 0.48f), 4f);
        Kit.Nubes(c.fondo, 30, 320, 75, 150, 22, 44, Kit.Translucido("Nube_Jupiter", new Color(1f, 0.86f, 0.68f, 0.24f)), 404);
        var fragmento = Kit.Tex("Fragmento_Tormenta", "rock_face_03", new Color(0.5f, 0.33f, 0.24f), new Vector2(2, 2));
        var ojoRojo = Kit.Emisivo("Ojo_Mancha_Roja", new Color(0.75f, 0.14f, 0.08f), 0.9f);
        var ojoOcre = Kit.Emisivo("Ojo_Remolino", new Color(0.6f, 0.4f, 0.22f), 0.5f);

        var m = Trazar(35, false, suelo, new[] { 22f, 36f, 18f, 42f, 28f }, 30f, 40f);
        PonerObjetivos(c, m);

        PonerImpulsos(c, m, suelo, 3);
        Kit.Pozo(c.obs, "Gran Mancha Roja", m.medios[3] + m.lados[3] * 10f, 55f, 26f, new Color(0.9f, 0.25f, 0.15f), ojoRojo);
        Kit.Pozo(c.obs, "Remolino ocre", m.tramos[2] - m.lados[1] * 16f, 34f, 22f, new Color(0.85f, 0.6f, 0.35f), ojoOcre);
        Kit.Pozo(c.obs, "Remolino blanco", m.tramos[10] + m.lados[5] * 16f, 34f, 22f, new Color(1f, 0.92f, 0.8f), ojoOcre);
        var rayos = Kit.Grupo("Rayos", c.obs);
        foreach (int t in new[] { 1, 3, 5, 8, 9, 11, 4 })
        {
            var p = m.tramos[t] + m.lados[t / 2] * c.R(-8f, 8f); p.y = suelo(p.x, p.z);
            Kit.RayoTormenta(rayos, p, 135f, 10f, c.R(5f, 7.5f), c.R(0f, 6f));
        }
        Moviles(c, m, 1, fragmento, 5, 10, new Vector3(4, 5, 4), new Vector3(10, 12, 10), 0.6f, 1.2f, "Fragmento de tormenta");

        Jugador(c, ModoNave.Libre3D, m.inicio, m.yaw, 4, "Júpiter", 5, "Nivel5_Saturno", new[]
        {
            "Júpiter es el planeta más grande: dentro cabrían más de 1300 Tierras.",
            "La Gran Mancha Roja es una tormenta más grande que la Tierra que lleva siglos activa.",
            "Júpiter es un gigante gaseoso de hidrógeno y helio: no tiene superficie sólida.",
            "Tiene más de 90 lunas conocidas; Ganimedes es la más grande del sistema solar.",
            "Su día dura menos de 10 horas: es el planeta que gira más rápido.",
        }, "Júpiter no tiene suelo: volamos sobre sus nubes. Los remolinos atraen la nave y las esferas que parpadean avisan dónde caerá un rayo.");
        c.control.factorGravedad = 0.3f;
        Reglas3D(c, 235, 140);
        Ambiente(c, Kit.CieloDegradado("Cielo_Jupiter", new Color(0.5f, 0.36f, 0.28f), niebla, new Color(0.6f, 0.42f, 0.28f), new Color(1f, 0.95f, 0.85f), 0.0002f, 0.25f),
                 24.79f, new Color(1f, 0.88f, 0.72f), 1.0f, new Color(0.5f, 0.42f, 0.35f), "NIVEL 4 · JÚPITER", 0.8f, true, niebla, 0.0042f);
        Guardar(c, "Nivel4_Jupiter");
    }

    // =====================================================================
    // NIVEL 5 · SATURNO (3D, dentro de los anillos)
    // =====================================================================
    static void Saturno()
    {
        var c = Nuevo(505, new Vector3(22, 40, 0));
        const float plano = 40f; // altura del plano de los anillos
        Kit.Estrellas(c.fondo, 420, true, 505);
        DiscoSol(c, 1500, 46);
        var hielo = Kit.Tex("Hielo_Saturno", "snow_02", new Color(0.86f, 0.94f, 1f), Vector2.one, 0.55f);

        // Saturno y sus anillos: el plano de juego ES el plano de los anillos.
        var centro = new Vector3(-760, plano, 760);
        const float radioPlaneta = 330f;
        Kit.Pieza(PrimitiveType.Sphere, "Saturno", c.fondo, centro, Vector3.one * radioPlaneta * 2f, Kit.Mat("Saturno_Planeta", "Standard", new Color(0.93f, 0.83f, 0.6f), 0.05f));
        var banda = Kit.Mat("Saturno_Banda", "Standard", new Color(0.8f, 0.66f, 0.45f), 0.05f);
        foreach (float h in new[] { -230f, -140f, -55f, 70f, 160f, 245f })
        {
            float r = Mathf.Sqrt(radioPlaneta * radioPlaneta - h * h) + 1.5f;
            Kit.Pieza(PrimitiveType.Cylinder, "Banda de nubes", c.fondo, centro + Vector3.up * h, new Vector3(r * 2f, 11f, r * 2f), banda);
        }
        var anilloA = Kit.Translucido("Anillo_Saturno_A", new Color(0.92f, 0.86f, 0.72f, 0.09f));
        var anilloB = Kit.Translucido("Anillo_Saturno_B", new Color(0.8f, 0.72f, 0.6f, 0.07f));
        foreach (var (diam, mat, dy) in new[] { (2900f, anilloB, 0f), (1500f, anilloA, 0.2f) })
            Kit.Pieza(PrimitiveType.Cylinder, "Anillos de Saturno", c.fondo, centro + Vector3.up * dy, new Vector3(diam, 0.05f, diam), mat)
               .GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Kit.Pieza(PrimitiveType.Sphere, "Titán", c.fondo, new Vector3(700, 260, 500), Vector3.one * 60, Kit.Mat("Titan", "Standard", new Color(0.9f, 0.62f, 0.25f), 0.05f));
        Kit.Particulas(c.fondo, "Polvo de los anillos", new Vector3(0, plano, 0), new Vector3(520, 10, 520), new Color(1, 1, 1, 0.7f), 260, 6f, 0.5f, new Vector3(2.5f, 0, 1f), 3000);

        // Tres cinturones de fragmentos de hielo que giran alrededor del centro.
        var cinturones = new (float radio, int n, float vel)[] { (75f, 20, 5f), (125f, 30, -3.5f), (175f, 40, 2.5f) };
        int k = 0;
        foreach (var (radio, n, vel) in cinturones)
        {
            var g = Kit.Grupo($"Cinturón de hielo (radio {radio:0})", c.obs);
            g.localPosition = new Vector3(0, plano, 0);
            g.gameObject.tag = "Obstaculo";
            var rb = g.gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            g.gameObject.AddComponent<Rotador>().gradosPorSegundo = vel;
            for (int i = 0; i < n; i++)
            {
                float a = (i + c.R(-0.25f, 0.25f)) * Mathf.PI * 2f / n, r = radio + c.R(-8f, 8f), s = c.R(5f, 11f);
                Kit.Roca("Fragmento de hielo", g, new Vector3(Mathf.Cos(a) * r, c.R(-7f, 7f), Mathf.Sin(a) * r),
                         new Vector3(s, s * c.R(0.6f, 1f), s * c.R(0.7f, 1.2f)), hielo, "Obstaculo", k++, new Vector3(c.R(0, 360), c.R(0, 360), 0));
            }
        }

        // Objetivos en los huecos entre cinturones (coordenadas polares: radio, angulo).
        Vector3 Polar(float r, float grados, float y) { float a = grados * Mathf.Deg2Rad; return new Vector3(r * Mathf.Sin(a), y, -r * Mathf.Cos(a)); }
        var m = new Mapa3D
        {
            inicio = new Vector3(0, plano + 10, -228), yaw = 0, meta = new Vector3(0, plano, 0),
            muestras = new[] { Polar(150, -35, 42), Polar(100, -100, 38), Polar(45, 180, 40), Polar(100, 110, 44), Polar(150, 50, 36) },
            combustibles = new[] { Polar(150, -68, 46), Polar(100, -145, 40), Polar(45, 95, 41), Polar(100, 160, 39), Polar(150, 85, 43) },
        };
        for (int i = 0; i < m.muestras.Length; i++) Kit.Muestra(c.items, $"Muestra {i + 1}", m.muestras[i], true);
        for (int i = 0; i < m.combustibles.Length; i++) Kit.Combustible(c.items, $"Combustible {i + 1}", m.combustibles[i], true);
        Kit.Anillo(c.nivel, m.meta, 9f, 0f, true);
        var sueltos = Kit.Grupo("Hielo a la deriva", c.obs);
        for (int i = 0; i < 9; i++)
        {
            var p = Polar(i % 2 == 0 ? 100 : 150, i * 40 + 20, plano + c.R(-5, 5));
            float s = c.R(4, 7);
            Kit.RocaMovil("Hielo a la deriva", sueltos, p, new Vector3(s, s * 0.8f, s), hielo, i, new Vector3(c.R(6, 12), c.R(2, 5), c.R(6, 12)), c.R(0.5f, 0.9f), i * 1.3f);
        }

        Jugador(c, ModoNave.Libre3D, m.inicio, 0, 5, "Saturno", 5, "Nivel6_Urano", new[]
        {
            "Los anillos de Saturno son trozos de hielo y roca, desde granos de polvo hasta bloques del tamaño de una casa.",
            "Saturno es tan poco denso que flotaría en el agua.",
            "Los anillos miden unos 280 000 km de ancho, pero en muchas zonas tienen apenas decenas de metros de grosor.",
            "Titán, su luna más grande, tiene una atmósfera densa y lagos de metano.",
            "Saturno tiene más de 140 lunas conocidas, más que ningún otro planeta.",
        }, "Estamos dentro de los anillos. Los cinturones de hielo giran: crúzalos por los huecos, o pasa por encima y baja a por las muestras.");
        c.control.factorGravedad = 0f; // en orbita no "caemos"
        Reglas3D(c, 255, 105, -25);
        Ambiente(c, CieloEspacio("Skybox_Saturno"), 10.44f, new Color(1f, 0.96f, 0.88f), 1.15f, new Color(0.3f, 0.3f, 0.36f), "NIVEL 5 · SATURNO", 1.12f);
        Guardar(c, "Nivel5_Saturno");
    }

    // =====================================================================
    // NIVEL 6 · URANO (3D, gravedad de lado)
    // =====================================================================
    static void Urano()
    {
        var c = Nuevo(606, new Vector3(48, -70, 0));
        var niebla = new Color(0.62f, 0.88f, 0.88f);
        var suelo = CapaDeNubes(c, "Nubes_Urano", new Color(0.6f, 0.93f, 0.93f), 6f);
        Kit.Nubes(c.fondo, 28, 320, 80, 150, 22, 42, Kit.Translucido("Nube_Urano", new Color(0.85f, 1f, 1f, 0.22f)), 606);
        var hielo = Kit.Tex("Hielo_Urano", "snow_02", new Color(0.8f, 0.97f, 1f), Vector2.one, 0.6f);
        var gravedad = new Vector3(1f, -0.25f, 0f);

        var m = Trazar(-50, true, suelo, new[] { 20f, 30f, 16f, 36f, 24f }, 28f, 34f);
        PonerObjetivos(c, m);
        PonerImpulsos(c, m, suelo);
        Moviles(c, m, 2, hielo, 6, 11, new Vector3(8, 3, 3), new Vector3(16, 7, 8), 0.7f, 1.3f, "Bloque de hielo");
        string aviso = "ASTRA: Una corriente de la atmósfera nos arrastra. Corrige el rumbo con A / D.";
        foreach (int t in new[] { 2, 4 })
        {
            var p = m.medios[t]; p.y += 6f;
            Kit.Viento(c.obs, "Corriente atmosférica", p, new Vector3(80, 54, 80), Vector3.right, 14f, false, 0f, new Color(0.85f, 1f, 1f), aviso);
        }
        // Cristales de hielo que "caen" de lado: muestran hacia donde tira la gravedad.
        Kit.Particulas(c.fondo, "Cristales de hielo", new Vector3(0, 50, 0), new Vector3(540, 95, 540), new Color(1, 1, 1, 0.8f), 420, 5f, 0.6f, gravedad.normalized * 10f, 3500);

        Jugador(c, ModoNave.Libre3D, m.inicio, m.yaw, 6, "Urano", 5, "Nivel7_Neptuno", new[]
        {
            "Urano gira de lado: su eje está inclinado 98 grados, como si rodara sobre su órbita.",
            "Es un gigante de hielo: agua, metano y amoníaco sobre un núcleo rocoso.",
            "El metano de su atmósfera absorbe la luz roja; por eso se ve azul verdoso.",
            "Tiene la atmósfera más fría de todos los planetas: hasta -224 °C.",
            "Urano tiene 13 anillos tenues y 28 lunas conocidas.",
        }, "Urano gira acostado: aquí la gravedad tira de lado y la nave deriva todo el tiempo. Mira los cristales de hielo: caen hacia donde nos arrastra.");
        c.control.factorGravedad = 1.2f;
        Reglas3D(c, 235, 140);
        Ambiente(c, Kit.CieloDegradado("Cielo_Urano", new Color(0.3f, 0.66f, 0.72f), niebla, new Color(0.45f, 0.75f, 0.75f), Color.white, 0.00012f, 0.2f),
                 8.69f, new Color(0.9f, 1f, 1f), 1.0f, new Color(0.42f, 0.55f, 0.56f), "NIVEL 6 · URANO", 0.94f, true, niebla, 0.0038f);
        c.amb.direccionGravedad = gravedad;
        Guardar(c, "Nivel6_Urano");
    }

    // =====================================================================
    // NIVEL 7 · NEPTUNO (3D, vientos supersonicos)
    // =====================================================================
    static void Neptuno()
    {
        var c = Nuevo(707, new Vector3(30, 150, 0));
        var niebla = new Color(0.12f, 0.2f, 0.5f);
        var suelo = CapaDeNubes(c, "Nubes_Neptuno", new Color(0.22f, 0.38f, 0.9f), 7f);
        Kit.Nubes(c.fondo, 28, 320, 80, 150, 22, 44, Kit.Translucido("Nube_Neptuno", new Color(0.5f, 0.65f, 1f, 0.2f)), 707);
        var fragmento = Kit.Tex("Fragmento_Neptuno", "snow_02", new Color(0.45f, 0.6f, 0.95f), Vector2.one, 0.5f);
        var ojo = Kit.Emisivo("Ojo_Mancha_Oscura", new Color(0.05f, 0.08f, 0.3f), 0.6f);

        var m = Trazar(120, false, suelo, new[] { 24f, 38f, 18f, 44f, 30f }, 30f, 40f);
        PonerObjetivos(c, m);
        string aviso = "ASTRA: ¡Vientos supersónicos! Las ráfagas cambian de dirección. Usa el turbo (Space) para atravesarlas.";
        foreach (int t in new[] { 1, 3, 5 })
        {
            var p = m.medios[t]; p.y += 6f;
            Kit.Viento(c.obs, "Tormenta de viento", p, new Vector3(90, 60, 90), m.lados[t], 22f, true, 0.012f, new Color(0.25f, 0.4f, 0.85f), aviso);
        }
        PonerImpulsos(c, m, suelo, 2);
        Kit.Pozo(c.obs, "Gran Mancha Oscura", m.medios[2] + m.lados[2] * 12f, 50f, 28f, new Color(0.1f, 0.15f, 0.5f), ojo);
        Kit.Pozo(c.obs, "Remolino oscuro", m.tramos[8] - m.lados[4] * 14f, 32f, 24f, new Color(0.2f, 0.3f, 0.7f), ojo);
        var rayos = Kit.Grupo("Rayos", c.obs);
        foreach (int t in new[] { 0, 3, 6, 9, 11 })
        {
            var p = m.tramos[t] + m.lados[t / 2] * c.R(-8f, 8f); p.y = suelo(p.x, p.z);
            Kit.RayoTormenta(rayos, p, 135f, 10f, c.R(4.5f, 6.5f), c.R(0f, 6f));
        }
        Moviles(c, m, 2, fragmento, 5, 9, new Vector3(8, 6, 8), new Vector3(16, 14, 16), 1.0f, 1.7f, "Fragmento a la deriva");

        Jugador(c, ModoNave.Libre3D, m.inicio, m.yaw, 7, "Neptuno", 5, "Nivel8_Tierra", new[]
        {
            "Neptuno tiene los vientos más rápidos del sistema solar: más de 2000 km/h.",
            "Está a 4500 millones de km del Sol: su año dura 165 años terrestres.",
            "Fue descubierto en 1846 con cálculos matemáticos, antes de verlo por telescopio.",
            "Tritón, su luna mayor, orbita al revés y tiene géiseres de nitrógeno.",
            "La Voyager 2 es la única nave que lo ha visitado, en 1989.",
        }, "Neptuno tiene los vientos más rápidos del sistema solar. En las tormentas las ráfagas cambian de dirección, y la Gran Mancha Oscura atrae la nave.");
        c.control.factorGravedad = 0.35f;
        Reglas3D(c, 235, 140);
        Ambiente(c, Kit.CieloDegradado("Cielo_Neptuno", new Color(0.02f, 0.05f, 0.22f), niebla, new Color(0.06f, 0.1f, 0.3f), new Color(0.8f, 0.9f, 1f), 0.0001f, 0.15f),
                 11.15f, new Color(0.75f, 0.85f, 1f), 0.85f, new Color(0.26f, 0.33f, 0.52f), "NIVEL 7 · NEPTUNO", 0.85f, true, niebla, 0.0045f);
        Guardar(c, "Nivel7_Neptuno");
    }

    // =====================================================================
    // NIVEL 8 · TIERRA (3D, reentrada y llegada a la base)
    // =====================================================================
    static void Tierra()
    {
        var c = Nuevo(808, new Vector3(40, -35, 0));
        const float giro = -20f, alturaBase = 6f;
        var basePos = EnMapa(metaBase, giro, false);
        Func<float, float, float> suelo = (x, z) =>
        {
            float r = Mathf.Sqrt(x * x + z * z);
            float h = 36f * Mathf.Pow(Kit.Fbm(x, z, 0.006f, 4, 8f), 1.4f) + Mathf.SmoothStep(0, 1, Mathf.InverseLerp(215, 340, r)) * 75f;
            float d = new Vector2(x - basePos.x, z - basePos.z).magnitude;
            return Mathf.Lerp(alturaBase, h, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(100, 150, d))); // explanada de la base
        };
        var pasto = Kit.Tex("Suelo_Tierra", "sparse_grass", new Color(0.78f, 1f, 0.7f), Vector2.one, 0.05f);
        var roca = Kit.Tex("Roca_Tierra", "rock_face_03", new Color(0.75f, 0.75f, 0.72f), new Vector2(2, 2));
        var metal = Kit.Tex("Metal_Base", "metal_plate", new Color(0.8f, 0.82f, 0.88f), new Vector2(3, 2), 0.5f);
        var chatarra = Kit.Tex("Chatarra_Espacial", "metal_plate", new Color(0.6f, 0.6f, 0.65f), Vector2.one, 0.6f);
        var panel = Kit.Emisivo("Panel_Solar", new Color(0.1f, 0.25f, 0.7f), 0.5f);

        Kit.Terreno("Terreno_Tierra", c.nivel, 860, 150, suelo, pasto, 16f);
        var m = Trazar(giro, false, suelo, new[] { 85f, 55f, 28f }, 11f, 125f);
        m.meta = new Vector3(basePos.x, alturaBase + 11f, basePos.z);
        for (int i = 0; i < m.muestras.Length; i++) Kit.Muestra(c.items, $"Muestra {i + 1}", m.muestras[i], true);
        for (int i = 0; i < m.combustibles.Length; i++) Kit.Combustible(c.items, $"Combustible {i + 1}", m.combustibles[i], true);
        PonerImpulsos(c, m, suelo);
        Esparcir(c, m, 34, 210, suelo, roca, 4, 11);
        Kit.Nubes(c.fondo, 22, 280, 60, 135, 16, 30, Kit.Translucido("Nube_Tierra", new Color(1f, 1f, 1f, 0.3f)), 808);
        Kit.Pieza(PrimitiveType.Sphere, "Luna", c.fondo, new Vector3(-520, 520, 900), Vector3.one * 95, Kit.Tex("Luna", "moon_01", Color.white, new Vector2(2, 1)));

        // Basura espacial: dos cinturones de chatarra y satelites viejos que giran en sentidos opuestos.
        var orbitas = new (float radio, float y, int n, float vel)[] { (118f, 82f, 24, 7f), (172f, 52f, 30, -5f) };
        foreach (var (radio, y, n, vel) in orbitas)
        {
            var g = Kit.Grupo($"Basura espacial (órbita {radio:0})", c.obs);
            g.localPosition = new Vector3(0, y, 0);
            g.gameObject.tag = "Obstaculo";
            var rb = g.gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            g.gameObject.AddComponent<Rotador>().gradosPorSegundo = vel;
            for (int i = 0; i < n; i++)
            {
                float a = (i + c.R(-0.3f, 0.3f)) * Mathf.PI * 2f / n, r = radio + c.R(-9f, 9f);
                var p = new Vector3(Mathf.Cos(a) * r, c.R(-9f, 9f), Mathf.Sin(a) * r);
                var pieza = Kit.Solido(PrimitiveType.Cube, i % 4 == 0 ? "Satélite viejo" : "Chatarra", g, p,
                                       i % 4 == 0 ? new Vector3(3.2f, 3.2f, 4.5f) : new Vector3(c.R(2, 7), c.R(0.6f, 3), c.R(2, 6)), chatarra, "Obstaculo");
                pieza.transform.localRotation = Quaternion.Euler(c.R(0, 360), c.R(0, 360), c.R(0, 360));
                if (i % 4 != 0) continue;
                Kit.Pieza(PrimitiveType.Cube, "Panel solar", pieza.transform, new Vector3(1.9f, 0, 0), new Vector3(2.6f, 0.06f, 0.8f), panel);
                Kit.Pieza(PrimitiveType.Cube, "Panel solar", pieza.transform, new Vector3(-1.9f, 0, 0), new Vector3(2.6f, 0.06f, 0.8f), panel);
            }
        }

        // Base de la mision: pista con luces, hangares, torre de control y el anillo de llegada sobre la pista.
        var ultimo = m.muestras[m.muestras.Length - 1];
        var haciaBase = m.meta - ultimo; haciaBase.y = 0;
        var b = Kit.Grupo("Base ODYSSEY", c.nivel);
        b.localPosition = new Vector3(basePos.x, alturaBase, basePos.z);
        b.localRotation = Quaternion.LookRotation(haciaBase);
        Kit.Solido(PrimitiveType.Cube, "Pista", b, new Vector3(0, 0.15f, 0), new Vector3(18, 0.4f, 96), Kit.Mat("Pista", "Standard", new Color(0.13f, 0.13f, 0.15f), 0.3f), "ColisionSegura");
        var linea = Kit.Emisivo("Pista_Linea", Color.white, 0.8f);
        var baliza = Kit.Emisivo("Pista_Baliza", new Color(0.3f, 0.8f, 1f), 2.5f);
        for (int i = -5; i <= 5; i++)
        {
            Kit.Pieza(PrimitiveType.Cube, "Línea central", b, new Vector3(0, 0.37f, i * 8.5f), new Vector3(0.5f, 0.02f, 4.5f), linea);
            Kit.Pieza(PrimitiveType.Sphere, "Baliza", b, new Vector3(-9.5f, 0.6f, i * 8.5f), Vector3.one * 0.7f, baliza);
            Kit.Pieza(PrimitiveType.Sphere, "Baliza", b, new Vector3(9.5f, 0.6f, i * 8.5f), Vector3.one * 0.7f, baliza);
        }
        // Edificio de ensamblaje (VAB) y laboratorio: modelos NASA.
        Kit.Modelo("vab", "Edificio de ensamblaje", b, new Vector3(-88, 0, 14), 90, 0.3f);
        Kit.Modelo("earth_lab", "Laboratorio de muestras", b, new Vector3(52, 0.3f, -34), 180, 0.6f);
        Kit.Solido(PrimitiveType.Cylinder, "Torre de control", b, new Vector3(30, 9, 0), new Vector3(5, 9, 5), metal, "Obstaculo");
        Kit.Pieza(PrimitiveType.Cylinder, "Cabina de la torre", b, new Vector3(30, 19.5f, 0), new Vector3(9, 1.6f, 9), Kit.Emisivo("Torre_Cabina", new Color(0.15f, 0.35f, 0.5f), 0.4f));
        Kit.Pieza(PrimitiveType.Cylinder, "Antena", b, new Vector3(30, 25, 0), new Vector3(0.3f, 4, 0.3f), metal);
        Kit.Pieza(PrimitiveType.Sphere, "Luz de la antena", b, new Vector3(30, 29.2f, 0), Vector3.one * 0.9f, Kit.Emisivo("Luz_Babor", new Color(1f, 0.15f, 0.15f), 2f));
        Kit.Anillo(b, new Vector3(0, 11f, 0), 9f, 0f, true);

        Jugador(c, ModoNave.Libre3D, m.inicio, m.yaw, 8, "la Tierra", 3, "", new[]
        {
            "La Tierra es el único planeta conocido con agua líquida en la superficie y con vida.",
            "Su atmósfera nos protege: quema la mayoría de los meteoritos y filtra la radiación del Sol.",
            "Hay miles de fragmentos de basura espacial en órbita: cuidar el espacio también es cuidar el planeta.",
        }, "Última etapa: recoge las 3 cápsulas de datos mientras bajas desde la órbita. Cuidado con los cinturones de basura espacial que giran.");
        c.reglas.mensajeVictoria = "ASTRA: ¡Bienvenido a casa! Entregamos las muestras de los siete planetas. MISIÓN PLANETARIA cumplida, piloto.";
        Reglas3D(c, 235, 180);
        var cielo = Kit.CieloDegradado("Cielo_Tierra", new Color(0.2f, 0.45f, 0.88f), new Color(0.68f, 0.8f, 0.95f), new Color(0.5f, 0.62f, 0.62f), new Color(1f, 0.98f, 0.9f), 0.0004f, 0.2f);
        Ambiente(c, cielo, 9.81f, new Color(1f, 0.97f, 0.9f), 1.3f, new Color(0.45f, 0.5f, 0.58f), "NIVEL 8 · TIERRA", 1.19f, true, new Color(0.68f, 0.8f, 0.95f), 0.0013f);
        Guardar(c, "Nivel8_Tierra");
    }

    // ---------- Escenas en orbita (sin reglas de nivel) ----------

    static void NaveLibre3D(Ctx c, Vector3 pos, float yaw)
    {
        c.nave = Kit.Nave(pos, ModoNave.Libre3D, yaw);
        var adelante = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        c.cam = Kit.Camara(pos - adelante * 13f + Vector3.up * 4.5f, 62, 3200);
        c.cam.transform.rotation = Quaternion.LookRotation(adelante);
        var seg = c.cam.gameObject.AddComponent<CamaraPersecucion>();
        seg.objetivo = c.nave.transform; seg.sueloMinimo = -99999f;
    }

    static PlanetaAmbiente AmbienteOrbita(Ctx c, GameObject sistema, string cieloNombre)
    {
        var cielo = CieloEspacio(cieloNombre);
        var amb = sistema.AddComponent<PlanetaAmbiente>();
        amb.skyboxPlaneta = cielo; amb.luzSol = c.luz; amb.gravedad = 0f;
        amb.colorSol = new Color(1f, 0.97f, 0.92f); amb.intensidadSol = 1.25f; amb.luzAmbiente = new Color(0.3f, 0.33f, 0.42f);
        RenderSettings.skybox = cielo;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = amb.luzAmbiente;
        RenderSettings.fog = false;
        c.luz.color = amb.colorSol; c.luz.intensity = amb.intensidadSol;
        return amb;
    }

    // La Tierra vista desde la orbita: esfera enorme bajo la escena, con un halo de atmosfera.
    static void TierraDesdeOrbita(Ctx c)
    {
        var p = new Vector3(0, -1350, 250);
        var giro = Quaternion.Euler(62, 0, 24); // el ecuador mira hacia la escena, no el polo
        Kit.Planeta("Tierra", c.fondo, p, 2300, Kit.MatPlaneta("Tierra_Orbita", "earth_day", Color.white, 0.3f)).transform.localRotation = giro;
        var mNubes = Kit.Aditivo("Tierra_Nubes", new Color(0.28f, 0.28f, 0.28f, 0.5f));
        mNubes.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Kit.DirNasa + "/planetas/earth_clouds.jpg");
        var nubes = Kit.Planeta("Nubes", c.fondo, p, 2312, mNubes);
        nubes.transform.localRotation = giro;
        var rot = nubes.AddComponent<Rotador>(); rot.gradosPorSegundo = 0.25f; rot.eje = giro * Vector3.up;
        Kit.Planeta("Atmósfera", c.fondo, p, 2350, Kit.Aditivo("Tierra_Atmosfera", new Color(0.25f, 0.5f, 1f, 0.045f)));
    }

    // =====================================================================
    // ESTACION DE RECARGA (3D): espiral de latas alrededor de la estacion, contra el reloj
    // =====================================================================
    static void Recarga()
    {
        var c = Nuevo(999, new Vector3(28, -150, 0));
        Kit.Estrellas(c.fondo, 520, true, 999);
        DiscoSol(c, 1900, 110);
        TierraDesdeOrbita(c);
        Kit.Modelo("iss_exterior", "Estación de recarga", c.nivel, new Vector3(20, -5, -9), 0, 1f);
        Kit.Modelo("transit_vehicle", "Carguero de combustible", c.nivel, new Vector3(-150, 34, 120), 120, 1.8f);
        var roca = Kit.Tex("Meteorito_Frio", "moon_rock_05", new Color(0.45f, 0.4f, 0.42f), Vector2.one, 0.35f);

        // Espiral de latas alrededor de la estacion: seguirla entera con turbo da el tanque lleno.
        Vector3 P(float i)
        {
            float a = i * 0.2f, r = 105f + 14f * Mathf.Sin(i * 0.45f);
            return new Vector3(Mathf.Sin(a) * r, 22f * Mathf.Sin(i * 0.3f), -Mathf.Cos(a) * r);
        }
        const int total = 46;
        for (int i = 0; i < total; i++)
        {
            var faro = Kit.Combustible(c.items, $"Combustible {i + 1}", P(i), true).transform.Find("Faro");
            if (faro) UnityEngine.Object.DestroyImmediate(faro.gameObject); // en el espacio no hay "arriba": sin haz de luz
        }
        var mov = Kit.Grupo("Meteoritos", c.obs);
        var imp = Kit.Grupo("Anillos de impulso", c.nivel);
        for (int i = 5; i < total; i += 5)
        {
            var p = P(i + 0.5f); var tang = (P(i + 1) - P(i)).normalized;
            if (i % 10 == 0) Kit.AnilloImpulso(imp, p, Quaternion.LookRotation(tang).eulerAngles.y);
            else
            {
                var radial = new Vector3(p.x, 0, p.z).normalized;
                Kit.RocaMovil("Meteorito", mov, p, Vector3.one * 6f, roca, i, radial * 11f + Vector3.up * 4f, 0.9f, i * 1.1f);
            }
        }

        var inicio = P(-2.2f);
        NaveLibre3D(c, inicio, Quaternion.LookRotation(P(0) - inicio).eulerAngles.y);
        var reglas = c.nave.AddComponent<NaveRecarga>();
        reglas.porLata = 0.4f;
        c.nave.AddComponent<NaveControl>().modo = ModoNave.Libre3D;

        var sistema = new GameObject("Sistema");
        AmbienteOrbita(c, sistema, "Skybox_Recarga");
        var est = sistema.AddComponent<EstacionRecarga>();
        est.nave = c.nave.transform; est.duracion = 45f; est.radio = 190f; est.latasTotales = total;
        reglas.estacion = est;
        Guardar(c, EstadoMision.EscenaRecarga);
    }

    // =====================================================================
    // BASE ORBITAL ODYSSEY: mundo central. Un portal por planeta; cada planeta completado abre el siguiente.
    // =====================================================================
    static void BaseOrbital()
    {
        var c = Nuevo(4242, new Vector3(22, -140, 0));
        Kit.Estrellas(c.fondo, 620, true, 4242);
        DiscoSol(c, 1900, 110);
        TierraDesdeOrbita(c);
        Kit.Modelo("iss_exterior", "Estación ODYSSEY", c.nivel, new Vector3(20, -5, -9), 0, 1f);
        Kit.Modelo("transit_vehicle", "Nave nodriza ODYSSEY", c.nivel, new Vector3(-70, 48, -62), 35, 2.2f);

        var planetas = new (string nombre, Material mat, float tam)[]
        {
            ("MERCURIO", Kit.MatPlaneta("Planeta_Mercurio", "moon_color", new Color(0.85f, 0.8f, 0.76f)), 44f),
            ("VENUS",    Kit.Tex("Planeta_Venus", "red_sand", new Color(1f, 0.85f, 0.45f), new Vector2(2, 1)), 56f),
            ("MARTE",    Kit.MatPlaneta("Planeta_Marte", "mars_color", Color.white), 50f),
            ("JÚPITER",  Kit.Tex("Planeta_Jupiter", "rock_face_03", new Color(1f, 0.78f, 0.55f), new Vector2(1, 5)), 86f),
            ("SATURNO",  Kit.Tex("Planeta_Saturno", "rock_face_03", new Color(1f, 0.9f, 0.62f), new Vector2(1, 6)), 74f),
            ("URANO",    Kit.Mat("Planeta_Urano", "Standard", new Color(0.55f, 0.9f, 0.92f), 0.4f), 64f),
            ("NEPTUNO",  Kit.Mat("Planeta_Neptuno", "Standard", new Color(0.18f, 0.32f, 0.9f), 0.4f), 62f),
            ("LA TIERRA", Kit.MatPlaneta("Planeta_Tierra", "earth_day", Color.white, 0.3f), 58f),
        };
        var colores = new[]
        {
            new Color(0.8f, 0.78f, 0.75f), new Color(1f, 0.7f, 0.2f), new Color(1f, 0.35f, 0.2f), new Color(1f, 0.6f, 0.35f),
            new Color(1f, 0.85f, 0.45f), new Color(0.4f, 0.95f, 0.95f), new Color(0.25f, 0.45f, 1f), new Color(0.3f, 1f, 0.45f),
        };
        var portales = Kit.Grupo("Portales", c.nivel);
        for (int i = 0; i < planetas.Length; i++)
        {
            float a = i * Mathf.PI * 2f / planetas.Length;
            var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
            var pos = dir * 178f + Vector3.up * (58f + 16f * Mathf.Sin(i * 1.9f));
            var anillo = Kit.Anillo(portales, pos, 13f, Quaternion.LookRotation(dir).eulerAngles.y, true);
            anillo.name = "Portal " + planetas[i].nombre; anillo.tag = "Untagged";
            var faro = anillo.transform.Find("Faro"); if (faro) UnityEngine.Object.DestroyImmediate(faro.gameObject);
            var mAro = Kit.Emisivo("Portal_" + (i + 1), colores[i], 1.4f);
            var mVelo = Kit.Aditivo("Portal_Velo_" + (i + 1), new Color(colores[i].r, colores[i].g, colores[i].b, 0.05f));
            foreach (var r in anillo.GetComponentsInChildren<Renderer>()) r.sharedMaterial = r.name == "Portal" ? mVelo : mAro;
            var portal = anillo.AddComponent<PortalPlaneta>();
            portal.numero = i + 1; portal.escena = Escenas[i]; portal.nombre = planetas[i].nombre;

            // El planeta, detras de su portal.
            var pp = pos + dir * (70f + planetas[i].tam * 0.5f);
            var esfera = Kit.Planeta("Planeta " + planetas[i].nombre, c.fondo, pp, planetas[i].tam, planetas[i].mat);
            esfera.transform.localRotation = Quaternion.Euler(0, 0, i == 5 ? 98f : 12f);
            esfera.AddComponent<Rotador>().gradosPorSegundo = 3f;
            if (i == 4) // anillos de Saturno
            {
                var an = Kit.Pieza(PrimitiveType.Cylinder, "Anillos", c.fondo, pp, new Vector3(planetas[i].tam * 2.1f, 0.15f, planetas[i].tam * 2.1f),
                                   Kit.Translucido("Planeta_Saturno_Anillos", new Color(0.92f, 0.84f, 0.65f, 0.55f)));
                an.transform.localRotation = Quaternion.Euler(18, 0, 12);
                an.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        NaveLibre3D(c, new Vector3(0, 66, -40), 0);
        c.nave.AddComponent<NaveControl>().modo = ModoNave.Libre3D;
        c.nave.AddComponent<NaveLibre>();
        var sistema = new GameObject("Sistema");
        AmbienteOrbita(c, sistema, "Skybox_Base");
        var b = sistema.AddComponent<BaseOrbital>();
        b.nave = c.nave.transform; b.radio = 270f;
        Guardar(c, EstadoMision.EscenaBase);
    }
}
