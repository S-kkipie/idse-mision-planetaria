using UnityEngine;

// Obstaculo en movimiento (solo en niveles superiores): oscila alrededor de su punto inicial
// (arriba/abajo, en circulo o en 3D) y gira sobre si mismo.
[RequireComponent(typeof(Rigidbody))]
public class ObstaculoMovil : MonoBehaviour
{
    public Vector3 amplitud = new Vector3(0, 4, 0);
    public float velocidad = 1f;
    public float fase;
    public Vector3 giro = new Vector3(20, 35, 10);

    Rigidbody rb;
    Vector3 inicio;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        inicio = transform.position;
    }

    void FixedUpdate()
    {
        float t = Time.time * velocidad + fase;
        var p = inicio + new Vector3(amplitud.x * Mathf.Cos(t), amplitud.y * Mathf.Sin(t), amplitud.z * Mathf.Sin(t * 0.7f));
        rb.MovePosition(p);
        rb.MoveRotation(rb.rotation * Quaternion.Euler(giro * Time.fixedDeltaTime));
    }
}
