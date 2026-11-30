using UnityEngine;

// Camara 2.5D: sigue a la nave de lado, con un poco de adelanto segun su velocidad.
public class CamaraSeguir : MonoBehaviour
{
    public Transform objetivo;
    public Vector3 desplazamiento = new Vector3(0f, 4f, -32f);
    public float suavizado = 4f;
    public float minX = -10f, maxX = 150f;

    Rigidbody rb;

    void Start() { if (objetivo) rb = objetivo.GetComponent<Rigidbody>(); }

    void LateUpdate()
    {
        if (!objetivo) return;
        Vector3 adelanto = rb ? new Vector3(rb.linearVelocity.x, rb.linearVelocity.y * 0.5f, 0f) * 0.4f : Vector3.zero;
        Vector3 destino = objetivo.position + desplazamiento + adelanto;
        destino.x = Mathf.Clamp(destino.x, minX, maxX);
        transform.position = Vector3.Lerp(transform.position, destino, 1f - Mathf.Exp(-suavizado * Time.unscaledDeltaTime));
        transform.LookAt(objetivo.position + Vector3.up * 2f + adelanto * 0.5f);
    }
}
