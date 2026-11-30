# MISIÓN PLANETARIA: Exploradores del Sistema Solar

Proyecto final del curso **IDSE — Game Developer 2026**. Videojuego en **Unity 6 (6000.3.29f1)**.

En el año 2150 la nave científica **ODYSSEY-01** recorre el sistema solar. El jugador es el piloto: esquiva obstáculos, administra el combustible y recoge una muestra de cada planeta. **ASTRA**, la IA de la nave, explica lo que la ciencia sabe de cada planeta. Al final vuelve a la Tierra para aterrizar y entregar las muestras.

![Menú principal](docs/capturas/01_menu_principal.png)

## Cómo jugar

| Tecla | Acción |
|---|---|
| Space / W / ↑ | Propulsor |
| A / D / ← → | Girar |
| Esc | Pausa |
| F1 / F2 / F3 | Paleta de daltonismo / Texto grande / Modo lento |

Recoge las **3 muestras** (diamantes) y el **combustible** (cilindros), esquiva rocas y cráteres y aterriza **despacio y derecho** en la plataforma verde.

![Nivel 1](docs/capturas/12_nivel1_muestra_astra.png)

## Niveles

| # | Planeta | Objetivo | Obstáculos | Dificultad |
|---|---------|----------|------------|------------|
| 1 | Mercurio (2.5D) | Muestras de roca | Cráteres y rocas estáticas | Baja |
| 2 | Venus (2.5D) | Muestras minerales | Rocas y zonas volcánicas | Media |
| 3 | Marte | Suelo marciano | Meteoritos y rocas en movimiento | Media |
| 4 | Júpiter | Partículas de nubes (sondas) | Tormentas y fragmentos móviles | Alta |
| 5 | Saturno | Hielo y polvo de los anillos | Fragmentos de hielo en movimiento | Alta |
| 6 | Urano | Partículas congeladas (sondas) | Bloques de hielo y corrientes | Alta |
| 7 | Neptuno | Muestras de atmósfera (sondas) | Tormentas y objetos móviles | Muy alta |
| 8 | Tierra | Aterrizar y entregar todo | Navegación final y aterrizaje | Final |

Cada nivel tiene un **skybox** propio con elementos reales del planeta (el Sol gigante en Mercurio, las nubes ácidas de Venus, Fobos y Deimos en Marte, la Gran Mancha Roja, los anillos de Saturno, etc.).

## Requisitos del curso (PROYECTO GAME DEVELOPER 2026)

- [ ] Entre 7 y 12 niveles (1/8: Mercurio jugable)
- [x] Sonido al colisionar con combustible, obstáculos, plataforma de llegada y propulsor (más música por escena)
- [x] Puntaje 100% al iniciar; cada choque resta 20%; al 5.º choque la misión falla
- [x] Combustible = 10 al iniciar cada nivel, baja con el tiempo y el sobrante se acumula al siguiente nivel
- [ ] Obstáculos en movimiento solo en niveles superiores
- [ ] Modo 2.5D en al menos los dos primeros niveles (Nivel 1 listo)
- [x] Guion visible relacionado con el TIF (panel **Historia**)
- [x] Ventana de créditos con los nombres completos de los autores (**faltan los nombres reales**)

**Entrega:** lunes 07/12 (semana 15), en horario de teoría.

## Responsabilidad social

- **Inclusión:** paletas para daltonismo (protanopia/deuteranopia, tritanopia, alto contraste), texto grande, narración de ASTRA y modo lento. Se configuran en el menú y se aplican en todos los niveles.
- **Educativo:** cada muestra recogida desbloquea la ficha del planeta que explica ASTRA.

## Estructura

```
Assets/
  Scripts/
    MenuPrincipal.cs    menú, historia, opciones de accesibilidad y créditos (UI construida por código)
    EstadoMision.cs     puntaje y combustible que pasan de un nivel a otro (rúbrica)
    NaveControl.cs      propulsión, giro, fuego y sonido del motor (2.5D)
    NaveColisiones.cs   reglas del nivel: Tags, muestras, combustible, choques, aterrizaje, ASTRA
    HUDNivel.cs         HUD, pausa, pantalla final, accesibilidad (F1, F2, F3)
    AudioJuego.cs       música por escena y efectos
    PlanetaAmbiente.cs  skybox, luz y gravedad real del planeta
    CamaraSeguir.cs     cámara lateral 2.5D
    Capturador*.cs      capturas automáticas: -capturas <dir> (menú) / -capturasNivel <dir> (recorre el Nivel 1)
  Editor/
    ConstruirMenu.cs    "Mision Planetaria > Regenerar escenas y compilar"
    ConstruirNivel1.cs  genera la escena de Mercurio
  Resources/Audio/      música y efectos (generados con tools/generar_audio.py, sin licencias externas)
  Scenes/               Menu.unity, Nivel1_Mercurio.unity
tools/generar_audio.py  sintetiza las pistas musicales y efectos
docs/capturas/          capturas del menú
```

## Cómo abrirlo

1. Clonar el repo y abrir la carpeta con Unity Hub (**Add > Add project from disk**), versión 6000.3.29f1.
2. Abrir `Assets/Scenes/Menu.unity` y darle Play.
3. Para los niveles, crear los Tags `ColisionSegura`, `Combustible`, `Muestra` y `Aterrizaje`.

## Capturas

| Historia | Accesibilidad |
|---|---|
| ![](docs/capturas/02_historia.png) | ![](docs/capturas/03_opciones.png) |
| **Alto contraste + texto grande** | **Créditos** |
| ![](docs/capturas/04_opciones_alto_contraste_texto_grande.png) | ![](docs/capturas/05_creditos.png) |
