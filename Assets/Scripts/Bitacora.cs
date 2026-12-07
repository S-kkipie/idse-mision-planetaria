using UnityEngine;

// Bitacora cientifica de la mision: lo que el piloto aprende en cada planeta.
// Al completar un planeta ASTRA hace una pregunta sobre lo que conto al recoger las muestras;
// si se responde bien, el planeta gana una insignia de explorador en la bitacora del menu.
public static class Bitacora
{
    public class Ficha
    {
        public string planeta, resumen, pregunta, explicacion;
        public string[] opciones;
        public int correcta;
    }

    public static readonly Ficha[] Fichas =
    {
        new Ficha { planeta = "Mercurio",
            resumen = "El más pequeño y el más cercano al Sol. Casi sin atmósfera: 430 °C de día y -180 °C de noche. Su año dura 88 días.",
            pregunta = "¿Por qué en Mercurio hace tanto frío de noche si está tan cerca del Sol?",
            opciones = new[] { "Porque está cubierto de hielo", "Porque casi no tiene atmósfera que guarde el calor", "Porque gira muy rápido" }, correcta = 1,
            explicacion = "Sin atmósfera, el calor del día se escapa al espacio en cuanto se oculta el Sol." },
        new Ficha { planeta = "Venus",
            resumen = "El planeta más caliente: 465 °C por el efecto invernadero de su atmósfera de CO2. Nubes de ácido sulfúrico y miles de volcanes.",
            pregunta = "¿Por qué Venus es más caliente que Mercurio, si está más lejos del Sol?",
            opciones = new[] { "Por el efecto invernadero de su atmósfera de CO2", "Porque tiene más volcanes", "Porque es más grande" }, correcta = 0,
            explicacion = "Su atmósfera de CO2 atrapa el calor: es el efecto invernadero llevado al extremo." },
        new Ficha { planeta = "Marte",
            resumen = "El planeta rojo: su suelo tiene óxido de hierro. Atmósfera muy fina, tormentas de polvo y dos lunas, Fobos y Deimos.",
            pregunta = "¿Por qué Marte se ve rojo?",
            opciones = new[] { "Por la lava de sus volcanes", "Por el calor de su atmósfera", "Por el óxido de hierro de su suelo" }, correcta = 2,
            explicacion = "El hierro de su suelo está oxidado, igual que un clavo viejo." },
        new Ficha { planeta = "Júpiter",
            resumen = "El más grande: caben más de 1300 Tierras. Gigante de hidrógeno y helio sin suelo firme. Su día dura menos de 10 horas.",
            pregunta = "¿Qué es la Gran Mancha Roja de Júpiter?",
            opciones = new[] { "Un volcán gigante", "Una tormenta más grande que la Tierra", "Un océano de lava" }, correcta = 1,
            explicacion = "Es una tormenta que lleva siglos girando y es más grande que nuestro planeta." },
        new Ficha { planeta = "Saturno",
            resumen = "Sus anillos son trozos de hielo y roca. Es tan poco denso que flotaría en el agua. Titán, su luna mayor, tiene lagos de metano.",
            pregunta = "¿De qué están hechos los anillos de Saturno?",
            opciones = new[] { "De trozos de hielo y roca", "De gas brillante", "De polvo de estrellas fundido" }, correcta = 0,
            explicacion = "Son millones de fragmentos de hielo y roca, desde granos de polvo hasta bloques como casas." },
        new Ficha { planeta = "Urano",
            resumen = "Gigante de hielo que gira acostado: su eje está inclinado 98 grados. El metano de su atmósfera lo hace azul verdoso. Llega a -224 °C.",
            pregunta = "¿Qué tiene de especial la forma en que gira Urano?",
            opciones = new[] { "No gira nunca", "Gira más rápido que todos", "Gira acostado, de lado" }, correcta = 2,
            explicacion = "Su eje está inclinado 98 grados: rueda sobre su órbita como una pelota." },
        new Ficha { planeta = "Neptuno",
            resumen = "El más lejano: su año dura 165 años terrestres. Tiene los vientos más rápidos del sistema solar, de más de 2000 km/h.",
            pregunta = "¿Qué récord tiene Neptuno?",
            opciones = new[] { "Es el planeta más caliente", "Tiene los vientos más rápidos del sistema solar", "Es el planeta más grande" }, correcta = 1,
            explicacion = "Sus vientos superan los 2000 km/h, más rápidos que el sonido en la Tierra." },
        new Ficha { planeta = "La Tierra",
            resumen = "El único planeta conocido con agua líquida en la superficie y con vida. Su atmósfera nos protege; cuidarla, y cuidar su órbita, es tarea de todos.",
            pregunta = "¿Cómo nos protege la atmósfera de la Tierra?",
            opciones = new[] { "Quema la mayoría de los meteoritos y filtra la radiación del Sol", "Aleja a la Luna", "Nos da la gravedad" }, correcta = 0,
            explicacion = "Es nuestro escudo: frena meteoritos y filtra la radiación. Por eso hay que cuidarla." },
    };

    public static Ficha De(int numeroNivel) => numeroNivel >= 1 && numeroNivel <= Fichas.Length ? Fichas[numeroNivel - 1] : null;

    public static bool Insignia(int numeroNivel) => PlayerPrefs.GetInt("insignia_" + numeroNivel, 0) == 1;

    public static void Responder(int numeroNivel, bool acerto)
    {
        if (!acerto) return;
        PlayerPrefs.SetInt("insignia_" + numeroNivel, 1);
        PlayerPrefs.Save();
    }

    public static int Insignias
    {
        get { int n = 0; for (int i = 1; i <= Fichas.Length; i++) if (Insignia(i)) n++; return n; }
    }
}
