using UnityEngine;

// Jefe del planeta: una gran maquina minera abandonada que guarda la llegada.
//  - Tiene tres fases (segun la vida que le queda): cada una dispara mas rapido y con patrones nuevos.
//  - Desde Venus lleva blindaje: sin hackear recibe poco dano; el pulso de hackeo (R) separa las placas
//    y deja a la vista el nucleo, que recibe dano doble.
//  - Mientras siga activo, la llegada (anillo o plataforma) esta bloqueada.
public class Jefe : Enemigo
{
    public string nombreJefe = "MÁQUINA MINERA";
    [TextArea] public string pista = "";
    public bool movil;
    public float radioOrbita = 14f;

    public int Fase { get; private set; } = 1;
    public bool Despierto { get; private set; }
    public float Fraccion => Mathf.Clamp01(Vida / Mathf.Max(1f, vidaMax));
    public override bool TieneBlindaje => nivel >= 2;
    public override bool NucleoExpuesto => !TieneBlindaje || Hackeado;
    public override Vector3 PosNucleo => nucleo ? nucleo.position : transform.position;
    protected override float FactorBlindaje => 0.3f;

    Transform nucleo, anillo, anillo2;
    Transform[] placas;
    Vector3[] placasBase;
    float apertura;
    int patron;

    protected override void Construir(CombateNivel n)
    {
        FabricaCombate.ConstruirJefe(this, n, out cuerpo, out nucleo, out placas, out anillo, out anillo2, out marca);
        placasBase = new Vector3[placas.Length];
        for (int i = 0; i < placas.Length; i++) placasBase[i] = placas[i].localPosition;
        apertura = TieneBlindaje ? 0f : 1f;
    }

    public void FijarVida(float v) => Vida = Mathf.Clamp(v, 1f, vidaMax);

    protected override void Animar(CombateNivel n, Vector3 hacia, float dt)
    {
        float t = Time.time;
        float golpe = Mathf.Clamp01((golpeHasta - t) / 0.12f);
        if (cuerpo) cuerpo.localScale = Vector3.one * escala * (1f + 0.07f * golpe);

        float vel = Despierto ? 1f + (Fase - 1) * 0.6f : 0.25f;
        if (Hackeado) vel = 0.1f;
        if (anillo) anillo.Rotate(0f, 55f * vel * dt, 0f, Space.Self);
        if (anillo2) anillo2.Rotate(0f, -38f * vel * dt, 0f, Space.Self);

        // Las placas se abren con el hackeo (o estan siempre abiertas si no hay blindaje).
        float objetivo = NucleoExpuesto ? 1f : 0f;
        apertura = Mathf.MoveTowards(apertura, objetivo, dt * 2.5f);
        if (placas != null)
            for (int i = 0; i < placas.Length; i++)
                if (placas[i]) placas[i].localPosition = placasBase[i] * (1f + apertura * 0.85f);

        if (nucleo)
        {
            float aviso = Mathf.Clamp01((avisoHasta - t) / 0.8f);
            float late = NucleoExpuesto ? 0.1f * Mathf.Sin(t * 6f) : 0f;
            nucleo.localScale = Vector3.one * (1.5f + late + 0.35f * aviso);
        }
    }

    protected override void Comportamiento(CombateNivel n, Vector3 hacia, float d, float dt)
    {
        if (!Despierto)
        {
            if (d > alcance) return;
            Despierto = true;
            proxDisparo = Time.time + 3f;
            n.JefeDespierta(this);
        }

        if (movil)
        {
            float a = Time.time * 0.22f + desfase;
            var destino = ancla + new Vector3(Mathf.Cos(a) * radioOrbita, Mathf.Sin(a * 1.7f) * 4f, Mathf.Sin(a) * radioOrbita);
            transform.position = Vector3.MoveTowards(transform.position, destino, 9f * dt);
        }

        int f = Fraccion > 0.66f ? 1 : Fraccion > 0.33f ? 2 : 3;
        if (f != Fase) { Fase = f; n.JefeCambiaFase(this); }

        if (d > alcance * 1.3f) return;
        float t = Time.time;
        if (!avisado && t >= proxDisparo - 0.8f)
        {
            avisado = true;
            avisoHasta = t + 0.8f;
            n.Sonar(n.sAlerta, 0.4f);
        }
        if (t < proxDisparo) return;
        avisado = false;
        proxDisparo = t + cadencia * (Fase == 1 ? 1f : Fase == 2 ? 0.82f : 0.68f);

        var dir = hacia / d;
        patron++;
        int ataque = Fase == 1 ? 0 : Fase == 2 ? patron % 2 : patron % 3;
        var eje = plano ? Vector3.forward : Vector3.up;
        switch (ataque)
        {
            case 0:   // disparo dirigido
                DispararA(n, dir);
                break;
            case 1:   // abanico
            {
                int balas = Fase == 2 ? 3 : 5;
                for (int i = 0; i < balas; i++)
                    DispararA(n, Quaternion.AngleAxis((i - (balas - 1) / 2f) * 13f, eje) * dir);
                break;
            }
            default:  // anillo de disparos lentos: hay que pasar por un hueco
            {
                int balas = plano ? 10 : 12;
                for (int i = 0; i < balas; i++)
                    DispararA(n, Quaternion.AngleAxis(i * 360f / balas + patron * 9f, eje) * dir);
                break;
            }
        }
    }

    public override void RecibirDano(float dano, Vector3 punto, bool debil = false)
    {
        // Los disparos tambien lo despiertan, aunque la nave este lejos.
        if (!Despierto && !Muerto && CombateNivel.Actual)
        {
            Despierto = true;
            proxDisparo = Time.time + 3f;
            CombateNivel.Actual.JefeDespierta(this);
        }
        base.RecibirDano(dano, punto, debil);
        if (CombateNivel.Actual) CombateNivel.Actual.JefeGolpeado();
        if (!Muerto) EstadoCombate.VidaJefe = Vida;
    }
}
