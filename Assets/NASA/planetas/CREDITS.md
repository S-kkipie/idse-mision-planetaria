# Créditos de las texturas de `web/public/journey/`

Todas las imágenes de esta carpeta derivan de material publicado por la NASA (las de Marte, además, por el nodo de geociencias de su Planetary Data System). Se descargaron el **15 de noviembre de 2026 (01:07 UTC las de la Tierra, la Luna y las estrellas; 04:21–04:27 UTC las de Marte; 14 de noviembre en hora de Perú)** y se convirtieron con [`journey-lab/tools/build_assets.py`](../../../journey-lab/tools/build_assets.py) (escala, recorte de canales y compresión AVIF de 8 bits). Los originales no están en el repositorio; se identifican abajo por su URL y su SHA-256.

**Uso.** El material de la NASA no suele estar sujeto a derechos de autor en Estados Unidos y puede reutilizarse citando la fuente, sin sugerir respaldo de la NASA ([NASA Images and Media Usage Guidelines](https://www.nasa.gov/nasa-brand-center/images-and-media/)). Dos de las fuentes incorporan datos de terceros, que se citan como pide cada página: el mapa de estrellas (catálogos Hipparcos, Tycho y Gaia DR2, de la ESA) y la batimetría (GEBCO). Este proyecto no está afiliado a la NASA ni cuenta con su respaldo.

**Qué es real y qué no.** Estas texturas son imágenes y datos reales. Las estaciones (laboratorio, ISS, hábitat) y el terreno cercano de las paradas de superficie son modelos procedimentales genéricos generados en el código y **no** proceden de la NASA (véase [`web/src/journey/README.md`](../../src/journey/README.md)).

## Archivos

| Archivo | Tamaño | Contenido | Fuente |
|---|---|---|---|
| `earth_day_8k.avif` | 1671 KB | Color de la superficie terrestre, 8192×4096 (solo calidad `high`) | [1] |
| `earth_day_4k.avif` | 586 KB | Ídem, 4096×2048 | [1] |
| `earth_day_2k.avif` | 201 KB | Ídem, 2048×1024 (calidad `low`) | [1] |
| `earth_night_4k.avif`, `earth_night_2k.avif` | 97 KB, 31 KB | Luces nocturnas, un canal. **Derivado:** se conserva solo la componente cálida (`R − 0.62·B`), que aísla las luces del fondo azulado del mosaico | [2] |
| `earth_clouds_4k.avif`, `earth_clouds_2k.avif` | 1007 KB, 284 KB | Capa de nubes, un canal (luminancia) | [3] |
| `earth_water_4k.avif`, `earth_water_2k.avif` | 118 KB, 46 KB | Máscara de agua, un canal. **Derivado:** umbral sobre la batimetría (en ella la tierra es blanca) | [4] |
| `moon_color_4k.avif`, `moon_color_2k.avif` | 752 KB, 224 KB | Color de la superficie lunar | [5] |
| `moon_relief_4k.avif`, `moon_relief_2k.avif` | 2236 KB, 786 KB | Relieve lunar. **Derivado:** canales R y G = pendientes este y norte × 2 calculadas del modelo de elevación (0.5 = llano); canal B = altura (de −9.2 a +10.8 km) | [6] |
| `mars_color_4k.avif`, `mars_color_2k.avif` | 1187 KB, 347 KB | Color de la superficie de Marte | [8] |
| `mars_relief_4k.avif`, `mars_relief_2k.avif` | 776 KB, 229 KB | Relieve de Marte. **Derivado:** canales R y G = pendientes este y norte × 2 calculadas de la topografía (0.5 = llano); canal B = altura (de −8.5 a +21.5 km) | [9] |
| `stars_4k.avif`, `stars_2k.avif` | 1201 KB, 211 KB | Campo de estrellas en coordenadas celestes, codificado con gamma 2.2 (las estrellas más brillantes quedan recortadas a 1.0) | [7] |

Total: 11.7 MB (9.2 MB sin Marte; las texturas de Marte solo se descargan si la parada `mars_habitat` está activa).

## Fuentes

1. **Blue Marble: Next Generation, con topografía y batimetría, agosto de 2004.** NASA Earth Observatory (Reto Stöckli).
   Página: <https://science.nasa.gov/earth/earth-observatory/blue-marble-next-generation/>
   Archivo: <https://assets.science.nasa.gov/content/dam/science/esd/eo/images/bmng/bmng-topography-bathymetry/august/world.topo.bathy.200408.3x21600x10800.jpg> (21600×10800, 27 216 225 bytes)
   SHA-256: `05d984f723776f3d44fc473cc3d9eb67a48c425e82a56d7133e3761b2e231e86`

2. **Earth at Night (Black Marble), mapa de color de 2016.** NASA Earth Observatory; imagen de Joshua Stevens con datos de Suomi NPP VIIRS de Miguel Román (NASA GSFC).
   Página: <https://earthobservatory.nasa.gov/features/NightLights>
   Archivo: <https://assets.science.nasa.gov/content/dam/science/esd/eo/images/imagerecords/144000/144898/BlackMarble_2016_3km.jpg> (13500×6750, 8 106 233 bytes)
   SHA-256: `230aac448ae68c358be433dd518888cccb3a85ccf66f7b44326441c324ad6725`

3. **Blue Marble: Clouds (2002).** NASA Goddard Space Flight Center; imagen de Reto Stöckli, mejoras de Robert Simmon.
   Registro: <https://visibleearth.nasa.gov/images/57747/blue-marble-clouds>
   Archivo original: <https://eoimages.gsfc.nasa.gov/images/imagerecords/57000/57747/cloud_combined_8192.tif> (8192×4096, 35 870 468 bytes)
   SHA-256: `d137775d8966ab8d443fd5126dc6e7ad72072bc1ed50555c5818d221735daf0f`
   **Nota de procedencia.** El servidor `eoimages.gsfc.nasa.gov` no respondió el día de la descarga y el archivo no se encontró en el nuevo servidor `assets.science.nasa.gov`. Se obtuvo la copia íntegra que conserva Internet Archive de esa misma URL (<https://web.archive.org/web/20261018141030id_/https://eoimages.gsfc.nasa.gov/images/imagerecords/57000/57747/cloud_combined_8192.tif>) y se comprobó que su SHA-256 coincide con el que publica de forma independiente otro proyecto para el archivo de la NASA (<https://github.com/voltura/voltura-worlds/blob/main/assets/orbit/ATTRIBUTION.md>). Conviene repetir la descarga desde el servidor de la NASA cuando vuelva a estar disponible y confirmar el mismo SHA-256.
   Se volvió a intentar el 15 de noviembre de 2026 a las 04:20 UTC, con el mismo resultado (sin respuesta del servidor).
   El mosaico es una composición de 2001–2002 retocada a mano; no representa el tiempo de ningún día.

4. **Blue Marble: Next Generation, batimetría (GEBCO_08).** «Imagery by Jesse Allen, NASA's Earth Observatory, using data from the General Bathymetric Chart of the Oceans (GEBCO) produced by the British Oceanographic Data Centre.»
   Página: <https://science.nasa.gov/earth/earth-observatory/blue-marble-next-generation/topography-bathymetry-maps/>
   Archivo: <https://assets.science.nasa.gov/content/dam/science/esd/eo/images/bmng/bathymetry/gebco_08_rev_bath_5400x2700.jpg> (5400×2700, 2 940 609 bytes)
   SHA-256: `d2e5de09ccd154fdde4f8c45473f311b12230b0d998a19b0cdc042833f0e963e`

5. **CGI Moon Kit, mapa de color de 2019 (LROC WAC).** NASA's Scientific Visualization Studio (visualización: Ernie Wright; científico: Noah Petro). Adaptado del mosaico «Hapke Normalized WAC Mosaic» del equipo de la cámara LROC. Según la página, «optimized for aesthetics, not science».
   Página: <https://svs.gsfc.nasa.gov/4720>
   Archivo: <https://svs.gsfc.nasa.gov/vis/a000000/a004700/a004720/lroc_color_poles_8k.tif> (8192×4096, 50 641 970 bytes)
   SHA-256: `4af8b0cd4d50c30851359d98e7e72040240dd8d03256b58b345b5b76e9edb4ef`

6. **CGI Moon Kit, mapa de desplazamiento (LRO LOLA), 16 píxeles por grado.** NASA's Scientific Visualization Studio. Enteros de 16 bits en medios metros con un desplazamiento de 20 000 (10 km), sobre una esfera de 1737.4 km.
   Página: <https://svs.gsfc.nasa.gov/4720>
   Archivo: <https://svs.gsfc.nasa.gov/vis/a000000/a004700/a004720/ldem_16_uint.tif> (5760×2880, 33 201 026 bytes)
   SHA-256: `45a2b32d56e81ed30db07fead8abc842b249b6511219d9ca2c53f81bc2dc5d62`

7. **Deep Star Maps 2020, coordenadas celestes, 4k.** «NASA/Goddard Space Flight Center Scientific Visualization Studio.» Catálogos Hipparcos-2, Tycho-2 y Gaia DR2 (crédito de los datos de Gaia según la página: «Gaia team/ESA»).
   Página: <https://svs.gsfc.nasa.gov/4851>
   Archivo: <https://svs.gsfc.nasa.gov/vis/a000000/a004800/a004851/starmap_2020_4k.exr> (4096×2048, 35 997 085 bytes)
   SHA-256: `69b841cd048c2ef35543eb1c5819b322530e78aa4b0cab97ec1de3ef56a4ddcd`

8. **Mars Viking MDIM 2.1, mosaico global en color (232 m por píxel en origen).** NASA/JPL/USGS: imágenes de los orbitadores Viking, mosaico del USGS Astrogeology Science Center. Servido por **NASA Solar System Treks (Mars Trek)** como teselas WMTS.
   Capa: `Mars_Viking_MDIM21_ClrMosaic_global_232m` · <https://trek.nasa.gov/mars/>
   Archivos: las 512 teselas del nivel 4 (16 filas × 32 columnas de 256 px = 8192×4096), `https://trek.nasa.gov/tiles/Mars/EQ/Mars_Viking_MDIM21_ClrMosaic_global_232m/1.0.0//default/default028mm/4/{fila}/{columna}.jpg` (26 MB en total)
   SHA-256 de las 512 teselas concatenadas en orden alfabético de `fila_columna.jpg`: `b1079627920cbd7ad93eb882400a97fa0ebc0d3a5054394dad86c5e5f8bdcc9b`
   El mosaico conserva la iluminación de las imágenes originales (no es un albedo calibrado).

9. **Topografía de Marte de MOLA (Mars Global Surveyor), MEGDR de 16 píxeles por grado.** Equipo de MOLA (productor: David E. Smith, NASA Goddard Space Flight Center), publicado en el NASA Planetary Data System, nodo de geociencias (Washington University in St. Louis). Conjunto `MGS-M-MOLA-5-MEGDR-L3-V1.0`. Enteros de 16 bits (orden MSB) en metros respecto al areoide; longitudes de 0° a 360° E.
   Archivo: <https://pds-geosciences.wustl.edu/mgs/mgs-m-mola-5-megdr-l3-v1/mgsl_300x/meg016/megt90n000eb.img> (5760×2880, 33 177 600 bytes) y su etiqueta `megt90n000eb.lbl`
   SHA-256: `d18d9b9ab8c5516d02e157dd2cde0f1d0d160c21940e953ba22391269a545e7b`

## Decodificadores (no son de la NASA)

Para los modelos glTF de `models/` (documentados y acreditados aparte, en `models/README.md` y `models/CREDITS.md`; los entregados usan Meshopt, que no necesita archivos) se incluyen los decodificadores que distribuye three.js 0.187 en `examples/jsm/libs/`, copiados sin modificar. Solo se descargan si un modelo usa esa compresión.

| Carpeta | Archivos | Tamaño | Origen y licencia |
|---|---|---|---|
| `draco/` | `draco_decoder.wasm`, `draco_wasm_wrapper.js` | 279 KB, 57 KB | [Draco](https://github.com/google/draco), Google. Apache-2.0 |
| `basis/` | `basis_transcoder.wasm`, `basis_transcoder.js` | 515 KB, 56 KB | [Basis Universal](https://github.com/BinomialLLC/basis_universal), Binomial LLC. Apache-2.0 |

El decodificador de Meshopt ([meshoptimizer](https://github.com/zeux/meshoptimizer), MIT) va dentro del código, no como archivo.

## Cómo regenerarlas

```bash
mkdir originales && cd originales   # carpeta nueva y vacía, fuera del repositorio
# descargar aquí los archivos de arriba (las teselas de Marte, en una subcarpeta tiles/ como <fila>_<columna>.jpg) y comprobar sus SHA-256
cd .. && python3 -I repo/journey-lab/tools/build_assets.py originales repo/web/public/journey
```

Requiere Pillow ≥ 11.3 (con AVIF), NumPy y `ffmpeg` (para leer el EXR). Los originales son datos no confiables: el guion solo los decodifica.
