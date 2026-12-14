using System.Collections.Generic;
using UnityEngine;

public enum TipoEnemigo { Torreta, Dron, Kamikaze, Escudado, Jefe }

// Maquina minera abandonada (basura espacial) que hay que desactivar.
//  Torreta  : fija, apunta y dispara despacio (avisa antes con un pitido y el ojo crece).
//  Dron     : vuela en formacion (ver Formacion) y dispara de vez en cuando.
//  Kamikaze : dormido hasta que la nave se acerca; entonces la persigue y estalla.
//  Escudado : su burbuja casi anula los disparos hasta que se le lanza el pulso de hackeo.
// No tienen colisionadores: los disparos se comprueban por distancia (ver Proyectil y CombateNivel).
public class Enemigo : MonoBehaviour
{
    public static readonly List<Enemigo> Vivos = new();

    public TipoEnemigo tipo = TipoEnemigo.Torreta;
    public bool plano;                 // nivel 2.5D: todo ocurre en el plano z = 0
    public int nivel = 1;
    public float vidaMax = 24f;
    public float radio = 1.8f;         // esfera de impacto
    public float radioNucleo = 0f;     // punto debil (solo jefes)
    public float alcance = 70f;        // a que distancia dispara (o se activa el kamikaze)
    public float cadencia = 3.2f;      // segundos entre disparos
    public float velProyectil = 30f;
    public float rapidez = 0f;         // velocidad de persecucion (kamikaze)
    public float escala = 1f;

    public float Vida { get; protected set; }
    public bool Muerto { get; protected set; }
    public bool Hackeado => Time.time < hackeadoHasta;
    public virtual bool TieneBlindaje => tipo == TipoEnemigo.Escudado;
    public virtual bool NucleoExpuesto => false;
    public Vector3 Centro => transform.position;
    public virtual Vector3 PosNucleo => transform.position;
    public Vector3 PuntoMira => NucleoExpuesto ? PosNucleo : transform.position;
    public Vector3 Velocidad { get; private set; }

    protected float hackeadoHasta = -1f, proxDisparo, golpeHasta = -1f, avisoHasta = -1f, proxRafaga, activoDesde, desfase;
    protected bool avisado, activo, enFormacion;
    protected int rafaga;
    protected Vector3 ancla, posAnterior;
    protected Transform cuerpo, cabeza, ojo;
    protected GameObject escudo, marca;
    Vector3 escalaOjo = Vector3.one;

    protected virtual float FactorBlindaje => 0.12f;

    protected void Awake()
    {
        Vida = vidaMax;
        ancla = posAnterior = transform.position;
        desfase = Random.Range(0f, 6.28f);
        proxDisparo = Time.time + Random.Range(2.5f, 5f);
        enFormacion = GetComponentInParent<Formacion>() != null;
        var n = CombateNivel.Actual ? CombateNivel.Actual : FindAnyObjectByType<CombateNivel>();
        Construir(n);
        if (ojo) escalaOjo = ojo.localScale;
    }

    protected virtual void Construir(CombateNivel n)
    {
        FabricaCombate.Construir(this, n, out cuerpo, out cabeza, out ojo, out escudo, out marca);
    }

    protected void OnEnable() { if (!Vivos.Contains(this)) Vivos.Add(this); }
    protected void OnDisable() { Vivos.Remove(this); }

