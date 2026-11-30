using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Genera Assets/Scenes/Nivel1_Mercurio.unity: nivel 2.5D de dificultad baja.
// Mercurio: cielo negro (casi no tiene atmosfera), Sol enorme, gravedad 3.7 m/s2,
// obstaculos = crateres y rocas estaticas.
public static class ConstruirNivel1
{
    public const string Ruta = "Assets/Scenes/Nivel1_Mercurio.unity";
    static readonly Dictionary<string, Material> mats = new();

    [MenuItem("Mision Planetaria/Regenerar Nivel 1 (Mercurio)")]
    public static void Construir()
    {
        CrearTags("ColisionSegura", "Aterrizaje", "Combustible", "Muestra", "Obstaculo");
        System.IO.Directory.CreateDirectory("Assets/Materiales");
        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // --- Cielo, Sol y estrellas ---
        var sky = Mat("Skybox_Mercurio", "Skybox/Procedural", Color.black);
        sky.SetFloat("_SunDisk", 0); sky.SetFloat("_AtmosphereThickness", 0f);
        sky.SetColor("_SkyTint", Color.black); sky.SetColor("_GroundColor", new Color(0.02f, 0.02f, 0.03f));
        sky.SetFloat("_Exposure", 0.2f);

        var luz = new GameObject("Sol (Directional Light)").AddComponent<Light>();
        luz.type = LightType.Directional; luz.shadows = LightShadows.Soft;
        luz.transform.rotation = Quaternion.Euler(35, -30, 0);

        var fondo = new GameObject("Fondo").transform;
        var sol = Pieza(PrimitiveType.Sphere, "Sol gigante", fondo, new Vector3(260, 140, 900), Vector3.one * 160, Unlit("Sol", new Color(1f, 0.95f, 0.75f)));
        var estrella = Unlit("Estrella", Color.white);
        var rnd = new System.Random(88);
        for (int i = 0; i < 260; i++)
        {
            var p = new Vector3(rnd.Next(-500, 700), rnd.Next(-20, 380), rnd.Next(500, 850));
            Pieza(PrimitiveType.Sphere, "Estrella", fondo, p, Vector3.one * (float)(0.8 + rnd.NextDouble() * 1.6), estrella);
        }

        // --- Terreno ---
        var suelo = Mat("Suelo_Mercurio", "Standard", new Color(0.42f, 0.40f, 0.38f));
        var roca = Mat("Roca_Mercurio", "Standard", new Color(0.55f, 0.42f, 0.35f));
        var crater = Mat("Crater", "Standard", new Color(0.18f, 0.17f, 0.17f));
        var nivel = new GameObject("Nivel").transform;
        Solido(PrimitiveType.Cube, "Suelo", nivel, new Vector3(70, -2, 14), new Vector3(240, 4, 90), suelo, "ColisionSegura");
        for (int i = 0; i < 9; i++) // montanas de fondo (sin colision)
            Pieza(PrimitiveType.Cube, "Montaña", nivel, new Vector3(-20 + i * 22, 2 + i % 3 * 2, 30 + i % 2 * 15),
                  new Vector3(26, 14 + i % 3 * 6, 10), Mat("Montaña_Fondo", "Standard", new Color(0.24f, 0.23f, 0.23f))).transform.rotation = Quaternion.Euler(0, 0, 45);
        var limite = Solido(PrimitiveType.Cube, "Limite izquierdo", nivel, new Vector3(-14, 25, 0), new Vector3(2, 60, 10), suelo, "ColisionSegura");
        limite.GetComponent<Renderer>().enabled = false;
        limite = Solido(PrimitiveType.Cube, "Limite derecho", nivel, new Vector3(146, 25, 0), new Vector3(2, 60, 10), suelo, "ColisionSegura");
        limite.GetComponent<Renderer>().enabled = false;
        Solido(PrimitiveType.Cube, "Techo", nivel, new Vector3(66, 46, 0), new Vector3(170, 2, 10), suelo, "ColisionSegura").GetComponent<Renderer>().enabled = false;

        // --- Plataformas ---
        var plat = Mat("Plataforma", "Standard", new Color(0.75f, 0.75f, 0.78f));
        var llegada = Mat("Plataforma_Llegada", "Standard", new Color(0.2f, 0.85f, 0.3f));
        Solido(PrimitiveType.Cube, "Plataforma de despegue", nivel, new Vector3(0, 0.5f, 0), new Vector3(7, 1, 7), plat, "ColisionSegura");
        var pista = Solido(PrimitiveType.Cube, "Plataforma de llegada", nivel, new Vector3(130, 0.5f, 0), new Vector3(9, 1, 7), llegada, "Aterrizaje");

        // --- Obstaculos: rocas estaticas y crateres ---
        var obs = new GameObject("Obstaculos").transform;
        var pilar = Solido(PrimitiveType.Cube, "Pilar de roca", obs, new Vector3(16, 5, 0), new Vector3(4, 10, 6), roca, "Obstaculo");
        Crater(obs, 34, crater, roca);
        Solido(PrimitiveType.Cube, "Roca baja", obs, new Vector3(56, 3, 0), new Vector3(8, 6, 6), roca, "Obstaculo");
        Solido(PrimitiveType.Cube, "Saliente", obs, new Vector3(56, 22, 0), new Vector3(8, 16, 6), roca, "Obstaculo");
        Solido(PrimitiveType.Sphere, "Roca redonda", obs, new Vector3(76, 4, 0), new Vector3(9, 11, 7), roca, "Obstaculo");
        Solido(PrimitiveType.Cube, "Muro alto", obs, new Vector3(90, 9, 0), new Vector3(3, 18, 6), roca, "Obstaculo").transform.rotation = Quaternion.Euler(0, 0, -8);
        Solido(PrimitiveType.Sphere, "Roca flotante", obs, new Vector3(104, 15, 0), new Vector3(7, 5, 6), roca, "Obstaculo");
        Crater(obs, 114, crater, roca);

        // --- Muestras (forma de diamante) y combustible (forma de cilindro) ---
        var mMuestra = Mat("Muestra", "Standard", new Color(0.2f, 0.85f, 0.4f));
        var mComb = Mat("Combustible", "Standard", new Color(1f, 0.8f, 0.1f));
        var items = new GameObject("Recolectables").transform;
        var muestras = new[] {
            Recolectable(PrimitiveType.Cube, "Muestra 1", items, new Vector3(25, 3, 0), Vector3.one * 1.3f, mMuestra, "Muestra"),
            Recolectable(PrimitiveType.Cube, "Muestra 2", items, new Vector3(56, 10, 0), Vector3.one * 1.3f, mMuestra, "Muestra"),
            Recolectable(PrimitiveType.Cube, "Muestra 3", items, new Vector3(104, 6.5f, 0), Vector3.one * 1.3f, mMuestra, "Muestra"),
        };
        foreach (var m in muestras) m.transform.rotation = Quaternion.Euler(45, 0, 45);
        var combustibles = new[] {
            Recolectable(PrimitiveType.Cylinder, "Combustible 1", items, new Vector3(42, 12, 0), new Vector3(1, 0.8f, 1), mComb, "Combustible"),
            Recolectable(PrimitiveType.Cylinder, "Combustible 2", items, new Vector3(82, 16, 0), new Vector3(1, 0.8f, 1), mComb, "Combustible"),
        };

        // --- Nave ODYSSEY-01 ---
        var nave = CrearNave(new Vector3(0, 1.05f, 0));
        var reglas = nave.GetComponent<NaveColisiones>();

        // --- Camara, ambiente, HUD ---
        var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cam.tag = "MainCamera";
        var c = cam.GetComponent<Camera>(); c.fieldOfView = 50; c.farClipPlane = 1500; c.clearFlags = CameraClearFlags.Skybox;
        cam.transform.position = new Vector3(0, 6, -32);
        var seg = cam.AddComponent<CamaraSeguir>(); seg.objetivo = nave.transform; seg.minX = -2; seg.maxX = 132;

        var sistema = new GameObject("Sistema");
        var amb = sistema.AddComponent<PlanetaAmbiente>();
        amb.skyboxPlaneta = sky; amb.luzSol = luz; amb.gravedad = 3.7f;
        amb.colorSol = new Color(1f, 0.97f, 0.9f); amb.intensidadSol = 1.25f; amb.luzAmbiente = new Color(0.28f, 0.27f, 0.3f);
        var hud = sistema.AddComponent<HUDNivel>(); hud.nave = reglas; hud.titulo = "NIVEL 1 · MERCURIO";
        var cap = sistema.AddComponent<CapturadorNivel>();
        cap.nave = reglas; cap.obstaculo = pilar.transform; cap.aterrizaje = pista.transform;
        cap.muestras = System.Array.ConvertAll(muestras, m => m.transform);
        cap.combustibles = System.Array.ConvertAll(combustibles, m => m.transform);

        RenderSettings.skybox = sky;
        EditorSceneManager.SaveScene(escena, Ruta);
    }

