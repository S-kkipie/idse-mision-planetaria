using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Piezas compartidas para generar las escenas por codigo: materiales con texturas de Poly Haven (CC0),
// rocas reales (modelos moon_rock de Poly Haven), terreno 3D, la nave, muestras, combustible y peligros.
public static class Kit
{
    public const string DirMat = "Assets/Materiales", DirTex = "Assets/PolyHaven/Texturas",
                        DirMod = "Assets/PolyHaven/Modelos", DirMallas = "Assets/Mallas";
    static readonly string[] modelosRoca = { "moon_rock_01", "moon_rock_03", "moon_rock_05" };
    static readonly Dictionary<int, Mesh> mallasRoca = new();

    // ---------- Preparacion de assets ----------

    public static void PrepararAssets()
    {
        System.IO.Directory.CreateDirectory(DirMat);
        System.IO.Directory.CreateDirectory(DirMallas);
        AssetDatabase.Refresh();
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { DirTex }))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            if (!ruta.EndsWith("_nor.jpg")) continue;
            var imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
            if (imp && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
        }
        foreach (var m in modelosRoca)
        {
            var imp = AssetImporter.GetAtPath($"{DirMod}/{m}.fbx") as ModelImporter;
            if (imp && (!imp.isReadable || imp.materialImportMode != ModelImporterMaterialImportMode.None))
            {
                imp.isReadable = true; // necesario para MeshCollider con escala no uniforme
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.SaveAndReimport();
            }
        }
        if (AssetDatabase.IsValidFolder(DirNasa))
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { DirNasa }))
            {
                string ruta = AssetDatabase.GUIDToAssetPath(guid);
                if (!ruta.EndsWith("_n.png")) continue;
                var imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
                if (imp && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
            }
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { DirNasa }))
            {
                var imp = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as ModelImporter;
                if (imp && !imp.isReadable) { imp.isReadable = true; imp.SaveAndReimport(); }
            }
        }
        mallasRoca.Clear();
        CrearTags("ColisionSegura", "Aterrizaje", "Combustible", "Muestra", "Obstaculo", "Meta");
    }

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

    // ---------- Modelos NASA (convertidos de GLB a FBX con Blender) ----------

    public const string DirNasa = "Assets/NASA";

    // Coloca un modelo de Assets/NASA/<archivo>/<archivo>.fbx. Con colision, cada malla es un obstaculo solido.
    public static GameObject Modelo(string archivo, string nombre, Transform padre, Vector3 pos, float yaw, float escala,
                                    bool colision = true, string tag = "Obstaculo")
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{DirNasa}/{archivo}/{archivo}.fbx");
        if (!prefab) { Debug.LogWarning("MODELO_FALTA " + archivo); var vacio = new GameObject(nombre); vacio.transform.SetParent(padre, false); return vacio; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0, yaw, 0) * go.transform.localRotation;
        go.transform.localScale *= escala;
        if (colision)
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                if (!mf.sharedMesh) continue;
                mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                mf.gameObject.tag = tag;
            }
        return go;
    }

    // Material de planeta con una textura real (Assets/NASA/planetas/<textura>.jpg, mapas de la NASA).
    public static Material MatPlaneta(string nombre, string textura, Color tinte, float brillo = 0.15f)
    {
        var m = Mat(nombre, "Standard", tinte, brillo);
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DirNasa}/planetas/{textura}.jpg");
        if (!t) Debug.LogWarning("TEXTURA_FALTA " + textura);
        m.mainTexture = t; m.mainTextureScale = Vector2.one;
        EditorUtility.SetDirty(m);
        return m;
    }

    // Esfera de alta resolucion (hecha en Blender): los planetas grandes no se ven facetados.
    public static GameObject Planeta(string nombre, Transform padre, Vector3 pos, float diametro, Material m)
    {
        var malla = AssetDatabase.LoadAssetAtPath<Mesh>($"{DirNasa}/planetas/esfera_hd.fbx");
        if (!malla) { Debug.LogWarning("MODELO_FALTA esfera_hd"); return Pieza(PrimitiveType.Sphere, nombre, padre, pos, Vector3.one * diametro, m); }
        var go = new GameObject(nombre, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos; go.transform.localScale = Vector3.one * diametro;
        go.GetComponent<MeshFilter>().sharedMesh = malla;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    // ---------- Materiales ----------

    public static Material Mat(string nombre, string shader, Color color, float brillo = 0.15f)
    {
        string ruta = $"{DirMat}/{nombre}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        var sh = Shader.Find(shader);
        if (!sh) { Debug.LogError("Shader no encontrado: " + shader); sh = Shader.Find("Standard"); }
        if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, ruta); }
        m.shader = sh;
        if (m.HasProperty("_Color")) m.color = color;
        if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", color);
        if (shader == "Standard")
        {
            m.SetFloat("_Glossiness", brillo);
            m.mainTexture = null; m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP");
            m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black);
            m.mainTextureScale = Vector2.one;
        }
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    // Standard con textura de Poly Haven (difusa + normal). "textura" = nombre base, p. ej. "moon_01".
    public static Material Tex(string nombre, string textura, Color tinte, Vector2 repeticion, float brillo = 0.1f)
    {
        var m = Mat(nombre, "Standard", tinte, brillo);
        var d = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DirTex}/{textura}_diff.jpg");
        if (!d) d = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DirMod}/{textura}_diff.jpg");
        if (!d) Debug.LogError("Textura no encontrada: " + textura);
        m.mainTexture = d; m.mainTextureScale = repeticion;
        var n = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DirTex}/{textura}_nor.jpg");
        if (n) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 1.2f); }
        EditorUtility.SetDirty(m);
        return m;
    }

    public static Material Emisivo(string nombre, Color color, float intensidad = 0.8f)
    {
        var m = Mat(nombre, "Standard", color, 0.4f);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        m.SetColor("_EmissionColor", color * intensidad);
        EditorUtility.SetDirty(m);
        return m;
    }

    public static Material Unlit(string nombre, Color c) => Mat(nombre, "Unlit/Color", c);
    // Luz aditiva (faros, rayos, portales). Se ve por los dos lados y no recibe sombras.
    public static Material Aditivo(string nombre, Color c) => Mat(nombre, "Legacy Shaders/Particles/Additive", c);
    // Semitransparente iluminado (nubes, anillos de polvo).
    public static Material Translucido(string nombre, Color c) => Mat(nombre, "Legacy Shaders/Transparent/Diffuse", c);

    public static Material Cielo(string nombre, Color tinte, Color suelo, float atmosfera, float exposicion, bool discoSol, float tamSol = 0.05f)
    {
        var m = Mat(nombre, "Skybox/Procedural", Color.white);
        m.SetColor("_SkyTint", tinte); m.SetColor("_GroundColor", suelo);
        m.SetFloat("_AtmosphereThickness", atmosfera); m.SetFloat("_Exposure", exposicion);
        m.SetFloat("_SunDisk", discoSol ? 2 : 0); m.SetFloat("_SunSize", tamSol); m.SetFloat("_SunSizeConvergence", 5);
        m.DisableKeyword("_SUNDISK_NONE"); m.DisableKeyword("_SUNDISK_SIMPLE"); m.DisableKeyword("_SUNDISK_HIGH_QUALITY");
        m.EnableKeyword(discoSol ? "_SUNDISK_HIGH_QUALITY" : "_SUNDISK_NONE");
        EditorUtility.SetDirty(m);
        return m;
    }

    // Cielo con degradado propio (shader MisionPlanetaria/CieloDegradado). tamSol = 0 quita el disco solar.
    public static Material CieloDegradado(string nombre, Color arriba, Color horizonte, Color abajo, Color sol, float tamSol, float resplandor = 0.35f)
    {
        var m = Mat(nombre, "MisionPlanetaria/CieloDegradado", Color.white);
        m.SetColor("_Arriba", arriba); m.SetColor("_Horizonte", horizonte); m.SetColor("_Abajo", abajo);
        m.SetColor("_SolColor", sol); m.SetFloat("_SolTam", tamSol); m.SetFloat("_Resplandor", resplandor);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- Primitivas ----------

    public static GameObject Pieza(PrimitiveType tipo, string nombre, Transform padre, Vector3 pos, Vector3 escala, Material m)
    {
        var go = GameObject.CreatePrimitive(tipo);
        go.name = nombre;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos; go.transform.localScale = escala;
        go.GetComponent<Renderer>().sharedMaterial = m;
        return go;
    }

    public static GameObject Solido(PrimitiveType tipo, string nombre, Transform padre, Vector3 pos, Vector3 escala, Material m, string tag)
    {
        var go = GameObject.CreatePrimitive(tipo);
        go.name = nombre; go.tag = tag;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos; go.transform.localScale = escala;
        go.GetComponent<Renderer>().sharedMaterial = m;
        return go;
    }

    public static Transform Grupo(string nombre, Transform padre = null)
    {
        var t = new GameObject(nombre).transform;
        if (padre) t.SetParent(padre, false);
        return t;
    }

    // ---------- Rocas (modelos reales) ----------

    static Mesh MallaRoca(int variante)
    {
        variante = ((variante % modelosRoca.Length) + modelosRoca.Length) % modelosRoca.Length;
        if (mallasRoca.TryGetValue(variante, out var m) && m) return m;
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{DirMod}/{modelosRoca[variante]}.fbx");
        Mesh mejor = null;
        if (fbx)
            foreach (var mf in fbx.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh && (!mejor || mf.sharedMesh.vertexCount > mejor.vertexCount)) mejor = mf.sharedMesh;
        if (!mejor) Debug.LogError("Modelo de roca no encontrado: " + modelosRoca[variante]);
        mallasRoca[variante] = mejor;
        return mejor;
    }

    // Roca con colision convexa. "tam" = tamano aproximado en metros (ancho, alto, fondo).
    public static GameObject Roca(string nombre, Transform padre, Vector3 pos, Vector3 tam, Material m, string tag = "Obstaculo",
                                  int variante = 0, Vector3? giro = null, bool colision = true)
    {
        var raiz = new GameObject(nombre) { tag = tag };
        raiz.transform.SetParent(padre, false);
        raiz.transform.localPosition = pos;
        raiz.transform.localRotation = Quaternion.Euler(giro ?? Vector3.zero);
        raiz.transform.localScale = tam;
        var malla = MallaRoca(variante);
        if (!malla) { Solido(PrimitiveType.Sphere, "Malla", raiz.transform, Vector3.zero, Vector3.one, m, tag); return raiz; }
        var hijo = new GameObject("Malla") { tag = tag };
        hijo.transform.SetParent(raiz.transform, false);
        var b = malla.bounds;
        // Se normaliza cada eje a 1 para que "tam" sea el tamano real, sin importar las proporciones del modelo.
        var k = new Vector3(1f / b.size.x, 1f / b.size.y, 1f / b.size.z);
        hijo.transform.localScale = k;
        hijo.transform.localPosition = -Vector3.Scale(b.center, k);
        hijo.AddComponent<MeshFilter>().sharedMesh = malla;
        hijo.AddComponent<MeshRenderer>().sharedMaterial = m;
        if (colision)
        {
            var mc = hijo.AddComponent<MeshCollider>();
            mc.sharedMesh = malla; mc.convex = true;
        }
        return raiz;
    }

    public static GameObject RocaMovil(string nombre, Transform padre, Vector3 pos, Vector3 tam, Material m, int variante,
                                       Vector3 amplitud, float velocidad, float fase)
    {
        var go = Roca(nombre, padre, pos, tam, m, "Obstaculo", variante, new Vector3(fase * 40f, fase * 70f, 0));
        var rb = go.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
        var mov = go.AddComponent<ObstaculoMovil>();
        mov.amplitud = amplitud; mov.velocidad = velocidad; mov.fase = fase;
        return go;
    }

    public static GameObject MeteoritoCayendo(string nombre, Transform padre, Vector3 pos, float tam, Material m, Material estela, int variante,
                                              Vector3 velocidad, float yArriba, float yAbajo, float xMin, float xMax, float zMin, float zMax)
    {
        var go = Roca(nombre, padre, pos, Vector3.one * tam, m, "Obstaculo", variante);
        var rb = go.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
        var met = go.AddComponent<Meteorito>();
        met.velocidad = velocidad; met.yArriba = yArriba; met.yAbajo = yAbajo;
        met.xMin = xMin; met.xMax = xMax; met.zMin = zMin; met.zMax = zMax;
        var tr = go.AddComponent<TrailRenderer>();
        tr.sharedMaterial = estela; tr.time = 0.7f; tr.startWidth = tam * 0.9f; tr.endWidth = 0f;
        tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    // ---------- Terreno 3D (malla propia con relieve) ----------

    public static GameObject Terreno(string nombre, Transform padre, float tam, int res, System.Func<float, float, float> altura,
                                     Material m, float metrosPorTextura, string tag = "Obstaculo")
    {
        int n = res + 1;
        var v = new Vector3[n * n]; var uv = new Vector2[n * n]; var tri = new int[res * res * 6];
        for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                float wx = -tam / 2f + tam * x / res, wz = -tam / 2f + tam * z / res;
                v[z * n + x] = new Vector3(wx, altura(wx, wz), wz);
                uv[z * n + x] = new Vector2(wx, wz) / metrosPorTextura;
            }
        int t = 0;
        for (int z = 0; z < res; z++)
            for (int x = 0; x < res; x++)
            {
                int i = z * n + x;
                tri[t++] = i; tri[t++] = i + n; tri[t++] = i + 1;
                tri[t++] = i + 1; tri[t++] = i + n; tri[t++] = i + n + 1;
            }
        var malla = new Mesh { name = nombre };
        if (v.Length > 65000) malla.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        malla.vertices = v; malla.uv = uv; malla.triangles = tri;
        malla.RecalculateNormals(); malla.RecalculateTangents(); malla.RecalculateBounds();
        string ruta = $"{DirMallas}/{nombre}.asset";
        AssetDatabase.DeleteAsset(ruta);
        AssetDatabase.CreateAsset(malla, ruta);

        var go = new GameObject("Suelo") { tag = tag };
        go.transform.SetParent(padre, false);
        go.AddComponent<MeshFilter>().sharedMesh = malla;
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
        go.AddComponent<MeshCollider>().sharedMesh = malla;
        return go;
    }

    public static float Fbm(float x, float z, float frecuencia, int octavas = 4, float semilla = 0f)
    {
        float s = 0f, a = 1f, total = 0f;
        for (int i = 0; i < octavas; i++)
        {
            s += a * Mathf.PerlinNoise(x * frecuencia + 100f + semilla, z * frecuencia + 100f - semilla);
            total += a; a *= 0.5f; frecuencia *= 2f;
        }
        return s / total;
    }

    // ---------- Nave ----------

    public static GameObject Nave(Vector3 pos, ModoNave modo, float yaw = 0f)
    {
        var raiz = new GameObject("ODYSSEY-01");
        raiz.transform.position = pos;
        bool d3 = modo == ModoNave.Libre3D;
        if (d3) raiz.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var rb = raiz.AddComponent<Rigidbody>();
        rb.mass = 1f; rb.linearDamping = 0.35f; rb.angularDamping = 4f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        var col = raiz.AddComponent<CapsuleCollider>();
        if (d3) { col.direction = 2; col.center = Vector3.zero; col.height = 3.4f; col.radius = 0.8f; }
        else { col.center = new Vector3(0, 1.6f, 0); col.height = 3.2f; col.radius = 0.75f; }

        var casco = Tex("Nave_Casco", "metal_plate", new Color(0.95f, 0.95f, 1f), new Vector2(2, 2), 0.55f);
        var naranja = Mat("Nave_Naranja", "Standard", new Color(1f, 0.5f, 0.1f), 0.5f);
        var vidrio = Emisivo("Nave_Vidrio", new Color(0.2f, 0.6f, 1f), 0.5f);
        var t = Grupo("Modelo", raiz.transform);
        if (d3) { t.localRotation = Quaternion.Euler(90, 0, 0); t.localPosition = new Vector3(0, 0, -1.6f); }
        Pieza(PrimitiveType.Cylinder, "Cuerpo", t, new Vector3(0, 1.5f, 0), new Vector3(1.2f, 1.1f, 1.2f), casco);
        Pieza(PrimitiveType.Sphere, "Punta", t, new Vector3(0, 2.8f, 0), new Vector3(1.2f, 1.4f, 1.2f), naranja);
        Pieza(PrimitiveType.Sphere, "Ventana", t, new Vector3(0, 1.9f, -0.5f), new Vector3(0.55f, 0.55f, 0.3f), vidrio);
        Pieza(PrimitiveType.Cylinder, "Franja", t, new Vector3(0, 0.95f, 0), new Vector3(1.24f, 0.08f, 1.24f), naranja);
        Pieza(PrimitiveType.Cylinder, "Tobera", t, new Vector3(0, 0.3f, 0), new Vector3(0.8f, 0.2f, 0.8f), naranja);
        for (int i = 0; i < 3; i++)
        {
            var a = Pieza(PrimitiveType.Cube, "Aleta", t, Vector3.zero, new Vector3(0.12f, 0.9f, 0.7f), naranja);
            a.transform.localRotation = Quaternion.Euler(0, i * 120, 0);
            a.transform.localPosition = a.transform.localRotation * new Vector3(0, 0.55f, -0.7f);
            a.transform.localRotation *= Quaternion.Euler(0, 90, 0);
        }
        if (d3)
        {
            // Alas y luces de navegacion: en 3D la nave se ve desde atras.
            Pieza(PrimitiveType.Cube, "Alas", t, new Vector3(0, 1.0f, 0.05f), new Vector3(4.2f, 0.9f, 0.1f), casco);
            Pieza(PrimitiveType.Cube, "Borde de ala", t, new Vector3(0, 1.42f, 0.05f), new Vector3(4.2f, 0.1f, 0.12f), naranja);
            var estela = Aditivo("Estela_Ala", new Color(0.3f, 0.65f, 1f, 0.16f));
            var rojo = Emisivo("Luz_Babor", new Color(1f, 0.15f, 0.15f), 2f);
            var verde = Emisivo("Luz_Estribor", new Color(0.2f, 1f, 0.3f), 2f);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                var punta = Pieza(PrimitiveType.Sphere, lado < 0 ? "Luz babor" : "Luz estribor", t,
                                  new Vector3(lado * 2.15f, 1.0f, 0.05f), Vector3.one * 0.22f, lado < 0 ? rojo : verde);
                var tr = punta.AddComponent<TrailRenderer>();
                tr.sharedMaterial = estela; tr.time = 0.28f; tr.startWidth = 0.1f; tr.endWidth = 0f; tr.minVertexDistance = 0.3f;
                tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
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

        var luzMotor = new GameObject("Luz del motor").AddComponent<Light>();
        luzMotor.transform.SetParent(t, false); luzMotor.transform.localPosition = new Vector3(0, -0.6f, 0);
        luzMotor.type = LightType.Point; luzMotor.color = new Color(1f, 0.6f, 0.2f); luzMotor.range = 9f; luzMotor.intensity = 1.6f;
        return raiz;
    }

    // ---------- Recolectables ----------

    public static GameObject Faro(Transform padre, Material m, float alto, float ancho)
    {
        var f = Pieza(PrimitiveType.Cylinder, "Faro", padre, new Vector3(0, alto / 2f, 0), new Vector3(ancho, alto / 2f, ancho), m);
        f.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return f;
    }

    public static GameObject Muestra(Transform padre, string nombre, Vector3 pos, bool d3)
    {
        var raiz = new GameObject(nombre) { tag = "Muestra" };
        raiz.transform.SetParent(padre, false); raiz.transform.localPosition = pos;
        var col = raiz.AddComponent<SphereCollider>(); col.isTrigger = true; col.radius = d3 ? 4.5f : 1.3f;
        var m = Emisivo("Muestra", new Color(0.2f, 0.85f, 0.4f), 0.6f);
        var gema = Pieza(PrimitiveType.Cube, "Gema", raiz.transform, Vector3.zero, Vector3.one * (d3 ? 2.4f : 1.3f), m);
        gema.transform.localRotation = Quaternion.Euler(45, 0, 45);
        gema.AddComponent<Girar>();
        if (d3)
        {
            var luz = Aditivo("Faro_Muestra", new Color(0.15f, 0.8f, 0.35f, 0.10f));
            Faro(raiz.transform, luz, 110f, 1.6f);
            var halo = Pieza(PrimitiveType.Sphere, "Halo", raiz.transform, Vector3.zero, Vector3.one * 5.5f, Aditivo("Halo_Muestra", new Color(0.15f, 0.8f, 0.35f, 0.05f)));
            halo.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return raiz;
    }

    public static GameObject Combustible(Transform padre, string nombre, Vector3 pos, bool d3)
    {
        var raiz = new GameObject(nombre) { tag = "Combustible" };
        raiz.transform.SetParent(padre, false); raiz.transform.localPosition = pos;
        var col = raiz.AddComponent<SphereCollider>(); col.isTrigger = true; col.radius = d3 ? 4f : 1.1f;
        var m = Emisivo("Combustible", new Color(1f, 0.8f, 0.1f), 0.6f);
        float k = d3 ? 1.8f : 1f;
        var lata = Pieza(PrimitiveType.Cylinder, "Lata", raiz.transform, Vector3.zero, new Vector3(1f, 0.8f, 1f) * k, m);
        lata.AddComponent<Girar>();
        Pieza(PrimitiveType.Cylinder, "Tapa", lata.transform, new Vector3(0, 1.15f, 0), new Vector3(0.45f, 0.15f, 0.45f), m);
        if (d3) Faro(raiz.transform, Aditivo("Faro_Combustible", new Color(0.9f, 0.7f, 0.1f, 0.08f)), 45f, 1f);
        return raiz;
    }

    // Anillo de llegada. En 3D se cruza por dentro; en 2.5D ocupa todo el alto del corredor.
    public static GameObject Anillo(Transform padre, Vector3 pos, float radio, float yaw, bool d3)
    {
        var raiz = new GameObject("Anillo de regreso") { tag = "Meta" };
        raiz.transform.SetParent(padre, false);
        raiz.transform.localPosition = pos; raiz.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        var m = Emisivo("Meta", new Color(0.2f, 0.9f, 0.35f), 1.2f);
        const int seg = 24;
        float grosor = radio * 0.12f;
        for (int i = 0; i < seg; i++)
        {
            float a = i * Mathf.PI * 2f / seg;
            var s = Pieza(PrimitiveType.Cube, "Segmento", raiz.transform, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * radio,
                          new Vector3(2f * Mathf.PI * radio / seg * 1.08f, grosor, grosor), m);
            s.transform.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg + 90f);
        }
        var portal = Pieza(PrimitiveType.Cylinder, "Portal", raiz.transform, Vector3.zero, new Vector3(radio * 2f, 0.02f, radio * 2f),
                           Aditivo("Portal_Meta", new Color(0.15f, 0.8f, 0.3f, 0.03f)));
        portal.transform.localRotation = Quaternion.Euler(90, 0, 0);
        portal.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (d3)
        {
            var c = raiz.AddComponent<SphereCollider>(); c.isTrigger = true; c.radius = radio * 0.92f;
            Faro(raiz.transform, Aditivo("Faro_Meta", new Color(0.15f, 0.8f, 0.3f, 0.10f)), 170f, 2.4f);
        }
        else
        {
            var c = raiz.AddComponent<BoxCollider>(); c.isTrigger = true; c.size = new Vector3(20f, 120f, 1.5f);
        }
        return raiz;
    }

    // Anillo de impulso (3D): mas pequeno y azul; acelera la nave al cruzarlo.
    public static GameObject AnilloImpulso(Transform padre, Vector3 pos, float yaw, float radio = 6f)
    {
        var raiz = new GameObject("Anillo de impulso");
        raiz.transform.SetParent(padre, false);
        raiz.transform.localPosition = pos; raiz.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        var m = Emisivo("Anillo_Impulso", new Color(0.2f, 0.7f, 1f), 1.6f);
        const int seg = 12;
        for (int i = 0; i < seg; i++)
        {
            float a = i * Mathf.PI * 2f / seg;
            // Segmentos alternos (anillo "punteado") con una punta hacia adelante: indica el sentido.
            var s = Pieza(PrimitiveType.Cube, "Segmento", raiz.transform, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * radio,
                          new Vector3(2f * Mathf.PI * radio / seg * 0.6f, radio * 0.1f, radio * (i % 2 == 0 ? 0.1f : 0.35f)), m);
            s.transform.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg + 90f);
            s.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        var c = raiz.AddComponent<SphereCollider>(); c.isTrigger = true; c.radius = radio * 0.95f;
        raiz.AddComponent<AnilloImpulso>();
        return raiz;
    }

    // ---------- Peligros y ambiente ----------

    public static ParticleSystem Particulas(Transform padre, string nombre, Vector3 pos, Vector3 caja, Color color, float tasa, float vida,
                                            float tam, Vector3 velocidad, int maximo = 1500)
    {
        var go = new GameObject(nombre, typeof(ParticleSystem));
        go.transform.SetParent(padre, false); go.transform.localPosition = pos;
        var ps = go.GetComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true; main.startLifetime = vida; main.startSpeed = 0f; main.maxParticles = maximo; main.prewarm = true;
        main.startSize = new ParticleSystem.MinMaxCurve(tam * 0.5f, tam * 1.5f);
        main.startColor = color;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission; em.rateOverTime = tasa;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = caja;
        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
        vel.x = velocidad.x; vel.y = velocidad.y; vel.z = velocidad.z;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                  new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(1, 0.8f), new GradientAlphaKey(0, 1) });
        col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Particle.mat");
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return ps;
    }

    public static ZonaViento Viento(Transform padre, string nombre, Vector3 pos, Vector3 tam, Vector3 direccion, float fuerza, bool rafagas,
                                    float niebla, Color color, string aviso)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false); go.transform.localPosition = pos;
        var c = go.AddComponent<BoxCollider>(); c.isTrigger = true; c.size = tam;
        var z = go.AddComponent<ZonaViento>();
        z.direccion = direccion; z.fuerza = fuerza; z.rafagas = rafagas; z.niebla = niebla; z.colorNiebla = color; z.aviso = aviso;
        var pc = color; pc.a = 0.5f;
        Particulas(go.transform, "Polvo", Vector3.zero, tam, pc, tam.x * tam.z / 22f, 3.5f, 1.6f, direccion.normalized * fuerza * 0.9f, 2500);
        return z;
    }

    public static PozoGravedad Pozo(Transform padre, string nombre, Vector3 pos, float radio, float fuerza, Color color, Material nucleo)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false); go.transform.localPosition = pos;
        var c = go.AddComponent<SphereCollider>(); c.isTrigger = true; c.radius = radio;
        var p = go.AddComponent<PozoGravedad>(); p.fuerza = fuerza;
        var visual = Grupo("Remolino", go.transform);
        p.visual = visual;
        string id = nombre.Replace(" ", "_");
        for (int i = 0; i < 4; i++)
        {
            var cc = color; cc.a = 0.16f + 0.06f * i;
            float r = radio * (1.7f - i * 0.38f);
            var d = Pieza(PrimitiveType.Cylinder, "Disco", visual, new Vector3(0, i * 0.6f, 0), new Vector3(r, 0.04f, r), Translucido($"Remolino_{id}_{i}", cc));
            d.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        for (int i = 0; i < 14; i++) // brazos en espiral
        {
            float a = i * 0.9f, r = radio * (0.2f + 0.05f * i);
            Pieza(PrimitiveType.Sphere, "Brazo", visual, new Vector3(Mathf.Cos(a) * r, 1.5f, Mathf.Sin(a) * r), Vector3.one * radio * 0.09f, nucleo);
        }
        Solido(PrimitiveType.Sphere, "Ojo del remolino", go.transform, Vector3.zero, new Vector3(radio * 0.3f, radio * 0.18f, radio * 0.3f), nucleo, "Obstaculo");
        return p;
    }

    public static Rayo RayoTormenta(Transform padre, Vector3 pos, float altura, float radio, float periodo, float fase)
    {
        var go = new GameObject("Rayo");
        go.transform.SetParent(padre, false); go.transform.localPosition = pos;
        var r = go.AddComponent<Rayo>();
        r.altura = altura; r.radio = radio; r.periodo = periodo; r.fase = fase;
        var mAviso = Aditivo("Rayo_Aviso", new Color(0.6f, 0.8f, 1f, 0.2f));
        var mCol = Aditivo("Rayo_Columna", new Color(0.8f, 0.9f, 1f, 0.6f));
        var aviso = Pieza(PrimitiveType.Sphere, "Aviso", go.transform, new Vector3(0, altura, 0), Vector3.one * radio * 1.2f, mAviso);
        r.aviso = aviso.GetComponent<Renderer>();
        // Marca de la zona de peligro: un cilindro tenue del mismo radio en que golpea el rayo.
        Faro(go.transform, Aditivo("Rayo_Zona", new Color(0.3f, 0.5f, 1f, 0.012f)), altura, radio * 2f).name = "Zona de peligro";
        var col = Pieza(PrimitiveType.Cylinder, "Descarga", go.transform, new Vector3(0, altura / 2f, 0), new Vector3(radio * 0.16f, altura / 2f, radio * 0.16f), mCol);
        col.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        // Nucleo fino y brillante + resplandor ancho y tenue: se lee como rayo, no como columna solida.
        var brillo = Pieza(PrimitiveType.Cylinder, "Resplandor", col.transform, Vector3.zero, new Vector3(4.5f, 1f, 4.5f),
                           Aditivo("Rayo_Resplandor", new Color(0.45f, 0.65f, 1f, 0.07f)));
        brillo.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.columna = col;
        var luz = new GameObject("Destello").AddComponent<Light>();
        luz.transform.SetParent(go.transform, false); luz.transform.localPosition = new Vector3(0, altura * 0.4f, 0);
        luz.type = LightType.Point; luz.color = new Color(0.7f, 0.85f, 1f); luz.range = 90f; luz.intensity = 0f;
        r.luz = luz;
        return r;
    }

    public static Geiser GeiserLava(Transform padre, float x, float altura, float periodo, float fase, Material lava, Material roca)
        => GeiserLava(padre, new Vector3(x, 0, 0), altura, periodo, fase, lava, roca, 3.2f);

    public static Geiser GeiserLava(Transform padre, Vector3 pos, float altura, float periodo, float fase, Material lava, Material roca, float ancho)
    {
        var go = new GameObject("Géiser");
        go.transform.SetParent(padre, false); go.transform.localPosition = pos;
        float e = ancho / 3.2f;
        Roca("Boca del géiser", go.transform, new Vector3(0, 0.3f * e, 0), new Vector3(7, 1.6f, 6) * e, roca, "Untagged", 1, null, false);
        var col = Solido(PrimitiveType.Cylinder, "Columna de lava", go.transform, Vector3.zero, new Vector3(ancho, 0.01f, ancho), lava, "Obstaculo");
        Object.DestroyImmediate(col.GetComponent<Collider>());
        col.AddComponent<BoxCollider>();
        var g = go.AddComponent<Geiser>();
        g.columna = col.transform; g.altura = altura; g.periodo = periodo; g.fase = fase;
        g.burbujas = Particulas(go.transform, "Burbujas", new Vector3(0, 1f, 0), new Vector3(3, 0.5f, 3) * e, new Color(1f, 0.5f, 0.1f, 0.9f), 6, 0.9f, 0.7f * e, new Vector3(0, 7f * e, 0), 300);
        var luz = new GameObject("Brillo").AddComponent<Light>();
        luz.transform.SetParent(go.transform, false); luz.transform.localPosition = new Vector3(0, 3, -3) * e;
        luz.type = LightType.Point; luz.color = new Color(1f, 0.45f, 0.1f); luz.range = 16f * e; luz.intensity = 2.5f;
        return g;
    }

    public static GameObject NubeAcida(Transform padre, Vector3 pos, Vector3 tam, Material m, int semilla)
    {
        var go = new GameObject("Nube ácida");
        go.transform.SetParent(padre, false); go.transform.localPosition = pos;
        var c = go.AddComponent<BoxCollider>(); c.isTrigger = true; c.size = tam;
        go.AddComponent<NubeAcida>();
        var rnd = new System.Random(semilla);
        for (int i = 0; i < 7; i++)
        {
            var p = new Vector3(((float)rnd.NextDouble() - 0.5f) * tam.x * 0.8f, ((float)rnd.NextDouble() - 0.5f) * tam.y * 0.6f, ((float)rnd.NextDouble() - 0.5f) * Mathf.Max(5f, tam.z * 0.8f));
            float s = Mathf.Min(tam.x, tam.y) * (0.5f + (float)rnd.NextDouble() * 0.4f);
            var n = Pieza(PrimitiveType.Sphere, "Bola de nube", go.transform, p, new Vector3(s * 1.3f, s * 0.8f, s), m);
            n.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return go;
    }

    public static void Nubes(Transform padre, int n, float radio, float yMin, float yMax, float tamMin, float tamMax, Material m, int semilla)
    {
        var rnd = new System.Random(semilla);
        var g = Grupo("Nubes", padre);
        for (int i = 0; i < n; i++)
        {
            float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = Mathf.Sqrt((float)rnd.NextDouble()) * radio;
            float s = Mathf.Lerp(tamMin, tamMax, (float)rnd.NextDouble());
            // Cada nube es un racimo de 4 bolas de distinto tamano (asi no parecen discos).
            var nube = Grupo("Nube", g);
            nube.localPosition = new Vector3(Mathf.Cos(a) * r, Mathf.Lerp(yMin, yMax, (float)rnd.NextDouble()), Mathf.Sin(a) * r);
            nube.localRotation = Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0);
            for (int j = 0; j < 4; j++)
            {
                float k = j == 0 ? 1f : 0.45f + (float)rnd.NextDouble() * 0.35f;
                var p = j == 0 ? Vector3.zero : new Vector3(((float)rnd.NextDouble() - 0.5f) * s * 1.3f, ((float)rnd.NextDouble() - 0.3f) * s * 0.3f, ((float)rnd.NextDouble() - 0.5f) * s * 0.8f);
                var bola = Pieza(PrimitiveType.Sphere, "Bola de nube", nube, p, new Vector3(s * 1.1f, s * 0.6f, s * 0.9f) * k, m);
                bola.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }

    // Estrellas: en 2.5D solo al fondo (z > 0); en 3D en toda la boveda.
    public static void Estrellas(Transform padre, int n, bool boveda, int semilla)
    {
        var m = Unlit("Estrella", Color.white);
        var rnd = new System.Random(semilla);
        var g = Grupo("Estrellas", padre);
        for (int i = 0; i < n; i++)
        {
            Vector3 p;
            if (boveda)
            {
                float u = (float)rnd.NextDouble() * 1.3f - 0.3f;
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, h = Mathf.Sqrt(1f - u * u);
                p = new Vector3(Mathf.Cos(a) * h, u, Mathf.Sin(a) * h) * 1300f;
            }
            else p = new Vector3(rnd.Next(-500, 1100), rnd.Next(-20, 380), rnd.Next(500, 850));
            float s = (float)(0.8 + rnd.NextDouble() * 1.6) * (boveda ? 2.2f : 1f);
            var e = Pieza(PrimitiveType.Sphere, "Estrella", g, p, Vector3.one * s, m);
            e.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    // ---------- Escena ----------

    public static Light Sol(Vector3 euler, bool sombras = true)
    {
        var luz = new GameObject("Sol (Directional Light)").AddComponent<Light>();
        luz.type = LightType.Directional; luz.shadows = sombras ? LightShadows.Soft : LightShadows.None;
        luz.transform.rotation = Quaternion.Euler(euler);
        RenderSettings.sun = luz;
        return luz;
    }

    public static Camera Camara(Vector3 pos, float fov, float lejos)
    {
        var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cam.tag = "MainCamera";
        var c = cam.GetComponent<Camera>();
        c.fieldOfView = fov; c.farClipPlane = lejos; c.nearClipPlane = 0.3f; c.clearFlags = CameraClearFlags.Skybox;
        cam.transform.position = pos;
        return c;
    }
}