    protected void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f || Muerto) return;
        var n = CombateNivel.Actual;
        if (!n || !n.Nave) return;

        Velocidad = (transform.position - posAnterior) / dt;
        posAnterior = transform.position;

        Vector3 hacia = n.PosNave - transform.position;
        if (plano) hacia.z = 0f;
        float d = hacia.magnitude;
        if (d < 0.01f) { hacia = Vector3.right; d = 0.01f; }

        Animar(n, hacia, dt);
        if (marca)
        {
            if (marca.activeSelf != Hackeado) marca.SetActive(Hackeado);
            if (Hackeado) marca.transform.Rotate(0f, 240f * dt, 0f, Space.World);
        }

        // Sin comportamiento hostil: partida terminada, prueba automatica, aturdido o recien empezado el nivel.
        if (n.Nave.Terminado || n.Nave.YendoARecarga || n.Automatico || Hackeado || Time.timeSinceLevelLoad < 6f) return;

        if (rafaga > 0 && Time.time >= proxRafaga)
        {
            rafaga--;
            proxRafaga = Time.time + 0.24f;
            DispararA(n, hacia / d);
        }
        Comportamiento(n, hacia, d, dt);
    }

    protected virtual void Animar(CombateNivel n, Vector3 hacia, float dt)
    {
        float t = Time.time;
        // Golpe recibido: el cuerpo "late" un instante.
        if (cuerpo)
        {
            float golpe = Mathf.Clamp01((golpeHasta - t) / 0.12f);
            cuerpo.localScale = Vector3.one * escala * (1f + 0.16f * golpe);
        }
        // Aviso de disparo: el ojo crece.
        if (ojo)
        {
            float aviso = Mathf.Clamp01((avisoHasta - t) / 0.7f);
            ojo.localScale = escalaOjo * (1f + 1.1f * aviso * (0.6f + 0.4f * Mathf.Sin(t * 40f)));
        }
        var arriba = plano ? Vector3.back : Vector3.up;
        switch (tipo)
        {
            case TipoEnemigo.Torreta:
                if (cabeza)
                {
                    if (Hackeado) cabeza.Rotate(0f, 200f * dt, 0f, Space.Self);
                    else cabeza.rotation = Quaternion.Slerp(cabeza.rotation, Quaternion.LookRotation(hacia, arriba), 4f * dt);
                }
                break;
            case TipoEnemigo.Dron:
            case TipoEnemigo.Escudado:
                if (cuerpo)
                {
                    if (Hackeado) cuerpo.Rotate(0f, 0f, 150f * dt, Space.Self);
                    else cuerpo.rotation = Quaternion.Slerp(cuerpo.rotation, Quaternion.LookRotation(hacia, arriba), 2.5f * dt);
                }
                if (escudo)
                {
                    bool ver = !Hackeado;
                    if (escudo.activeSelf != ver) escudo.SetActive(ver);
                    if (ver) escudo.transform.localScale = Vector3.one * (3.5f + 0.12f * Mathf.Sin(t * 3f + desfase));
                }
                break;
            case TipoEnemigo.Kamikaze:
                if (cuerpo) cuerpo.Rotate(new Vector3(60f, 140f, 30f) * dt * (activo ? 3f : 0.4f), Space.Self);
                break;
        }
    }

    protected virtual void Comportamiento(CombateNivel n, Vector3 hacia, float d, float dt)
    {
        switch (tipo)
        {
            case TipoEnemigo.Torreta:
                Tiro(n, d, 1);
                break;
            case TipoEnemigo.Dron:
                if (!enFormacion)   // escolta de un jefe: flota cerca de donde aparecio
                    transform.position = ancla + new Vector3(Mathf.Sin(Time.time * 0.7f + desfase) * 5f, Mathf.Sin(Time.time * 1.1f + desfase) * 2f, 0f);
                Tiro(n, d, 1);
                break;
            case TipoEnemigo.Escudado:
                transform.position = ancla + new Vector3(Mathf.Sin(Time.time * 0.45f + desfase) * 6f, Mathf.Sin(Time.time * 0.8f + desfase) * 2.2f,
                                                         plano ? 0f : Mathf.Cos(Time.time * 0.45f + desfase) * 6f);
                Tiro(n, d, 3);
                break;
            case TipoEnemigo.Kamikaze:
                if (!activo)
                {
                    if (d < alcance)
                    {
                        activo = true; activoDesde = Time.time;
                        n.Sonar(n.sAlerta, 0.5f);
                        n.AvisoKamikaze();
                    }
                    return;
                }
                avisoHasta = Time.time + 0.35f;   // el detonador late mientras persigue
                transform.position += hacia / d * rapidez * dt;
                if (d < radio + 1.7f) { n.DanarNave(); Morir(false); return; }
                if (Time.time - activoDesde > 11f) Morir(false);   // se queda sin energia: no persigue para siempre
                break;
        }
    }

    // Disparo con aviso previo. "balas" > 1 = rafaga corta.
    protected void Tiro(CombateNivel n, float d, int balas)
    {
        float t = Time.time;
        if (d > alcance) { proxDisparo = Mathf.Max(proxDisparo, t + 1.2f); avisado = false; return; }
        if (!avisado && t >= proxDisparo - 0.7f)
        {
            avisado = true;
            avisoHasta = t + 0.7f;
            n.Sonar(n.sAlerta, 0.22f, transform.position);
        }
        if (t < proxDisparo) return;
        avisado = false;
        proxDisparo = t + cadencia * Random.Range(0.85f, 1.25f);
        rafaga = balas;
        proxRafaga = t;
    }

    protected void DispararA(CombateNivel n, Vector3 dir)
    {
        if (plano) { dir.z = 0f; if (dir.sqrMagnitude < 0.001f) dir = Vector3.left; dir.Normalize(); }
        Vector3 origen = (cabeza ? cabeza.position : transform.position) + dir * (radio * 0.8f);
        n.Disparar(true, origen, dir, velProyectil, 1f, plano ? 0.45f : 0.7f, 6f, plano ? 0.7f : 1.1f);
        n.Sonar(n.sHostil, 0.3f, transform.position);
    }

    public virtual void RecibirDano(float dano, Vector3 punto, bool debil = false)
    {
        if (Muerto) return;
        var n = CombateNivel.Actual;
        if (TieneBlindaje && !Hackeado)
        {
            dano *= FactorBlindaje;
            if (n) n.AvisoBlindaje();
        }
        else if (debil) dano *= 2f;
        Vida -= dano;
        golpeHasta = Time.time + 0.12f;
        if (Vida <= 0f) Morir(true);
    }

    // Pulso de hackeo: aturde y abre el blindaje durante unos segundos.
    public virtual void Hackear(float segundos)
    {
        if (Muerto) return;
        hackeadoHasta = Time.time + segundos;
        rafaga = 0; avisado = false;
        proxDisparo = Mathf.Max(proxDisparo, Time.time + segundos + 1f);
    }

    public virtual void Morir(bool porJugador)
    {
        if (Muerto) return;
        Muerto = true;
        Vivos.Remove(this);
        var n = CombateNivel.Actual;
        if (n) n.EnemigoDestruido(this, porJugador);
        Destroy(gameObject);
    }
}
