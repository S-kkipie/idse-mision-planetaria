using System.Collections.Generic;
using UnityEngine;

// Lo que debe sobrevivir al viaje a la Estacion de recarga (la escena del nivel se vuelve a cargar al volver).
public static class EstadoCombate
{
    public static string Escena;
    public static readonly HashSet<string> Destruidos = new();
    public static float VidaJefe = -1f;
    public static bool JefeDerrotado;

    public static void Reiniciar(string escena)
    {
        Escena = escena;
        Destruidos.Clear();
        VidaJefe = -1f;
        JefeDerrotado = false;
    }
}

// Director del combate de un nivel. Lo crea el editor (ConstruirNiveles.Combate) junto con los enemigos.
// Tema: los enemigos son maquinas mineras y satelites abandonados (basura espacial); desactivarlos y
// reciclarlos es parte de la mision. Aqui viven las reglas comunes:
//   - colores segun la paleta de accesibilidad (se actualizan si el jugador la cambia con F1),
//   - disparos, impactos, explosiones, sonidos y pulso de hackeo,
//   - el jefe bloquea la llegada hasta que se le desactiva,
//   - en la prueba automatica (-recorrido) el combate no estorba: nadie dispara a la nave y el jefe se rinde.
[DefaultExecutionOrder(-50)]
public class CombateNivel : MonoBehaviour
{
    public static CombateNivel Actual { get; private set; }

    public int numeroNivel = 1;
    public CombateRecursos recursos;
    public Jefe jefe;
    [TextArea] public string fraseAstra = "";

    public NaveColisiones Nave { get; private set; }
    public Armas ArmasNave { get; private set; }
    public bool Plano { get; private set; }
    public bool Automatico { get; private set; }
    public Vector3 PosNave => Nave ? Nave.transform.position : Vector3.zero;
    public int Destruidos { get; private set; }
    public int Activos { get; private set; }
    public float TiempoImpacto { get; private set; } = -9f;
    public bool ImpactoDebil { get; private set; }
    public float TiempoGolpeJefe { get; private set; } = -9f;

    // Materiales compartidos, pintados con la paleta activa.
    public Material MatPeligro { get; private set; }
    public Material MatNucleo { get; private set; }
    public Material MatProyHostil { get; private set; }
    public Material MatProyJugador { get; private set; }
    public Material MatHack { get; private set; }
    public Material MatEscudo { get; private set; }

    [System.NonSerialized] public AudioClip sDisparo, sDispersor, sLanza, sHostil, sExplosion, sHack, sAlerta, sCalor, sCambio;

    AudioSource voz;
    bool restaurando, escoltaLista;
    int modoVisto = -1, luces, escoltas;
    float avisoBlindaje = -99f, avisoKamikaze = -99f, proxConteo, avisoReciclaje = -99f;
    const int LucesMaximas = 6;

    static Color Vivo(Color c)
    {
        float m = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
        return m > 0.001f ? new Color(c.r / m, c.g / m, c.b / m, 1f) : Color.white;
    }

    int Modo => Accesibilidad.Modo;
    public Color ColPeligro => Modo == 0 ? new Color(1f, 0.22f, 0.12f) : Vivo(Accesibilidad.De(Modo, Accesibilidad.Peligro));
    public Color ColJugador => Vivo(Accesibilidad.De(Modo, Accesibilidad.Acento));
    public Color ColNucleo => Vivo(Accesibilidad.De(Modo, Accesibilidad.Combustible));
    public Color ColHack => Vivo(Accesibilidad.De(Modo, Accesibilidad.Llegada));

