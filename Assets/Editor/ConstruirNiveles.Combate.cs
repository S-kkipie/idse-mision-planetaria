using System.Collections.Generic;
using UnityEngine;

// Combate de cada nivel: maquinas mineras y satelites abandonados (basura espacial) y un jefe por planeta.
// Se llama desde cada nivel justo antes de guardar la escena:  Combate(c, numero, m)   (m = null en los niveles 2.5D).
//  1 Mercurio (2.5D): 2 torretas fijas + Excavadora Helios (fija, sin blindaje: tutorial de disparo)
//  2 Venus    (2.5D): 3 torretas fijas + Refineria Azufre (fija, con blindaje: tutorial del hackeo)
//  3 Marte          : torretas + una formacion de drones + Cosechadora Oxido
//  4 Jupiter        : torretas + 2 formaciones + drones suicidas + Colectora Tormenta
//  5 Saturno        : formacion + escudados + suicidas + Desguazadora de Anillos
//  6 Urano          : escudados + 2 formaciones + torretas + Perforadora Glacial
//  7 Neptuno        : 2 formaciones + suicidas + escudados + Draga Abisal
//  8 Tierra         : de todo + Red Kessler (la basura que dejamos en orbita)
// Rubrica: en los niveles 1 y 2 nada se desplaza (solo torretas y jefe fijos); lo movil empieza en Marte.
public static partial class ConstruirNiveles
{
    static readonly string[] frasesCombate =
    {
        "Esas torretas son de una mina abandonada hace décadas: nadie las retiró. Apunta la nave hacia ellas y dispara con clic izquierdo o F. Cada una que desactives se recicla en combustible.",
        "Aquí las máquinas llevan blindaje. Pulsa R para lanzar el pulso de hackeo: abre el blindaje unos segundos. Con 1, 2 y 3 cambias de herramienta.",
        "Los drones mineros siguen patrullando en formación aunque la mina cerró. Cuantos menos quedan, más rápido se mueven. Usa las rocas como cobertura.",
        "Cuidado con los drones averiados: se lanzan contra la nave. El dispersor (2) es ideal para ellos; se quedan sin energía en pocos segundos.",
        "Los drones con burbuja están protegidos: primero el pulso de hackeo (R), luego dispara. La lanza (3) se carga manteniendo el gatillo y atraviesa a varios.",
        "Estas perforadoras llevan años abandonadas en el hielo. Hackea, dispara y recicla: lo que dejamos atrás en el espacio no desaparece solo.",
        "Los vientos arrastran las formaciones de drones. Dispara en ráfagas cortas para no sobrecalentar las armas.",
        "Esta es nuestra propia basura: satélites viejos que siguen en órbita. Si chocan entre sí crean más fragmentos; por eso hay que retirarlos. Limpia el camino a casa.",
    };

    static readonly (string nombre, string pista)[] jefesCombate =
    {
        ("Excavadora Helios", "Está sobre la plataforma de llegada. Colócate debajo, apunta la nave hacia su núcleo brillante y dispara."),
        ("Refinería Azufre", "Su blindaje casi anula los disparos: pulsa R cuando estés cerca y apunta al núcleo. Si no cae a la primera, damos otra vuelta."),
        ("Cosechadora Óxido", "Guarda el anillo de regreso. Hackéala con R y dispara al núcleo mientras las placas estén abiertas."),
        ("Colectora Tormenta", "Lanza abanicos de disparos lentos: muévete de lado y contraataca cuando abra el blindaje."),
        ("Desguazadora de Anillos", "Usa los fragmentos de hielo como cobertura y dispara al núcleo tras hackearla."),
        ("Perforadora Glacial", "La gravedad tira de lado: corrige el rumbo y no dejes de moverte."),
        ("Draga Abisal", "Sus anillos de disparos dejan huecos: pasa por ellos y apunta al núcleo."),
        ("Red Kessler", "Es un enjambre de satélites viejos enredados. Hackéala, dispara al núcleo y dejaremos la órbita limpia."),
    };

