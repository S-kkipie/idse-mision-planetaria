using UnityEngine;

// Nube de acido sulfurico (Venus): mientras la nave esta dentro, el tanque se corroe y pierde combustible.
public class NubeAcida : MonoBehaviour
{
    public float corrosionPorSegundo = 0.6f;
    float ultimoAviso = -99f;

    void OnTriggerStay(Collider c)
    {
        var nave = c.GetComponent<NaveColisiones>();
        if (!nave || nave.Terminado) return;
        nave.Consumir(corrosionPorSegundo * Time.fixedDeltaTime);
        if (Time.time - ultimoAviso > 8f)
        {
            ultimoAviso = Time.time;
            nave.Decir("ASTRA: ¡Nube de ácido sulfúrico! Está corroyendo el tanque. Sal rápido de las nubes amarillas.");
        }
    }
}