    void Awake()
    {
        Actual = this;
        Automatico = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-recorrido") >= 0;
        string escena = gameObject.scene.name;
        restaurando = Retorno.Volviendo && Retorno.Escena == escena && EstadoCombate.Escena == escena;
        if (!restaurando) EstadoCombate.Reiniciar(escena);

        if (!recursos) recursos = GetComponent<CombateRecursos>();
        if (recursos)
        {
            MatPeligro = Clon(recursos.emisivo); MatNucleo = Clon(recursos.emisivo);
            MatProyHostil = Clon(recursos.proyectil); MatProyJugador = Clon(recursos.proyectil); MatHack = Clon(recursos.proyectil);
            MatEscudo = Clon(recursos.escudo);
        }
        Pintar();

        voz = gameObject.AddComponent<AudioSource>();
        voz.playOnAwake = false; voz.spatialBlend = 0f;
        sDisparo = FabricaCombate.Barrido("c_disparo", 0.13f, 1500f, 320f, 0.08f, 0.55f);
        sDispersor = FabricaCombate.Barrido("c_dispersor", 0.2f, 720f, 150f, 0.4f, 0.6f);
        sLanza = FabricaCombate.Barrido("c_lanza", 0.42f, 2300f, 180f, 0.12f, 0.65f);
        sHostil = FabricaCombate.Barrido("c_hostil", 0.2f, 520f, 190f, 0.15f, 0.5f);
        sExplosion = FabricaCombate.Barrido("c_explosion", 0.75f, 95f, 28f, 0.85f, 0.9f);
        sHack = FabricaCombate.Barrido("c_hack", 0.55f, 280f, 1600f, 0.05f, 0.5f);
        sAlerta = FabricaCombate.Barrido("c_alerta", 0.14f, 900f, 880f, 0f, 0.45f);
        sCalor = FabricaCombate.Barrido("c_calor", 0.35f, 210f, 110f, 0.35f, 0.6f);
        sCambio = FabricaCombate.Barrido("c_cambio", 0.07f, 620f, 940f, 0f, 0.35f);

        // Al volver de la recarga, lo ya desactivado no reaparece.
        if (restaurando)
            foreach (var e in GetComponentsInChildren<Enemigo>(true))
                if (EstadoCombate.Destruidos.Contains(e.name))
                {
                    e.gameObject.SetActive(false);
                    Destroy(e.gameObject);
                }
    }

    static Material Clon(Material m) => m ? new Material(m) : null;

    void Start()
    {
        Nave = FindAnyObjectByType<NaveColisiones>();
        if (!Nave) { enabled = false; return; }
        Plano = !Nave.Modo3D;
        ArmasNave = Nave.GetComponent<Armas>();
        if (!ArmasNave) ArmasNave = Nave.gameObject.AddComponent<Armas>();
        gameObject.AddComponent<HUDCombate>();
        var cam = Camera.main;
        if (cam && !cam.GetComponent<SacudidaCamara>()) cam.gameObject.AddComponent<SacudidaCamara>();

        if (EstadoCombate.JefeDerrotado) jefe = null;
        if (jefe)
        {
            Nave.BloquearLlegada($"La {jefe.nombreJefe} sigue activa y bloquea la llegada. Desactívala primero.");
            if (restaurando && EstadoCombate.VidaJefe > 0f) jefe.FijarVida(EstadoCombate.VidaJefe);
        }
        if (!restaurando && !string.IsNullOrEmpty(fraseAstra)) Invoke(nameof(Presentar), 16f);
        Nave.AlTerminar += AlTerminar;
        Contar();
        Debug.Log($"COMBATE nivel {numeroNivel}: {Activos} máquinas, jefe {(jefe ? jefe.nombreJefe : "ninguno")}, " +
                  $"{(Plano ? "2.5D" : "3D")}{(Automatico ? ", prueba automática" : "")}{(restaurando ? ", restaurado" : "")}");
    }

    void OnDestroy()
    {
        if (Actual == this) Actual = null;
        foreach (var m in new[] { MatPeligro, MatNucleo, MatProyHostil, MatProyJugador, MatHack, MatEscudo })
            if (m) Destroy(m);
    }

    void Presentar()
    {
        if (Nave && !Nave.Terminado && !Nave.YendoARecarga) Nave.Decir("ASTRA: " + fraseAstra);
    }

    void AlTerminar()
    {
        Debug.Log("COMBATE " + Resumen());
        // Al terminar el nivel se retiran los disparos que queden en el aire.
        foreach (var p in FindObjectsByType<Proyectil>(FindObjectsSortMode.None)) Destroy(p.gameObject);
    }

    public string Resumen()
        => $"nivel {numeroNivel}: desactivadas {Destruidos}, activas {Activos}, jefe {(EstadoCombate.JefeDerrotado ? "desactivado" : jefe ? "activo" : "no hay")}, " +
           $"disparos {(ArmasNave ? ArmasNave.Disparos : 0)}";