    static void Combate(Ctx c, int nivel, Mapa3D m)
    {
        var raiz = new GameObject("Combate");
        var cn = raiz.AddComponent<CombateNivel>();
        cn.numeroNivel = nivel;
        cn.recursos = KitCombate.Recursos(raiz);
        cn.fraseAstra = frasesCombate[Mathf.Clamp(nivel - 1, 0, frasesCombate.Length - 1)];
        var t = raiz.transform;
        var (nombreJefe, pistaJefe) = jefesCombate[Mathf.Clamp(nivel - 1, 0, jefesCombate.Length - 1)];

        if (m == null)
        {
            // ----- Niveles 2.5D: todo fijo, en el plano z = 0 -----
            if (nivel == 1)
            {
                // Sobre el pilar de roca del principio y sobre la aguja alta.
                KitCombate.Poner(t, "Torreta 1", TipoEnemigo.Torreta, new Vector3(16f, 12.6f, 0f), true, nivel);
                KitCombate.Poner(t, "Torreta 2", TipoEnemigo.Torreta, new Vector3(90f, 20.6f, 0f), true, nivel);
                cn.jefe = KitCombate.PonerJefe(t, nombreJefe, pistaJefe, new Vector3(131f, 27f, 0f), true, nivel, false);
            }
            else
            {
                // Sobre tres de las agujas volcanicas; el jefe espera justo detras del anillo de llegada.
                KitCombate.Poner(t, "Torreta 1", TipoEnemigo.Torreta, new Vector3(30f, 13.4f, 0f), true, nivel);
                KitCombate.Poner(t, "Torreta 2", TipoEnemigo.Torreta, new Vector3(126f, 19.4f, 0f), true, nivel);
                KitCombate.Poner(t, "Torreta 3", TipoEnemigo.Torreta, new Vector3(172f, 14.4f, 0f), true, nivel);
                cn.jefe = KitCombate.PonerJefe(t, nombreJefe, pistaJefe, new Vector3(254f, 17f, 0f), true, nivel, false);
            }
            return;
        }

        // ----- Niveles 3D: todo flota junto a la ruta inicio -> muestras -> llegada -----
        var ruta = new List<Vector3> { m.inicio };
        ruta.AddRange(m.muestras);
        ruta.Add(m.meta);
        int tramos = ruta.Count - 1;

        Vector3 Dir(int i)
        {
            i = Mathf.Clamp(i, 0, tramos - 1);
            var d = ruta[i + 1] - ruta[i]; d.y = 0f;
            return d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward;
        }
        Vector3 Lado(int i) => Vector3.Cross(Vector3.up, Dir(i));
        // Punto del tramo "i" (u = 0 inicio, 1 final), desplazado de lado y hacia arriba.
        Vector3 P(int i, float u, float lado, float alto)
        {
            i = Mathf.Clamp(i, 0, tramos - 1);
            return Vector3.Lerp(ruta[i], ruta[i + 1], u) + Lado(i) * lado + Vector3.up * alto;
        }

        int nTorreta = 0, nSuicida = 0, nEscudado = 0, nFormacion = 0;
        void Torreta(int i, float u, float lado, float alto) => KitCombate.Poner(t, $"Torreta {++nTorreta}", TipoEnemigo.Torreta, P(i, u, lado, alto), false, nivel);
        void Suicida(int i, float u, float lado, float alto) => KitCombate.Poner(t, $"Dron averiado {++nSuicida}", TipoEnemigo.Kamikaze, P(i, u, lado, alto), false, nivel);
        void Escudado(int i, float u, float lado, float alto) => KitCombate.Poner(t, $"Dron escudado {++nEscudado}", TipoEnemigo.Escudado, P(i, u, lado, alto), false, nivel);
        void Formar(int i, float u, float alto, int columnas, int filas)
        {
            int k = Mathf.Clamp(i, 0, tramos - 1);
            KitCombate.PonerFormacion(t, $"Formación {++nFormacion}", P(k, u, 0f, alto), Lado(k), -Dir(k), columnas, filas, nivel);
        }

        switch (nivel)
        {
            case 3:
                Torreta(1, 0.5f, 18f, 6f); Torreta(2, 0.45f, -18f, 8f); Torreta(4, 0.5f, 16f, 7f);
                Formar(3, 0.5f, 12f, 3, 2);
                break;
            case 4:
                Torreta(1, 0.4f, -18f, 8f); Torreta(3, 0.6f, 18f, 8f);
                Formar(2, 0.5f, 13f, 4, 2); Formar(4, 0.5f, 13f, 3, 2);
                Suicida(1, 0.8f, 30f, 14f); Suicida(3, 0.3f, -30f, 12f); Suicida(4, 0.75f, 28f, 10f);
                break;
            case 5:
                Formar(2, 0.5f, 15f, 4, 2);
                Escudado(1, 0.5f, 16f, 13f); Escudado(3, 0.5f, -16f, 13f);
                Suicida(2, 0.2f, -28f, 15f); Suicida(4, 0.4f, 26f, 15f); Suicida(4, 0.8f, -24f, 13f);
                break;
            case 6:
                Escudado(1, 0.5f, -16f, 10f); Escudado(2, 0.6f, 18f, 10f); Escudado(4, 0.5f, 16f, 10f);
                Formar(3, 0.5f, 13f, 4, 2); Formar(5, 0.3f, 13f, 3, 2);
                Torreta(2, 0.2f, -20f, 8f); Torreta(3, 0.85f, 20f, 8f);
                break;
            case 7:
                Formar(1, 0.5f, 13f, 4, 2); Formar(3, 0.5f, 13f, 5, 2);
                Suicida(1, 0.85f, 28f, 12f); Suicida(2, 0.5f, -28f, 12f); Suicida(3, 0.2f, 26f, 10f); Suicida(4, 0.6f, -26f, 12f);
                Escudado(2, 0.3f, 18f, 10f); Escudado(4, 0.4f, -18f, 10f);
                break;
            default:
                Formar(1, 0.5f, 10f, 5, 2); Formar(2, 0.5f, 10f, 4, 2);
                Suicida(1, 0.3f, 26f, 10f); Suicida(2, 0.75f, -26f, 10f); Suicida(3, 0.4f, 24f, 10f);
                Escudado(1, 0.75f, -18f, 8f); Escudado(2, 0.3f, 18f, 8f);
                Torreta(3, 0.3f, -20f, 10f); Torreta(3, 0.7f, 20f, 10f);
                break;
        }

        // El jefe guarda la llegada: flota delante del anillo, del lado por el que llega la nave.
        var posJefe = m.meta - Dir(tramos - 1) * 55f + Vector3.up * (nivel >= 8 ? 24f : 12f);
        cn.jefe = KitCombate.PonerJefe(t, nombreJefe, pistaJefe, posJefe, false, nivel, true);
    }
}
