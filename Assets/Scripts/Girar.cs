using UnityEngine;

// Hace girar y flotar las muestras y el combustible para que se noten.
public class Girar : MonoBehaviour
{
    public Vector3 velocidad = new Vector3(0, 90, 30);
    public float flotacion = 0.4f;
    Vector3 inicio;
    void Start() => inicio = transform.position;
    void Update()
    {
        transform.Rotate(velocidad * Time.deltaTime, Space.World);
        transform.position = inicio + Vector3.up * Mathf.Sin(Time.time * 2f + inicio.x) * flotacion;
    }
}
