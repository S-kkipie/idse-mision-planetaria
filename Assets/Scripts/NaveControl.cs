using UnityEngine;

// ODYSSEY-01. Tres modos de manejo:
//  - Clasico (Nivel 1, 2.5D): Space/W/Arriba = propulsor, A/D = girar.
//  - Flappy (Nivel 2 y Estacion de recarga, 2.5D): la nave avanza sola; Space/W/Arriba = impulso, S/Abajo = bajar.
//  - Libre3D (Niveles 3+): vuelo libre en 3D. W/S = subir/bajar la nariz, A/D = girar,
//    Space = turbo (gasta mas combustible), Shift = frenar.
public enum ModoNave { Clasico, Flappy, Libre3D }

[RequireComponent(typeof(Rigidbody))]
public class NaveControl : MonoBehaviour
{
    public ModoNave modo = ModoNave.Clasico;

    [Header("Clasico")]
    public float empuje = 14f;            // aceleracion del propulsor (m/s2)
    public float velocidadRotacion = 140f;

    [Header("Flappy")]
    public float velocidadAvance = 9f;    // m/s hacia la derecha
    public float alturaSalto = 3.2f;      // cuanto sube cada impulso (se calcula con la gravedad del planeta)
    public float bajada = 18f;            // aceleracion extra al mantener S / Abajo
    public float consumoImpulso = 0.05f;  // combustible por impulso

    [Header("Libre 3D")]
    public float velocidadCrucero = 16f, velocidadTurbo = 30f, velocidadFreno = 7f;
    public float giroYaw = 75f, giroPitch = 60f;
    public float respuesta = 2.5f;        // que tan rapido la nave alcanza la velocidad deseada
    public float factorGravedad = 0.45f;  // la gravedad del planeta "tira" un poco de la nave
    public float consumoTurbo = 0.5f;     // combustible extra por segundo con turbo

    public bool Encendida { get; private set; }
    public bool Turbo { get; private set; }
    public bool Impulsado => Time.time < impulsoHasta;   // paso por un anillo de impulso
    public bool Controlable { get; set; } = true;
    public bool ForzarPropulsion { get; set; } // solo para capturas automaticas
    public bool Modo3D => modo == ModoNave.Libre3D;
    public float Yaw => yaw;
    public float Pitch => pitch;

    Rigidbody rb;
    AudioSource motor;
    ParticleSystem fuego;
    NaveColisiones estado;
    NaveRecarga recarga;
    Transform modelo;
    bool propulsar, impulsoPendiente, bajar, arranco;
    float giro, fuegoHasta, yaw, pitch, inputYaw, inputPitch, alabeo, impulsoHasta = -1f;
    Vector3 empujeFrame, rebote;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        estado = GetComponent<NaveColisiones>();
        recarga = GetComponent<NaveRecarga>();
        fuego = GetComponentInChildren<ParticleSystem>();
        modelo = transform.Find("Modelo");

        motor = gameObject.AddComponent<AudioSource>();
        motor.clip = AudioJuego.Clip("sfx_propulsor");
        motor.loop = true;
        motor.volume = 0.6f;

