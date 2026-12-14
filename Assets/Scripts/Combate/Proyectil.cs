using UnityEngine;

// Disparo (de la nave o de un enemigo). No usa colisionadores: avanza por codigo y comprueba
//  - el escenario con un rayo (las rocas sirven de cobertura, como los escudos de los juegos clasicos),
//  - los enemigos o la nave con una prueba de distancia a su esfera.
public class Proyectil : MonoBehaviour
{
    public bool hostil;
    public float dano = 8f, radio = 0.4f;
    public Vector3 velocidad;
    public float muereEn;
    public bool conLuz;

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        var n = CombateNivel.Actual;
        if (!n || !n.Nave) { Destroy(gameObject); return; }

        Vector3 a = transform.position, b = a + velocidad * dt;
        if (Physics.Linecast(a, b, out var golpe, ~0, QueryTriggerInteraction.Ignore) && !n.EsNave(golpe.transform))
        {
            n.Chispa(golpe.point, hostil);
            Destroy(gameObject);
            return;
        }
        if (hostil)
        {
            if (n.GolpeaNave(a, b, radio)) { n.Chispa(b, true); Destroy(gameObject); return; }
        }
        else
        {
            var e = n.EnemigoEnSegmento(a, b, radio, out var punto, out bool debil);
            if (e)
            {
                e.RecibirDano(dano, punto, debil);
                n.Impacto(punto, debil);
                Destroy(gameObject);
                return;
            }
        }
        transform.position = b;
        if (Time.time >= muereEn) Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (conLuz && CombateNivel.Actual) CombateNivel.Actual.DevolverLuz();
    }
}
