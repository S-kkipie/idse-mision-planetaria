using UnityEngine;

// Camara 2.5D: sigue a la nave de lado, con un poco de adelanto segun su velocidad.
// En modo flappy (seguirY = false) queda a una altura fija y mira por delante de la nave
// para que se vea el corredor completo y lo que viene.
public class CamaraSeguir : MonoBehaviour
{
    public Transform objetivo;
    public Vector3 desplazamiento = new Vector3(0f, 4f, -32f);
    public float suavizado = 4f;
    public float minX = -10f, maxX = 150f;
    public bool seguirY = true;
    public float yFija = 14f;
    public float adelantoX = 0f;

    Rigidbody rb;

    void Start() { if (objetivo) rb = objetivo.GetComponent<Rigidbody>(); }

    void LateUpdate()
    {
        if (!objetivo) return;
        if (!seguirY)
        {
            float x = Mathf.Clamp(objetivo.position.x + adelantoX, minX, maxX);
            var d = new Vector3(x, yFija, desplazamiento.z);
            // El primer cuadro se coloca directo (por ejemplo al volver de la recarga a mitad del nivel).
            transform.position = Time.timeSinceLevelLoad < 0.2f ? d : Vector3.Lerp(transform.position, d, 1f - Mathf.Exp(-suavizado * 2f * Time.unscaledDeltaTime));
            transform.rotation = Quaternion.identity;
            return;
        }
        Vector3 adelanto = rb ? new Vector3(rb.linearVelocity.x, rb.linearVelocity.y * 0.5f, 0f) * 0.4f : Vector3.zero;
        Vector3 destino = objetivo.position + desplazamiento + adelanto;
        destino.x = Mathf.Clamp(destino.x, minX, maxX);
        transform.position = Time.timeSinceLevelLoad < 0.2f ? destino : Vector3.Lerp(transform.position, destino, 1f - Mathf.Exp(-suavizado * Time.unscaledDeltaTime));
        transform.LookAt(objetivo.position + Vector3.up * 2f + adelanto * 0.5f);
    }
}
