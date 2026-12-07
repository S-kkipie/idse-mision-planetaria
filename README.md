# MISIÓN PLANETARIA: Exploradores del Sistema Solar

Proyecto final del curso **IDSE — Game Developer 2026**. Videojuego en **Unity 6 (6000.3.29f1)**, Built-in Render Pipeline.

En el año 2150 la nave científica **ODYSSEY-01** recorre el sistema solar. El jugador es el piloto: esquiva obstáculos, administra el combustible y recoge muestras de cada planeta. **ASTRA**, la IA de la nave, explica lo que la ciencia sabe de cada planeta. Al final vuelve a la Tierra para entregar las muestras.

![Base orbital](docs/capturas/08_base_orbital.png)

## Cómo se juega

Los dos primeros planetas se juegan en **2.5D** (escenario 3D visto de lado, la nave se mueve en un plano) y desde Marte el juego pasa a **vuelo libre en 3D** con cámara en tercera persona.

**Mercurio (2.5D, aterrizaje):** Space / W enciende el propulsor y A / D giran la nave. Hay que despegar, recoger las muestras y posarse derecho y despacio en la plataforma de llegada.

**Venus (2.5D, avance lateral):** la nave avanza sola; Space / W da un impulso hacia arriba y S / ↓ baja. Hay que cruzar el anillo de llegada con todas las muestras (si falta alguna, se da otra vuelta).

**Desde Marte (3D) y en la base orbital:**

| Tecla | Acción |
|---|---|
| W / S | Nariz arriba / abajo |
| A / D | Girar |
| Space | Turbo (gasta más combustible) |
| Shift | Frenar |
| F / Ctrl izq. / clic izquierdo | Disparar (en los 8 planetas) |
| Clic derecho + ratón, o Q / E | Orbitar la cámara alrededor de la nave (vuelve sola al soltar) |
| Esc | Pausa (en la base: volver al menú) |
| F1 / F2 / F3 | Paleta de color (daltonismo) / Texto grande / Modo lento |

### Base orbital ODYSSEY (mundo central)

La misión empieza en una estación en órbita de la Tierra. Alrededor hay **ocho portales**, uno por planeta: se vuela hasta el portal para entrar al nivel. Al completar un planeta se vuelve a la base y **se abre el portal del siguiente**; los ya completados se pueden repetir. El progreso se guarda (**CONTINUAR MISIÓN** en el menú).

![Portal abierto](docs/capturas/09_base_portal.png)

### Drones hostiles y disparos

En cada planeta aparecen **drones hostiles** que siguen a la nave, le disparan y al final la embisten. Se derriban con **F, Ctrl izquierdo o clic izquierdo** (2 disparos por dron; el disparo persigue al dron si está más o menos al frente). Un disparo enemigo quema 1 de combustible, una embestida cuenta como choque y cada dron derribado deja +0.5 de combustible. Todo está en `Assets/Scripts/Combate.cs` y se instala solo al cargar el nivel.

### En cada planeta

Hay que recoger **todas las muestras** (gemas) y luego llegar a la meta: la plataforma en Mercurio y el **anillo de llegada** en los demás. En los niveles 3D un indicador en pantalla señala el siguiente objetivo y su distancia, y los **anillos triples** dan un impulso gratis. Los cilindros son combustible.

## Niveles

Cada planeta tiene su propia mecánica, basada en un dato real:

| # | Planeta | Mecánica propia | Obstáculos |
|---|---------|-----------------|------------|
| 1 | Mercurio (2.5D) | Tutorial de despegue y aterrizaje con gravedad baja, entre cráteres | Rocas y agujas estáticas |
| 2 | Venus (2.5D) | Avance lateral sobre el mar de lava, entre volcanes; las nubes ácidas corroen el combustible | Agujas de roca volcánica estáticas |
| 3 | Marte | Tormentas de polvo que empujan la nave y lluvias de meteoritos | Agujas de roca, meteoritos |
| 4 | Júpiter | Remolinos de gravedad (Gran Mancha Roja) y rayos | Fragmentos móviles, rayos |
| 5 | Saturno | Vuelo sin gravedad dentro de los anillos | Tres cinturones de hielo que giran |
| 6 | Urano | Gravedad lateral (el planeta gira "acostado") y corrientes | Bloques de hielo móviles |
| 7 | Neptuno | Los vientos más rápidos del sistema solar, a rachas | Mancha oscura, rayos, fragmentos |
| 8 | Tierra | Reentrada entre basura espacial y llegada a la base | Cinturones de chatarra orbital |

