using System.Collections;
using System.IO;
using UnityEngine;

// Solo con:  MisionPlanetaria.exe -capturasNivel <carpeta>
// Recorre el Nivel 1 moviendo la nave por codigo (muestras, combustible, un choque y el aterrizaje),
// guarda capturas de cada momento y cierra el juego. Sirve para comprobar que el nivel se puede completar.
public class CapturadorNivel : MonoBehaviour
{
    public NaveColisiones nave;
    public Transform[] muestras, combustibles;
    public Transform obstaculo, aterrizaje;
    string carpeta;

    void Awake()
    {
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-capturasNivel");
        if (i < 0 || i + 1 >= args.Length) { enabled = false; return; }
        carpeta = args[i + 1];
        Directory.CreateDirectory(carpeta);
        PlayerPrefs.DeleteAll();
        EstadoMision.NuevaMision();
    }

    IEnumerator Start()
    {
        if (!enabled) yield break;
        var rb = nave.GetComponent<Rigidbody>();
        var control = nave.GetComponent<NaveControl>();
        yield return Esperar(2f);
        yield return Foto("10_nivel1_inicio");

        control.ForzarPropulsion = true;
        yield return Esperar(1.6f);
        yield return Foto("11_nivel1_despegue");
        control.ForzarPropulsion = false;

        Mover(rb, combustibles[0].position + Vector3.left * 3f, new Vector3(6, 0, 0));
        yield return Esperar(1.5f);
        for (int k = 0; k < muestras.Length; k++)
        {
            Mover(rb, muestras[k].position + Vector3.left * 2.5f, new Vector3(5, 0.5f, 0));
            yield return Esperar(1.4f);
            if (k == 0) yield return Foto("12_nivel1_muestra_astra");
        }

        Mover(rb, obstaculo.position + new Vector3(-4f, 0, 0), new Vector3(9, 0, 0));
        yield return Esperar(1.2f);
        yield return Foto("13_nivel1_choque");

        Mover(rb, aterrizaje.position + Vector3.up * 3f, Vector3.zero);
        yield return Esperar(4f);
        yield return Foto("14_nivel1_mision_cumplida");

        PlayerPrefs.DeleteAll();
        Application.Quit();
    }

    static void Mover(Rigidbody rb, Vector3 p, Vector3 v)
    {
        rb.position = p; rb.transform.position = p;
        rb.rotation = Quaternion.identity; rb.transform.rotation = Quaternion.identity;
        rb.linearVelocity = v; rb.angularVelocity = Vector3.zero;
    }

    static WaitForSecondsRealtime Esperar(float s) => new WaitForSecondsRealtime(s);

    IEnumerator Foto(string nombre)
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(carpeta, nombre + ".png"));
        yield return new WaitForSecondsRealtime(0.4f);
    }
}
