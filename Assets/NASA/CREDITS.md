# Créditos de los modelos de `web/public/journey/models/`

Este proyecto no está afiliado a la NASA ni cuenta con su respaldo. Ningún modelo ilustrativo lleva insignias, rótulos ni marcas; `vab.glb` conserva la bandera de los Estados Unidos de la fachada.

## Modelos ilustrativos (hechos para este proyecto)

Modelados con Blender 4.5 LTS a partir de los guiones de [`scripts/blender/`](../../../../scripts/blender/); `earth_lab.glb` y `vab.glb`, con Blender 5.3 (los aportó el PR #5, de Walter Melendez). **No representan equipos de vuelo, instalaciones ni diseños reales o planificados, con dos salvedades: `earth_lab.glb` y `vab.glb` son ilustraciones basadas en edificios reales, sin pretensión de fidelidad.** Sus texturas (normales de paneles, tela acolchada y lámina; color y relieve del suelo y del regolito; celdas solares; oclusión ambiental horneada) son procedimentales: las calcula `scripts/blender/make_textures.py` o las hornea Blender; no proceden de ninguna fuente externa, salvo la imagen de la bandera de `vab.glb`.

| Archivo | Título | Autoría | Nota |
|---|---|---|---|
| `earth_lab.glb` | Laboratorio de combustión en tierra, en una nave con torre de caída | Proyecto, ilustración basada en un edificio real | Basado en la Zero Gravity Research Facility del NASA Glenn Research Center (Cleveland, Ohio). No es un modelo fiel: solo tres medidas proceden de la página de la NASA (cámara de vacío de 6,1 m de diámetro, pozo de 8,7 m, vehículo de caída de 1 m × 4 m; comprobadas contra la página el 15 de noviembre de 2026); la distribución interior y el resto de dimensiones son estimaciones visuales de su autor. El banco, la cámara de ensayo con la ventana de la llama, el bastidor y los cilindros son los del pabellón genérico anterior, que este modelo sustituye (decisión y comparación en `web/src/journey/HANDOFF.md`, «PR #5 tras la fusión de Walter»). Modelado el 15 de noviembre de 2026 con `scripts/blender/build_zero_g.py`. Referencias, más abajo |
| `vab.glb` | Edificio de ensamblaje, decorado lejano de la parada de la Tierra | Proyecto, ilustración basada en un edificio real | Basado en el Vehicle Assembly Building de la NASA (Kennedy Space Center, Florida). Procede de una escena de Blender de su autor, modelada sin planos: **sus dimensiones no están verificadas** y no es un modelo fiel. La textura de color se hornea de materiales procedimentales de esa escena. Se retiró la insignia de la NASA que llevaba la escena. Conserva la bandera de los Estados Unidos (véase abajo). Preparado con `scripts/blender/build_vab.py` |
| `iss.glb` | Extremo en corte de un módulo de laboratorio orbital, con bastidor de ciencia y caja de guantes | Proyecto, ilustrativo | Inspirado en el aspecto general de los laboratorios de la ISS. **No** es un modelo de la Microgravity Science Glovebox ni del Combustion Integrated Rack. La abertura del casco y la posición del bastidor en el extremo del módulo son un recurso visual |
| `lunar_habitat.glb` | Módulo de hábitat sobre regolito lunar | Proyecto, ilustrativo | Concepto genérico. No corresponde al diseño de ningún programa ni a un sitio real |
| `mars_habitat.glb` | Módulo de hábitat en la superficie de Marte | Proyecto, ilustrativo | Variante del anterior. Concepto genérico |
| `pressurized_rover.glb` | Rover presurizado de superficie lunar | Proyecto, ilustrativo | Concepto genérico: una cabina presurizada sobre un bastidor de seis ruedas. **No** es el vehículo de ningún programa ni reproduce un diseño real o planificado; sus medidas son verosímiles, no tomadas de ningún proyecto. La ventana de la llama en el morro es un recurso visual. Modelado el 15 de noviembre de 2026 con `scripts/blender/build_pressurized_rover.py` |
| `transit_vehicle.glb` | Nave tripulada en tránsito cislunar: cápsula con módulo de servicio | Proyecto, ilustrativo | Concepto genérico («cápsula cónica, módulo de servicio cilíndrico, cuatro alas solares en aspa»). **No** es ninguna nave concreta ni reproduce un diseño real o planificado, y no deriva de ningún modelo 3D publicado por la NASA ni por terceros. La ventana de la llama ocupa el lugar de la escotilla de acoplamiento: es un recurso visual. Modelado el 15 de noviembre de 2026 con `scripts/blender/build_transit_vehicle.py` |

Licencia: la del repositorio.

**Referencias de `earth_lab.glb`**, consultadas por su autor únicamente como guía visual: la página oficial de la instalación y su galería fotográfica (<https://www.nasa.gov/centers-and-facilities/glenn/zero-gravity-research-facility/>, consultada el 15 de noviembre de 2026) y el corte, la planta y la fotografía aérea de 1982 del Lewis Research Center, reproducidos en el estudio «Man in Space» del National Park Service y acreditados a la NASA (<https://npshistory.com/publications/nhl/theme-studies/man-in-space/space6p.htm>). El archivo no incorpora ninguna imagen, textura ni geometría de esas fuentes. Su uso no implica respaldo de la NASA.

**Bandera de `vab.glb`.** La imagen horneada en la textura es `Flag of the United States.svg` de Wikimedia Commons (versión de 1280 px, descargada el 14 de noviembre de 2026 por el autor del modelo). Su ficha en Commons, consultada por la interfaz de programación el 15 de noviembre de 2026, la declara de **dominio público** (`LicenseShortName: Public domain`, `Copyrighted: False`): <https://commons.wikimedia.org/wiki/File:Flag_of_the_United_States.svg>.

**`vab.glb` en la parada de la Tierra** es una composición ilustrativa, un decorado estático en el horizonte: el edificio real está en el Kennedy Space Center, en Florida, y no en el NASA Glenn. La escena lo dice en su aviso de escala.

**Lo que se retiró del PR #5.** Su lanzador genérico (`rocket.glb`, `scripts/blender/build_rocket.py`) y su secuencia de lanzamiento se retiraron por decisión del propietario (15 de noviembre de 2026): no hay cohete en la escena. Se miró si un modelo de la NASA lo sustituía con facilidad y con mejor aspecto, y no: en NASA 3D Resources (<https://github.com/nasa/NASA-3D-Resources>, consultado ese día) el Space Launch System solo está en archivos 7z de 14 a 74 MB y el Saturn V (`Saturn V.glb`, 0,93 MB) es un modelo esquemático de colores planos. Ambos archivos siguen en el historial (commit `274c9a9`) y en la rama `feat/lab-zero-g-cohete`.

## Modelo de la NASA (modificado)

| Archivo | `iss_exterior.glb`, `iss_exterior_lod1.glb` |
|---|---|
| Título original | «International Space Station 3D Model» |
| Autoría | NASA Visualization Technology Applications and Development (VTAD) |
| Página | <https://science.nasa.gov/resource/international-space-station-3d-model/> (publicada el 22 de abril de 2019; archivo glTF fechado el 9 de septiembre de 2023) |
| Archivo descargado | <https://assets.science.nasa.gov/content/dam/science/psd/solar/2023/09/i/ISS_stationary.glb> (44 495 916 bytes) |
| SHA-256 | `26dba905b4b7555edbcb0c5f5a61b5c18659f5166076ab27dbb0e64025759fca` |
| Fecha de descarga | 15 de noviembre de 2026, 03:02 UTC (14 de noviembre en hora de Perú) |
| Uso | El material de la NASA no suele estar sujeto a derechos de autor en Estados Unidos y puede reutilizarse citando la fuente, sin sugerir respaldo de la NASA ([NASA Images and Media Usage Guidelines](https://www.nasa.gov/nasa-brand-center/images-and-media/)). El modelo incluye la insignia de la NASA en la textura de uno de sus módulos, tal como viene en el original; no se ha añadido ninguna |

El original no está en el repositorio (se guarda en `D:\nasa-psi\blender\src\nasa_iss\`). **Modificaciones** hechas por este proyecto, con `scripts/blender/build_iss_exterior.py` y `scripts/blender/build.py`:

1. **Reorientación y traslado** al sistema de `iss.glb` (origen en la ventana de la llama; `+X` proa, `+Y` cenit, `+Z` estribor), con el eje del laboratorio Columbus sobre el eje Z.
2. **Se retiró el extremo de estribor de Columbus** (su cono de cierre y lo que lleva montado, incluido el instrumento RapidScat) a partir de 0,45 m por detrás de la ventana. En ese lugar `iss.glb` coloca un cono en corte **ilustrativo**: lo que se ve dentro no es el interior real de Columbus.
3. **Fusión de mallas** por material en un nodo `structure`; las ocho alas solares (`solar_wing_*`) y los dos radiadores principales (`radiator_s1`, `radiator_p1`) quedan como nodos propios, con el nombre original en el extra `nasa_name`.
4. **Reducción de triángulos:** de 247 529 a unos 111 000 en `iss_exterior.glb` (simplificador de gltfpack) y a unos 19 400 en `iss_exterior_lod1.glb` (se quitan las piezas de menos de 1,2 m y las caras pequeñas de las alas, y el resto se reduce con el modificador *Decimate* de Blender).
5. **Texturas** recomprimidas a WebP (1024 px como máximo; las de oclusión, a 512 px; en la versión ligera, 512 y 256 px) y sin copias repetidas. Geometría cuantizada y comprimida con Meshopt.

El modelo conserva la geometría, los materiales y las texturas de la NASA en todo lo demás.

## Modelo de Perseverance de la NASA (modificado)

| Archivo | `perseverance.glb` |
|---|---|
| Título original | «Mars Perseverance Rover, 3D Model» |
| Autoría | NASA/JPL-Caltech |
| Página | <https://science.nasa.gov/resource/mars-perseverance-rover-3d-model/> (fechada el 10 de junio de 2020) |
| Archivo descargado | <https://assets.science.nasa.gov/content/dam/science/psd/mars/resources/gltf_files/25042_Perseverance.glb> (11 687 880 bytes) |
| SHA-256 | `484f00aa5d3739b127b6d413e77149a2d74ae87b76ae57463c4b91965ffb4990` |
| Fecha de descarga | 15 de noviembre de 2026, 05:31 UTC (14 de noviembre en hora de Perú) |
| Uso | Las mismas condiciones que el modelo de la ISS: material de la NASA, reutilizable citando la fuente y sin sugerir su respaldo. Las texturas conservan los rótulos e insignias que trae el original; no se ha añadido ninguno |

El original no está en el repositorio. **Modificaciones** hechas por este proyecto, con `scripts/rover/build_rover.py`:

1. **Transformaciones horneadas:** los 66 nodos del original, con sus giros y escalas, pasan a vértices en un único sistema (metros, `+Y` arriba, proa a `+Z`).
2. **Ruedas separadas:** en el original las seis ruedas son una sola malla; cada triángulo se asigna a su rueda y cada rueda queda como nodo propio con el origen en su eje, para que pueda rodar y orientarse.
3. **Suspensión separada:** también es una sola malla en el original, hecha de piezas sueltas; cada pieza va entera a su balancín (`rocker_l`, `rocker_r`) o a su bogie (`bogie_l`, `bogie_r`), con el origen en el centro del cubo de giro correspondiente. La barra del diferencial se queda en el chasis.
4. **Cabeza del mástil separada**, con el origen en el nodo `head` del original, para que pueda girar.
5. **Fusión** del resto en un nodo `chassis`, con una primitiva por material; los materiales idénticos se unen (de 48 a 43) y se descarta un material auxiliar totalmente transparente.
6. **Reducción de triángulos:** de 199 309 a 54 870, fundiendo los vértices que caen en una misma celda (36 mm en el chasis y la suspensión, 26 mm en las ruedas, 14 mm en la cabeza) con normal parecida.
7. **Texturas** recodificadas a WebP de 512 px como máximo y sin copias repetidas (de 24 imágenes a 22). Solo se conserva el primer juego de UV.

No se ha redibujado ni añadido geometría. La pose del brazo es la del original. **En la escena, el rover es un guiño ilustrativo:** el sitio de la parada es genérico y no hay ningún rover operando en él; Perseverance está en el cráter Jezero. La animación (recorrido, velocidad, movimiento de la suspensión, giros de la cabeza) y las piedras del suelo son de este proyecto y no reproduce ninguna operación real.

## Herramientas

Blender 4.5 LTS y Blender 5.3 (GPL; los archivos que producen no heredan su licencia), gltfpack 1.3 de meshoptimizer (MIT), Pillow (HPND), NumPy (BSD; solo para `perseverance.glb`) y, para la comprobación, three.js 0.187 (MIT) y Chromium.