    static GameObject CrearNave(Vector3 pos)
    {
        var raiz = new GameObject("ODYSSEY-01");
        raiz.transform.position = pos;
        var rb = raiz.AddComponent<Rigidbody>();
        rb.mass = 1f; rb.linearDamping = 0.35f; rb.angularDamping = 4f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        var col = raiz.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0, 1.6f, 0); col.height = 3.2f; col.radius = 0.75f;

        var casco = Mat("Nave_Casco", "Standard", new Color(0.92f, 0.92f, 0.95f));
        var naranja = Mat("Nave_Naranja", "Standard", new Color(1f, 0.5f, 0.1f));
        var vidrio = Mat("Nave_Vidrio", "Standard", new Color(0.2f, 0.6f, 1f));
        var t = raiz.transform;
        Pieza(PrimitiveType.Cylinder, "Cuerpo", t, new Vector3(0, 1.5f, 0), new Vector3(1.2f, 1.1f, 1.2f), casco);
        Pieza(PrimitiveType.Sphere, "Punta", t, new Vector3(0, 2.8f, 0), new Vector3(1.2f, 1.4f, 1.2f), naranja);
        Pieza(PrimitiveType.Sphere, "Ventana", t, new Vector3(0, 1.9f, -0.5f), new Vector3(0.55f, 0.55f, 0.3f), vidrio);
        Pieza(PrimitiveType.Cylinder, "Tobera", t, new Vector3(0, 0.3f, 0), new Vector3(0.8f, 0.2f, 0.8f), naranja);
        for (int i = 0; i < 3; i++)
        {
            var a = Pieza(PrimitiveType.Cube, "Aleta", t, Vector3.zero, new Vector3(0.12f, 0.9f, 0.7f), naranja);
            a.transform.localRotation = Quaternion.Euler(0, i * 120, 0);
            a.transform.localPosition = a.transform.localRotation * new Vector3(0, 0.55f, -0.7f) ;
            a.transform.localRotation *= Quaternion.Euler(0, 90, 0);
        }

