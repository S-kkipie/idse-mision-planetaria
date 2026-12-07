using UnityEngine;

// Camara en tercera persona para el vuelo 3D: sigue a la nave desde atras y un poco arriba,
// se abre con el turbo (sensacion de velocidad) y evita meterse bajo el suelo.
// El jugador puede orbitarla: clic derecho + raton, o Q / E. Al soltar vuelve sola detras de la nave.
public class CamaraPersecucion : MonoBehaviour
{
    public Transform objetivo;
    public float distancia = 11.5f, altura = 4f, mirarAdelante = 12f;
    public float suavizado = 5f;
    public float sueloMinimo = 1.5f;
    public bool evitarObstaculos = true;

    NaveControl control;
    Camera cam;
    float fovBase, orbYaw, orbPitch;

    void Start()
    {
        if (objetivo) control = objetivo.GetComponent<NaveControl>();
        cam = GetComponent<Camera>();
        fovBase = cam.fieldOfView;
    }

    void LateUpdate()
    {
        if (!objetivo) return;
        float dt = Time.unscaledDeltaTime;

        // Orbita manual.
        bool raton = Input.GetMouseButton(1);
        float teclas = (Input.GetKey(KeyCode.E) ? 1f : 0f) - (Input.GetKey(KeyCode.Q) ? 1f : 0f);
        if (raton)
        {
            orbYaw += Input.GetAxis("Mouse X") * 4f;
            orbPitch = Mathf.Clamp(orbPitch - Input.GetAxis("Mouse Y") * 2.5f, -30f, 60f);
        }
        if (teclas != 0f) orbYaw += teclas * 110f * dt;
        if (!raton && teclas == 0f)
        {
            orbYaw = Mathf.MoveTowardsAngle(orbYaw, 0f, Mathf.Max(60f, Mathf.Abs(orbYaw) * 2.5f) * dt);
            orbPitch = Mathf.MoveTowards(orbPitch, 0f, 70f * dt);
        }
        orbYaw = Mathf.Clamp(Mathf.DeltaAngle(0f, orbYaw), -175f, 175f);

        // Se usa el rumbo horizontal + la mitad del cabeceo para que la camara no de vueltas bruscas.
        var adelante = objetivo.forward;
        var plano = new Vector3(adelante.x, 0f, adelante.z);
        if (plano.sqrMagnitude < 0.01f) plano = transform.forward;
        plano.Normalize();
        var dir = Vector3.Slerp(plano, adelante, 0.5f).normalized;
        dir = Quaternion.AngleAxis(orbYaw, Vector3.up) * dir;

        float sube = altura + orbPitch * 0.22f;
        Vector3 destino = objetivo.position - dir * distancia + Vector3.up * sube;

        // Si hay una roca o el terreno entre la nave y la camara, la camara se acerca.
        if (evitarObstaculos)
        {
            var desde = objetivo.position + Vector3.up * 1.2f;
            var hacia = destino - desde;
            if (Physics.SphereCast(desde, 0.6f, hacia.normalized, out var golpe, hacia.magnitude, ~0, QueryTriggerInteraction.Ignore)
                && golpe.transform != objetivo && !golpe.transform.IsChildOf(objetivo))
                destino = desde + hacia.normalized * Mathf.Max(2.5f, golpe.distance - 0.3f);
        }
        if (destino.y < sueloMinimo) destino.y = sueloMinimo;

        bool inicio = Time.timeSinceLevelLoad < 0.2f;
        float k = 1f - Mathf.Exp(-suavizado * dt);
        transform.position = inicio ? destino : Vector3.Lerp(transform.position, destino, k);
        float frente = mirarAdelante * (1f - Mathf.Clamp01(Mathf.Abs(orbYaw) / 70f));
        var mira = Quaternion.LookRotation(objetivo.position + adelante * frente + Vector3.up * 1.2f - transform.position, Vector3.up);
        transform.rotation = inicio ? mira : Quaternion.Slerp(transform.rotation, mira, k * 1.4f);

        if (cam && control) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fovBase + (control.Turbo || control.Impulsado ? 12f : 0f), k);
    }
}
