using System.Collections;
using UnityEngine;

// Reglas de la nave en la Estacion de recarga: cada lata suma combustible,
// cada meteorito resta un poco (no cuenta como choque del nivel).
public class NaveRecarga : MonoBehaviour
{
    public EstacionRecarga estacion;
    public float porLata = 1f;
    public float perdidaPorChoque = 1.5f;
    float invulnerableHasta;

    void OnTriggerEnter(Collider c)
    {
        if (estacion.Terminada || !c.CompareTag("Combustible")) return;
        estacion.Sumar(porLata);
        AudioJuego.Efecto("sfx_combustible", 0.8f);
        Destroy(c.gameObject);
    }

    void OnCollisionEnter(Collision c)
    {
        if (estacion.Terminada || c.gameObject.CompareTag("ColisionSegura")) return;
        var normal = c.contactCount > 0 ? c.GetContact(0).normal : Vector3.up;
        var control = GetComponent<NaveControl>();
        if (Mathf.Abs(normal.y) > 0.6f || c.gameObject.name == "Suelo") control.Rebotar(normal);
        else StartCoroutine(Atravesar(c.collider));
        if (Time.time < invulnerableHasta) return;
        invulnerableHasta = Time.time + 1f;
        estacion.Sumar(-perdidaPorChoque);
        AudioJuego.Efecto("sfx_choque", 0.7f);
    }

    IEnumerator Atravesar(Collider otro)
    {
        var mio = GetComponent<Collider>();
        Physics.IgnoreCollision(mio, otro, true);
        GetComponent<NaveControl>().Rebotar(Vector3.up);
        yield return new WaitForSeconds(1.5f);
        if (otro && mio) Physics.IgnoreCollision(mio, otro, false);
    }
}
