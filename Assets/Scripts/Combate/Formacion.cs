using UnityEngine;

// Formacion de drones al estilo de los juegos de naves clasicos: el grupo marcha de lado a lado,
// en cada extremo da un paso hacia el jugador y, cuantos menos drones quedan, mas rapido se mueve.
// Los drones son hijos de este objeto (cada uno con su componente Enemigo).
public class Formacion : MonoBehaviour
{
    public Vector3 eje = Vector3.right;      // direccion de la marcha lateral
    public Vector3 avance = Vector3.back;    // hacia donde da los pasos
    public float amplitud = 14f, velocidad = 4f, paso = 3f;
    public int pasosMaximos = 4;

    Vector3 origen;
    float lado, sentido = 1f, proxCuenta;
    int pasos, total = 1, vivos = 1;

    void Start()
    {
        origen = transform.position;
        total = vivos = Mathf.Max(1, GetComponentsInChildren<Enemigo>().Length);
        eje = eje.sqrMagnitude > 0.001f ? eje.normalized : Vector3.right;
        avance = avance.sqrMagnitude > 0.001f ? avance.normalized : Vector3.back;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        if (Time.time >= proxCuenta)
        {
            proxCuenta = Time.time + 0.5f;
            vivos = GetComponentsInChildren<Enemigo>().Length;
            if (vivos == 0) { Destroy(gameObject); return; }
        }
        float v = velocidad * (1f + 1.3f * (1f - vivos / (float)total));
        lado += sentido * v * dt;
        if (Mathf.Abs(lado) >= amplitud)
        {
            lado = Mathf.Sign(lado) * amplitud;
            sentido = -sentido;
            pasos = (pasos + 1) % Mathf.Max(2, pasosMaximos * 2);
        }
        float adelante = Mathf.PingPong(pasos, pasosMaximos) * paso;
        transform.position = origen + eje * lado + avance * adelante;
    }
}