        var fuego = new GameObject("Fuego del propulsor", typeof(ParticleSystem));
        fuego.transform.SetParent(t, false);
        fuego.transform.localPosition = new Vector3(0, 0.1f, 0);
        fuego.transform.localRotation = Quaternion.Euler(90, 0, 0);
        var ps = fuego.GetComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false; main.loop = true; main.startLifetime = 0.35f; main.startSpeed = 9f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.3f), new Color(1f, 0.35f, 0.05f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission; em.rateOverTime = 90;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 12; sh.radius = 0.25f;
        var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0));
        fuego.GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Particle.mat");

        raiz.AddComponent<NaveColisiones>();
        raiz.AddComponent<NaveControl>();
        return raiz;
    }

    static void Crater(Transform padre, float x, Material fondo, Material borde)
    {
        var c = Pieza(PrimitiveType.Cylinder, "Cráter", padre, new Vector3(x, -0.05f, 0), new Vector3(12, 0.1f, 8), fondo);
        Solido(PrimitiveType.Sphere, "Borde del cráter", padre, new Vector3(x - 6.5f, 0.5f, 0), new Vector3(4, 3.5f, 6), borde, "Obstaculo");
        Solido(PrimitiveType.Sphere, "Borde del cráter", padre, new Vector3(x + 6.5f, 0.5f, 0), new Vector3(4, 3.5f, 6), borde, "Obstaculo");
        Solido(PrimitiveType.Cylinder, "Fondo del cráter", padre, new Vector3(x, 0.1f, 0), new Vector3(7, 0.3f, 6), fondo, "Obstaculo");
    }

    // ---------- utilidades ----------

    static GameObject Pieza(PrimitiveType tipo, string nombre, Transform padre, Vector3 pos, Vector3 escala, Material m)
    {
        var go = GameObject.CreatePrimitive(tipo);
        go.name = nombre;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos; go.transform.localScale = escala;
        go.GetComponent<Renderer>().sharedMaterial = m;
        return go;
    }

    static GameObject Solido(PrimitiveType tipo, string nombre, Transform padre, Vector3 pos, Vector3 escala, Material m, string tag)
    {
        var go = GameObject.CreatePrimitive(tipo);
        go.name = nombre; go.tag = tag;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos; go.transform.localScale = escala;
        go.GetComponent<Renderer>().sharedMaterial = m;
        go.isStatic = true;
        return go;
    }

    static GameObject Recolectable(PrimitiveType tipo, string nombre, Transform padre, Vector3 pos, Vector3 escala, Material m, string tag)
    {
        var go = Solido(tipo, nombre, padre, pos, escala, m, tag);
        go.isStatic = false;
        go.GetComponent<Collider>().isTrigger = true;
        go.AddComponent<Girar>();
        return go;
    }

    static Material Mat(string nombre, string shader, Color color)
    {
        string ruta = $"Assets/Materiales/{nombre}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (!m) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, ruta); }
        m.shader = Shader.Find(shader);
        if (m.HasProperty("_Color")) m.color = color;
        if (shader == "Standard") m.SetFloat("_Glossiness", 0.15f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Unlit(string nombre, Color c) => Mat(nombre, "Unlit/Color", c);

    static void CrearTags(params string[] nuevos)
    {
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var tags = tm.FindProperty("tags");
        foreach (var n in nuevos)
        {
            bool existe = false;
            for (int i = 0; i < tags.arraySize; i++) if (tags.GetArrayElementAtIndex(i).stringValue == n) existe = true;
            if (existe) continue;
            tags.InsertArrayElementAtIndex(tags.arraySize);
            tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = n;
        }
        tm.ApplyModifiedPropertiesWithoutUndo();
    }
}