    void Update()
    {
        if (Modo != modoVisto) Pintar();
        if (Time.time >= proxConteo) { proxConteo = Time.time + 0.5f; Contar(); }
        if (!Nave) return;

        // Prueba automatica: con todas las muestras recogidas, el jefe se rinde para no bloquear el recorrido.
        if (Automatico && jefe && !jefe.Muerto && Nave.Muestras >= Nave.muestrasNecesarias)
        {
            Debug.Log($"COMBATE nivel {numeroNivel}: {jefe.nombreJefe} se rinde (prueba automática)");
            jefe.Morir(false);
        }
    }

    void Contar()
    {
        int n = 0;
        for (int i = 0; i < Enemigo.Vivos.Count; i++)
        {
            var e = Enemigo.Vivos[i];
            if (e && !e.Muerto && !(e is Jefe)) n++;
        }
        Activos = n;
    }

    // ---------- Paleta ----------

    void Pintar()
    {
        modoVisto = Modo;
        Emisivo(MatPeligro, ColPeligro, 3.6f);
        Emisivo(MatNucleo, ColNucleo, 5.5f);
        Luminoso(MatProyHostil, ColPeligro, 16f);
        Luminoso(MatProyJugador, ColJugador, 16f);
        Luminoso(MatHack, ColHack, 7f);
        if (MatEscudo)
        {
            var c = ColHack; c.a = 0.2f;
            MatEscudo.SetColor("_BaseColor", c);
        }
    }

    static void Emisivo(Material m, Color c, float k)
    {
        if (!m) return;
        m.SetColor("_BaseColor", new Color(c.r * 0.4f, c.g * 0.4f, c.b * 0.4f, 1f));
        m.SetColor("_EmissiveColor", c.linear * k);
    }

    static void Luminoso(Material m, Color c, float nits)
    {
        if (!m) return;
        m.SetColor("_UnlitColor", c);
        m.SetColor("_EmissiveColor", c.linear * nits);
    }

    // ---------- Geometria ----------

    public bool EsNave(Transform t) => Nave && t && (t == Nave.transform || t.IsChildOf(Nave.transform));

