using System.Collections.Generic;
using UnityEngine;

// Estado que pasa de un nivel a otro (rubrica del curso):
//  - Puntaje: 100% al iniciar el Nivel 1; cada choque con un obstaculo resta 20%; maximo 5 choques.
//  - Combustible: cada nivel empieza con 10 + lo que sobro del nivel anterior.
public static class EstadoMision
{
    public const float CombustibleBase = 10f;
    public const int ChoquesMaximos = 5;
    public const float PenalizacionChoque = 100f / ChoquesMaximos;
    public const string EscenaRecarga = "Recarga_Combustible";
    public const string EscenaBase = "Base_Orbital";

    // Planeta mas avanzado que esta abierto en la Base orbital (1 = solo Mercurio).
    public static int Progreso
    {
        get => PlayerPrefs.GetInt("progreso", 1);
        set { PlayerPrefs.SetInt("progreso", Mathf.Max(1, value)); PlayerPrefs.Save(); }
    }

    public static void Completar(int numeroNivel) => Progreso = Mathf.Max(Progreso, numeroNivel + 1);

    public static float Puntaje
    {
        get => PlayerPrefs.GetFloat("puntaje", 100f);
        set { PlayerPrefs.SetFloat("puntaje", Mathf.Clamp(value, 0f, 100f)); PlayerPrefs.Save(); }
    }

    public static float CombustibleAcumulado
    {
        get => PlayerPrefs.GetFloat("combustibleAcumulado", 0f);
        set { PlayerPrefs.SetFloat("combustibleAcumulado", Mathf.Max(0f, value)); PlayerPrefs.Save(); }
    }

    public static int Paleta => PlayerPrefs.GetInt("paleta", 0);
    public static bool TextoGrande => PlayerPrefs.GetInt("textoGrande", 0) == 1;
    public static bool Lento => PlayerPrefs.GetInt("lento", 0) == 1;

    public static void NuevaMision()
    {
        Puntaje = 100f;
        CombustibleAcumulado = 0f;
        Retorno.Limpiar();
    }
}

// Viaje a la Estacion de recarga: cuando la nave se queda sin combustible en un nivel,
// se guarda donde estaba y lo que ya habia recogido; al terminar la recarga vuelve al mismo punto.
public static class Retorno
{
    public static bool Pendiente;          // hay un nivel esperando a que volvamos
    public static bool Volviendo;          // la recarga termino: el nivel debe restaurar el estado
    public static string Escena;
    public static Vector3 Posicion;
    public static float Yaw;
    public static int Choques, Muestras;
    public static float PuntajeAlIniciar, CombustibleInicial;
    public static float CombustibleTraido;
    public static readonly HashSet<string> Recogidos = new();

    public static void Limpiar()
    {
        Pendiente = Volviendo = false;
        Escena = null;
        Recogidos.Clear();
    }
}
