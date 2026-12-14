using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// Prueba automatica. Solo se activa con:  MisionPlanetaria.exe -recorrido <carpeta> [-solo N]
// Recorre los 8 niveles moviendo la nave por codigo: recoge las muestras, prueba el viaje a la
// Estacion de recarga (y la vuelta al mismo punto) y llega a la meta. Guarda capturas y un
// resultado.txt con lo que paso en cada nivel. Sirve para comprobar que todo se puede completar.
public class RecorridoPrueba : MonoBehaviour
{
    string carpeta;
    int solo = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Iniciar()
    {
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-recorrido");
        if (i < 0 || i + 1 >= args.Length) return;
        var go = new GameObject("RecorridoPrueba");
        DontDestroyOnLoad(go);
        var r = go.AddComponent<RecorridoPrueba>();
        r.carpeta = args[i + 1];
        int j = System.Array.IndexOf(args, "-solo");
        if (j >= 0 && j + 1 < args.Length) int.TryParse(args[j + 1], out r.solo);
    }

    void Anotar(string s)
    {
        Debug.Log("[RECORRIDO] " + s);
        File.AppendAllText(Path.Combine(carpeta, "resultado.txt"), s + "\n");
    }

    void AlRegistrar(string mensaje, string pila, LogType tipo)
    {
        if (tipo == LogType.Exception || tipo == LogType.Error)
            File.AppendAllText(Path.Combine(carpeta, "resultado.txt"), $"  !! {tipo}: {mensaje}\n     {pila.Split('\n')[0]}\n");
    }

    IEnumerator Start()
    {
        Directory.CreateDirectory(carpeta);
        File.WriteAllText(Path.Combine(carpeta, "resultado.txt"), "");
        Application.logMessageReceived += AlRegistrar;
        PlayerPrefs.DeleteAll();
        EstadoMision.NuevaMision();
        yield return Esperar(1f);
        yield return Foto("00_menu");
        var menu = FindAnyObjectByType<MenuPrincipal>();
        if (menu) { menu.MostrarPanel("Niveles"); yield return Esperar(0.5f); yield return Foto("00_menu_niveles"); }

        // Base orbital: una vista con solo Mercurio abierto y otra con media mision hecha.
        if (solo <= 0 && Application.CanStreamedLevelBeLoaded(EstadoMision.EscenaBase))
        {
            SceneManager.LoadScene(EstadoMision.EscenaBase);
            yield return null; yield return Esperar(1.5f);
            yield return Foto("01_base_inicio");
            EstadoMision.Progreso = 5;
            SceneManager.LoadScene(EstadoMision.EscenaBase);
            yield return null; yield return Esperar(1.5f);
            yield return Foto("02_base_progreso");
            var naveBase = FindAnyObjectByType<NaveControl>();
            if (naveBase)
            {
                naveBase.GetComponent<Rigidbody>().position = new Vector3(-30, 95, -170);
                naveBase.transform.position = new Vector3(-30, 95, -170);
                naveBase.Orientar(12f, -28f);
                yield return Esperar(0.7f);
                yield return Foto("03_base_estacion");
            }
            var portal = FindAnyObjectByType<BaseOrbital>();
            Anotar($"Base orbital: {(portal ? "ok" : "NO CARGA")}, portales {FindObjectsByType<PortalPlaneta>(FindObjectsSortMode.None).Length}");
            EstadoMision.Progreso = 1;
        }

        for (int n = 1; n <= MenuPrincipal.Niveles.Length; n++)
        {
            if (solo > 0 && n != solo) continue;
            yield return Probar(n, MenuPrincipal.Niveles[n - 1].escena);
        }
        Anotar("FIN");
        PlayerPrefs.DeleteAll();
        Application.Quit();
    }

