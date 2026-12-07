using UnityEngine;

// Meteorito que cae en diagonal dentro de una zona y reaparece arriba al salir (lluvia de meteoritos).
// Deja una estela de fuego. Solo se usa en niveles superiores (obstaculos en movimiento).
[RequireComponent(typeof(Rigidbody))]
public class Meteorito : MonoBehaviour
{
    public Vector3 velocidad = new Vector3(-4f, -9f, 0f);
    public float yArriba = 34f, yAbajo = -2f;
    public float xMin, xMax, zMin, zMax;   // zona donde cae (en 2.5D zMin = zMax = 0)
    public Vector3 giro = new Vector3(90, 60, 30);

    Rigidbody rb;
    System.Random rnd;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rnd = new System.Random(GetInstanceID());
    }

    void FixedUpdate()
    {
        var p = rb.position + velocidad * Time.fixedDeltaTime;
        if (p.y < yAbajo)
            p = new Vector3(xMin + (float)rnd.NextDouble() * (xMax - xMin), yArriba + (float)rnd.NextDouble() * 6f, zMin + (float)rnd.NextDouble() * (zMax - zMin));
        rb.MovePosition(p);
        rb.MoveRotation(rb.rotation * Quaternion.Euler(giro * Time.fixedDeltaTime));
    }
}
