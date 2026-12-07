using UnityEngine;

// Anillo de impulso (niveles 3D): al cruzarlo la nave acelera unos segundos sin gastar combustible.
// Estan a mitad de cada tramo de la ruta: seguirlos es la forma mas rapida de llegar a la siguiente muestra.
public class AnilloImpulso : MonoBehaviour
{
    public float segundos = 2.5f;
    float ultimo = -9f;

    void Update() => transform.Rotate(0f, 0f, 40f * Time.deltaTime, Space.Self);

    void OnTriggerEnter(Collider c)
    {
        var control = c.GetComponent<NaveControl>();
        if (!control || Time.time - ultimo < 1f) return;
        ultimo = Time.time;
        control.Impulsar(segundos);
        AudioJuego.Efecto("sfx_combustible", 0.5f);
        var nave = c.GetComponent<NaveColisiones>();
        if (nave) nave.Decir("ASTRA: ¡Anillo de impulso! Velocidad extra sin gastar combustible.");
    }
}
