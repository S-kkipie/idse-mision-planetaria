using UnityEngine;

// Cuerpo que flota en un fluido simulado (FluidoAlturas) con fisica real:
//   · Masa = densidad del cuerpo × volumen.
//   · Empuje de Arquimedes = densidad del FLUIDO × gravedad × volumen sumergido, aplicado en 4 puntos del casco
//     (por eso el cuerpo cabecea y se inclina con las olas).
//   · Rozamiento viscoso proporcional a la velocidad de la parte sumergida.
// Una placa de basalto (2600 kg/m³) en lava (3100 kg/m³) queda hundida un 84 %: 2600 / 3100.
[RequireComponent(typeof(Rigidbody))]
public class Flotador : MonoBehaviour
{
    public float densidad = 2600f;
    public float zMin = float.NegativeInfinity;   // no deja que la deriva lo meta en el carril de vuelo
    public Collider ignorar;                       // el bloque solido del mar (el fluido lo simula FluidoAlturas)

    Rigidbody rb;
    Vector3 tam;
    static readonly Vector2[] esquinas = { new Vector2(-0.4f, -0.4f), new Vector2(0.4f, -0.4f), new Vector2(-0.4f, 0.4f), new Vector2(0.4f, 0.4f) };

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        tam = transform.lossyScale;
        rb.mass = densidad * tam.x * tam.y * tam.z * 0.64f;
        if (ignorar) foreach (var c in GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c, ignorar);
    }

    void FixedUpdate()
    {
        var f = FluidoAlturas.En(transform.position);
        if (!f) { rb.AddForce(-Physics.gravity * rb.mass * 0.98f); return; }   // fuera de la rejilla: se queda a flote sin simular
        float g = Physics.gravity.magnitude, area = tam.x * tam.z * 0.64f / 4f;
        foreach (var e in esquinas)
        {
            var p = transform.TransformPoint(new Vector3(e.x, -0.5f, e.y));
            float hundido = Mathf.Clamp(f.Altura(p) - p.y, 0f, tam.y);
            if (hundido <= 0f) continue;
            rb.AddForceAtPosition(Vector3.up * f.densidad * g * area * hundido, p);
            var vel = rb.GetPointVelocity(p);
            rb.AddForceAtPosition(-vel * rb.mass * 0.55f * (hundido / tam.y), p);
            // El cuerpo tambien mueve el fluido: al hundirse lo empuja hacia abajo y levanta una onda alrededor.
            if (Mathf.Abs(vel.y) > 0.25f) f.Impulso(p, vel.y * 0.04f, 2.2f);
        }
        if (transform.position.z < zMin) rb.AddForce(Vector3.forward * rb.mass * 1.5f);
    }
}