        switch (modo)
        {
            case ModoNave.Flappy:
                // La nave va acostada, con la punta hacia la derecha.
                rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationY;
                rb.linearDamping = 0f;
                transform.rotation = rb.rotation = Quaternion.Euler(0, 0, -90);
                break;
            case ModoNave.Libre3D:
                rb.useGravity = false;   // la gravedad se aplica a mano, suavizada
                rb.linearDamping = 0f;
                rb.constraints = RigidbodyConstraints.None;
                var e = transform.eulerAngles;
                yaw = e.y; pitch = -NormalizarAngulo(e.x);
                break;
            default:
                rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationY;
                break;
        }
    }

    static float NormalizarAngulo(float a) => a > 180f ? a - 360f : a;

    bool HayCombustible => recarga ? true : (!estado || estado.Combustible > 0f);

    // Fuerzas del entorno (viento, pozos de gravedad...). Se llama cada FixedUpdate mientras actuan.
    public void AgregarEmpuje(Vector3 aceleracion) => empujeFrame += aceleracion;

    public void Impulsar(float segundos) => impulsoHasta = Time.time + segundos;

    // Fija la orientacion 3D (al volver de la recarga).
    public void Orientar(float nuevoYaw, float nuevoPitch)
    {
        yaw = nuevoYaw; pitch = nuevoPitch;
        transform.rotation = rb.rotation = Quaternion.Euler(-pitch, yaw, 0);
        rb.linearVelocity = transform.forward * velocidadCrucero;
    }

    void Update()
    {
        bool arriba = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
        switch (modo)
        {
            case ModoNave.Flappy: ActualizarFlappy(); break;
            case ModoNave.Libre3D: Actualizar3D(); break;
            default:
                propulsar = Controlable && HayCombustible && (ForzarPropulsion || arriba);
                giro = 0f;
                if (Controlable)
                {
                    if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) giro += 1f;
                    if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) giro -= 1f;
                }
                Encendida = propulsar;
                break;
        }

        if (Encendida && !motor.isPlaying) motor.Play();
        if (!Encendida && motor.isPlaying) motor.Stop();
        motor.pitch = Turbo || Impulsado ? 1.35f : 1f;
        if (fuego)
        {
            if (Encendida && !fuego.isEmitting) fuego.Play();
            if (!Encendida && fuego.isEmitting) fuego.Stop();
        }
    }

    void ActualizarFlappy()
    {
        bool pulso = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
        bajar = Controlable && (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow));
        if (pulso && Controlable && HayCombustible)
        {
            impulsoPendiente = true;
            fuegoHasta = Time.time + 0.22f;
            if (estado) estado.Consumir(consumoImpulso);
        }
        Encendida = Time.time < fuegoHasta;
    }

    void Actualizar3D()
    {
        inputYaw = inputPitch = 0f;
        Turbo = false;
        if (Controlable)
        {
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) inputYaw -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) inputYaw += 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) inputPitch += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) inputPitch -= 1f;
            Turbo = HayCombustible && (Input.GetKey(KeyCode.Space) || ForzarPropulsion);
            if (Turbo && estado) estado.Consumir(consumoTurbo * Time.deltaTime);
        }
        // Sin combustible el motor se apaga, pero la nave sigue planeando (ASTRA activa la recarga).
        Encendida = Controlable && (HayCombustible || Impulsado);
    }

    // Rebote al chocar, para que la nave no se quede pegada al obstaculo.
    public void Rebotar(Vector3 normal)
    {
        if (modo == ModoNave.Flappy)
        {
            var v = rb.linearVelocity;
            v.y = Mathf.Sign(normal.y == 0 ? 1f : normal.y) * ImpulsoVertical() * 0.8f;
            rb.linearVelocity = v;
        }
        else if (modo == ModoNave.Libre3D)
        {
            if (normal.sqrMagnitude < 0.01f) normal = Vector3.up;
            rebote = normal.normalized * 14f;
            if (normal.y > 0.5f) pitch = Mathf.Max(pitch, 15f); // contra el suelo: levanta la nariz
        }
    }

    float ImpulsoVertical() => Mathf.Sqrt(2f * Mathf.Abs(Physics.gravity.y) * alturaSalto);

    void FixedUpdate()
    {
        if (rb.isKinematic) return;
        switch (modo)
        {
            case ModoNave.Flappy: FixedFlappy(); break;
            case ModoNave.Libre3D: Fixed3D(); break;
            default:
                if (propulsar) rb.AddRelativeForce(Vector3.up * empuje, ForceMode.Acceleration);
                if (giro != 0f)
                {
                    rb.angularVelocity = Vector3.zero; // giro preciso, como en el Lab 06
                    rb.MoveRotation(rb.rotation * Quaternion.Euler(0, 0, giro * velocidadRotacion * Time.fixedDeltaTime));
                }
                break;
        }
        empujeFrame = Vector3.zero;
    }

    void FixedFlappy()
    {
        var v = rb.linearVelocity;
        v.x = Controlable ? velocidadAvance : Mathf.MoveTowards(v.x, 0f, 20f * Time.fixedDeltaTime);
        if (impulsoPendiente) { v.y = ImpulsoVertical(); impulsoPendiente = false; arranco = true; }
        // Gracia inicial: la nave flota hasta el primer impulso (maximo 4 s) para que el jugador se prepare.
        if (!arranco && Time.timeSinceLevelLoad > 4f) arranco = true;
        rb.useGravity = arranco;
        if (!arranco) v.y = 0f;
        if (bajar) v.y -= bajada * Time.fixedDeltaTime;
        v += empujeFrame * Time.fixedDeltaTime;
        v.y = Mathf.Max(v.y, -22f);
        rb.linearVelocity = v;
        // Inclinacion visual: la punta sigue la direccion del vuelo.
        float inclinacion = Mathf.Clamp(v.y * 3f, -35f, 35f);
        rb.angularVelocity = Vector3.zero;
        rb.MoveRotation(Quaternion.Euler(0, 0, -90 + inclinacion));
    }

    void Fixed3D()
    {
        float dt = Time.fixedDeltaTime;
        yaw += inputYaw * giroYaw * dt;
        pitch = Mathf.Clamp(pitch + inputPitch * giroPitch * dt, -70f, 70f);
        // Sin tocar W/S la nariz vuelve poco a poco al horizonte (mas facil de manejar).
        if (inputPitch == 0f) pitch = Mathf.MoveTowards(pitch, 0f, 12f * dt);
        var rot = Quaternion.Euler(-pitch, yaw, 0);
        rb.angularVelocity = Vector3.zero;
        rb.MoveRotation(rot);

        // Alabeo visual del modelo al girar.
        alabeo = Mathf.Lerp(alabeo, -inputYaw * 35f, 5f * dt);
        if (modelo) modelo.localRotation = Quaternion.AngleAxis(alabeo, Vector3.forward) * Quaternion.Euler(90, 0, 0);

        float vel = !Controlable ? 0f : !HayCombustible ? velocidadFreno * 0.6f
                  : Impulsado ? velocidadTurbo * 1.15f
                  : Turbo ? velocidadTurbo
                  : (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) ? velocidadFreno : velocidadCrucero;
        Vector3 deseada = rot * Vector3.forward * vel;
        var v = Vector3.Lerp(rb.linearVelocity, deseada, 1f - Mathf.Exp(-respuesta * dt));
        v += (Physics.gravity * factorGravedad + empujeFrame) * dt;
        v += rebote;
        rebote = Vector3.zero;
        rb.linearVelocity = v;
    }
}