    IEnumerator Probar(int n, string escena)
    {
        SceneManager.LoadScene(escena);
        yield return null;
        yield return Esperar(1.2f);
        var nave = FindAnyObjectByType<NaveColisiones>();
        if (!nave) { Anotar($"Nivel {n}: NO CARGA ({escena})"); yield break; }
        string modo = nave.Modo3D ? "3D" : nave.ModoFlappy ? "impulsos" : "clasico";
        Anotar($"Nivel {n} {escena} [{modo}] combustible inicial {nave.Combustible:0.0}, muestras {nave.muestrasNecesarias}, " +
               $"obstaculos {GameObject.FindGameObjectsWithTag("Obstaculo").Length}");
        yield return Foto($"{n}0_inicio");
        nave.HacerInvulnerable(3f);
        yield return Esperar(2.2f);
        yield return Foto($"{n}1_vuelo");

        // Vista de cada modelo importado (para revisar materiales y orientacion).
        int k = 0;
        foreach (var nombre in new[] { "Base científica", "Rover presurizado", "Hábitat marciano", "Rover Perseverance", "Edificio de ensamblaje", "Laboratorio de muestras" })
        {
            var go = GameObject.Find(nombre);
            if (!go) continue;
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) { Anotar($"  MODELO sin mallas: {nombre}"); continue; }
            var caja = rs[0].bounds; foreach (var r in rs) caja.Encapsulate(r.bounds);
            var antesPos = nave.transform.position; float yawAntes = nave.GetComponent<NaveControl>().Yaw;
            var dir = caja.center - nave.transform.position; dir.y = 0; dir.Normalize();
            nave.HacerInvulnerable(4f);
            Colocar(nave, caja.center - dir * (caja.extents.magnitude * 1.25f + 14f) + Vector3.up * (caja.extents.y * 0.5f + 3f), dir);
            yield return Esperar(0.5f);
            yield return Foto($"{n}7_modelo{++k}");
            Anotar($"  MODELO {nombre}: {rs.Length} mallas, tamaño {caja.size}");
            Colocar(nave, antesPos, Quaternion.Euler(0, yawAntes, 0) * Vector3.forward);
            yield return Esperar(0.3f);
        }

        // La mitad de las muestras, luego la recarga, luego el resto.
        int mitad = Mathf.Max(1, nave.muestrasNecesarias / 2);
        yield return Recoger(nave, n, mitad, true);

        // Tanque vacio -> Estacion de recarga -> vuelta al mismo punto.
        var antes = nave.transform.position; int muestrasAntes = nave.Muestras;
        nave.Consumir(9999f);
        float t = 0f;
        while (SceneManager.GetActiveScene().name != EstadoMision.EscenaRecarga && (t += Time.unscaledDeltaTime) < 8f) yield return null;
        if (SceneManager.GetActiveScene().name != EstadoMision.EscenaRecarga) { Anotar("  RECARGA: no se cargo la estacion"); yield break; }
        yield return Esperar(1.0f);
        var est = FindAnyObjectByType<EstacionRecarga>();
        var rbE = est.nave.GetComponent<Rigidbody>();
        yield return Foto($"{n}3_recarga");
        // Pasa por unas cuantas latas y luego termina la recarga.
        int tomadas = 0;
        foreach (var lata in GameObject.FindGameObjectsWithTag("Combustible"))
        {
            if (tomadas++ >= 24) break;
            rbE.position = lata.transform.position; rbE.linearVelocity = Vector3.zero;
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
        }
        yield return Foto($"{n}3b_recarga");
        float recogido = est.Recolectado;
        est.TerminarYa();
        t = 0f;
        while (SceneManager.GetActiveScene().name != escena && (t += Time.unscaledDeltaTime) < 12f) yield return null;
        yield return Esperar(0.8f);
        nave = FindAnyObjectByType<NaveColisiones>();
        if (!nave) { Anotar("  RECARGA: no volvio al nivel"); yield break; }
        Anotar($"  RECARGA ok: recogio {recogido:0.0}; volvio con {nave.Combustible:0.0}, muestras {nave.Muestras} (antes {muestrasAntes}), " +
               $"a {Vector3.Distance(antes, nave.transform.position):0.0} m de donde se quedo");
        yield return Foto($"{n}4_vuelta");

        yield return Recoger(nave, n, nave.muestrasNecesarias, false);