Los obstáculos en movimiento aparecen solo desde el nivel 3.

| Mercurio | Venus |
|---|---|
| ![](docs/capturas/10_mercurio.png) | ![](docs/capturas/20_venus.png) |
| **Marte** | **Júpiter** |
| ![](docs/capturas/30_marte.png) | ![](docs/capturas/40_jupiter.png) |
| **Saturno** | **Urano** |
| ![](docs/capturas/50_saturno.png) | ![](docs/capturas/60_urano.png) |
| **Neptuno** | **Tierra** |
| ![](docs/capturas/70_neptuno.png) | ![](docs/capturas/80_tierra.png) |

## Estación de recarga

Cuando la nave **se queda sin combustible** en cualquier nivel, no pierde: salta a la **Estación de recarga orbital**. Hay 45 segundos para seguir una espiral de 46 latas alrededor de la estación (+0.4 cada una, el turbo es gratis) esquivando meteoritos (−1.5). Al terminar vuelve al mismo punto del planeta con lo recogido (mínimo 5), conservando muestras, choques y puntaje.

![Estación de recarga](docs/capturas/90_recarga.png)

## Modelos y texturas reales

| Base científica (Mercurio) | Hábitat y Perseverance (Marte) | Edificio de ensamblaje (Tierra) |
|---|---|---|
| ![](docs/capturas/11_mercurio_base.png) | ![](docs/capturas/31_marte_habitat.png) | ![](docs/capturas/81_tierra_vab.png) |

