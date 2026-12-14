using UnityEngine;

// Sacudida leve de la camara (impactos y explosiones). Se ejecuta despues de los scripts de camara
// y solo suma un desplazamiento pequeno, asi no cambia como siguen a la nave.
[DefaultExecutionOrder(1000)]
public class SacudidaCamara : MonoBehaviour
{
    static float fuerza;

    public static void Sacudir(float f)
    {
        // Con el modo lento (accesibilidad) la sacudida es mas suave.
        if (EstadoMision.Lento) f *= 0.5f;
        fuerza = Mathf.Min(0.6f, Mathf.Max(fuerza, f));
    }

    void OnEnable() { fuerza = 0f; }

    void LateUpdate()
    {
        if (fuerza <= 0.001f) return;
        if (Time.timeScale > 0f) transform.position += Random.insideUnitSphere * fuerza;
        fuerza = Mathf.MoveTowards(fuerza, 0f, Time.unscaledDeltaTime * 1.8f);
    }
}
