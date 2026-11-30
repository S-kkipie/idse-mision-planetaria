using UnityEngine;

// ODYSSEY-01. Controles de los labs: Space = propulsion, A/D = giro (tambien flechas).
// Movimiento 2.5D: la nave vive en el plano Z = 0.
[RequireComponent(typeof(Rigidbody))]
public class NaveControl : MonoBehaviour
{
    public float empuje = 14f;            // aceleracion del propulsor (m/s2)
    public float velocidadRotacion = 140f;

    public bool Encendida { get; private set; }
    public bool Controlable { get; set; } = true;
    public bool ForzarPropulsion { get; set; } // solo para capturas automaticas

    Rigidbody rb;
    AudioSource motor;
    ParticleSystem fuego;
    NaveColisiones estado;
    bool propulsar;
    float giro;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationY;
        estado = GetComponent<NaveColisiones>();
        fuego = GetComponentInChildren<ParticleSystem>();

        motor = gameObject.AddComponent<AudioSource>();
        motor.clip = AudioJuego.Clip("sfx_propulsor");
        motor.loop = true;
        motor.volume = 0.6f;
    }

    void Update()
    {
        bool hayCombustible = !estado || estado.Combustible > 0f;
        propulsar = Controlable && hayCombustible && (ForzarPropulsion ||
                    Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow));
        giro = 0f;
        if (Controlable)
        {
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) giro += 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) giro -= 1f;
        }

        Encendida = propulsar;
        if (propulsar && !motor.isPlaying) motor.Play();
        if (!propulsar && motor.isPlaying) motor.Stop();
        if (fuego)
        {
            if (propulsar && !fuego.isEmitting) fuego.Play();
            if (!propulsar && fuego.isEmitting) fuego.Stop();
        }
    }

    void FixedUpdate()
    {
        if (propulsar) rb.AddRelativeForce(Vector3.up * empuje, ForceMode.Acceleration);
        if (giro != 0f)
        {
            rb.angularVelocity = Vector3.zero; // giro preciso, como en el Lab 06
            rb.MoveRotation(rb.rotation * Quaternion.Euler(0, 0, giro * velocidadRotacion * Time.fixedDeltaTime));
        }
    }
}
