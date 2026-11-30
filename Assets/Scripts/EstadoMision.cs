using UnityEngine;

// Estado que pasa de un nivel a otro (rubrica del curso):
//  - Puntaje: 100% al iniciar el Nivel 1; cada choque con un obstaculo resta 20%; maximo 5 choques.
//  - Combustible: cada nivel empieza con 10 + lo que sobro del nivel anterior.
public static class EstadoMision
{
    public const float CombustibleBase = 10f;
    public const int ChoquesMaximos = 5;
    public const float PenalizacionChoque = 100f / ChoquesMaximos;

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
    }
}