- **Modelos NASA** (`Assets/NASA/`): estación espacial, vehículo de tránsito, hábitats lunar y marciano, rover Perseverance, rover presurizado, VAB y laboratorio. Vienen del proyecto `nasa-space-apps-2026` en formato GLB y se convirtieron a FBX con **Blender** (aplicar transformaciones, quitar el disco de terreno, exportar texturas). Atribución en `Assets/NASA/CREDITS.md`.
- **Mapas de la Tierra, Marte y la Luna** (`Assets/NASA/planetas/`): imágenes de la NASA, sobre una esfera de alta resolución hecha en Blender. El planeta de Mercurio en la base usa el mapa de la Luna como aproximación.
- **Texturas y rocas** del terreno: [Poly Haven](https://polyhaven.com) (CC0).
- **Música y efectos**: sintetizados con `tools/generar_audio.py`.

## Requisitos del curso (PROYECTO GAME DEVELOPER 2026)

- [x] Entre 7 y 12 niveles (8 planetas + base orbital + estación de recarga)
- [x] Sonido al colisionar con combustible, obstáculos, meta y propulsor (más música por escena)
- [x] Puntaje 100% al iniciar; cada choque resta 20%; al 5.º choque la misión falla
- [x] Combustible = 10 al iniciar cada nivel, baja con el tiempo y el sobrante se acumula al siguiente nivel
- [x] Obstáculos en movimiento solo en niveles superiores (desde el nivel 3)
- [x] Modo 2.5D en los dos primeros niveles (Mercurio y Venus); el resto es 3D libre
- [x] Guion visible relacionado con el TIF (panel **Historia**)
- [ ] Ventana de créditos con los nombres completos de los autores (**faltan los nombres reales**: `autores` en `MenuPrincipal.cs`)

**Entrega:** lunes 07/12 (semana 15), en horario de teoría.

## Responsabilidad social

- **Inclusión (daltonismo):** cinco paletas de color — Normal, **Protanopia**, **Deuteranopia**, **Tritanopia** y **Alto contraste** — basadas en la paleta Okabe-Ito. Se cambian en el menú o con **F1** dentro del nivel y recolorean muestras, combustible, peligros, llegada, portales e interfaz. El color nunca es la única pista: cada cosa tiene además su forma, su texto y su sonido, y el HUD muestra una leyenda con la paleta activa. Los mensajes de ASTRA no nombran colores.
- **Inclusión (lectura y ritmo):** texto grande (F2), modo lento al 50 % (F3) y **narración por voz**: ASTRA lee sus mensajes con el sintetizador de voz de Windows (usa una voz en español si está instalada).
- **Educativo:** cada muestra recogida desbloquea un dato real del planeta y la mecánica de cada nivel representa un fenómeno real. Al completar un planeta, **ASTRA hace una pregunta** sobre lo aprendido; al acertar se gana una insignia de explorador. La **Bitácora científica** del menú reúne los datos de los planetas visitados y las insignias.

| Paleta para protanopia | Pregunta de ASTRA | Bitácora científica |
|---|---|---|
| ![](docs/capturas/03b_opciones_protanopia.png) | ![](docs/capturas/12_pregunta_astra.png) | ![](docs/capturas/04b_bitacora.png) |

## Estructura

Las escenas no se editan a mano: se generan por código desde el editor.

```
Assets/
  Scripts/
    MenuPrincipal.cs      menú, historia, elegir planeta, bitácora, accesibilidad y créditos
    Accesibilidad.cs      paletas de daltonismo y narración por voz de ASTRA
    Bitacora.cs           datos y preguntas de cada planeta, insignias
    EstadoMision.cs       puntaje, combustible y progreso; estado de ida y vuelta a la recarga
    BaseOrbital.cs, PortalPlaneta.cs, NaveLibre.cs   mundo central y sus portales
    NaveControl.cs        vuelo de la nave
    NaveColisiones.cs     reglas del nivel: muestras, combustible, choques, meta, ASTRA
    NaveRecarga.cs, EstacionRecarga.cs   minijuego de recarga
    CamaraPersecucion.cs  cámara en tercera persona, orbitable, que esquiva obstáculos
    HUDNivel.cs           HUD, indicador de objetivo, pausa, final, accesibilidad
    Meteorito, ZonaViento, PozoGravedad, Rayo, Geiser, NubeAcida,
    ObstaculoMovil, Rotador, AnilloImpulso   mecánicas de los planetas
    RecorridoPrueba.cs    prueba automática (ver abajo)
  Editor/
    Kit.cs                piezas reutilizables: nave, modelos NASA, rocas, terreno, cielos, peligros
    ConstruirNiveles.cs   genera los 8 niveles, la recarga y la base orbital
    ConstruirMenu.cs      "Mision Planetaria > Regenerar escenas y compilar"
  NASA/                   modelos FBX y mapas de planetas
  PolyHaven/              texturas y modelos de roca (CC0)
  Shaders/CieloDegradado.shader
  Resources/Audio/
  Scenes/                 Menu, Base_Orbital, Nivel1_Mercurio … Nivel8_Tierra, Recarga_Combustible
```

## Cómo abrirlo

1. Clonar el repo y abrirlo con Unity Hub, versión 6000.3.29f1.
2. Abrir `Assets/Scenes/Menu.unity` y darle Play.
3. Para regenerar todas las escenas y compilar: menú **Mision Planetaria > Regenerar escenas y compilar**, o por línea de comandos:

```
Unity.exe -batchmode -projectPath . -executeMethod ConstruirMenu.Ejecutar -logFile build.log
```

### Prueba automática

El ejecutable puede recorrer solo la base y los 8 niveles (incluida la ida y vuelta a la recarga), guardando capturas y un `resultado.txt`:

```
Build\MisionPlanetaria.exe -recorrido <carpeta> [-solo N] -screen-width 1280 -screen-height 720 -screen-fullscreen 0
```

## Menú

| Historia | Accesibilidad |
|---|---|
| ![](docs/capturas/02_historia.png) | ![](docs/capturas/03_opciones.png) |
| **Elegir planeta** | **Créditos** |
| ![](docs/capturas/07_elegir_planeta.png) | ![](docs/capturas/05_creditos.png) |
