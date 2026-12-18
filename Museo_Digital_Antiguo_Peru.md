# Museo Digital del Antiguo Perú

## 1. Idea del proyecto

Crear un museo histórico virtual, accesible desde una página web, dedicado a las culturas del antiguo Perú. A diferencia de un recorrido fotográfico convencional, el museo será un entorno tridimensional explorable como un videojuego en tercera persona.

El visitante podrá controlar un personaje, desplazarse libremente por el museo, acercarse a los objetos arqueológicos e inspeccionarlos para conocer su información histórica.

## 2. Alcance inicial

- Un museo completamente tridimensional.
- Una galería principal con espacio para caminar y explorar.
- Ocho objetos arqueológicos en 3D.
- Un personaje controlable en tercera persona.
- Interacción e inspección individual de los objetos.

## 3. Colección inicial

| N.º | Objeto | Cultura | Modelo 3D |
|---|---|---|---|
| 01 | Cabeza clava RN 3346 | Chavín | [Sketchfab](https://sketchfab.com/3d-models/cabeza-clava-rn-3346-84339746207a41fa8553148bee422acb) |
| 02 | Lanzón Monolítico | Chavín | [Sketchfab](https://sketchfab.com/3d-models/lanzon-monolitico-7e8a9da3e4c440c38b1f5bbc6743ab6c) |
| 03 | Botella de cerámica Nasca | Nazca | [Sketchfab](https://sketchfab.com/3d-models/botella-ceramica-nasca-fda5ae1c799842b08e2c319d88d4dd04) |
| 04 | Botella silbadora de doble cuerpo | Moche | [Sketchfab](https://sketchfab.com/3d-models/botella-silbadora-de-doble-cuerpo-e0870d6d719645cf8a4dc60da384a7c2) |
| 05 | Vasija antropomorfa | Moche | [Sketchfab](https://sketchfab.com/3d-models/vasija-antropomorfa-moche-48281af8513246d0a25b61c2652ef507) |
| 06 | Vasija con jinete sobre una llama | Moche | [Sketchfab](https://sketchfab.com/3d-models/vessel-in-the-form-of-a-llama-rider-5c4ae9c4a3cb47a4b6273eb2839a7b8c) |
| 07 | Cántaro Chimú-Inca | Chimú | [Sketchfab](https://sketchfab.com/3d-models/cantaro-chimu-inca-237bcb7bb4fa4ee2b8c2aacd96408bbb) |
| 08 | Aríbalo de cerámica | Inca | [Sketchfab](https://sketchfab.com/3d-models/aribalo-de-ceramica-de-estilo-inca-77b586eed03140f18ab1f059da6c1b09) |

Se reemplazó la botella Paracas por la vasija Moche con jinete sobre una llama. La selección se basa en modelos identificados como descargables. Antes de incorporarlos a la web, se deberán verificar las condiciones de reutilización de cada pieza y conservar sus créditos correspondientes.

Repositorio de referencia: [Ministerio de Cultura del Perú en Sketchfab](https://sketchfab.com/MinisteriodeCulturaPeru/models).

## 4. Diseño visual seleccionado

El museo tendrá una arquitectura contemporánea de inspiración andina, con paredes y pisos de piedra en tonos cálidos, iluminación ambiental, reflectores para las piezas y elementos decorativos textiles.

- Las dos piezas de piedra de Chavín estarán sobre pedestales, con el Lanzón como pieza destacada al fondo.
- Las seis piezas de cerámica estarán presentadas en vitrinas de vidrio individuales sobre bases de piedra.
- El pasillo central permanecerá despejado para la exploración libre.
- Cada pieza contará con un espacio de identificación e información.

[Imagen conceptual seleccionada](https://chatgpt.com/library?file_id=libfile_eb085330765081919031bc7e452c9a9d&account_id=personal) (referencia del diseño original; se generó también una versión sin personaje para el modelado arquitectónico).

La imagen es una referencia conceptual, no una reconstrucción arqueológica exacta. Las dimensiones de las piezas se ajustarán a los modelos reales.

### 4.1 Salón actualizado

El salón definitivo es una **rotonda circular con óculo** y un vestíbulo de entrada (modelo `ancient stone temple 3d model.zip`, generado con Tripo). Las piezas pequeñas ya no van en vitrinas de vidrio: se exhiben sobre **cubos sólidos de piedra clara**.

- **Escala:** el modelo venía normalizado a 1 unidad; se llevó a escala real multiplicando por 18. Así la rotonda mide 12,2 m de diámetro interior, los muros 7,6 m de alto, la puerta 3,56 × 2,24 m y el óculo 4 m de diámetro.
- **Reconstrucción:** el modelo es un corte arquitectónico tipo "casa de muñecas". Le faltaban el muro y el techo del cuadrante sureste, así que se reconstruyeron un tramo de muro curvo y una losa de techo que deja libre el óculo.
- **Distribución:** el Lanzón está al centro, bajo el óculo, sobre un plinto de 1,5 × 1,5 × 0,45 m y mirando a la entrada. Las otras siete piezas forman un anillo de 4,3 m de radio, en orden cronológico de izquierda a derecha al entrar: Chavín, Nazca, Moche ×3, Chimú e Inca. Cada una mira al centro de la sala.
- **Pedestales:** los de cerámica miden 0,55 × 1,05 × 0,55 m. El de la Cabeza clava mide 0,62 × 0,85 × 1,15 m, con la espiga hacia el muro.

## 5. Escala real de las piezas

Los modelos de Sketchfab venían en escalas distintas: centímetros, milímetros, metros o arbitrarias. Cada pieza se llevó a una medida documentada o al rango típico de su tipo.

| Pieza | Medida usada | Fuente o criterio |
|---|---|---|
| Lanzón Monolítico | 4,54 m de alto | Altura citada habitualmente (~4,5 m; Smarthistory la describe como "over 15 feet tall") |
| Cabeza clava RN 3346 | 0,44 × 0,49 m de cabeza; 0,96 m con espiga | El modelo venía en cm; coincide con el inventario de cabezas clavas del Museo Nacional Chavín (tesis de González-Ramírez, UAB 2014: 54–82 cm de largo y unos 50 cm de alto) |
| Botella Nasca | 18 cm de alto | Rango de botellas Nasca en museos: 15–23 cm (Met, LACMA, MBAM, Brooklyn) |
| Botella silbadora de doble cuerpo | 20 cm de alto | Botellas silbadoras Moche con cabeza de loro: 15,7–20,3 cm (Lowe Art Museum, Mia) |
| Vasija antropomorfa (MNHN Chile) | 23,4 cm de alto | El modelo venía en mm; coincide con vasijas Moche de figura sentada (18–25 cm) |
| Vasija con jinete sobre llama (Bonn, inv. 4500) | 22 cm de alto | El escaneo venía en metros reales; pieza similar en Cornell: 22,2 cm |
| Cántaro Chimú-Inca | 23 cm de alto | Pieza análoga del Brooklyn Museum: 22,9 cm |
| Aríbalo Inca | 22 cm de alto | Rango típico de aríbalos en museos: 16–27 cm |

Ninguna de las piezas del Ministerio de Cultura publica sus medidas en Sketchfab. Si se consiguen las fichas de catálogo, basta con cambiar la medida en `herramientas/preparar_modelos_blender.py` y volver a ejecutarlo.

## 6. Estado actual

El museo ya está construido en **Unity 6000.5.9f1 (URP)**, en la carpeta `MuseoUnity/`, escena `Assets/Scenes/Museo.unity`. Se puede recorrer en tercera persona:

- **Controles:** WASD o flechas para caminar, Shift para correr, clic para capturar el ratón y girar la cámara, rueda para el zoom y Esc para liberar el ratón.
- **Rehacer la escena:** menú **Museo ▸ Construir escena**.
- **Preparar los modelos:** `herramientas/preparar_modelos_blender.py` (Blender 5.2) escala, orienta y exporta el salón y las piezas.
- **Créditos:** en `CREDITOS.md`. Siete piezas son CC BY (exigen citar al autor) y la vasija antropomorfa es CC0.

**Pendiente:**

- **Personaje:** el robot es provisional (CC0). Conviene reemplazarlo por un humanoide, por ejemplo de Kenney o Mixamo.
- **Publicación web:** falta instalar el módulo WebGL.
- **Identificación de piezas:** faltan las cédulas o carteles con nombre y cultura.
- **Inspección:** falta la vista para inspeccionar cada objeto.
