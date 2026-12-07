using UnityEngine;

// Remolino de Jupiter: atrae la nave hacia su centro (mas fuerte cuanto mas cerca).
// El nucleo es un obstaculo solido: si la nave cae dentro, choca.
[RequireComponent(typeof(SphereCollider))]
public class PozoGravedad : MonoBehaviour
{
    public float fuerza = 28f;
    public Vector3 giroVisual = new Vector3(0, 60, 0);
    public Transform visual;   // discos del remolino (solo esto gira)
    float ultimoAviso = -99f;

    void Update() { if (visual) visual.Rotate(giroVisual * Time.deltaTime, Space.Self); }

    void OnTriggerStay(Collider c)
    {
        var control = c.GetComponent<NaveControl>();
        if (!control) return;
        var col = GetComponent<SphereCollider>();
        float radio = col.radius * transform.lossyScale.x;
        var hacia = transform.position - c.transform.position;
        float k = 1f - Mathf.Clamp01(hacia.magnitude / radio);
        control.AgregarEmpuje(hacia.normalized * fuerza * (0.3f + k));
        if (Time.time - ultimoAviso > 12f)
        {
            ultimoAviso = Time.time;
            c.GetComponent<NaveColisiones>()?.Decir("ASTRA: ¡Un remolino nos atrae! Usa el turbo (Space) para escapar.");
        }
    }
}
