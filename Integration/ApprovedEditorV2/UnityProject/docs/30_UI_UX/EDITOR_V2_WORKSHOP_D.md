# Editor V2 — D · Taller contextual

## Decisión del creador — 17/10/2026

El creador elige la propuesta D entre cinco alternativas y pide programarla con sus funciones conectadas. [Referencia aprobada](references/WORKSHOP_D_APPROVED_20261017.png). Sustituye la presentación de Construir/Paredes y Superficies; la ficha B de mobiliario conserva su contrato.

## Composición nativa

Un único panel lateral marfil/latón por modo, herramientas ilustradas mediante geometría vectorial, previsualización arquitectónica de 2048 × 1024 desde la revisión del 19/10 (1536 × 768 en la entrega inicial), secciones desplegables y presupuesto/Aplicar/Descartar fijos al pie. El scroll queda acotado dentro del marco y separado del pie. `BistroBuilderEditChromeSurface` declara la propiedad del estilo y evita la recoloración genérica; `BistroBuilderCustomScrollLayout` conserva el layout explícito. Se retira el inspector arquitectónico anterior para no superponer dos formularios.

Construir presenta Habitación, Pared, Módulo, Puerta, Ventana y Separador. Trazado modifica los parámetros reales de la herramienta; Seleccionar/Editar permite operar sobre la arquitectura existente. Altura/grosor/longitud de pared se validan; la longitud solo corresponde a módulos o paredes seleccionadas. Tipo de espacio usa las zonas publicadas. Ajustes utiliza el snapping de construcción y su paso; Girar usa la operación existente de arquitectura. Copiar, eliminar e invertir/desplazar aberturas mantienen sus comandos canónicos.

Pared y Habitación admiten arrastre y la interacción de dos clics. El umbral de ocho píxeles distingue el arrastre de un clic; una confirmación completa sigue siendo una acción de historial. No cambia el arrastre de paredes/uniones existentes. La altura de mobiliario continúa bloqueada por D-042.

La cabecera editorial usa grafito con un borde inferior difuminado sobre el local. «Modo Edición» lleva el compás aprobado y los mandos de la cabecera responden al cursor y al foco con un realce en latón. Los iconos de Taller de diseño son un muestrario para Catálogo, una pieza entre guías para Inspector y un foco orientable para Iluminación.

## Superficies y destinos

La biblioteca publicada contiene veinte acabados: cuatro por cada destino Suelos, Paredes, Techos, Zócalos y Exterior. Cada entrada tiene ID, roles compatibles, material real, muestra y descripción. El precio procede de la tabla canónica de Finance. Se conservan las tarifas anteriores y se añaden tarifas provisionales para el nuevo contenido; los zócalos usan metro lineal y los demás destinos metro cuadrado. Las muestras no constituyen una tarifa separada de la UI.

Los destinos proceden de las habitaciones reales y del perímetro inmutable del local. El acabado base puede elegirse sin dibujar otra habitación. Las habitaciones con acabado propio conservan su prioridad sobre el acabado base; los planos se separan milímetros para impedir parpadeo por coplanaridad. Exterior utiliza las caras externas de la fachada del local, no las caras internas de una habitación. El techo se representa hacia abajo para mantener despejada la cámara superior.

La medición compartida usa la geometría de las paredes y la unión de sus aberturas. Las caras verticales conservan el hueco de puertas y ventanas. Los zócalos miden las franjas realmente disponibles, incluyendo la discontinuidad de pasos. El contexto inmutable del perímetro se transmite de su proveedor a la sesión, cotización y proyecciones; no se guarda/cobra como paredes construidas por el jugador.