        // Meta
        nave.HacerInvulnerable(6f);
        var rb = nave.GetComponent<Rigidbody>();
        var pista = GameObject.FindGameObjectWithTag(nave.Modo3D || nave.ModoFlappy ? "Meta" : "Aterrizaje");
        if (nave.Modo3D)
        {
            var dir = pista.transform.position - rb.position; dir.y = 0;
            Colocar(nave, pista.transform.position - dir.normalized * 45f + Vector3.up * 3f, dir);
            yield return Esperar(1.0f);
            yield return Foto($"{n}5_meta");
        }
        else if (nave.ModoFlappy) Colocar(nave, pista.transform.position + Vector3.left * 30f, Vector3.right);
        else { rb.position = pista.transform.position + Vector3.up * 2.2f; rb.rotation = Quaternion.identity; rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
        t = 0f;
        while (!nave.Terminado && (t += Time.unscaledDeltaTime) < 7f) yield return null;
        if (!nave.Terminado && pista) { rb.position = pista.transform.position; yield return Esperar(0.5f); Anotar("  (meta: hizo falta colocar la nave encima)"); }
        yield return Esperar(1.2f);
        yield return Foto($"{n}6_fin");
        if (CombateNivel.Actual) Anotar("  COMBATE " + CombateNivel.Actual.Resumen());
        Anotar($"  RESULTADO: {(nave.Gano ? "GANO" : nave.Terminado ? "PERDIO" : "NO TERMINO")}  puntaje {nave.Puntaje:0}%  choques {nave.Choques}  combustible {nave.Combustible:0.0}");
        Time.timeScale = 1f;
    }

    IEnumerator Recoger(NaveColisiones nave, int n, int hasta, bool foto)
    {
        while (nave && nave.Muestras < hasta && !nave.Terminado)
        {
            var obj = MasCercana(nave.transform.position, "Muestra");
            if (!obj) { Anotar("  faltan muestras en la escena"); yield break; }
            int antes = nave.Muestras;
            nave.HacerInvulnerable(5f);
            var destino = obj.transform.position;
            if (nave.Modo3D)
            {
                var dir = destino - nave.transform.position; dir.y = 0;
                if (dir.sqrMagnitude < 1f) dir = Vector3.forward;
                Colocar(nave, destino - dir.normalized * 34f + Vector3.up * 2f, dir);
                yield return Esperar(0.7f);
                if (foto && antes == 0) yield return Foto($"{n}2_muestra");
            }
            else if (nave.ModoFlappy) Colocar(nave, destino + new Vector3(-7f, 1.2f, 0f), Vector3.right);
            else Colocar(nave, destino + new Vector3(-2.5f, 0.3f, 0f), Vector3.right);
            float t = 0f;
            while (nave.Muestras == antes && (t += Time.unscaledDeltaTime) < 4f) yield return null;
            if (nave.Muestras == antes)
            {
                nave.GetComponent<Rigidbody>().position = destino;
                yield return Esperar(0.4f);
                Anotar($"  (muestra {antes + 1}: hizo falta colocar la nave encima)");
            }
            if (!nave.Modo3D && foto && antes == 0) yield return Foto($"{n}2_muestra");
            yield return Esperar(0.3f);
        }
    }

    static GameObject MasCercana(Vector3 p, string tag)
    {
        GameObject mejor = null; float d = float.MaxValue;
        foreach (var go in GameObject.FindGameObjectsWithTag(tag))
        {
            float x = (go.transform.position - p).sqrMagnitude;
            if (x < d) { d = x; mejor = go; }
        }
        return mejor;
    }

    static void Colocar(NaveColisiones nave, Vector3 p, Vector3 dir)
    {
        var rb = nave.GetComponent<Rigidbody>();
        var control = nave.GetComponent<NaveControl>();
        rb.position = p; nave.transform.position = p;
        if (nave.Modo3D) control.Orientar(Quaternion.LookRotation(dir).eulerAngles.y, 0f);
        else if (nave.ModoFlappy) rb.linearVelocity = new Vector3(control.velocidadAvance, 0f, 0f);
        else { rb.rotation = Quaternion.identity; nave.transform.rotation = Quaternion.identity; rb.linearVelocity = new Vector3(5f, 0.5f, 0f); rb.angularVelocity = Vector3.zero; }
    }

    static WaitForSecondsRealtime Esperar(float s) => new WaitForSecondsRealtime(s);

    IEnumerator Foto(string nombre)
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(carpeta, nombre + ".png"));
        yield return new WaitForSecondsRealtime(0.35f);
    }
}
