using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Datos de un cielo: en HDRP el cielo, la niebla y el posprocesado viven en un Volume por escena.
public class DatosCielo
{
    public string nombre;
    public Color arriba, horizonte, abajo, sol = Color.white;
    public float tamSol;
    public bool espacio;   // sin atmosfera: fondo negro con estrellas
    public bool fisico;    // cielo con dispersion atmosferica real (Tierra)
    public float nubes;    // 0 = sin nubes; 1 poco nuboso, 2 nuboso, 3 cubierto (nubes volumetricas)
    public Color tinteNubes = Color.white;
    public float alturaNubes = 1200f;
}

// Piezas compartidas para generar las escenas por codigo: materiales con texturas de Poly Haven (CC0),
// rocas reales (modelos moon_rock de Poly Haven), terreno 3D, la nave, muestras, combustible y peligros.
public static partial class Kit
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
                // Los materiales embebidos se generaron con el pipeline antiguo: se reimporta para que sean HDRP/Lit.
                string ruta = AssetDatabase.GUIDToAssetPath(guid);
                bool viejo = false;
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(ruta))
                    if (o is Material mm && mm.shader && !mm.shader.name.StartsWith("HDRP/")) viejo = true;
                if (viejo) AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceUpdate);
            }
        }
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { DirTex }))
        {
            var imp = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;
            if (imp && imp.anisoLevel < 16) { imp.anisoLevel = 16; imp.SaveAndReimport(); }
        }
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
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
        m.SetTexture("_BaseColorMap", t);
        HDMaterial.ValidateMaterial(m);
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

    // ---------- Mapas generados (quitan el aspecto liso, "de plastilina") ----------

    static Color[] LeerPixeles(string ruta, out int w, out int h)
    {
        w = h = 0;
        if (!System.IO.File.Exists(ruta)) return null;
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        t.LoadImage(System.IO.File.ReadAllBytes(ruta));
        w = t.width; h = t.height;
        var px = t.GetPixels();
        Object.DestroyImmediate(t);
        return px;
    }

    static Texture2D GuardarLineal(Color[] px, int w, int h, string ruta)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
        t.SetPixels(px); t.Apply();
        System.IO.File.WriteAllBytes(ruta, t.EncodeToPNG());
        Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(ruta);
        var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
        imp.sRGBTexture = false; imp.anisoLevel = 8; imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
    }

    static string RutaColor(string textura)
    {
        string r = $"{DirTex}/{textura}_diff.jpg";
        return System.IO.File.Exists(r) ? r : $"{DirMod}/{textura}_diff.jpg";
    }

    // Mascara HDRP (R metal, G oclusion, A suavidad) sacada del color: las zonas oscuras son huecos
    // (mas oclusion, mas asperas) y las claras brillan un poco mas. Rompe el brillo uniforme.
    public static Texture2D Mascara(string textura)
    {
        string ruta = $"{DirTex}/{textura}_mask.png";
        var ya = AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        if (ya) return ya;
        var px = LeerPixeles(RutaColor(textura), out int w, out int h);
        if (px == null) return null;
        float media = 0f; foreach (var p in px) media += p.grayscale; media /= px.Length;
        var sal = new Color[px.Length];
        for (int i = 0; i < px.Length; i++)
        {
            float l = Mathf.Clamp01(px[i].grayscale / Mathf.Max(0.05f, media) * 0.5f);   // 0.5 = tono medio
            float ao = Mathf.SmoothStep(0.25f, 1f, Mathf.InverseLerp(0.12f, 0.55f, l));
            float suave = Mathf.Pow(l, 1.6f) * 1.5f;
            sal[i] = new Color(0f, Mathf.Lerp(0.35f, 1f, ao), 0f, Mathf.Clamp01(suave));
        }
        return GuardarLineal(sal, w, h, ruta);
    }

    // Mapa de detalle HDRP (G y A = normal fina, R = variacion de color, B = variacion de suavidad),
    // hecho con la normal de una roca. Se repite muchas veces sobre cada material.
    public static Texture2D Detalle()
    {
        string ruta = $"{DirTex}/detalle_roca.png";
        var ya = AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        if (ya) return ya;
        var nor = LeerPixeles($"{DirTex}/rock_face_03_nor.jpg", out int w, out int h);
        var col = LeerPixeles($"{DirTex}/rock_face_03_diff.jpg", out int w2, out int h2);
        if (nor == null) return null;
        float media = 0.5f;
        if (col != null && col.Length == nor.Length) { media = 0f; foreach (var p in col) media += p.grayscale; media /= col.Length; }
        var sal = new Color[nor.Length];
        for (int i = 0; i < nor.Length; i++)
        {
            float v = col != null && col.Length == nor.Length ? Mathf.Clamp01(0.5f + (col[i].grayscale - media) * 1.4f) : 0.5f;
            sal[i] = new Color(v, nor[i].g, v, nor[i].r);
        }
        return GuardarLineal(sal, w, h, ruta);
    }

    // ---------- Materiales (HDRP) ----------

    public static Material Mat(string nombre, string shader, Color color, float brillo = 0.15f, float metal = 0f)
    {
        if (shader == "Standard") shader = "HDRP/Lit";
        else if (shader == "Unlit/Color") shader = "HDRP/Unlit";
        string ruta = $"{DirMat}/{nombre}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        var sh = Shader.Find(shader);
        if (!sh) { Debug.LogError("Shader no encontrado: " + shader); sh = Shader.Find("HDRP/Lit"); }
        if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, ruta); }
        if (m.shader != sh) m.shader = sh;
        if (shader == "HDRP/Lit")
        {
            m.SetColor("_BaseColor", color); m.SetFloat("_Smoothness", brillo); m.SetFloat("_Metallic", metal);
            m.SetTexture("_BaseColorMap", null); m.SetTextureScale("_BaseColorMap", Vector2.one);
            m.SetTexture("_NormalMap", null); m.SetFloat("_NormalScale", 1f);
            m.SetTexture("_MaskMap", null); m.SetTexture("_DetailMap", null);
            m.SetColor("_EmissiveColor", Color.black);
            m.SetFloat("_SurfaceType", 0f); m.SetFloat("_DoubleSidedEnable", 0f);
            HDMaterial.ValidateMaterial(m);
        }
        else if (shader == "HDRP/Unlit")
        {
            m.SetColor("_UnlitColor", color); m.SetColor("_EmissiveColor", Color.black);
            m.SetFloat("_SurfaceType", 0f);
            HDMaterial.ValidateMaterial(m);
        }
        else
        {
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", color);
        }
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    // PBR con textura de Poly Haven (color + normal). "textura" = nombre base, p. ej. "moon_01".
    public static Material Tex(string nombre, string textura, Color tinte, Vector2 repeticion, float brillo = 0.1f, float metal = 0f)
    {
        var m = Mat(nombre, "Standard", tinte, brillo, metal);
        var d = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DirTex}/{textura}_diff.jpg");
        if (!d) d = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DirMod}/{textura}_diff.jpg");
        if (!d) Debug.LogError("Textura no encontrada: " + textura);
        m.SetTexture("_BaseColorMap", d); m.SetTextureScale("_BaseColorMap", repeticion);
        var n = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DirTex}/{textura}_nor.jpg");
        if (n) { m.SetTexture("_NormalMap", n); m.SetFloat("_NormalScale", 2.1f); }
        var mk = Mascara(textura);
        if (mk)
        {
            m.SetTexture("_MaskMap", mk);
            m.SetFloat("_Metallic", metal > 0f ? 1f : 0f);     // con mascara, el metal sale de su canal R (0): se compensa abajo
            m.SetFloat("_SmoothnessRemapMin", brillo * 0.25f); m.SetFloat("_SmoothnessRemapMax", Mathf.Clamp01(brillo * 1.25f + 0.05f));
            m.SetFloat("_AORemapMin", 0.25f); m.SetFloat("_AORemapMax", 1f);
        }
        if (metal > 0f) { m.SetTexture("_MaskMap", null); m.SetFloat("_Metallic", metal); }   // los metales conservan su valor fijo
        var det = Detalle();
        if (det)
        {
            m.SetTexture("_DetailMap", det);
            float rep = Mathf.Max(3f, Mathf.Max(repeticion.x, repeticion.y) * 5f);
            m.SetTextureScale("_DetailMap", new Vector2(rep, rep));
            m.SetFloat("_DetailNormalScale", n ? 0.9f : 1.6f); m.SetFloat("_DetailAlbedoScale", 0.9f); m.SetFloat("_DetailSmoothnessScale", 0.8f);
        }
        HDMaterial.ValidateMaterial(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    // La emision va en valores HDR: con el bloom, lo emisivo brilla de verdad.
    public static Material Emisivo(string nombre, Color color, float intensidad = 0.8f)
    {
        var m = Mat(nombre, "Standard", color, 0.5f);
        m.SetColor("_EmissiveColor", color.linear * intensidad * 3.2f);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        HDMaterial.ValidateMaterial(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    // Sin iluminacion. "nits" > 0 lo hace emisivo HDR (estrellas, sol).
    public static Material Unlit(string nombre, Color c, float nits = 0f)
    {
        var m = Mat(nombre, "Unlit/Color", c);
        if (nits > 0f) { m.SetColor("_EmissiveColor", c.linear * nits); HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); }
        return m;
    }

    // Luz aditiva (faros, rayos, portales, estelas). Se ve por los dos lados y no recibe sombras.
    // En espacio lineal la suma de luz se nota mucho mas: los resplandores tenues se atenuan.
    public static Material Aditivo(string nombre, Color c)
    {
        if (c.a <= 0.25f) c.a *= 0.3f;
        return Mat(nombre, "Legacy Shaders/Particles/Additive", c);
    }

    // Semitransparente iluminado (nubes, anillos de polvo).
    public static Material Translucido(string nombre, Color c)
    {
        var m = Mat(nombre, "Standard", c, 0.05f);
        m.SetFloat("_SurfaceType", 1f); m.SetFloat("_BlendMode", 0f);
        m.SetFloat("_DoubleSidedEnable", 1f);
        HDMaterial.ValidateMaterial(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    // Material de particulas (usa el color por vertice del sistema de particulas).
    public static Material MatParticula(bool aditiva = false)
    {
        var m = Mat(aditiva ? "Particula_Aditiva" : "Particula", aditiva ? "Legacy Shaders/Particles/Additive" : "Legacy Shaders/Particles/Alpha Blended",
                    new Color(0.5f, 0.5f, 0.5f, 0.5f));
        m.mainTexture = AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd");
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- Sol, lava y agua ----------

    // Resplandor suave (corona del Sol): un plano con degradado radial que suma luz, mirando al centro de la escena.
    public static GameObject Halo(string nombre, Transform padre, Vector3 pos, float tam, Color c)
    {
        var m = Mat("Halo_" + nombre, "Legacy Shaders/Particles/Additive", c);
        m.mainTexture = AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd");
        EditorUtility.SetDirty(m);
        var q = Pieza(PrimitiveType.Quad, nombre, padre, pos, Vector3.one * tam, m);
        q.transform.rotation = Quaternion.LookRotation(pos.sqrMagnitude > 1f ? pos.normalized : Vector3.forward);
        q.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        return q;
    }

    // Sol visible: disco muy brillante (HDR) con dos halos, en vez de esferas concentricas.
    public static void SolVisible(Transform padre, Vector3 pos, float tam, Color color, string id = "Sol", bool atmosfera = false)
    {
        return;   // el Sol ya no es una esfera: lo dibuja el cielo fisico (ver Sol() y Volumen())
#pragma warning disable CS0162
        var s = Pieza(PrimitiveType.Sphere, "Sol", padre, pos, Vector3.one * tam, Unlit(id, color, atmosfera ? 120f : 900f));
        s.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        // Solo con atmosfera hay aureola: el aire dispersa la luz alrededor del disco.
        if (atmosfera) Halo("Aureola_" + id, padre, pos - pos.normalized * tam * 0.6f, tam * 3f, new Color(1f, 0.85f, 0.6f, 0.1f));
#pragma warning restore CS0162
    }

    // Ruido que se repite sin costuras (para texturas que se desplazan).
    static float RuidoCiclico(float u, float v, float escala, float semilla)
    {
        float a = Mathf.PerlinNoise(u * escala + semilla, v * escala + semilla);
        float b = Mathf.PerlinNoise((u - 1f) * escala + semilla, v * escala + semilla);
        float c = Mathf.PerlinNoise(u * escala + semilla, (v - 1f) * escala + semilla);
        float d = Mathf.PerlinNoise((u - 1f) * escala + semilla, (v - 1f) * escala + semilla);
        return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
    }

    // Mapas de la lava: grietas incandescentes entre placas de corteza enfriada.
    static void MapasLava(out Texture2D emision, out Texture2D color)
    {
        string rE = $"{DirTex}/lava_emision.png", rC = $"{DirTex}/lava_color.png";
        emision = AssetDatabase.LoadAssetAtPath<Texture2D>(rE); color = AssetDatabase.LoadAssetAtPath<Texture2D>(rC);
        if (emision && color) return;
        const int n = 512;
        var e = new Color[n * n]; var col = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n, v = y / (float)n;
                // Deformacion del dominio: las grietas serpentean.
                float du = RuidoCiclico(u, v, 3f, 11f) - 0.5f, dv = RuidoCiclico(u, v, 3f, 37f) - 0.5f;
                float uu = Mathf.Repeat(u + du * 0.18f, 1f), vv = Mathf.Repeat(v + dv * 0.18f, 1f);
                float g1 = 1f - Mathf.Abs(2f * RuidoCiclico(uu, vv, 5f, 3f) - 1f);
                float g2 = 1f - Mathf.Abs(2f * RuidoCiclico(uu, vv, 11f, 19f) - 1f);
                float g3 = 1f - Mathf.Abs(2f * RuidoCiclico(uu, vv, 23f, 53f) - 1f);
                float grieta = Mathf.Pow(g1, 24f) + 0.5f * Mathf.Pow(g2, 28f) + 0.22f * Mathf.Pow(g3, 30f);
                float charco = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 0.9f, RuidoCiclico(u, v, 2.2f, 71f)));   // zonas todavia fundidas
                float calor = Mathf.Clamp01(grieta * 1.25f + charco * (0.45f + 0.4f * g2));
                // Del rojo oscuro al amarillo casi blanco segun la temperatura.
                var tono = Color.Lerp(new Color(0.55f, 0.03f, 0f), new Color(1f, 0.32f, 0.02f), Mathf.Clamp01(calor * 1.6f));
                tono = Color.Lerp(tono, new Color(1f, 0.85f, 0.4f), Mathf.Clamp01((calor - 0.6f) * 2.5f));
                float brillo = Mathf.Pow(calor, 1.6f);
                e[y * n + x] = new Color(tono.r * brillo, tono.g * brillo, tono.b * brillo, 1f);
                float costra = 0.045f + 0.06f * RuidoCiclico(u, v, 31f, 5f) + 0.05f * g3 * g3;
                col[y * n + x] = Color.Lerp(new Color(costra, costra * 0.92f, costra * 0.88f, 1f), new Color(0.5f, 0.1f, 0.02f, 1f), Mathf.Clamp01(calor * 1.2f));
            }
        emision = GuardarLineal(e, n, n, rE); color = GuardarLineal(col, n, n, rC);
        foreach (var r in new[] { rE, rC })
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(r);
            imp.sRGBTexture = true; imp.wrapMode = TextureWrapMode.Repeat; imp.anisoLevel = 16; imp.SaveAndReimport();
        }
        emision = AssetDatabase.LoadAssetAtPath<Texture2D>(rE); color = AssetDatabase.LoadAssetAtPath<Texture2D>(rC);
    }

    // Lava: corteza oscura y rugosa con grietas que emiten luz HDR (el componente FlujoMaterial la hace fluir).
    public static Material Lava(string nombre, Vector2 repeticion, float intensidad = 1f)
    {
        MapasLava(out var emision, out var color);
        var m = Mat(nombre, "Standard", Color.white, 0.32f);
        m.SetTexture("_BaseColorMap", color); m.SetTextureScale("_BaseColorMap", repeticion);
        var n = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DirTex}/volcanic_rock_tiles_nor.jpg");
        if (n) { m.SetTexture("_NormalMap", n); m.SetTextureScale("_NormalMap", repeticion); m.SetFloat("_NormalScale", 1.4f); }
        m.SetTexture("_EmissiveColorMap", emision); m.SetTextureScale("_EmissiveColorMap", repeticion);
        m.SetColor("_EmissiveColor", Color.white * 0.85f * intensidad);
        m.SetFloat("_AlbedoAffectEmissive", 0f);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        HDMaterial.ValidateMaterial(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    // Erupcion: bombas de lava balisticas (gravedad del planeta, chocan y rebotan en el terreno), columna de ceniza
    // y una nube volumetrica que el fuego del crater ilumina desde dentro.
    public static GameObject Erupcion(Transform padre, Vector3 pos, float radio, float fase)
    {
        var go = new GameObject("Erupción");
        go.transform.SetParent(padre, false); go.transform.localPosition = pos;
        var bombas = new GameObject("Bombas de lava", typeof(ParticleSystem));
        bombas.transform.SetParent(go.transform, false);
        bombas.transform.localRotation = Quaternion.Euler(-90, 0, 0);   // el cono dispara hacia arriba
        var ps = bombas.GetComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true; main.duration = 7f; main.startDelay = fase; main.prewarm = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(15f, 29f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 1.5f);
        main.startColor = new Color(1f, 0.6f, 0.2f, 1f);
        main.gravityModifier = 1f; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 260;
        var em = ps.emission; em.rateOverTime = 2.5f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 14, 24), new ParticleSystem.Burst(3.4f, 6, 12) });
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 19f; sh.radius = Mathf.Max(1f, radio * 0.5f);
        var col = ps.collision;
        col.enabled = true; col.type = ParticleSystemCollisionType.World; col.mode = ParticleSystemCollisionMode.Collision3D;
        col.bounce = 0.18f; col.dampen = 0.45f; col.lifetimeLoss = 0.25f; col.radiusScale = 0.6f;
        col.quality = ParticleSystemCollisionQuality.Medium;
        var cl = ps.colorOverLifetime; cl.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.95f, 0.7f), 0f), new GradientColorKey(new Color(1f, 0.5f, 0.12f), 0.3f), new GradientColorKey(new Color(0.55f, 0.08f, 0.02f), 0.85f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
        cl.color = g;
        var tr = ps.trails;
        tr.enabled = true; tr.ratio = 0.75f; tr.lifetime = 0.1f; tr.inheritParticleColor = true; tr.dieWithParticles = true;
        tr.widthOverTrail = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0));
        var r = bombas.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = MatParticula(true); r.trailMaterial = MatParticula(true);
        r.shadowCastingMode = ShadowCastingMode.Off;

        var humo = Particulas(go.transform, "Columna de ceniza", new Vector3(0, 5, 0), new Vector3(radio, 1, radio), new Color(0.15f, 0.1f, 0.085f, 0.5f),
                              3f, 17f, radio * 1.2f, new Vector3(2.2f, 6.5f, 0.5f), 200);
        var tam = humo.sizeOverLifetime; tam.enabled = true; tam.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.45f, 1, 2.8f));
        var ru = humo.noise; ru.enabled = true; ru.strength = 1.4f; ru.frequency = 0.14f;

        var nube = new GameObject("Penacho (niebla volumétrica)");
        nube.transform.SetParent(go.transform, false); nube.transform.localPosition = new Vector3(0, 20, 0);
        var nb = nube.AddComponent<LocalVolumetricFog>();
        nb.parameters.albedo = new Color(0.62f, 0.52f, 0.46f);
        nb.parameters.meanFreePath = 16f;
        nb.parameters.size = new Vector3(radio * 3f, 46f, radio * 3f);
        nb.parameters.positiveFade = Vector3.one * 0.5f; nb.parameters.negativeFade = Vector3.one * 0.5f;
        LuzPunto("Fuego del cráter", go.transform, new Vector3(0, 4, 0), new Color(1f, 0.42f, 0.1f), radio * 6f, 3.2f);
        return go;
    }

    // Borboteo de la lava: salpicaduras pequenas que saltan y vuelven a caer.
    public static void Borboteo(Transform padre, Vector3 pos)
    {
        var go = new GameObject("Borboteo de lava", typeof(ParticleSystem));
        go.transform.SetParent(padre, false); go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(-90, 0, 0);
        var ps = go.GetComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true; main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.5f); main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 6.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.5f); main.startColor = new Color(1f, 0.55f, 0.15f, 1f);
        main.gravityModifier = 1f; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 60;
        var em = ps.emission; em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 5, 10, 0, 1.3f + (Mathf.Abs(pos.x) % 1.7f)) });
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 34f; sh.radius = 0.8f;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = MatParticula(true); r.shadowCastingMode = ShadowCastingMode.Off;
    }

    // Rio de lava: una cinta de malla que sigue el relieve (centro abombado, bordes hundidos en la roca) por donde corre la textura.
    public static GameObject RioLava(Transform padre, string nombre, System.Func<float, float, float> alto, List<Vector2> eje, float ancho, Material mat)
    {
        float[] lado = { -1f, -0.55f, 0f, 0.55f, 1f }, sube = { -1.3f, 0.45f, 0.85f, 0.45f, -1.3f };
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        float dist = 0f;
        for (int j = 0; j < eje.Count; j++)
        {
            var a = eje[Mathf.Max(0, j - 1)]; var b = eje[Mathf.Min(eje.Count - 1, j + 1)];
            var t = (b - a).normalized; var n = new Vector2(-t.y, t.x);
            if (j > 0) dist += (eje[j] - eje[j - 1]).magnitude;
            float w = ancho * (0.75f + 0.5f * Mathf.PerlinNoise(j * 0.21f, 3.7f));
            for (int i = 0; i < 5; i++)
            {
                var p = eje[j] + n * lado[i] * w * 0.5f;
                v.Add(new Vector3(p.x, alto(p.x, p.y) + sube[i], p.y));
                uv.Add(new Vector2(lado[i] * 0.5f + 0.5f, dist / (ancho * 2.2f)));
            }
        }
        for (int j = 0; j < eje.Count - 1; j++)
            for (int i = 0; i < 4; i++)
            {
                int p = j * 5 + i, q = p + 5;
                tri.Add(p); tri.Add(q); tri.Add(p + 1); tri.Add(p + 1); tri.Add(q); tri.Add(q + 1);
            }
        var malla = new Mesh { name = nombre };
        malla.SetVertices(v); malla.SetUVs(0, uv); malla.SetTriangles(tri, 0);
        malla.RecalculateNormals();
        if (malla.normals[2].y < 0f) { tri.Reverse(); malla.SetTriangles(tri, 0); malla.RecalculateNormals(); }
        malla.RecalculateTangents(); malla.RecalculateBounds();
        string ruta = $"{DirMallas}/{nombre}.asset";
        AssetDatabase.DeleteAsset(ruta); AssetDatabase.CreateAsset(malla, ruta);
        var go = new GameObject("Río de lava", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(padre, false);
        go.GetComponent<MeshFilter>().sharedMesh = malla;
        var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    // Hace fluir un material (lava): desplaza sus texturas y hace latir la emision.
    public static void Fluir(GameObject go, Vector2 velocidad, float latido = 0.18f)
    {
        var f = go.AddComponent<FlujoMaterial>();
        f.velocidad = velocidad; f.latido = latido;
    }

    // Agua de verdad (Water System de HDRP): olas, reflejos, refraccion y dispersion bajo la superficie.
    public static GameObject Agua(Transform padre, float y, Color fondo, Color dispersion, float viento = 9f, float tiempo = 1f, bool rizos = true, float absorcion = 4f)
    {
        var go = new GameObject("Agua (HDRP Water)");
        go.transform.SetParent(padre, false);
        go.transform.localPosition = new Vector3(0, y, 0);
        var w = go.AddComponent<WaterSurface>();
        w.surfaceType = WaterSurfaceType.OceanSeaLake;
        w.geometryType = WaterGeometryType.Infinite;
        w.largeWindSpeed = viento; w.ripplesWindSpeed = 6f; w.ripples = rizos; w.timeMultiplier = tiempo;
        w.refractionColor = fondo; w.scatteringColor = dispersion;
        w.absorptionDistance = absorcion; w.maxRefractionDistance = 1.5f;
        // Calidad: malla teselada, espuma en las crestas, causticas en el fondo y vista bajo el agua.
        Campo(w, "tessellation", true); Campo(w, "maxTessellationFactor", 8f);
        Campo(w, "foam", rizos); Campo(w, "simulationFoamAmount", 0.45f); Campo(w, "simulationFoamSmoothness", 0.7f);
        Campo(w, "caustics", rizos); Campo(w, "causticsIntensity", 0.6f); Campo(w, "causticsPlaneBlendDistance", 3f);
        Campo(w, "underWater", false); Campo(w, "startSmoothness", 0.96f); Campo(w, "endSmoothness", 0.86f);
        return go;
    }

    public static DatosCielo CieloDegradado(string nombre, Color arriba, Color horizonte, Color abajo, Color sol, float tamSol, float resplandor = 0.35f)
        => new DatosCielo { nombre = nombre, arriba = arriba, horizonte = horizonte, abajo = abajo, sol = sol, tamSol = tamSol };

    public static DatosCielo CieloEspacio(string nombre) => new DatosCielo { nombre = nombre, espacio = true };

    public static DatosCielo ConNubes(this DatosCielo d, float cantidad, Color tinte, float altura)
    {
        d.nubes = cantidad; d.tinteNubes = tinte; d.alturaNubes = altura;
        return d;
    }

    // Asigna un campo o propiedad publica por nombre (APIs que cambian entre versiones de HDRP).
    static void Campo(object o, string nombre, object valor)
    {
        var t = o.GetType();
        try
        {
            var f = t.GetField(nombre);
            if (f != null) { f.SetValue(o, System.Convert.ChangeType(valor, f.FieldType)); return; }
            var p = t.GetProperty(nombre);
            if (p != null && p.CanWrite) { p.SetValue(o, System.Convert.ChangeType(valor, p.PropertyType)); return; }
        }
        catch (System.Exception e) { Debug.LogWarning($"CAMPO: {t.Name}.{nombre}: {e.Message}"); return; }
        Debug.LogWarning($"CAMPO: {t.Name}.{nombre} no existe");
    }

    // Asigna un parametro de un VolumeComponent por nombre (evita depender de la version exacta de HDRP).
    static void Param(VolumeComponent comp, string campo, object valor)
    {
        var f = comp.GetType().GetField(campo);
        if (f == null)
        {
            // Algunos parametros (p. ej. cloudPreset) son propiedades con campo privado.
            var pr = comp.GetType().GetProperty(campo);
            if (pr == null) { Debug.LogWarning("VOLUMEN: no existe el parametro " + campo); return; }
            try
            {
                if (valor is string s2 && pr.PropertyType.IsEnum) valor = System.Enum.Parse(pr.PropertyType, s2);
                pr.SetValue(comp, valor);
            }
            catch (System.Exception e) { Debug.LogWarning($"VOLUMEN: {campo}: {e.Message}"); }
            return;
        }
        var p = (VolumeParameter)f.GetValue(comp);
        var prop = p.GetType().GetProperty("value");
        try
        {
            if (valor is string s && prop.PropertyType.IsEnum) valor = System.Enum.Parse(prop.PropertyType, s);
            prop.SetValue(p, valor);
            p.overrideState = true;
        }
        catch (System.Exception e) { Debug.LogWarning($"VOLUMEN: {campo}: {e.Message}"); }
    }

    // ---------- Volume global de la escena: cielo, niebla volumetrica, exposicion, bloom y trazado de rayos ----------

    public const string DirPerfiles = "Assets/Render/Perfiles";

    public static Volume Volumen(DatosCielo cielo, Color ambiente, bool niebla, Color colorNiebla, float densidad)
    {
        System.IO.Directory.CreateDirectory(DirPerfiles);
        string ruta = $"{DirPerfiles}/{cielo.nombre}.asset";
        AssetDatabase.DeleteAsset(ruta);
        var p = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(p, ruta);
        T Mas<T>() where T : VolumeComponent
        {
            var comp = p.Add<T>(false);
            comp.hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector;
            AssetDatabase.AddObjectToAsset(comp, p);
            return comp;
        }

        var ve = Mas<VisualEnvironment>();
        // Cielo FISICO en todas las escenas (como un paquete de shaders): la dispersion del aire, el disco del Sol
        // y su resplandor los calcula el shader del cielo a partir de la luz direccional. No hay esferas pintadas.
        ve.skyType.Override((int)SkyType.PhysicallyBased);
        var pbs = Mas<PhysicallyBasedSky>();
        if (cielo.espacio)
        {
            // Sin atmosfera: cielo negro, sin dispersion; solo el disco solar.
            Param(pbs, "type", "Custom"); Param(pbs, "atmosphericScattering", false);
            Param(pbs, "airDensityR", 0f); Param(pbs, "airDensityG", 0f); Param(pbs, "airDensityB", 0f);
            Param(pbs, "aerosolDensity", 0f); Param(pbs, "ozoneDensityDimmer", 0f); Param(pbs, "groundTint", Color.black);
        }
        else if (!cielo.fisico)
        {
            // Otros planetas: el aire y el polvo dispersan con el color propio de su atmosfera.
            Color Vivo(Color k) { float mx = Mathf.Max(0.05f, k.maxColorComponent); return new Color(k.r / mx, k.g / mx, k.b / mx, 1f); }
            Param(pbs, "type", "Custom");
            Param(pbs, "airTint", Vivo(cielo.arriba)); Param(pbs, "aerosolTint", Vivo(cielo.horizonte));
            Param(pbs, "aerosolDensity", 0.06f); Param(pbs, "aerosolAnisotropy", 0.78f);
            Param(pbs, "zenithTint", Color.Lerp(Color.white, Vivo(cielo.arriba), 0.75f)); Param(pbs, "horizonTint", Color.Lerp(Color.white, Vivo(cielo.horizonte), 0.75f));
            Param(pbs, "groundTint", cielo.abajo);
        }
        if (cielo.nubes > 0f)
        {
            // Nubes volumetricas de verdad (antes eran racimos de esferas).
            var vc = Mas<VolumetricClouds>();
            Param(vc, "enable", true);
            Param(vc, "cloudPreset", cielo.nubes >= 3f ? "Overcast" : cielo.nubes >= 2f ? "Cloudy" : "Sparse");
            Param(vc, "bottomAltitude", cielo.alturaNubes);
            Param(vc, "altitudeRange", 1700f);
            Param(vc, "scatteringTint", cielo.tinteNubes);
        }
        ve.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
        var gs = Mas<GradientSky>();
        if (cielo.espacio)
        {
            // En el espacio el "cielo" solo aporta la luz ambiente: la camara pinta el fondo negro.
            // Sin atmosfera casi no hay luz de relleno: las sombras son duras y el rebote lo pone el trazado de rayos.
            gs.top.Override(ambiente.linear * 0.3f); gs.middle.Override(ambiente.linear * 0.24f); gs.bottom.Override(ambiente.linear * 0.14f);
        }
        else
        {
            // Cielos algo menos saturados: asi el suelo conserva su color propio y no todo queda de un solo tono.
            Color Gris(Color k, float t) { float g = k.grayscale; return Color.Lerp(k, new Color(g, g, g, k.a), t); }
            gs.top.Override(Gris(cielo.arriba, 0.25f).linear); gs.middle.Override(Gris(cielo.horizonte, 0.22f).linear); gs.bottom.Override(Gris(cielo.abajo, 0.3f).linear);
            colorNiebla = Gris(colorNiebla, 0.28f);
        }
        gs.gradientDiffusion.Override(1.6f);

        var fog = Mas<Fog>();
        fog.enabled.Override(niebla);
        if (niebla)
        {
            float camino = 2.2f / Mathf.Max(densidad, 0.0002f);   // la niebla volumetrica de HDRP se ve mas densa que la antigua
            fog.colorMode.Override(cielo.fisico ? FogColorMode.SkyColor : FogColorMode.ConstantColor);
            fog.color.Override(colorNiebla.linear);
            fog.meanFreePath.Override(camino);
            bool gaseoso = cielo.nombre == "Cielo_Jupiter" || cielo.nombre == "Cielo_Urano" || cielo.nombre == "Cielo_Neptuno";
            if (gaseoso)
            {
                // Gigantes gaseosos: bruma densa pegada al mar de nubes, que se aclara al subir.
                camino = Mathf.Min(camino, 420f);
                fog.meanFreePath.Override(camino);
                fog.baseHeight.Override(6f); fog.maximumHeight.Override(70f);
            }
            else { fog.baseHeight.Override(350f); fog.maximumHeight.Override(1600f); }
            fog.maxFogDistance.Override(Mathf.Min(1500f, Mathf.Max(900f, camino * 1.1f)));   // el cielo y el sol no se tapan del todo
            fog.enableVolumetricFog.Override(true);
            fog.albedo.Override(colorNiebla);
            fog.depthExtent.Override(200f);
            fog.anisotropy.Override(0.7f);
            Param(fog, "fogControlMode", "Manual"); Param(fog, "volumeSliceCount", 160); Param(fog, "screenResolutionPercentage", 25f);
            Param(fog, "denoisingMode", "Both"); Param(fog, "multipleScatteringIntensity", 0.35f); Param(fog, "sliceDistributionUniformity", 0.6f);
        }

        var ex = Mas<Exposure>();
        ex.mode.Override(ExposureMode.Fixed);
        ex.fixedExposure.Override(-1.25f);   // EV -0.26 es multiplicador 1; algo mas abierto para compensar el ACES
        Mas<Tonemapping>().mode.Override(TonemappingMode.ACES);
        var bl = Mas<Bloom>();
        bl.threshold.Override(0.95f); bl.intensity.Override(0.38f); bl.scatter.Override(0.74f);
        // Destellos de lente a partir de lo que brilla (sol, toberas, lava).
        var lf = Mas<ScreenSpaceLensFlare>();
        lf.intensity.Override(0.22f); lf.firstFlareIntensity.Override(0.6f); lf.secondaryFlareIntensity.Override(0.5f);
        lf.warpedFlareIntensity.Override(0.35f); lf.streaksIntensity.Override(0.9f); lf.streaksLength.Override(0.55f);
        lf.chromaticAbberationIntensity.Override(0.5f);
        var agua = Mas<WaterRendering>();
        Param(agua, "enable", true);
        var ca = Mas<ColorAdjustments>();
        ca.contrast.Override(22f); ca.saturation.Override(4f);
        var grano = Mas<FilmGrain>();
        grano.type.Override(FilmGrainLookup.Thin1); grano.intensity.Override(0.22f); grano.response.Override(0.8f);
        Mas<ChromaticAberration>().intensity.Override(0.07f);
        var vi = Mas<Vignette>();
        vi.intensity.Override(0.24f); vi.smoothness.Override(0.45f);

        // Trazado de rayos (DXR): reflejos, iluminacion global y oclusion ambiental.
        var ssr = Mas<ScreenSpaceReflection>();
        ssr.enabled.Override(true); ssr.enabledTransparent.Override(true);
        ssr.tracing.Override(RayCastingMode.RayTracing);
        Param(ssr, "mode", "Quality"); Param(ssr, "bounceCount", 2); Param(ssr, "sampleCount", 2);
        Param(ssr, "denoise", true); Param(ssr, "minSmoothness", 0.35f); Param(ssr, "smoothnessFadeStart", 0.5f);
        var gi = Mas<GlobalIllumination>();
        gi.enable.Override(true);
        gi.tracing.Override(RayCastingMode.RayTracing);
        Param(gi, "mode", "Quality"); Param(gi, "bounceCount", 2); Param(gi, "sampleCount", 2); Param(gi, "denoise", true);
        var ao = Mas<ScreenSpaceAmbientOcclusion>();
        ao.rayTracing.Override(true); ao.intensity.Override(1.3f);
        // Path tracing (trazado de caminos completo): apagado por defecto; el Modo foto (F4) lo enciende con el juego en pausa.
        var pt = Mas<PathTracing>();
        pt.enable.Override(false); pt.maximumSamples.Override(512); pt.maximumDepth.Override(6); pt.maximumIntensity.Override(12f);
        var sombras = Mas<HDShadowSettings>();
        sombras.maxShadowDistance.Override(520f);

        EditorUtility.SetDirty(p);
        var go = new GameObject("Volumen global (cielo, niebla, RTX)");
        var v = go.AddComponent<Volume>();
        v.isGlobal = true; v.priority = 1f; v.sharedProfile = p;
        return v;
    }

    // Luz puntual con la intensidad "antigua" convertida a candelas (HDRP usa unidades fisicas).
    public static Light LuzPunto(string nombre, Transform padre, Vector3 pos, Color color, float rango, float intensidad)
    {
        var luz = new GameObject(nombre).AddComponent<Light>();
        luz.transform.SetParent(padre, false); luz.transform.localPosition = pos;
        luz.type = LightType.Point; luz.color = color; luz.range = rango;
        luz.gameObject.AddComponent<HDAdditionalLightData>();
        luz.intensity = intensidad * Candelas(rango);
        luz.shadows = LightShadows.None;
        return luz;
    }

    public static float Candelas(float rango) => Mathf.PI * rango * rango / 50f;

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

    // Material de suelo en 3 capas (HDRP/LayeredLit): tierra, roca en las pendientes (triplanar, sin estirarse)
    // y la misma tierra a gran escala para romper la repeticion. El color de vertice del terreno decide la mezcla.
    public static Material Suelo(string nombre, string texSuelo, Color tinte, string texRoca, Color tinteRoca, float metros, float brillo = 0.08f)
    {
        string ruta = $"{DirMat}/{nombre}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        var sh = Shader.Find("HDRP/LayeredLit");
        if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, ruta); }
        if (m.shader != sh) m.shader = sh;
        Texture2D D(string t) { var d = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DirTex}/{t}_diff.jpg"); return d ? d : AssetDatabase.LoadAssetAtPath<Texture2D>($"{DirMod}/{t}_diff.jpg"); }
        Texture2D N(string t) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{DirTex}/{t}_nor.jpg");
        void Capa(int i, string tex, Color c, float mapeo, float escala, float normal, float liso)
        {
            m.SetColor("_BaseColor" + i, c);
            m.SetTexture("_BaseColorMap" + i, D(tex));
            var nor = N(tex);
            m.SetTexture("_NormalMap" + i, nor); m.SetFloat("_NormalScale" + i, nor ? normal : 0f);
            m.SetFloat("_Smoothness" + i, liso); m.SetFloat("_Metallic" + i, 0f);
            m.SetFloat("_UVBase" + i, mapeo); m.SetFloat("_TexWorldScale" + i, escala);
            var mk = Mascara(tex);
            m.SetTexture("_MaskMap" + i, mk);
            m.SetFloat("_SmoothnessRemapMin" + i, 0.01f); m.SetFloat("_SmoothnessRemapMax" + i, liso * 1.3f + 0.05f);
            m.SetFloat("_AORemapMin" + i, 0.2f); m.SetFloat("_AORemapMax" + i, 1f);
            var det = Detalle();
            m.SetTexture("_DetailMap" + i, det); m.SetTextureScale("_DetailMap" + i, new Vector2(7f, 7f));
            m.SetFloat("_DetailNormalScale" + i, 1.1f); m.SetFloat("_DetailAlbedoScale" + i, 1f); m.SetFloat("_DetailSmoothnessScale" + i, 0.8f);
        }
        m.SetFloat("_LayerCount", 4f);
        m.SetFloat("_VertexColorMode", 1f);   // la mascara de capas se multiplica por el color de vertice
        Capa(0, texSuelo, tinte, 4f, 1f / 9f, 2.5f, brillo);                                  // planar (XZ del mundo)
        Capa(1, texRoca, tinteRoca, 5f, 1f / 12.5f, 2.6f, brillo + 0.04f);                              // triplanar
        // Capas 2 y 3: el mismo suelo a otras escalas (no multiplos entre si) y otro tono. Al mezclarse con manchas de ruido
        // ya no se ve la baldosa repetida: es la tecnica "anti-tiling" de los terrenos de los juegos grandes.
        Capa(2, texSuelo, new Color(tinte.r * 0.72f, tinte.g * 0.7f, tinte.b * 0.68f), 5f, 1f / 41f, 1.5f, brillo);
        Capa(3, texSuelo, new Color(Mathf.Min(1f, tinte.r * 1.07f), Mathf.Min(1f, tinte.g * 1.04f), tinte.b * 0.97f), 4f, 1f / 23.7f, 2.1f, brillo);
        HDMaterial.ValidateMaterial(m);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    public static GameObject Terreno(string nombre, Transform padre, float tam, int res, System.Func<float, float, float> altura,
                                     Material m, float metrosPorTextura, string tag = "Obstaculo", float detalle = 0f)
    {
        bool rugoso = m && m.shader && m.shader.name.Contains("LayeredLit");   // suelos de roca/arena (no las capas de nubes)
        if (rugoso) res = Mathf.Min(Mathf.RoundToInt(res * 1.7f), 480);
        float aspereza = rugoso ? 0.32f + detalle * 0.45f : 0f;
        int n = res + 1;
        var v = new Vector3[n * n]; var uv = new Vector2[n * n]; var tri = new int[res * res * 6];
        for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                float wx = -tam / 2f + tam * x / res, wz = -tam / 2f + tam * z / res;
                // "detalle": relieve fino (ondulaciones y bultos) que no cambia la forma general del mapa.
                float fino = detalle > 0f ? (Fbm(wx, wz, 0.045f, 3, 31f) - 0.5f) * 2f * detalle + (Fbm(wx, wz, 0.18f, 2, 57f) - 0.5f) * detalle * 0.45f : 0f;
                if (rugoso)
                {
                    // Crestas (ruido "ridged") + bultos: rompen las lomas lisas de plastilina.
                    float cresta = 1f - Mathf.Abs(2f * Mathf.PerlinNoise(wx * 0.085f + 71f, wz * 0.085f + 17f) - 1f);
                    float cresta2 = 1f - Mathf.Abs(2f * Mathf.PerlinNoise(wx * 0.021f + 5f, wz * 0.021f + 43f) - 1f);
                    fino += aspereza * ((cresta * cresta - 0.35f) * 1.1f + (Fbm(wx, wz, 0.2f, 2, 91f) - 0.5f) * 0.9f) + aspereza * 2.2f * (cresta2 * cresta2 - 0.3f);
                }
                v[z * n + x] = new Vector3(wx, altura(wx, wz) + fino, wz);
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
        // Color de vertice = mezcla de capas del material Suelo: R roca en pendientes, G variacion a gran escala.
        var nor = malla.normals; var col = new Color[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            float pendiente = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.86f, 0.64f, nor[i].y));
            float ruido = Fbm(v[i].x, v[i].z, 0.05f, 2, 11f);
            float roca = Mathf.Clamp01(pendiente * (0.75f + ruido * 0.6f));
            float macro = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 0.68f, Fbm(v[i].x, v[i].z, 0.007f, 3, 23f))) * 0.5f;
            float manchas = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.36f, 0.6f, Fbm(v[i].x, v[i].z, 0.031f, 3, 67f))) * 0.85f * (1f - roca);
            col[i] = new Color(roca, macro, manchas, 1f);
        }
        malla.colors = col;
        string ruta = $"{DirMallas}/{nombre}.asset";
        AssetDatabase.DeleteAsset(ruta);
        AssetDatabase.CreateAsset(malla, ruta);

        var go = new GameObject("Suelo") { tag = tag };
        go.transform.SetParent(padre, false);
        go.AddComponent<MeshFilter>().sharedMesh = malla;
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
        go.AddComponent<MeshCollider>().sharedMesh = malla;
        if (rugoso) Horizonte(go.transform, nombre, tam, altura, m);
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

    // ---------- Nave (modelo propio hecho en Blender: Assets/Modelos/nave/odyssey.fbx) ----------

    public const string RutaNave = "Assets/Modelos/nave/odyssey.fbx";

    public static GameObject Nave(Vector3 pos, ModoNave modo, float yaw = 0f)
    {
        var raiz = new GameObject("ODYSSEY-01");
        raiz.transform.position = pos;
        raiz.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var rb = raiz.AddComponent<Rigidbody>();
        rb.mass = 1f; rb.linearDamping = 0.35f; rb.angularDamping = 4f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        var col = raiz.AddComponent<CapsuleCollider>();
        col.direction = 2; col.center = Vector3.zero; col.height = 4.0f; col.radius = 0.8f;

        // "Modelo" usa el espacio que espera NaveControl: morro hacia +Y, techo hacia -Z.
        var t = Grupo("Modelo", raiz.transform);
        // 3D: morro hacia delante. Clasico (2.5D): morro arriba, se ve la planta de la nave. Flappy (2.5D): de perfil.
        t.localRotation = modo == ModoNave.Libre3D ? Quaternion.Euler(90, 0, 0) : Quaternion.identity;
        if (modo != ModoNave.Libre3D) col.direction = 1;
        const float e = 0.75f;

        var casco = Tex("Nave_Casco", "metal_plate", new Color(0.93f, 0.94f, 0.97f), new Vector2(2.5f, 2.5f), 0.6f, 0.12f);
        var oscuro = Mat("Nave_Oscuro", "Standard", new Color(0.13f, 0.14f, 0.17f), 0.55f, 0.4f);
        var acento = Mat("Nave_Naranja", "Standard", new Color(1f, 0.4f, 0.05f), 0.78f, 0.2f);
        var vidrio = Mat("Nave_Vidrio", "Standard", new Color(0.02f, 0.06f, 0.12f), 0.97f, 0.9f);
        vidrio.SetColor("_EmissiveColor", new Color(0.02f, 0.12f, 0.25f)); HDMaterial.ValidateMaterial(vidrio);
        var metal = Mat("Nave_Metal", "Standard", new Color(0.5f, 0.52f, 0.56f), 0.82f, 1f);
        var plasma = Emisivo("Nave_Tobera", new Color(0.3f, 0.75f, 1f), 5f);
        Material Para(string n)
        {
            if (n.StartsWith("Luz de tobera")) return plasma;
            if (n.StartsWith("Tobera")) return metal;
            if (n.StartsWith("Cabina")) return vidrio;
            if (n.StartsWith("Banda") || n.StartsWith("Borde") || n.StartsWith("Punta de deriva")) return acento;
            if (n.StartsWith("Panza") || n.StartsWith("Marco") || n.StartsWith("Punta de ala") || n.StartsWith("Toma")) return oscuro;
            return casco;
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaNave);
        if (!prefab) Debug.LogError("MODELO_FALTA nave " + RutaNave);
        else
        {
            var m = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            m.name = "Casco ODYSSEY";
            m.transform.SetParent(t, false);
            m.transform.localPosition = Vector3.zero;
            m.transform.localRotation = Quaternion.Euler(-90, 0, 0) * m.transform.localRotation;
            m.transform.localScale *= e;
            foreach (var r in m.GetComponentsInChildren<Renderer>())
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) ms[i] = Para(r.name);
                r.sharedMaterials = ms;
            }
        }

        // Luces de navegacion en las puntas de ala, con estela.
        var estela = Aditivo("Estela_Ala", new Color(0.3f, 0.65f, 1f, 0.16f));
        var rojo = Emisivo("Luz_Babor", new Color(1f, 0.15f, 0.15f), 3f);
        var verde = Emisivo("Luz_Estribor", new Color(0.2f, 1f, 0.3f), 3f);
        for (int lado = -1; lado <= 1; lado += 2)
        {
            var punta = Pieza(PrimitiveType.Sphere, lado < 0 ? "Luz babor" : "Luz estribor", t,
                              new Vector3(lado * 2.47f, -2.3f, 0.12f) * e, Vector3.one * 0.13f, lado < 0 ? rojo : verde);
            var tr = punta.AddComponent<TrailRenderer>();
            tr.sharedMaterial = estela; tr.time = 0.3f; tr.startWidth = 0.1f; tr.endWidth = 0f; tr.minVertexDistance = 0.3f;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // Dos chorros de plasma, uno por tobera (el segundo es hijo del primero: se encienden juntos).
        ParticleSystem Chorro(Transform padre, Vector3 p, Quaternion rot)
        {
            var fuego = new GameObject("Fuego del propulsor", typeof(ParticleSystem));
            fuego.transform.SetParent(padre, false);
            fuego.transform.localPosition = p; fuego.transform.localRotation = rot;
            var ps = fuego.GetComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false; main.loop = true; main.startLifetime = 0.2f; main.startSpeed = 10f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.38f, 0.62f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.75f, 0.92f, 1f), new Color(0.2f, 0.55f, 1f));
            main.simulationSpace = ParticleSystemSimulationSpace.Local;   // el chorro queda pegado a la tobera
            var em = ps.emission; em.rateOverTime = 170;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 7; sh.radius = 0.12f;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0));
            var r = fuego.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = MatParticula(true);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }
        var chorro = Chorro(t, new Vector3(0.78f, -2.95f, -0.02f) * e, Quaternion.Euler(90, 0, 0));
        Chorro(chorro.transform, new Vector3(-1.56f * e, 0, 0), Quaternion.identity);

        LuzPunto("Luz del motor", raiz.transform, modo == ModoNave.Libre3D ? new Vector3(0, 0.2f, -3.2f) : new Vector3(0, -3.2f, -0.6f), new Color(0.4f, 0.7f, 1f), 12f, 1.6f);
        return raiz;
    }

    // ---------- Mallas propias ----------

    // Toro de radio 1 en el plano XY (eje Z). "tubo" = radio del tubo.
    public static Mesh MallaToro(float tubo, int seg = 72, int lados = 16)
    {
        string ruta = $"{DirMallas}/Toro_{Mathf.RoundToInt(tubo * 1000)}.asset";
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
        if (m) return m;
        var v = new List<Vector3>(); var nn = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        for (int i = 0; i <= seg; i++)
            for (int j = 0; j <= lados; j++)
            {
                float a = i * Mathf.PI * 2f / seg, b = j * Mathf.PI * 2f / lados;
                var c = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                var n = c * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b);
                v.Add(c + n * tubo); nn.Add(n); uv.Add(new Vector2(i * 8f / seg, j / (float)lados));
            }
        for (int i = 0; i < seg; i++)
            for (int j = 0; j < lados; j++)
            {
                int p = i * (lados + 1) + j, q = p + lados + 1;
                tri.Add(p); tri.Add(q); tri.Add(p + 1);
                tri.Add(p + 1); tri.Add(q); tri.Add(q + 1);
            }
        m = new Mesh { name = "Toro" };
        m.SetVertices(v); m.SetNormals(nn); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
        m.RecalculateTangents(); m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, ruta);
        return m;
    }

    public static GameObject Toro(string nombre, Transform padre, Vector3 pos, float radio, float tubo, Material mat)
    {
        var go = new GameObject(nombre, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos; go.transform.localScale = Vector3.one * radio;
        go.GetComponent<MeshFilter>().sharedMesh = MallaToro(tubo);
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    // Cristal de dos puntas con caras planas (alto 2, ancho 1).
    public static Mesh MallaGema()
    {
        string ruta = $"{DirMallas}/Gema.asset";
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
        if (m) return m;
        const int lados = 6;
        var v = new List<Vector3>(); var tri = new List<int>();
        void Cara(Vector3 a, Vector3 b, Vector3 c) { tri.Add(v.Count); tri.Add(v.Count + 1); tri.Add(v.Count + 2); v.Add(a); v.Add(b); v.Add(c); }
        for (int i = 0; i < lados; i++)
        {
            float a0 = i * Mathf.PI * 2f / lados, a1 = (i + 1) * Mathf.PI * 2f / lados;
            Vector3 p0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * 0.5f, p1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * 0.5f;
            Vector3 alto = Vector3.up * 0.28f, punta = Vector3.up;
            Cara(p0 + alto, punta, p1 + alto);                 // corona
            Cara(p0 - alto, p1 - alto, -punta);                // culata
            Cara(p0 + alto, p1 + alto, p1 - alto);             // cintura
            Cara(p0 + alto, p1 - alto, p0 - alto);
        }
        m = new Mesh { name = "Gema" };
        m.SetVertices(v); m.SetTriangles(tri, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, ruta);
        return m;
    }

    // ---------- Recolectables ----------

    public static GameObject Faro(Transform padre, Material m, float alto, float ancho)
    {
        // Un foco real apuntando al cielo: donde hay atmosfera, la niebla volumetrica dibuja el haz;
        // en el vacio no se ve haz (como en la realidad) y guia la brujula del HUD.
        var c = m && m.HasProperty("_TintColor") ? m.GetColor("_TintColor") : Color.white;
        c.a = 1f; float mx = Mathf.Max(0.01f, c.maxColorComponent); c = new Color(c.r / mx, c.g / mx, c.b / mx);
        var luz = new GameObject("Faro").AddComponent<Light>();
        luz.transform.SetParent(padre, false);
        luz.transform.localRotation = Quaternion.Euler(-90, 0, 0);
        luz.type = LightType.Spot; luz.color = c; luz.range = alto; luz.spotAngle = 4f + ancho * 2f; luz.innerSpotAngle = 2f;
        var hd = luz.gameObject.AddComponent<HDAdditionalLightData>();
        luz.intensity = 9f * Candelas(alto);
        luz.shadows = LightShadows.None;
        hd.affectsVolumetric = true; hd.volumetricDimmer = 6f;
        return luz.gameObject;
    }

    public static GameObject Muestra(Transform padre, string nombre, Vector3 pos, bool d3)
    {
        var raiz = new GameObject(nombre) { tag = "Muestra" };
        raiz.transform.SetParent(padre, false); raiz.transform.localPosition = pos;
        var col = raiz.AddComponent<SphereCollider>(); col.isTrigger = true; col.radius = d3 ? 4.5f : 1.3f;
        var m = Emisivo("Muestra", new Color(0.2f, 0.85f, 0.4f), 0.14f);
        m.SetFloat("_Smoothness", 0.96f); m.SetFloat("_Metallic", 0f); EditorUtility.SetDirty(m);
        var gema = new GameObject("Gema", typeof(MeshFilter), typeof(MeshRenderer));
        gema.transform.SetParent(raiz.transform, false);
        gema.transform.localScale = new Vector3(2.3f, 2.1f, 2.3f);
        gema.transform.localRotation = Quaternion.Euler(12, 0, 8);
        gema.GetComponent<MeshFilter>().sharedMesh = MallaGema();
        gema.GetComponent<MeshRenderer>().sharedMaterial = m;
        gema.AddComponent<Girar>();
        LuzPunto("Brillo", raiz.transform, Vector3.zero, new Color(0.3f, 1f, 0.5f), d3 ? 22f : 12f, 2.4f);
        if (d3)
        {
            var luz = Aditivo("Faro_Muestra", new Color(0.15f, 0.8f, 0.35f, 0.07f));
            Faro(raiz.transform, luz, 110f, 1.0f);
        }
        return raiz;
    }

    public static GameObject Combustible(Transform padre, string nombre, Vector3 pos, bool d3)
    {
        var raiz = new GameObject(nombre) { tag = "Combustible" };
        raiz.transform.SetParent(padre, false); raiz.transform.localPosition = pos;
        var col = raiz.AddComponent<SphereCollider>(); col.isTrigger = true; col.radius = d3 ? 4f : 1.1f;
        var m = Emisivo("Combustible", new Color(1f, 0.8f, 0.1f), 0.35f);
        float k = d3 ? 1.8f : 1f;
        LuzPunto("Brillo", raiz.transform, Vector3.zero, new Color(1f, 0.8f, 0.3f), d3 ? 18f : 10f, 1.6f);
        var metalLata = Mat("Combustible_Metal", "Standard", new Color(0.75f, 0.6f, 0.2f), 0.75f, 0.9f);
        var lata = Pieza(PrimitiveType.Cylinder, "Lata", raiz.transform, Vector3.zero, new Vector3(1f, 0.8f, 1f) * k, metalLata);
        lata.AddComponent<Girar>();
        Pieza(PrimitiveType.Cylinder, "Tapa", lata.transform, new Vector3(0, 1.15f, 0), new Vector3(0.45f, 0.15f, 0.45f), metalLata);
        foreach (float y in new[] { -0.55f, 0f, 0.55f })
            Pieza(PrimitiveType.Cylinder, "Banda", lata.transform, new Vector3(0, y, 0), new Vector3(1.06f, 0.09f, 1.06f), m);
        if (d3) Faro(raiz.transform, Aditivo("Faro_Combustible", new Color(0.9f, 0.7f, 0.1f, 0.05f)), 45f, 0.7f);
        return raiz;
    }

    // Anillo de llegada. En 3D se cruza por dentro; en 2.5D ocupa todo el alto del corredor.
    public static GameObject Anillo(Transform padre, Vector3 pos, float radio, float yaw, bool d3)
    {
        var raiz = new GameObject("Anillo de regreso") { tag = "Meta" };
        raiz.transform.SetParent(padre, false);
        raiz.transform.localPosition = pos; raiz.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        // Holograma proyectado (no un tubo de luz): ver KitHolograma.cs
        AroHolografico(raiz.transform, radio, new Color(0.25f, 1f, 0.5f), "Meta");
        if (d3)
        {
            var c = raiz.AddComponent<SphereCollider>(); c.isTrigger = true; c.radius = radio * 0.92f;
            Faro(raiz.transform, Aditivo("Faro_Meta", new Color(0.15f, 0.8f, 0.3f, 0.06f)), 170f, 1.6f);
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
        // Tres laminas holograficas que se estrechan: un "tunel de aceleracion" proyectado.
        var m = Holografico("Holo_Impulso", new Color(0.3f, 0.75f, 1f), 0.9f);
        BandaHolo(raiz.transform, "Segmento", Vector3.zero, radio * 0.94f, radio, m);
        BandaHolo(raiz.transform, "Segmento", new Vector3(0, 0, radio * 0.32f), radio * 0.75f, radio * 0.8f, m);
        BandaHolo(raiz.transform, "Segmento", new Vector3(0, 0, radio * 0.6f), radio * 0.58f, radio * 0.62f, m);
        var flechas = BandaHolo(raiz.transform, "Arcos", new Vector3(0, 0, -0.05f), radio * 1.04f, radio * 1.09f, m, 0, 360, 4);
        raiz.AddComponent<Holograma>();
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
        r.sharedMaterial = MatParticula();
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
        VisualTormenta(visual, radio, color);   // niebla volumetrica + nubes en espiral (ver KitExtra.cs)
        Solido(PrimitiveType.Sphere, "Ojo del remolino", go.transform, Vector3.zero, new Vector3(radio * 0.3f, radio * 0.18f, radio * 0.3f), nucleo, "Obstaculo").GetComponent<Renderer>().enabled = false;   // el ojo solo es la zona de choque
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
        var luz = LuzPunto("Destello", go.transform, new Vector3(0, altura * 0.4f, 0), new Color(0.7f, 0.85f, 1f), 90f, 0f);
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
        LuzPunto("Brillo", go.transform, new Vector3(0, 3, -3) * e, new Color(1f, 0.45f, 0.1f), 16f * e, 2.5f);
        return g;
    }

    public static GameObject NubeAcida(Transform padre, Vector3 pos, Vector3 tam, Material m, int semilla)
    {
        var go = new GameObject("Nube ácida");
        go.transform.SetParent(padre, false); go.transform.localPosition = pos;
        var c = go.AddComponent<BoxCollider>(); c.isTrigger = true; c.size = tam;
        go.AddComponent<NubeAcida>();
        // Banco de niebla volumetrica amarilla: la luz del sol y de la lava se dispersa dentro.
        var niebla = go.AddComponent<LocalVolumetricFog>();
        niebla.parameters.albedo = new Color(0.95f, 0.82f, 0.18f);
        niebla.parameters.meanFreePath = 7f;
        niebla.parameters.size = tam;
        niebla.parameters.positiveFade = Vector3.one * 0.45f;
        niebla.parameters.negativeFade = Vector3.one * 0.45f;
        float s = Mathf.Min(tam.x, tam.y);
        Particulas(go.transform, "Vapor ácido", Vector3.zero, tam * 0.6f, new Color(0.95f, 0.85f, 0.25f, 0.12f), 4f, 7f, s * 0.75f, new Vector3(0.7f, 0.35f, 0.2f), 60);
        return go;
    }

    // ---------- Texturas generadas por codigo ----------

    const string DirGen = "Assets/Render/Texturas";

    static Texture2D GuardarColor(Color[] px, int w, int h, string nombre)
    {
        System.IO.Directory.CreateDirectory(DirGen);
        string ruta = $"{DirGen}/{nombre}.png";
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.SetPixels(px); t.Apply();
        System.IO.File.WriteAllBytes(ruta, t.EncodeToPNG());
        Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
        imp.alphaIsTransparency = true; imp.wrapMode = TextureWrapMode.Repeat; imp.maxTextureSize = 2048;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
    }

    // Gigante gaseoso: bandas de nubes por latitud con turbulencia (textura equirectangular generada).
    public static Material MatBandas(string nombre, Color a, Color b, Color c3, int semilla, float bandas = 9f, float brillo = 0.25f)
    {
        const int w = 1024, h = 512;
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = y / (float)h;
            for (int x = 0; x < w; x++)
            {
                float ang = x / (float)w * Mathf.PI * 2f;
                float cx = Mathf.Cos(ang), sx = Mathf.Sin(ang);
                // remolinos: desplazan la latitud (la textura cierra bien porque se muestrea sobre un circulo)
                float giro = (Mathf.PerlinNoise(semilla + cx * 2.2f + 7f, sx * 2.2f + v * 9f) - 0.5f) * 0.035f
                           + (Mathf.PerlinNoise(semilla + cx * 7f + 31f, sx * 7f + v * 30f) - 0.5f) * 0.012f;
                float lat = v + giro;
                float n1 = Mathf.PerlinNoise(semilla * 1.7f + 3f, lat * bandas);
                float n2 = Mathf.PerlinNoise(semilla * 0.9f + 11f, lat * bandas * 3.7f);
                float n3 = Mathf.PerlinNoise(cx * 18f + semilla, sx * 18f + lat * 60f);
                var col = Color.Lerp(a, b, Mathf.SmoothStep(0.25f, 0.75f, n1));
                col = Color.Lerp(col, c3, Mathf.SmoothStep(0.45f, 0.85f, n2) * 0.55f);
                col *= 0.9f + n3 * 0.2f;
                float polo = Mathf.SmoothStep(0f, 0.16f, Mathf.Min(v, 1f - v));
                col = Color.Lerp(col * 0.72f, col, polo);
                col.a = 1f;
                px[y * w + x] = col;
            }
        }
        var m = Mat(nombre, "Standard", Color.white, brillo);
        m.SetTexture("_BaseColorMap", GuardarColor(px, w, h, nombre));
        HDMaterial.ValidateMaterial(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    public static Material UnlitTransparente(string nombre, Color c, Texture2D tex)
    {
        var m = Mat(nombre, "Unlit/Color", c);
        m.SetFloat("_SurfaceType", 1f); m.SetFloat("_BlendMode", 0f); m.SetFloat("_DoubleSidedEnable", 1f);
        m.SetTexture("_UnlitColorMap", tex);
        HDMaterial.ValidateMaterial(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    // Disco de anillos (corona plana) con miles de bandas finas y huecos: se ve a traves de el.
    public static GameObject DiscoAnillos(string nombre, Transform padre, Vector3 centro, float rInt, float rExt, Color tinte, int semilla, float opacidad = 0.5f)
    {
        const int seg = 220, w = 2048;
        var v = new Vector3[(seg + 1) * 2]; var uv = new Vector2[v.Length]; var tri = new int[seg * 6];
        for (int i = 0; i <= seg; i++)
        {
            float a = i * Mathf.PI * 2f / seg, co = Mathf.Cos(a), si = Mathf.Sin(a);
            v[i * 2] = new Vector3(co * rInt, 0, si * rInt); v[i * 2 + 1] = new Vector3(co * rExt, 0, si * rExt);
            uv[i * 2] = new Vector2(0.002f, 0.5f); uv[i * 2 + 1] = new Vector2(0.998f, 0.5f);
            if (i == seg) break;
            int t = i * 6, p = i * 2;
            tri[t] = p; tri[t + 1] = p + 1; tri[t + 2] = p + 2; tri[t + 3] = p + 1; tri[t + 4] = p + 3; tri[t + 5] = p + 2;
        }
        var malla = new Mesh { name = "Disco de anillos", vertices = v, uv = uv, triangles = tri };
        malla.RecalculateNormals(); malla.RecalculateBounds();

        var px = new Color[w * 4];
        for (int x = 0; x < w; x++)
        {
            float u = x / (float)w;
            float n = Mathf.PerlinNoise(u * 26f, semilla) * 0.55f + Mathf.PerlinNoise(u * 110f, semilla + 3.3f) * 0.3f + Mathf.PerlinNoise(u * 420f, semilla + 8.1f) * 0.15f;
            float alfa = Mathf.Clamp01((n - 0.22f) * 1.9f);
            alfa *= 1f - 0.93f * Mathf.SmoothStep(0.035f, 0f, Mathf.Abs(u - 0.47f));      // division de Cassini
            alfa *= 1f - 0.8f * Mathf.SmoothStep(0.012f, 0f, Mathf.Abs(u - 0.83f));       // hueco de Encke
            alfa *= Mathf.SmoothStep(0f, 0.05f, u) * Mathf.SmoothStep(1f, 0.9f, u);
            var col = tinte * (0.62f + 0.5f * Mathf.PerlinNoise(u * 60f, semilla + 20f));
            col.a = alfa * opacidad;
            for (int y = 0; y < 4; y++) px[y * w + x] = col;
        }
        var go = new GameObject(nombre, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(padre, false); go.transform.localPosition = centro;
        go.GetComponent<MeshFilter>().sharedMesh = malla;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = UnlitTransparente(nombre.Replace(' ', '_'), Color.white, GuardarColor(px, w, 4, nombre.Replace(' ', '_')));
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    // Satelite abandonado: cuerpo con lamina dorada, paneles solares, antena parabolica y tobera.
    static Material satLamina, satMetal, satPanel;
    public static GameObject Satelite(Transform padre, Vector3 pos, float escala, string tag = "Obstaculo")
    {
        if (!satLamina)
        {
            satLamina = Tex("Sat_Lamina", "metal_plate", new Color(0.95f, 0.7f, 0.26f), new Vector2(2, 2), 0.7f, 0.95f);
            satMetal = Tex("Sat_Metal", "metal_plate", new Color(0.72f, 0.74f, 0.78f), Vector2.one, 0.55f, 0.85f);
            satPanel = Mat("Sat_Panel", "Standard", new Color(0.05f, 0.08f, 0.2f), 0.88f, 0.55f);
            var solar = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DirNasa}/transit_vehicle/transit_vehicle__solar_c.png");
            if (solar) { satPanel.SetColor("_BaseColor", Color.white); satPanel.SetTexture("_BaseColorMap", solar); satPanel.SetTextureScale("_BaseColorMap", new Vector2(3, 1)); HDMaterial.ValidateMaterial(satPanel); }
        }
        var raiz = new GameObject("Satélite viejo") { tag = tag };
        raiz.transform.SetParent(padre, false); raiz.transform.localPosition = pos; raiz.transform.localScale = Vector3.one * escala;
        var t = raiz.transform;
        Solido(PrimitiveType.Cube, "Cuerpo", t, Vector3.zero, new Vector3(1.7f, 1.7f, 2.6f), satLamina, tag);
        Pieza(PrimitiveType.Cube, "Bandeja", t, new Vector3(0, 0, 1.38f), new Vector3(1.95f, 1.95f, 0.14f), satMetal);
        Pieza(PrimitiveType.Cylinder, "Tobera", t, new Vector3(0, 0, -1.55f), new Vector3(0.95f, 0.28f, 0.95f), satMetal).transform.localRotation = Quaternion.Euler(90, 0, 0);
        foreach (float s in new[] { -1f, 1f })
        {
            Pieza(PrimitiveType.Cylinder, "Brazo", t, new Vector3(s * 1.5f, 0, 0), new Vector3(0.09f, 0.7f, 0.09f), satMetal).transform.localRotation = Quaternion.Euler(0, 0, 90);
            for (int j = 0; j < 3; j++)
            {
                var p = Solido(PrimitiveType.Cube, "Panel solar", t, new Vector3(s * (3.05f + j * 1.9f), 0, 0), new Vector3(1.8f, 0.05f, 1.7f), satPanel, tag);
                p.transform.localRotation = Quaternion.Euler(18, 0, 0);
            }
            Pieza(PrimitiveType.Cube, "Larguero", t, new Vector3(s * 4.9f, 0, 0), new Vector3(5.6f, 0.07f, 0.07f), satMetal).transform.localRotation = Quaternion.Euler(18, 0, 0);
        }
        Pieza(PrimitiveType.Cylinder, "Mástil", t, new Vector3(0, 1.15f, 0.5f), new Vector3(0.07f, 0.32f, 0.07f), satMetal);
        Pieza(PrimitiveType.Sphere, "Antena parabólica", t, new Vector3(0, 1.55f, 0.5f), new Vector3(1.7f, 0.32f, 1.7f), satMetal).transform.localRotation = Quaternion.Euler(-25, 0, 0);
        Pieza(PrimitiveType.Cylinder, "Antena de varilla", t, new Vector3(0.5f, -1.2f, -0.6f), new Vector3(0.03f, 0.9f, 0.03f), satMetal).transform.localRotation = Quaternion.Euler(0, 0, 20);
        return raiz;
    }

    // Estrellas: en 2.5D solo al fondo (z > 0); en 3D en toda la boveda.
    public static void Estrellas(Transform padre, int n, bool boveda, int semilla)
    {
        var m = Unlit("Estrella", Color.white, 3.5f);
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
        var hd = luz.gameObject.AddComponent<HDAdditionalLightData>();
        hd.angularDiameter = 0.55f;                      // penumbra realista
        hd.useScreenSpaceShadows = sombras; hd.useRayTracedShadows = sombras;   // sombras trazadas con rayos
        hd.numRayTracingSamples = 8; hd.filterTracedShadow = true; hd.filterSizeTraced = 12;
        hd.affectsVolumetric = true; hd.volumetricDimmer = 1f;
        // Cuerpo celeste: el cielo dibuja su disco (tamano angular real) con oscurecimiento del limbo y resplandor.
        hd.interactsWithSky = true; hd.surfaceTint = new Color(0.5f, 0.5f, 0.5f);
        hd.flareSize = 3f; hd.flareFalloff = 5f; hd.flareMultiplier = 1f; hd.flareTint = new Color(1f, 0.93f, 0.82f);
        return luz;
    }

    public static Camera Camara(Vector3 pos, float fov, float lejos)
    {
        var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cam.tag = "MainCamera";
        var c = cam.GetComponent<Camera>();
        c.fieldOfView = fov; c.farClipPlane = lejos; c.nearClipPlane = 0.3f; c.clearFlags = CameraClearFlags.Skybox;
        var hd = cam.AddComponent<HDAdditionalCameraData>();
        hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
        hd.taaSharpenStrength = 0.75f;
        hd.allowDynamicResolution = true; hd.allowDeepLearningSuperSampling = true;   // DLSS (si la tarjeta lo admite)
        cam.transform.position = pos;
        return c;
    }
}
