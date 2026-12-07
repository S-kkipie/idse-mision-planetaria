using UnityEngine;

// Nave en zonas sin reglas de nivel (Base orbital): solo rebota al tocar algo.
public class NaveLibre : MonoBehaviour
{
    float ultimo = -9f;

    void OnCollisionEnter(Collision c)
    {
        var normal = c.contactCount > 0 ? c.GetContact(0).normal : Vector3.up;
        GetComponent<NaveControl>().Rebotar(normal);
        if (Time.time - ultimo < 0.6f) return;
        ultimo = Time.time;
        AudioJuego.Efecto("sfx_choque", 0.35f);
    }
}
