# Editor V2 — motor cinematográfico de construcción A, C, E, I, K y T

## Decisión vigente — 19/10/2026

El creador rechaza la primera aproximación visual y exige reproducciones idénticas o casi de sus seis láminas. Su documento de ejecución amplía la entrega a un motor reutilizable, perfiles, validación y doce demostraciones reales. El sexto efecto se conserva como **T · Molde evanescente**: el documento lo denomina F, pero la elección directa y la sexta imagen dicen T. No cambia la aprobación previa de las miniaturas A de herramientas.

**Estado artístico de los seis efectos: PENDIENTE DE REVISIÓN VISUAL.** Compilar o superar pruebas técnicas no significa aceptación del creador. No integrar en `integration/master-current-20260918` sin autorización expresa.

| Código | Implementación | Identidad de la referencia |
|---|---|---|
| A | `LightEffect` | Anclajes, filamento direccional con núcleo marfil y halo dorado, guía translúcida, crecimiento material y sellado de coronación. El perímetro de una habitación se traza en orden. |
| C | `FloatingEffect` | Paneles rígidos suspendidos, anticipación acotada, trayectorias hacia la huella, desaceleración, encaje y acentos de contacto. Las separaciones de esquina se cierran. |
| E | `FoldEffect` | Giro rígido real desde bisagras en el suelo, despliegue hacia fuera, eje discontinuo y arcos de dirección. No es un escalado de altura. El giro máximo se limita según el espacio real disponible ante cada panel. |
| I | `StrataEffect` | Estratos volumétricos secuenciados, juntas temporales, barrido de luz y fusión continua. Cantidad, separación y solapamiento configurables. |
| K | `ZipperEffect` | Dientes geométricos y costura móvil, guía técnica únicamente en la parte pendiente, recorrido continuo por paredes/esquinas y último pulso. No es una textura desplazándose sobre una pared completa. |
| T | `MouldEffect` | Molde esmerilado con cierres de latón, dos frentes de materia con relieve espacial continuo, cierre central y retirada del molde. Sin humo pesado ni hileras de esferas desconectadas. |

## Contratos y recursos

El controlador `BistroBuilderConstructionEffects` consume `WallPose`, altura y espesor validados por el sistema canónico. `IEffect`/`Frame` y el registro por código separan secuenciación e implementación. Cada efecto vive en su propio archivo. La política común gestiona selección, anticipación, tiempo no escalado, interrupción, calidad y estado de los Renderer originales.

`CinematicEffects.asset` (`BistroBuilderConstructionEffectsConfiguration`) permite editar duraciones de muro/habitación, curvas, desfase entre esquinas, filamento HDR, estratos, separación, solapamiento, elevación, dientes, relieve y bloom. Las duraciones iniciales son 1,2–1,5 s. No hay precios, IDs de construcción ni datos de gameplay en este recurso.

Dos pools persistentes, para guía y confirmación, comparten materiales y geometrías. Los paneles, estratos, dientes y frentes orgánicos se escriben en un buffer opaco reutilizado por secuencia; los filamentos, nodos, anillos y acentos comparten otro buffer. Son actualizaciones geométricas acotadas mientras hay un efecto activo, con listas de capacidad conservada. La conversión de colores de material sRGB a datos lineales de vértice evita cambiar el tono al entregar el renderizado a la arquitectura real.

La revisión 5 elimina cálculos repetidos sin cambiar la forma: el frente orgánico comparte una retícula de muestras entre caras contiguas, convierte el color por volumen y transforma una única normal local por cara. Esta optimización responde al coste de CPU medido del molde de habitación en la revisión 4; los resultados anteriores se conservan para comparar.

Se heredan color, textura base, repetición, metalicidad y suavidad del material canónico. Las coordenadas métricas se conservan entre estratos y dientes. El objeto final mantiene también todos los mapas y propiedades propios de su material original.

Los shaders URP incluyen iluminación física, sombras y profundidad; se ha comprobado el recorrido Forward+ del proyecto. La microtextura de enlucido se prepara una sola vez y usa mipmaps. El cristal utiliza la textura opaca ya disponible y filtra el grano subpíxel. La guía K no se dibuja coplanar sobre el sólido, evitando z-fighting.

## Integración y autoridad

`BistroBuilderConstructionAuthoringRuntimeTool` conserva `ConstructionGesture`, snapping, validación, coordinador, historial y Finance. El documento cambia inmediatamente al confirmar; la animación no retrasa el comando. Sólo se ocultan temporalmente los Renderer de la proyección correspondiente, conservando sus estados originales, incluidos los deshabilitados. El tramo final entrega la imagen al Renderer canónico y elimina la geometría temporal. El resultado definitivo usa la malla y el material verdaderos, incluidos sus encuentros, en lugar de una copia de prueba.

Cancelar, deshacer, reconstruir la proyección, cambiar de herramienta, cerrar el taller, deshabilitar o destruir el presentador limpia sus temporales y restaura los estados originales. El pliegue consulta una instantánea de los límites visibles de mobiliario y arquitectura al iniciar el gesto. Su ángulo se reduce si no hay espacio para desplegar el panel; en contacto no se fuerza el giro a través de un obstáculo. Esta política es sólo visual y no decide la viabilidad del comando.

No se añaden colliders, obstáculos, reservas, trabajadores, registros de guardado ni transacciones financieras. Un gesto inválido mantiene el tratamiento de error anterior. Los huecos, puertas, ventanas, módulos y movimientos conservan su flujo anterior; estas seis secuencias se aplican a muros nuevos y habitaciones rectangulares. No se afirma cobertura de animación de topologías complejas con huecos.

## Revisión nativa y calidad

La build de revisión mantiene un selector nativo en Construir, pruebas de muro/habitación, interruptor, regreso a la cámara general y selección Optimizada/Ultra. Las pruebas del selector son representaciones sin compra ni creación de registros; los vídeos de aceptación se graban aparte desde gestos reales, con geometría canónica al final.

Optimizada conserva la geometría de las seis variantes, filamentos analíticos y un frente orgánico de 24 segmentos. Ultra añade bloom HDR contenido, más acentos y 36 segmentos orgánicos. El volumen de bloom es temporal y propio; no modifica el perfil compartido ni guarda cambios en la escena. La selección visual no es dato persistente de la partida.

La captura normal es 1920 × 1080; las inspecciones de 3840 × 2160 se renderizan desde Unity con factor 2. Se distinguen expresamente las capturas por fotogramas de los tiempos reales de juego. La cámara y luz de comparación se anotan en `conditions.txt`; la luz de revisión se restaura y no altera el proyecto. No se presenta una imagen generada como prueba del motor.

## Aceptación

Cada una de las doce combinaciones tiene estados separados de implementación, comprobaciones técnicas ejecutadas y aprobación artística. El objetivo de 60 FPS a 1080p requiere una medición del equipo disponible y de la misma escena base: no puede deducirse de compilar, de los vídeos codificados a 30 FPS ni de los tiempos de CPU del presentador. Los resultados, diferencias conocidas y pendientes se registran en el informe de esta revisión.

La entrega permanece aislada y no cierra globalmente Editor V2. La primera entrega funcional y sus métricas históricas se conservan como evidencia, sin convertirlas en aceptación de esta revisión.

La revisión 6 depura E con guía neutra y superficie plegada provisional en planta. Las otras cinco implementaciones y los shaders conservan sus fuentes de revisión 5; el manifiesto distingue la procedencia de sus demostraciones. La captura nativa específica de 1440p queda pendiente: en este equipo la resolución efectiva permaneció en 1920 × 1080. Se verifican por separado las inspecciones de 3840 × 2160.
