using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Construye por codigo (en el juego) el aspecto de enemigos y jefes, y los efectos: luces, rafagas de particulas y sonidos.
// Cada tipo tiene una silueta distinta para que no dependa del color:
//   Torreta = boya con cabeza y canon · Dron = platillo con alas · Suicida = bola con puas · Escudado = cubo dentro de una burbuja
//   Jefe = nucleo brillante rodeado de placas, anillos y brazos mineros.
public static class FabricaCombate
{
    public static GameObject Pieza(PrimitiveType tipo, string nombre, Transform padre, Vector3 pos, Vector3 escala, Material m,
                                   Vector3 euler = default, bool sombras = true)
    {
        var go = GameObject.CreatePrimitive(tipo);
        go.name = nombre;
        var col = go.GetComponent<Collider>();
        if (col) { col.enabled = false; Object.Destroy(col); }
        if (padre) go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localScale = escala;
        go.transform.localRotation = Quaternion.Euler(euler);
        var r = go.GetComponent<Renderer>();
        if (m) r.sharedMaterial = m;
        if (!sombras) r.shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    // Luz puntual con la misma conversion a candelas que usa el resto del juego (Kit.LuzPunto).
    public static Light Luz(Transform padre, Vector3 pos, Color color, float rango, float intensidad)
    {
        var go = new GameObject("Luz");
        if (padre) go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        var luz = go.AddComponent<Light>();
        luz.type = LightType.Point; luz.color = color; luz.range = rango;
        luz.shadows = LightShadows.None;
        go.AddComponent<HDAdditionalLightData>();
        luz.intensity = intensidad * Mathf.PI * rango * rango / 50f;
        return luz;
    }

    // ---------- Enemigos ----------

    public static void Construir(Enemigo e, CombateNivel n, out Transform cuerpo, out Transform cabeza, out Transform ojo,
                                 out GameObject escudo, out GameObject marca)
    {
        cabeza = null; ojo = null; escudo = null;
        var rec = n ? n.recursos : null;
        Material casco = rec ? rec.casco : null, claro = rec ? rec.cascoClaro : null;
        Material pel = n ? n.MatPeligro : null;

        cuerpo = new GameObject("Cuerpo").transform;
        cuerpo.SetParent(e.transform, false);
        cuerpo.localScale = Vector3.one * e.escala;

        switch (e.tipo)
        {
            case TipoEnemigo.Torreta:
            {
                // Boya minera: plato, antena hacia abajo, paneles solares y una cabeza que gira con su canon.
                Pieza(PrimitiveType.Cylinder, "Plato", cuerpo, new Vector3(0, -0.55f, 0), new Vector3(1.9f, 0.14f, 1.9f), casco);
                Pieza(PrimitiveType.Cylinder, "Antena", cuerpo, new Vector3(0, -1.5f, 0), new Vector3(0.12f, 0.9f, 0.12f), claro);
                Pieza(PrimitiveType.Sphere, "Baliza", cuerpo, new Vector3(0, -2.45f, 0), Vector3.one * 0.3f, pel, default, false);
                cabeza = new GameObject("Cabeza").transform;
                cabeza.SetParent(cuerpo, false);
                Pieza(PrimitiveType.Sphere, "Casco", cabeza, Vector3.zero, Vector3.one * 1.35f, claro);
                Pieza(PrimitiveType.Cylinder, "Cañón", cabeza, new Vector3(0, 0, 0.95f), new Vector3(0.3f, 0.6f, 0.3f), casco, new Vector3(90, 0, 0));
                Pieza(PrimitiveType.Cube, "Panel solar", cabeza, new Vector3(1.35f, 0, -0.1f), new Vector3(1.2f, 0.06f, 0.75f), casco);
                Pieza(PrimitiveType.Cube, "Panel solar", cabeza, new Vector3(-1.35f, 0, -0.1f), new Vector3(1.2f, 0.06f, 0.75f), casco);
                ojo = Pieza(PrimitiveType.Sphere, "Ojo", cabeza, new Vector3(0, 0.22f, 0.5f), Vector3.one * 0.42f, pel, default, false).transform;
                break;
            }
            case TipoEnemigo.Dron:
            {
                // Platillo ancho con dos alas inclinadas y un emisor debajo.
                Pieza(PrimitiveType.Sphere, "Platillo", cuerpo, Vector3.zero, new Vector3(2.3f, 0.85f, 1.7f), claro);
                Pieza(PrimitiveType.Sphere, "Cúpula", cuerpo, new Vector3(0, 0.38f, -0.1f), new Vector3(1.1f, 0.6f, 1f), casco);
                Pieza(PrimitiveType.Cube, "Ala", cuerpo, new Vector3(1.55f, -0.05f, 0), new Vector3(1.25f, 0.1f, 1.1f), casco, new Vector3(0, 0, -22));
                Pieza(PrimitiveType.Cube, "Ala", cuerpo, new Vector3(-1.55f, -0.05f, 0), new Vector3(1.25f, 0.1f, 1.1f), casco, new Vector3(0, 0, 22));
                Pieza(PrimitiveType.Cylinder, "Emisor", cuerpo, new Vector3(0, -0.5f, 0), new Vector3(0.6f, 0.08f, 0.6f), pel, default, false);
                ojo = Pieza(PrimitiveType.Sphere, "Ojo", cuerpo, new Vector3(0, 0.02f, 0.82f), Vector3.one * 0.42f, pel, default, false).transform;
                break;
            }
            case TipoEnemigo.Kamikaze:
            {
                // Bola con tres puas cruzadas y una banda luminosa.
                Pieza(PrimitiveType.Sphere, "Carcasa", cuerpo, Vector3.zero, Vector3.one * 1.4f, casco);
                Pieza(PrimitiveType.Cube, "Púa", cuerpo, Vector3.zero, new Vector3(0.22f, 0.22f, 3.1f), claro, new Vector3(0, 0, 45));
                Pieza(PrimitiveType.Cube, "Púa", cuerpo, Vector3.zero, new Vector3(3.1f, 0.22f, 0.22f), claro, new Vector3(45, 0, 0));
                Pieza(PrimitiveType.Cube, "Púa", cuerpo, Vector3.zero, new Vector3(0.22f, 3.1f, 0.22f), claro, new Vector3(0, 45, 0));
                Pieza(PrimitiveType.Cylinder, "Banda", cuerpo, Vector3.zero, new Vector3(1.5f, 0.07f, 1.5f), pel, default, false);
                ojo = Pieza(PrimitiveType.Sphere, "Detonador", cuerpo, new Vector3(0, 0, 0.62f), Vector3.one * 0.5f, pel, default, false).transform;
                break;
            }
            case TipoEnemigo.Escudado:
            {
                // Cubo girado dentro de una burbuja de escudo: hay que hackearlo para abrirla.
                Pieza(PrimitiveType.Cube, "Bloque", cuerpo, Vector3.zero, Vector3.one * 1.5f, casco, new Vector3(45, 0, 45));
                Pieza(PrimitiveType.Cube, "Refuerzo", cuerpo, Vector3.zero, new Vector3(2.3f, 0.3f, 0.6f), claro);
                Pieza(PrimitiveType.Cube, "Refuerzo", cuerpo, Vector3.zero, new Vector3(0.3f, 2.3f, 0.6f), claro);
                ojo = Pieza(PrimitiveType.Sphere, "Ojo", cuerpo, new Vector3(0, 0, 1.05f), Vector3.one * 0.5f, pel, default, false).transform;
                escudo = Pieza(PrimitiveType.Sphere, "Escudo", cuerpo, Vector3.zero, Vector3.one * 3.5f, n ? n.MatEscudo : null, default, false);
                break;
            }
        }
        marca = CrearMarca(e, n);
    }

    static GameObject CrearMarca(Enemigo e, CombateNivel n)
    {
        // Rombo que aparece sobre el enemigo mientras esta hackeado (aturdido y con el blindaje abierto).
        var marca = Pieza(PrimitiveType.Cube, "Marca de hackeo", e.transform, Vector3.up * (e.radio + 1.3f),
                          Vector3.one * Mathf.Max(0.6f, e.radio * 0.28f), n ? n.MatHack : null, new Vector3(45, 0, 45), false);
        marca.SetActive(false);
        return marca;
    }

    public static void ConstruirJefe(Jefe j, CombateNivel n, out Transform cuerpo, out Transform nucleo, out Transform[] placas,
                                     out Transform anillo, out Transform anillo2, out GameObject marca)
    {
        var rec = n ? n.recursos : null;
        Material casco = rec ? rec.casco : null, claro = rec ? rec.cascoClaro : null;
        Material pel = n ? n.MatPeligro : null;

        cuerpo = new GameObject("Cuerpo").transform;
        cuerpo.SetParent(j.transform, false);
        cuerpo.localScale = Vector3.one * j.escala;

        // Nucleo: el punto debil (brilla con el color de "combustible" de la paleta).
        nucleo = Pieza(PrimitiveType.Sphere, "Núcleo", cuerpo, Vector3.zero, Vector3.one * 1.5f, n ? n.MatNucleo : null, default, false).transform;

        // Seis placas de blindaje, una por cara: se separan cuando el jefe esta hackeado.
        Vector3[] caras = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        placas = new Transform[caras.Length];
        for (int i = 0; i < caras.Length; i++)
        {
            var p = Pieza(PrimitiveType.Cube, "Placa de blindaje", cuerpo, caras[i] * 1.0f, new Vector3(1.75f, 1.75f, 0.32f), claro);
            p.transform.localRotation = Quaternion.LookRotation(caras[i], Mathf.Abs(caras[i].y) > 0.5f ? Vector3.forward : Vector3.up);
            placas[i] = p.transform;
        }

        // Anillo con emisores que gira alrededor del nucleo.
        anillo = CrearAnillo("Anillo", cuerpo, 4.3f, new Vector3(20, 0, 15), 4, casco, pel);
        anillo2 = j.nivel >= 5 ? CrearAnillo("Anillo exterior", cuerpo, 5.4f, new Vector3(-68, 0, 30), 6, casco, pel) : null;

        // Brazos mineros en el plano XY (se ven bien tambien en los niveles 2.5D).
        int brazos = 2 + j.nivel / 2;
        for (int i = 0; i < brazos; i++)
        {
            float a = (i * 360f / brazos + 45f) * Mathf.Deg2Rad;
            var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            var giro = Quaternion.FromToRotation(Vector3.up, dir);
            var b = Pieza(PrimitiveType.Cylinder, "Brazo", cuerpo, dir * 2.7f, new Vector3(0.34f, 1.5f, 0.34f), casco);
            b.transform.localRotation = giro;
            var g = Pieza(PrimitiveType.Cube, "Garra", cuerpo, dir * 4.3f, new Vector3(0.95f, 0.5f, 0.95f), claro);
            g.transform.localRotation = giro;
            Pieza(PrimitiveType.Sphere, "Emisor", cuerpo, dir * 4.75f, Vector3.one * 0.42f, pel, default, false);
        }

        if (j.nivel == 7)
        {
            // Leviatan: una cresta de puas a lo largo del eje Z.
            for (int i = -2; i <= 2; i++)
                Pieza(PrimitiveType.Cube, "Púa", cuerpo, new Vector3(0, 1.9f, i * 0.9f), new Vector3(0.25f, 1.6f - Mathf.Abs(i) * 0.3f, 0.25f), claro, new Vector3(i * 12f, 0, 0));
        }
        if (j.nivel >= 8)
        {
            // Enjambre: restos de satelites atrapados alrededor (la basura que hemos dejado en orbita).
            var rnd = new System.Random(8);
            for (int i = 0; i < 16; i++)
            {
                var d = Random.onUnitSphere;
                float s = 0.3f + (float)rnd.NextDouble() * 0.5f;
                Pieza(PrimitiveType.Cube, "Resto de satélite", anillo, d * (2.9f + (float)rnd.NextDouble() * 1.1f), new Vector3(s * 1.6f, s * 0.3f, s),
                      i % 3 == 0 ? casco : claro, new Vector3(rnd.Next(0, 360), rnd.Next(0, 360), 0));
            }
        }
        marca = CrearMarca(j, n);
    }

    static Transform CrearAnillo(string nombre, Transform padre, float diametro, Vector3 euler, int emisores, Material casco, Material pel)
    {
        var t = new GameObject(nombre).transform;
        t.SetParent(padre, false);
        t.localRotation = Quaternion.Euler(euler);
        Pieza(PrimitiveType.Cylinder, "Aro", t, Vector3.zero, new Vector3(diametro, 0.05f, diametro), casco);
        for (int i = 0; i < emisores; i++)
        {
            float a = i * Mathf.PI * 2f / emisores;
            Pieza(PrimitiveType.Sphere, "Emisor", t, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (diametro * 0.5f), Vector3.one * 0.45f, pel, default, false);
        }
        return t;
    }

    // ---------- Efectos ----------

    // Rafaga de particulas que se destruye sola.
    public static ParticleSystem Rafaga(Vector3 pos, int n, float velMin, float velMax, float vidaMin, float vidaMax,
                                        float tamMin, float tamMax, Color color, Material m)
    {
        var go = new GameObject("Rafaga");
        go.SetActive(false);   // se configura apagado: no se puede cambiar la duracion de un sistema en marcha
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = 1f; main.loop = false; main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(vidaMin, vidaMax);
        main.startSpeed = new ParticleSystem.MinMaxCurve(velMin, velMax);
        main.startSize = new ParticleSystem.MinMaxCurve(tamMin, tamMax);
        main.startColor = color;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = n + 4;
        main.stopAction = ParticleSystemStopAction.Destroy;
        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Clamp(n, 1, 200)) });
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.25f;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var tam = ps.sizeOverLifetime;
        tam.enabled = true;
        tam.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.25f));
        var r = go.GetComponent<ParticleSystemRenderer>();
        if (m) r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off;
        go.SetActive(true);
        return ps;
    }

    // ---------- Sonidos hechos por codigo ----------

    // Barrido de frecuencia con algo de ruido: sirve para disparos, explosiones, alertas y el pulso de hackeo.
    public static AudioClip Barrido(string nombre, float duracion, float f0, float f1, float ruido, float volumen)
    {
        const int frecuencia = 44100;
        int n = Mathf.Max(64, (int)(duracion * frecuencia));
        var datos = new float[n];
        var rnd = new System.Random(nombre.GetHashCode());
        float fase = 0f;
        for (int i = 0; i < n; i++)
        {
            float u = i / (float)n;
            float f = Mathf.Lerp(f0, f1, u);
            fase += 2f * Mathf.PI * f / frecuencia;
            float env = Mathf.Pow(1f - u, 1.6f) * Mathf.Clamp01(u * 60f);
            float s = Mathf.Sin(fase) * 0.75f + Mathf.Sign(Mathf.Sin(fase)) * 0.12f;
            s = Mathf.Lerp(s, (float)rnd.NextDouble() * 2f - 1f, ruido);
            datos[i] = Mathf.Clamp(s * env * volumen, -1f, 1f);
        }
        var clip = AudioClip.Create(nombre, n, 1, frecuencia, false);
        clip.SetData(datos, 0);
        return clip;
    }
}