Los revestimientos y zócalos de los tabiques unidos al perímetro siguen el redondeo de la geometría estructural, con continuidad de altura en la moldura. La proyección del acabado de fachada se prolonga en las caras del tabique, y el acabado propio de una estancia conserva su prioridad. [Unión estructural aprobada](../20_GAME_SYSTEMS/CONSTRUCTION_AUTHORING.md#encuentro-estructural-con-el-perímetro--d-050).

Desde el 10/12/2026, las partidas nuevas de Ivory incluyen caliza mate color avena y estuco marfil con arrimadero salvia. Los dos acabados iniciales se guardan en el documento del local. La barra curva de demostración y sus cuatro taburetes se retiran de la preparación inicial.

## Borrador, dinero e historial

Elegir una muestra prepara una representación temporal y cotiza la propuesta completa sin mover dinero ni añadir historial. Preparar acabado en Destino incorpora el ID al Draft mediante `BistroBuilderApplySurfaceFinishCommand`, permitiendo acumular varios destinos. Aplicar incorpora el candidato actual y confirma la reforma a través del coordinador transaccional y Finance existentes. Descartar restaura la baseline y retira el candidato hasta otra selección explícita. El presupuesto incluye la reforma actual y contempla si una superficie se añade, modifica o vuelve a su acabado de baseline.

La proyección del borrador sigue los eventos del documento e historial global. Deshacer/Rehacer actualizan los materiales reales y el estado de selección de la ficha; una previsualización antigua no puede tapar el resultado de Deshacer. Las proyecciones no añaden colliders, sujetos BBSIS ni datos de Navigation. Cambiar de modo retira el candidato y mantiene solamente el Draft real hasta Aplicar/Descartar.

## Persistencia y representación

Los acabados usan los registros de superficies del documento arquitectónico y su proveedor de guardado existente. No hay otro formato de partida. La carga valida IDs publicados, compatibilidad de destino, identidad y geometría finita antes de reconstruir. Los materiales y muestras se resuelven por ID; no se serializan objetos Unity ni se modifican materiales originales.

La ilustración de la herramienta se renderiza con geometría y materiales reales en un contexto aislado; conserva luces/ambiente y mantiene una caché acotada. Es una viñeta de presentación del tipo/material, no una segunda escena de gameplay ni un sustituto del documento arquitectónico.

[Pruebas y capturas de Windows](../40_TESTING/EDITOR_V2_WORKSHOP_D_20261017.md).

## Revisión de nitidez — 19/10/2026

El creador confirma que la fluidez ya permite jugar y pide corregir el naranja dentado, el límite entre suelo y fondo negro y los iconos básicos/desformateados. Los controles del taller pasan a una superficie analítica compartida de cuatro vértices: borde redondeado con antialias, ribete de latón y degradado marfil/dorado calculados por píxel. Se conservan los estados de selección, desactivado, hover y pulsación y el enmascarado de la UI. Los campos numéricos, desplegables y scrollbar usan esa misma superficie; no se añade trabajo continuo de reconstrucción de geometría.

Los diez símbolos de Construir y Superficies se redibujan como miniaturas arquitectónicas vectoriales con perspectiva, materiales y escala coherentes. El contenedor es cuadrado y cada título ocupa una fila centrada independiente. Módulo y Habitación tienen siluetas distintas; los cinco destinos de Superficies mantienen sus identidades.

La fotografía sustituye el borde visible de una plataforma finita por un suelo continuo y un ambiente cálido neutro. Las 26 vistas estándar se preparan a 4096 × 2048 con MSAA 4× y se publican a 2048 × 1024 con mipmaps y compresión BC7 para Windows. El coste de esa preparación corresponde a la autoría/build. Las medidas personalizadas conservan el render bajo demanda a 2048 × 1024 y la caché acotada; el uso normal carga las vistas publicadas.

[Evidencia nativa, rendimiento y límites de esta revisión](../40_TESTING/EDITOR_V2_WORKSHOP_POLISH_20261019.md). No cambia las autoridades de construcción, Finance, historial ni guardado, ni declara el cierre global de Editor V2.

## Arte A aprobado — 19/10/2026

El creador rechaza los símbolos básicos de Construir y elige A · Miniaturas 3D entre cuatro propuestas. La imagen A original pasa a ser la fuente gráfica vinculante de las seis herramientas: Habitación, Pared, Módulo, Puerta, Ventana y Separador. Se conserva sin modificar su RGB, sus materiales, siluetas, sombras, marcos y títulos. Las coordenadas de publicación y la proporción de la barra proceden de esa imagen, no de nuevas ilustraciones aproximadas. Los iconos anteriores y sus textos/marcos adicionales dejan de renderizarse en esa fila. Esta aprobación corresponde a Construir; los cinco destinos de Superficies conservan su presentación vigente.

Cada casilla es un Button nativo independiente conectado al ID y comando existentes. Se utiliza un atlas compartido y cuatro vértices por botón, sin cámaras ni modelos 3D de iconos en ejecución. Una máscara separada cambia el fondo marfil/dorado según la herramienta real, preservando la miniatura. El documento de autoría contiene la referencia, sus coordenadas y perfiles de fondo; no duplica estado de construcción ni reglas de juego. Las etiquetas semánticas se mantienen asociadas a los controles, y las etiquetas visibles pertenecen al arte aprobado en español.

La barra conserva su proporción original al adaptarse al panel. El contenido inferior continúa dentro del ScrollRect y el presupuesto/Aplicar/Descartar permanecen fijos. El lanzador de revisión activa explícitamente Pared después de sincronizar la autoridad del editor, para mostrar el mismo estado dorado de la referencia sin falsear la selección.

[Comparación de píxeles, pruebas y capturas reales](../40_TESTING/EDITOR_V2_WORKSHOP_A_20261019.md).


## Efectos opcionales de construcción — 19/10/2026

Se añade una revisión nativa para comparar A, C, E, I, K y T, conservando las miniaturas A del taller y la autoridad de construcción. [Contrato y manejo](EDITOR_V2_CONSTRUCTION_EFFECTS.md). La validación de esta revisión está en [la aceptación de efectos](../40_TESTING/EDITOR_V2_CONSTRUCTION_EFFECTS_20261019.md).

## Edición contextual de cocina y baños

Pulsar el suelo o la cara de una pared abre el contexto de la habitación.
**Objetos** filtra el catálogo compatible y conserva las herramientas de
selección, movimiento y retirada habituales. **Superficies** abre el taller
con la habitación como destino. Sus muestras se filtran por uso, también
al validar vistas previas y al preparar un acabado. El suelo y las paredes
de cocina y baño tienen opciones propias. Las partidas anteriores conservan
los acabados que ya se habían aplicado.
