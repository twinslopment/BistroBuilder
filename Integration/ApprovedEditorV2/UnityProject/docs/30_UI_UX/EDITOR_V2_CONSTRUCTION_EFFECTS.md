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
| K / K2 | `ZipperEffect` + `LaminarRibbon` | K2 sustituye el frente de dientes de K por láminas volumétricas curvadas y biseladas, avance por longitud del perímetro y fusión en pared lisa. La referencia K original queda histórica. |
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

## Decisión K2 — 20/10/2026

El creador elige **K2 · Encaje laminar** entre las tres variantes conceptuales y pide código, animaciones y previsualización. La referencia seleccionada se conserva en `references/construction-k2-20261020/K2.png`. La reproducción nativa permanece pendiente de su revisión; la selección del concepto no aprueba automáticamente la build. K1/K3 no se implementan. Las implementaciones de A/C/E/I/T se conservan.

La revisión 9 mantiene el código estable K para historial del selector, configuración y verificadores, y presenta K2 en la interfaz. Un único frente viaja en metros por la cadena de poses canónicas, con la misma fase al cruzar una esquina. Los encuentros usan el mismo vector de inglete desde ambos tramos. No se altera la topología canónica.

Una franja activa de hasta 65 cm contiene 24 láminas, con 8 subdivisiones en Optimizada o 12 en Ultra y un pequeño bisel de cierre. La curvatura nominal alcanza 5,5 cm y se limita proporcionalmente a la franja en muros cortos. Las juntas de 8 mm sólo se abren dentro de esa franja y desaparecen al fundirse en el volumen trasero. La opción Movimiento reducido elimina la flexión lateral. La posición del frente incluye una pequeña onda por altura; no se escala la altura del muro.

Las láminas escriben en el buffer opaco existente y sus luces en el buffer de filamentos: no hay objetos, materiales ni colliders por lámina. Los buffers conservan capacidad. Al finalizar se restituye la malla y material canónicos. Cancelar, deshacer, cambiar de modo/efecto/calidad o deshabilitar restaura estados y corta sonido.

Un Foley breve de rozamiento fino y cierre mineral se sintetiza una vez al iniciar el presentador y se libera al destruirlo. Sus AudioSource respetan AudioListener.volume, que controla Opciones. No utiliza archivos externos, no modifica la escena ni crea estado de guardado. Los vídeos por fotogramas son silenciosos; el sonido se prueba en el ejecutable.

El selector incorpora Velocidad normal/lenta (0,35×), que cambia la duración de presentación sin modificar el momento del comando, costes ni historial. La entrada optativa `-bb-effects-k2-preview` abre Construir, selecciona K2 y lanza una demostración sin compra. El método `BistroBuilderConstructionEffectsBuild.RunK2` produce una build separada en `Builds/Windows/EditorV2_K2_Laminar_20261020`. No se integra en MASTER.

## K2 breve — decisión y revisión 10 — 20/10/2026

El creador autoriza convertir K2 en una respuesta breve y depurar su lectura: referencia de 750 ms por habitación, límite 650–900 ms según perímetro, respuesta inicial de 50 ms y sellado final de 120 ms dentro de ese total. Cocina/salón/baño no alteran los tiempos; sólo la geometría consumida por presentación. Un muro usa alrededor de 400 ms, limitado entre 340 y 460 ms según longitud. El recurso CinematicEffects conserva los valores, límites y referencias de tamaño. Los demás efectos mantienen sus duraciones.

La construcción recorre la longitud acumulada con una velocidad casi constante y una pequeña modulación configurable. No hay esperas añadidas en esquinas. La configuración separa duración de respuesta, ensamblaje y cierre. El Foley de cierre dura 105 ms y se dispara al comenzar el sellado; respeta cámara lenta y volumen general.

El frente tiene láminas con nariz redondeada en tres subdivisiones, franja nominal de 75 cm y flexión de 6,5 cm, limitada proporcionalmente en muros cortos. La oclusión de junta se añade localmente como sombreado de vértices y desaparece detrás del frente; no modifica materiales canónicos. Un único filamento une los puntos del frente, reduciendo la lectura de dientes rectangulares. Las coordenadas métricas de tapas y caras se mantienen separadas para evitar estirar la textura sobre la coronación.

Confirmación y previsualización tienen dimensiones independientes. Iniciar otro gesto no puede cambiar el alto/espesor de la animación anterior; el comando ya confirmado sigue siendo inmediato. Cancelar el gesto siguiente conserva el documento anterior. La presentación mantiene un único slot de confirmación: un nuevo comando puede terminar la representación anterior y entregar sus Renderer, sin bloquear la edición ni revertir el comando.

Build separada: `Builds/Windows/EditorV2_K2_Breve_20261020`, método `BistroBuilderConstructionEffectsBuild.RunK2Short`. La revisión 9 y sus medios quedan históricos. El creador aprueba el aspecto y ritmo de la revisión 10 el 20/10/2026 («ok, pues asi lo dejamos»). Se conserva esta versión sin cambios en código ni animación; esta aceptación se limita a K2 breve y no autoriza integración en MASTER ni aprueba los demás efectos. La página compara recortes temporales nativos de ambas, con las mismas cámara y luz, y trazados de tamaño similar con dimensiones registradas; no usa interpolación ni aceleración de fotogramas para simular el resultado.


## Acceso en el juego — 01/12/2026

La build acumulada de Tilos incluía los efectos, pero el presentador se instalaba
solo con los argumentos de las demos de construcción. El arranque normal
conserva Ivory y ahora inicializa el presentador al usar Construir. K2 breve se
activa automáticamente para Pared, Habitación y los separadores trazados como
pared. El botón **Efectos** de Construir abre el selector plegable con A, C, E,
I, K2 y T, las pruebas, el interruptor, la calidad y la velocidad. La calidad
inicial es Optimizada. El selector ofrece Ultra cuando el jugador la necesita.

Conservar los tiempos, los recursos de K2 revisión 10 y la misma geometría
confirmada. El efecto se ejecuta al concluir el trazado válido del borrador.
Colocar mobiliario sigue mostrando el proxy con elevación y asentamiento desde
la transacción existente. La envolvente K5 corresponde a la selección de muebles.
