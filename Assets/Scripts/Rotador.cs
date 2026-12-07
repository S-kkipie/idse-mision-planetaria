using UnityEngine;

// Hace girar un grupo de obstaculos alrededor de un eje (anillos de hielo de Saturno, basura espacial en orbita).
// Usa un Rigidbody cinematico para que los choques con la nave funcionen bien.
[RequireComponent(typeof(Rigidbody))]
public class Rotador : MonoBehaviour
{
    public Vector3 eje = Vector3.up;
    public float gradosPorSegundo = 6f;
    Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    void FixedUpdate() => rb.MoveRotation(Quaternion.AngleAxis(gradosPorSegundo * Time.fixedDeltaTime, eje) * rb.rotation);
}