    public static float DistSegmento(Vector3 a, Vector3 b, Vector3 p, out Vector3 cerca)
    {
        var ab = b - a;
        float l2 = ab.sqrMagnitude;
        float t = l2 > 1e-6f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / l2) : 0f;
        cerca = a + ab * t;
        return Vector3.Distance(cerca, p);
    }

    // Primer enemigo que toca el segmento a-b (con un grosor "r"). Indica si dio en el punto debil.
    public Enemigo EnemigoEnSegmento(Vector3 a, Vector3 b, float r, out Vector3 punto, out bool debil)
    {
        Enemigo mejor = null;
        float dMejor = float.MaxValue;
        punto = b; debil = false;
        for (int i = Enemigo.Vivos.Count - 1; i >= 0; i--)
        {
            var e = Enemigo.Vivos[i];
            if (!e || e.Muerto) continue;
            bool nuc = false;
            Vector3 c = e.Centro;
            if (e.NucleoExpuesto && e.radioNucleo > 0f && DistSegmento(a, b, e.PosNucleo, out c) <= e.radioNucleo + r) nuc = true;
            else if (DistSegmento(a, b, e.Centro, out c) > e.radio + r) continue;
            float d = (c - a).sqrMagnitude;
            if (d < dMejor) { dMejor = d; mejor = e; punto = c; debil = nuc; }
        }
        return mejor;
    }

    public bool GolpeaNave(Vector3 a, Vector3 b, float r)
    {
        if (Automatico || !Nave || Nave.Terminado || Nave.YendoARecarga) return false;
        if (DistSegmento(a, b, PosNave, out _) > r + 1.3f) return false;
        DanarNave();
        return true;
    }

    // Un impacto enemigo cuenta como un choque (reglas del curso: maximo 5), con un respiro despues.
    public void DanarNave()
    {
        if (Automatico || !Nave || Nave.Terminado || Nave.Invulnerable) return;
        Nave.Choque();
        Nave.HacerInvulnerable(2.2f);
        SacudidaCamara.Sacudir(0.45f);
    }

    // ---------- Disparos ----------

    public bool PedirLuz()
    {
        if (luces >= LucesMaximas) return false;
        luces++;
        return true;
    }

    public void DevolverLuz() { luces = Mathf.Max(0, luces - 1); }

    public Proyectil Disparar(bool hostil, Vector3 pos, Vector3 dir, float vel, float dano, float radio, float vida, float tam)
    {
        if (dir.sqrMagnitude < 1e-6f) dir = Vector3.forward;
        dir.Normalize();
        var go = new GameObject(hostil ? "Disparo hostil" : "Disparo");
        go.transform.position = pos;
        var arriba = Mathf.Abs(Vector3.Dot(dir, Vector3.up)) > 0.98f ? Vector3.forward : Vector3.up;
        go.transform.rotation = Quaternion.LookRotation(dir, arriba);
        var color = hostil ? ColPeligro : ColJugador;

        // Formas distintas: los disparos hostiles son rombos; los de la nave, capsulas alargadas.
        if (hostil)
            FabricaCombate.Pieza(PrimitiveType.Cube, "Forma", go.transform, Vector3.zero, Vector3.one * tam * 0.75f, MatProyHostil, new Vector3(45, 0, 45), false);
        else
            FabricaCombate.Pieza(PrimitiveType.Capsule, "Forma", go.transform, Vector3.zero, new Vector3(tam * 0.32f, tam * 1.1f, tam * 0.32f), MatProyJugador, new Vector3(90, 0, 0), false);

        var estela = go.AddComponent<TrailRenderer>();
        estela.time = hostil ? 0.32f : 0.14f;
        estela.startWidth = tam * (hostil ? 0.6f : 0.4f); estela.endWidth = 0f;
        estela.startColor = new Color(color.r, color.g, color.b, 0.6f); estela.endColor = new Color(color.r, color.g, color.b, 0f);
        estela.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (recursos && recursos.particula) estela.sharedMaterial = recursos.particula;

        var p = go.AddComponent<Proyectil>();
        p.hostil = hostil; p.dano = dano; p.radio = radio; p.velocidad = dir * vel; p.muereEn = Time.time + vida;
        if (PedirLuz())
        {
            p.conLuz = true;
            FabricaCombate.Luz(go.transform, Vector3.zero, color, hostil ? 10f : 8f, 2.2f);
        }
        return p;
    }

    // Rayo instantaneo de la lanza de iones: atraviesa a todos los enemigos de la linea, pero no las rocas.
    public int RayoJugador(Vector3 origen, Vector3 dir, float alcance, float dano, float grosor)
    {
        dir.Normalize();
        float largo = alcance;
        if (Physics.Raycast(origen, dir, out var h, alcance, ~0, QueryTriggerInteraction.Ignore) && !EsNave(h.transform)) largo = h.distance;
        Vector3 fin = origen + dir * largo;
        int tocados = 0;
        for (int i = Enemigo.Vivos.Count - 1; i >= 0; i--)
        {
            if (i >= Enemigo.Vivos.Count) continue;
            var e = Enemigo.Vivos[i];
            if (!e || e.Muerto) continue;
            Vector3 c = e.Centro;
            bool nuc = e.NucleoExpuesto && e.radioNucleo > 0f && DistSegmento(origen, fin, e.PosNucleo, out c) <= e.radioNucleo + grosor;
            if (!nuc && DistSegmento(origen, fin, e.Centro, out c) > e.radio + grosor) continue;
            tocados++;
            e.RecibirDano(dano, c, nuc);
            Impacto(c, nuc);
        }

        var go = new GameObject("Rayo de iones");
        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true; lr.positionCount = 2;
        lr.SetPosition(0, origen); lr.SetPosition(1, fin);
        lr.widthMultiplier = grosor * 0.9f;
        lr.numCapVertices = 4;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (MatProyJugador) lr.sharedMaterial = MatProyJugador;
        var ef = go.AddComponent<EfectoTemporal>();
        ef.duracion = 0.28f; ef.linea = lr;
        ef.luz = FabricaCombate.Luz(go.transform, Vector3.Lerp(origen, fin, 0.15f), ColJugador, 26f, 3.5f);
        Chispa(fin, false);
        return tocados;
    }

    // Pulso de hackeo: aturde a todo lo que este dentro del radio y abre los blindajes.
    public int PulsoHackeo(Vector3 centro, float radio, float segundos)
    {
        int n = 0;
        for (int i = Enemigo.Vivos.Count - 1; i >= 0; i--)
        {
            var e = Enemigo.Vivos[i];
            if (!e || e.Muerto) continue;
            if (Vector3.Distance(e.Centro, centro) > radio + e.radio) continue;
            e.Hackear(segundos);
            n++;
        }
        // Onda expansiva translucida.
        Material m = recursos && recursos.escudo ? new Material(recursos.escudo) : null;
        if (m) { var c = ColHack; c.a = 0.3f; m.SetColor("_BaseColor", c); }
        var go = FabricaCombate.Pieza(PrimitiveType.Sphere, "Pulso de hackeo", null, centro, Vector3.one, m, default, false);
        var ef = go.AddComponent<EfectoTemporal>();
        ef.duracion = 0.7f; ef.escalaIni = Vector3.one * 2f; ef.escalaFin = Vector3.one * radio * 2f;
        ef.material = m; ef.destruirMaterial = true;
        ef.luz = FabricaCombate.Luz(go.transform, Vector3.zero, ColHack, Mathf.Min(60f, radio), 2.5f);
        Sonar(sHack, 0.7f);
        return n;
    }

    // ---------- Efectos ----------

    public void Sonar(AudioClip clip, float volumen)
    {
        if (clip && voz) voz.PlayOneShot(clip, volumen);
    }

    // Igual, pero mas flojo cuanto mas lejos de la nave este lo que suena.
    public void Sonar(AudioClip clip, float volumen, Vector3 pos)
    {
        float d = Vector3.Distance(pos, PosNave);
        Sonar(clip, volumen * Mathf.Clamp01(1.15f - d / (Plano ? 70f : 160f)));
    }

    public void Chispa(Vector3 pos, bool hostil)
    {
        FabricaCombate.Rafaga(pos, 7, 2f, 7f, 0.15f, 0.35f, 0.15f, 0.4f, hostil ? ColPeligro : ColJugador, recursos ? recursos.particula : null);
    }

    public void Impacto(Vector3 pos, bool debil)
    {
        TiempoImpacto = Time.time;
        ImpactoDebil = debil;
        FabricaCombate.Rafaga(pos, debil ? 14 : 8, 3f, 10f, 0.15f, 0.4f, 0.2f, debil ? 0.7f : 0.45f, debil ? ColNucleo : ColJugador, recursos ? recursos.particula : null);
    }

    public void Explosion(Vector3 pos, float tam)
    {
        var col = ColPeligro;
        FabricaCombate.Rafaga(pos, Mathf.RoundToInt(26f * Mathf.Min(tam, 3f)), 5f * tam, 16f * tam, 0.35f, 0.9f, 0.5f * tam, 1.6f * tam,
                              Color.Lerp(col, Color.white, 0.35f), recursos ? recursos.particula : null);
        FabricaCombate.Rafaga(pos, 10, tam, 4f * tam, 0.8f, 1.6f, 1.5f * tam, 3.5f * tam, new Color(0.2f, 0.2f, 0.22f, 0.5f), recursos ? recursos.humo : null);
        var go = FabricaCombate.Pieza(PrimitiveType.Sphere, "Destello", null, pos, Vector3.one, MatProyHostil, default, false);
        var ef = go.AddComponent<EfectoTemporal>();
        ef.duracion = 0.3f; ef.escalaIni = Vector3.one * tam * 2.6f; ef.escalaFin = Vector3.zero;
        ef.luz = FabricaCombate.Luz(go.transform, Vector3.zero, col, 20f * tam, 4f);
        Sonar(sExplosion, 0.8f, pos);
        float d = Vector3.Distance(pos, PosNave);
        SacudidaCamara.Sacudir(Mathf.Clamp01(1f - d / (Plano ? 50f : 110f)) * 0.3f * Mathf.Min(tam, 2f));
    }

    // ---------- Sucesos ----------

    public void EnemigoDestruido(Enemigo e, bool porJugador)
    {
        EstadoCombate.Destruidos.Add(e.name);
        if (e is Jefe j)
        {
            Explosion(e.Centro, 3.2f);
            JefeDerrotado(j);
            return;
        }
        Explosion(e.Centro, 0.9f + e.radio * 0.3f);
        if (!porJugador || !Nave) return;
        Destruidos++;
        // Reciclar: cada maquina desactivada devuelve un poco de combustible.
        Nave.Recargar(0.4f);
        if (!Automatico && Time.time - avisoReciclaje > 25f && !Nave.Terminado)
        {
            avisoReciclaje = Time.time;
            Nave.Decir("ASTRA: Máquina desactivada. Reciclamos su batería: +0.4 de combustible. Limpiar la basura espacial también es parte de la misión.");
        }
    }

    void JefeDerrotado(Jefe j)
    {
        EstadoCombate.JefeDerrotado = true;
        EstadoCombate.VidaJefe = -1f;
        if (jefe == j) jefe = null;
        Debug.Log($"COMBATE nivel {numeroNivel}: {j.nombreJefe} desactivada");
        foreach (var p in FindObjectsByType<Proyectil>(FindObjectsSortMode.None))
            if (p.hostil) Destroy(p.gameObject);
        if (!Nave) return;
        Nave.DesbloquearLlegada();
        Nave.Recargar(3f);
        SacudidaCamara.Sacudir(0.6f);
        if (!Nave.Terminado)
            Nave.Decir($"ASTRA: ¡La {j.nombreJefe} quedó desactivada! Reciclamos 3 de combustible de sus tanques. La llegada está libre" +
                       (Nave.Muestras < Nave.muestrasNecesarias ? "; no olvides las muestras." : "."));
    }

    public void JefeGolpeado() { TiempoGolpeJefe = Time.time; }

    public void JefeDespierta(Jefe j)
    {
        Sonar(sAlerta, 0.7f);
        if (Nave && !Nave.Terminado && !Automatico)
            Nave.Decir($"ASTRA: ¡Detecto la {j.nombreJefe}! {j.pista}");
    }

    public void JefeCambiaFase(Jefe j)
    {
        Sonar(sAlerta, 0.6f);
        SacudidaCamara.Sacudir(0.25f);
        if (Nave && !Nave.Terminado)
            Nave.Decir(j.Fase == 2
                ? $"ASTRA: La {j.nombreJefe} cambia de patrón: ahora dispara en abanico. ¡Vas muy bien!"
                : $"ASTRA: Última fase de la {j.nombreJefe}: anillos de disparos lentos. Busca el hueco y apunta al núcleo.");
        // Desde Marte, el jefe pide ayuda una vez: dos drones de escolta.
        if (!Plano && numeroNivel >= 3 && !escoltaLista && j.Fase == 2)
        {
            escoltaLista = true;
            for (int i = 0; i < 2; i++) CrearEscolta(j.Centro + new Vector3(i == 0 ? -16f : 16f, 6f, 0f));
        }
    }

    void CrearEscolta(Vector3 pos)
    {
        var go = new GameObject($"Dron de escolta {++escoltas}");
        go.SetActive(false);   // asi su Awake corre con los datos ya puestos
        go.transform.SetParent(transform, false);
        go.transform.position = pos;
        var e = go.AddComponent<Enemigo>();
        e.tipo = TipoEnemigo.Dron; e.plano = false; e.nivel = numeroNivel;
        e.vidaMax = 16f; e.radio = 2f; e.alcance = 85f; e.cadencia = 5.5f; e.velProyectil = 34f; e.escala = 1.15f;
        go.SetActive(true);
    }

    public void AvisoBlindaje()
    {
        if (Automatico || !Nave || Nave.Terminado || Time.time - avisoBlindaje < 9f) return;
        avisoBlindaje = Time.time;
        Nave.Decir("ASTRA: Blindaje activo: los disparos casi no le hacen daño. Pulsa R para lanzar el pulso de hackeo y abrirlo.");
    }

    public void AvisoKamikaze()
    {
        if (Automatico || !Nave || Nave.Terminado || Time.time - avisoKamikaze < 20f) return;
        avisoKamikaze = Time.time;
        Nave.Decir("ASTRA: ¡Un dron averiado viene en rumbo de colisión! Derríbalo o esquívalo: se queda sin energía en unos segundos.");
    }
}
