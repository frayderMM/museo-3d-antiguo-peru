# Museo 3D del Antiguo Perú

Museo virtual explorable en tercera persona, hecho en Unity y jugable en el navegador (WebGL). Una rotonda de piedra reúne ocho piezas arqueológicas escaneadas en 3D, de las culturas Chavín, Nasca, Moche, Chimú e Inca. Cada pieza se puede examinar de cerca junto a su ficha histórica.

**▶ Visitar el museo:** https://fraydermm.github.io/museo-3d-antiguo-peru/ (se recomienda una computadora; la primera carga baja unos 48 MB)

## Controles

| Acción | Tecla |
|---|---|
| Caminar / correr | WASD o flechas / Shift |
| Girar la cámara | Clic para capturar el ratón y moverlo (Esc lo libera) |
| Examinar una pieza | Acercarse, mirarla y pulsar **E** |
| En la inspección | Arrastrar para girar, rueda para acercar, **E** o **Esc** para volver |

## Estructura

- `MuseoUnity/`: proyecto de Unity 6 (6000.5.9f1, URP).
  - `Assets/Museo/Editor/MuseoConstructor.cs` genera la escena completa: menú **Museo ▸ Construir escena**.
  - `Assets/Museo/Editor/MuseoWeb.cs` compila para la web: menú **Museo ▸ Compilar para la web** (sale en `MuseoUnity/Build/Web`).
  - `Assets/Museo/Textos/fichas.json` contiene los textos de las fichas. Después de editarlos hay que reconstruir la escena.
- `herramientas/`: scripts de Blender y Python para preparar los modelos.
- `recursos/`: modelos originales.
- `Museo_Digital_Antiguo_Peru.md`: documento del proyecto (idea, colección, escalas y estado).
- `CREDITOS.md`: autores y licencias de los modelos, las fuentes y el personaje.

## Cómo abrirlo

1. Instala [Git LFS](https://git-lfs.com) antes de clonar. Los modelos, las texturas y las fuentes se guardan con LFS.
2. Abre `MuseoUnity/` con Unity 6000.5.9f1 y luego la escena `Assets/Scenes/Museo.unity`.
3. Para verlo en el navegador, compila con **Museo ▸ Compilar para la web**. El build queda en `MuseoUnity/Build/Web` y se copia también a `docs/`, que es la carpeta que publica GitHub Pages. Para actualizar el sitio basta con hacer commit y push. Localmente hay que servirlo con un servidor HTTP: no funciona abriendo el `index.html` directamente.

## Créditos

Siete piezas son del [Ministerio de Cultura del Perú](https://sketchfab.com/MinisteriodeCulturaPeru) y del Bonn Center for Digital Humanities (CC BY 4.0). Una es del Museo Nacional de Historia Natural de Chile (CC0). El detalle completo está en [CREDITOS.md](CREDITOS.md).
