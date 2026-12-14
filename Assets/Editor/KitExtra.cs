using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Segunda parte del Kit: hologramas proyectados, fluido simulado, horizonte lejano y tormentas volumetricas.
public static partial class Kit
{
    // ---------- Hologramas (en vez de tubos de luz) ----------

    // Textura de lineas de barrido: lo que hace que una lamina se lea como proyeccion holografica.
    public static Texture2D TexHolograma()
    {
        string ruta = $"{DirTex}/holograma_lineas.png";
        var ya = AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        if (ya) return ya;
        const int w = 4, h = 64;
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            float a = y % 4 < 2 ? 1f : 0.3f;
            if (y % 16 == 0) a = 1.6f;                 // una linea mas intensa cada cierto tramo
            if (y % 32 > 27) a *= 0.45f;               // banda mas tenue: la proyeccion no es uniforme
            for (int x = 0; x < w; x++) px[y * w + x] = new Color(a, a, a, Mathf.Clamp01(a));
        }
        return GuardarLineal(px, w, h, ruta);
    }

    // Lamina holografica: transparente, aditiva, de dos caras, con lineas de barrido. No es emisiva "de neon":
    // su brillo queda por debajo del umbral del bloom y deja ver lo que hay detras.
    public static Material Holografico(string nombre, Color c, float alfa = 0.5f)
    {
        var m = Mat(nombre, "HDRP/Unlit", Color.white);
        m.SetColor("_UnlitColor", new Color(c.r * 2f, c.g * 2f, c.b * 2f, alfa));
        m.SetTexture("_UnlitColorMap", TexHolograma()); m.SetTextureScale("_UnlitColorMap", new Vector2(1f, 5f));
        m.SetFloat("_SurfaceType", 1f); m.SetFloat("_BlendMode", 1f); m.SetFloat("_DoubleSidedEnable", 1f);
        m.SetFloat("_ZWrite", 0f); m.SetFloat("_AlphaCutoffEnable", 0f);
        HDMaterial.ValidateMaterial(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    // Corona plana (en el plano XY) entre dos radios. "tramos" > 1 la parte en arcos separados.
    public static GameObject BandaHolo(Transform padre, string nombre, Vector3 pos, float rDentro, float rFuera, Material m,
                                       float desde = 0f, float hasta = 360f, int tramos = 1)
    {
        string ruta = $"{DirMallas}/Holo_{Mathf.RoundToInt(rDentro * 100)}_{Mathf.RoundToInt(rFuera * 100)}_{tramos}.asset";
        var malla = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
        if (!malla)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            const int seg = 96;
            for (int t = 0; t < tramos; t++)
            {
                float a0 = desde + (hasta - desde) * t / tramos, a1 = desde + (hasta - desde) * (t + (tramos > 1 ? 0.68f : 1f)) / tramos;
                int n = Mathf.Max(4, seg / tramos), b = v.Count;
                for (int i = 0; i <= n; i++)
                {
                    float a = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad;
                    var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                    v.Add(d * rDentro); v.Add(d * rFuera);
                    uv.Add(new Vector2(d.x * rDentro, d.y * rDentro) / (2f * rFuera) + Vector2.one * 0.5f);
                    uv.Add(new Vector2(d.x, d.y) * 0.5f + Vector2.one * 0.5f);
                }
                for (int i = 0; i < n; i++)
                {
                    int p = b + i * 2;
                    tri.Add(p); tri.Add(p + 1); tri.Add(p + 2); tri.Add(p + 2); tri.Add(p + 1); tri.Add(p + 3);
                }
            }
            malla = new Mesh { name = "Holograma" };
            malla.SetVertices(v); malla.SetUVs(0, uv); malla.SetTriangles(tri, 0);
            malla.RecalculateNormals(); malla.RecalculateBounds();
            AssetDatabase.CreateAsset(malla, ruta);
        }
        var go = new GameObject(nombre, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(padre, false); go.transform.localPosition = pos;
        go.GetComponent<MeshFilter>().sharedMesh = malla;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        return go;
    }

    // Aro holografico completo: dos coronas con lineas de barrido, arcos exteriores que giran, un velo casi invisible
    // y tres proyectores fisicos de metal de donde "sale" la imagen.
    public static void AroHolografico(Transform raiz, float radio, Color c, string id)
    {
        var m = Holografico("Holo_" + id, c, 0.9f);
        var velo = Holografico("Holo_" + id + "_Velo", c, 0.1f);
        BandaHolo(raiz, "Segmento", Vector3.zero, radio * 0.93f, radio, m);
        BandaHolo(raiz, "Segmento", Vector3.zero, radio * 0.855f, radio * 0.875f, m);
        BandaHolo(raiz, "Arcos", new Vector3(0, 0, -0.1f), radio * 1.05f, radio * 1.1f, m, 0, 360, 3);
        BandaHolo(raiz, "Velo", new Vector3(0, 0, 0.05f), 0f, radio * 0.855f, velo);
        var metal = Mat("Proyector_Metal", "Standard", new Color(0.3f, 0.32f, 0.36f), 0.62f, 0.9f);
        foreach (float grados in new[] { 210f, 270f, 330f })
        {
            float a = grados * Mathf.Deg2Rad;
            var p = Pieza(PrimitiveType.Cube, "Proyector", raiz, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * radio * 1.17f,
                          new Vector3(radio * 0.12f, radio * 0.05f, radio * 0.16f), metal);
            p.transform.localRotation = Quaternion.Euler(0, 0, grados + 90f);
        }
        LuzPunto("Luz del holograma", raiz, Vector3.zero, c, radio * 2f, 0.45f);
        raiz.gameObject.AddComponent<Holograma>();
    }

    // Cambia el color de un holograma ya construido (portales de la base: uno por planeta).
    public static void TintarHolograma(GameObject go, Color c, string id)
    {
        var m = Holografico("Holo_" + id, c, 0.9f);
        var velo = Holografico("Holo_" + id + "_Velo", c, 0.1f);
        foreach (var r in go.GetComponentsInChildren<Renderer>())
            if (r.sharedMaterial && r.sharedMaterial.HasProperty("_UnlitColorMap")) r.sharedMaterial = r.name == "Velo" ? velo : m;
        foreach (var l in go.GetComponentsInChildren<Light>()) l.color = c;
    }

    // ---------- Fluido simulado ----------

    // Superficie de fluido viscoso (lava): una malla cuya altura la calcula cada cuadro la simulacion FluidoAlturas.
    public static GameObject FluidoViscoso(Transform padre, string nombre, Vector3 centro, int nx, int nz, float celda, Material m)
    {
        var go = new GameObject(nombre, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(padre, false); go.transform.localPosition = centro;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
        r.rayTracingMode = UnityEngine.Experimental.Rendering.RayTracingMode.DynamicGeometry;
        var f = go.AddComponent<FluidoAlturas>();
        f.nx = nx; f.nz = nz; f.celda = celda;
        // Lava basaltica: muy densa y muy viscosa. Las ondas viajan despacio y se apagan pronto.
        f.velocidadOnda = 2.4f; f.amortiguacion = 0.55f; f.viscosidad = 0.4f; f.densidad = 3100f;
        f.burbujasPorSegundo = 6f; f.fuerzaBurbuja = 0.9f; f.oleaje = 0.14f;
        f.mosaico = new Vector2(760f, 520f);   // mismas coordenadas de textura que el bloque del mar
        return go;
    }

    // Placa de corteza solidificada que flota: cuerpo rigido con empuje segun la densidad del fluido.
    public static GameObject CostraFlotante(Transform padre, Vector3 pos, Vector3 tam, Material roca, int variante, Collider ignorar = null)
    {
        var go = Roca("Corteza flotante", padre, pos, tam, roca, "Untagged", variante, new Vector3(0, variante * 47f, 0));
        var rb = go.AddComponent<Rigidbody>();
        rb.angularDamping = 1.5f; rb.linearDamping = 0.15f;
        var fl = go.AddComponent<Flotador>();
        fl.densidad = 2600f; fl.zMin = 6f; fl.ignorar = ignorar;
        return go;
    }

    // ---------- Horizonte ----------

    // Cordillera lejana alrededor del mapa: llena el horizonte (antes el terreno acababa en un borde vacio).
    // Es solo paisaje: sin colision, y la niebla atmosferica la funde con el cielo.
    public static void Horizonte(Transform padre, string nombre, float tam, System.Func<float, float, float> altura, Material m)
    {
        const int segA = 240, segR = 24;
        float r0 = tam * 0.46f, r1 = tam * 1.75f, alto = tam * 0.11f;
        float sem = 0f; foreach (char ch in nombre) sem = (sem * 31f + ch) % 997f;
        int n = segR + 1;
        var v = new Vector3[(segA + 1) * n]; var uv = new Vector2[v.Length]; var tri = new int[segA * segR * 6];
        for (int a = 0; a <= segA; a++)
        {
            float th = (a % segA) * Mathf.PI * 2f / segA;
            float cx = Mathf.Cos(th), cz = Mathf.Sin(th);
            float cresta = 1f - Mathf.Abs(2f * Mathf.PerlinNoise(cx * 2.3f + 40f + sem, cz * 2.3f + 40f) - 1f);
            float pico = alto * (0.3f + 1.15f * cresta * cresta + 0.5f * Mathf.PerlinNoise(cx * 6f + 9f, cz * 6f + sem));
            for (int j = 0; j <= segR; j++)
            {
                float t = j / (float)segR, r = Mathf.Lerp(r0, r1, t);
                float x = cx * r, z = cz * r;
                float borde = altura(Mathf.Clamp(x, -tam * 0.5f, tam * 0.5f), Mathf.Clamp(z, -tam * 0.5f, tam * 0.5f));
                float perfil = Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.65f));
                float rug = 1f + 0.7f * (Fbm(x, z, 2.6f / tam, 4, sem) - 0.5f) * 2f;
                float fino = (Fbm(x, z, 14f / tam, 3, sem + 5f) - 0.5f) * alto * 0.3f * perfil;
                float y = Mathf.Lerp(borde - 2f, borde * 0.25f + pico * perfil * rug + fino, Mathf.SmoothStep(0f, 1f, t * 4f));
                v[a * n + j] = new Vector3(x, y, z); uv[a * n + j] = new Vector2(x, z) / 20f;
            }
        }
        int k = 0;
        for (int a = 0; a < segA; a++)
            for (int j = 0; j < segR; j++)
            {
                int p = a * n + j, q = p + n;
                tri[k++] = p; tri[k++] = p + 1; tri[k++] = q; tri[k++] = p + 1; tri[k++] = q + 1; tri[k++] = q;
            }
        var malla = new Mesh { name = nombre + "_Horizonte" };
        malla.vertices = v; malla.uv = uv; malla.triangles = tri;
        malla.RecalculateNormals();
        if (malla.normals[n / 2].y < 0f) { System.Array.Reverse(tri); malla.triangles = tri; malla.RecalculateNormals(); }
        malla.RecalculateTangents(); malla.RecalculateBounds();
        var nor = malla.normals; var col = new Color[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            float pend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.9f, 0.6f, nor[i].y));
            col[i] = new Color(pend, 0.35f * Fbm(v[i].x, v[i].z, 0.004f, 2, 3f), 0.3f * (1f - pend), 1f);
        }
        malla.colors = col;
        string ruta = $"{DirMallas}/{nombre}_Horizonte.asset";
        AssetDatabase.DeleteAsset(ruta); AssetDatabase.CreateAsset(malla, ruta);
        var go = new GameObject("Cordillera del horizonte", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(padre, false);
        go.GetComponent<MeshFilter>().sharedMesh = malla;
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
    }

    // ---------- Tormentas ----------

    // Remolino de tormenta: un disco de niebla volumetrica y nubes que giran en espiral hacia el ojo,
    // con relampagos dentro. Sustituye a los discos y esferas de antes.
    public static void VisualTormenta(Transform visual, float radio, Color color)
    {
        var nube = new GameObject("Niebla de la tormenta");
        nube.transform.SetParent(visual, false); nube.transform.localPosition = new Vector3(0, 1f, 0);
        var nb = nube.AddComponent<LocalVolumetricFog>();
        nb.parameters.albedo = new Color(color.r, color.g, color.b);
        nb.parameters.meanFreePath = Mathf.Max(6f, radio * 0.55f);
        nb.parameters.size = new Vector3(radio * 3.2f, radio * 0.7f, radio * 3.2f);
        nb.parameters.positiveFade = new Vector3(0.6f, 0.7f, 0.6f); nb.parameters.negativeFade = new Vector3(0.6f, 0.7f, 0.6f);

        var go = new GameObject("Nubes en espiral", typeof(ParticleSystem));
        go.transform.SetParent(visual, false); go.transform.localRotation = Quaternion.Euler(-90, 0, 0);
        var ps = go.GetComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true; main.prewarm = true; main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f); main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(radio * 0.22f, radio * 0.5f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        var cc = Color.Lerp(color, Color.white, 0.25f); cc.a = 0.3f;
        var osc = Color.Lerp(color, Color.black, 0.45f); osc.a = 0.34f;
        main.startColor = new ParticleSystem.MinMaxGradient(cc, osc);
        main.simulationSpace = ParticleSystemSimulationSpace.Local; main.maxParticles = 420;
        var em = ps.emission; em.rateOverTime = 55f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = radio * 1.7f; sh.radiusThickness = 0.55f;
        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
        vel.orbitalZ = new ParticleSystem.MinMaxCurve(0.9f, 1.5f);          // giran alrededor del ojo
        vel.radial = new ParticleSystem.MinMaxCurve(-radio * 0.2f);          // y caen hacia el
        vel.x = 0f; vel.y = 0f; vel.z = 0f;
        var tam = ps.sizeOverLifetime; tam.enabled = true; tam.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1f, 1, 0.35f));
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                  new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(1, 0.75f), new GradientAlphaKey(0, 1) });
        col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = MatParticula(); r.shadowCastingMode = ShadowCastingMode.Off;
        LuzPunto("Relámpagos", visual, new Vector3(0, 2f, 0), Color.Lerp(color, Color.white, 0.6f), radio * 2.4f, 1.2f);
    }
}
