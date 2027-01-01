# Bistro Builder — roadmap vivo

**Corte documental:** 12/09/2026. `CERRADO` significa cierre dentro del alcance declarado; una regresión posterior puede abrir hardening sin invalidar todo el diseño.

| Área | Estado canónico | Nota |
|---|---|---|
| 365B/C/D Seating, snapping e indicadores | CERRADO | PASS |
| 366/366B Save/Load estructura + `game.general` | CERRADO | PASS |
| 367A–F Carta, comandas, preparación, consumo, compartidos/pases | CERRADO | PASS en su alcance |
| 2.2 Inventario/Almacén V1 | CERRADO | FEFO, lotes, recepciones, mínimos/previsión, UI |
| 2.3 Proveedores V1 | CERRADO | catálogo de 30 proveedores y 224 ofertas, mercado, pedidos, storage y compra Inteligente |
| 3 Economía y Finanzas | CERRADO | cierre formal 28/08/2026 |
| 4 Personal | CERRADO | arquitectura laboral separada de agentes operativos |
| 5 Horarios y Turnos | CERRADO | cierre posterior prevalece sobre auditorías antiguas pendientes |
| 6 Reservas | CERRADO | capacidad, disponibilidad, servicio, persistencia, UI, Queen |
| 7 Marketing / 8 Reputación / 9 Progresión | CERRADO V1 | rama consolidada 7–9 |
| 10 Clientes / 11 Comandas / 12 Cocina / 13 Camareros avanzados | CERRADO V1 | ramas específicas integradas/hardened |
| 14 Entrada, Sala y Barra | CERRADO V1 | espera virtual general; barra con espera física |
| 15 Fin de servicio/día | CERRADO V1 | rama específica |
| 16 Nueva partida/apertura | CERRADO V1 + hardening | existe V2 de apertura |
| 17 Navegación V1 | CERRADO V1 + hardening | Crowd Flow transversal continúa integración/regresiones |
| 18 Modo Edición/Construcción | CORE V1 CERRADO; EDITOR V2 B0 PASS; GATE A4A→SAVIC PASS; B1 PASS; B2 PASS; B3 PASS | Selección común validada 28/28 y consumida por la barra de edición; regresiones B2/Core/Scene/Lifecycle/Queen PASS; B4 Undo/Redo global desbloqueado |
| 21A UI/UX definitiva | EN DESARROLLO | diseño vinculante y rama propia; cierre aún no ratificado |

## Sistemas transversales
- **BBSIS v1:** COMPLETO, VALIDADO Y CERRADO; hardening solo ante regresión real.
- **Interaction & Reservation v1:** IMPLEMENTADO, VALIDADO Y CERRADO; auditoría destructiva futura antes de vertical slice/beta.
- **Character & Interaction Animation v1:** INTEGRADO, VALIDADO Y SUBIDO; futuras ampliaciones son V2/hardening.
- **Animation V2 — gestos de camarero BB Anim Studio (30/11/2026):** 11 gestos aprobados por camarero (MeshyWaitress y MeshyWaiter_ServiceRig) añadidos como clips y Motion Recipes `waiter.bbas.*`; instalados, validados y conectados a la presentación de servicio; cada build los instala/conecta/valida automáticamente (preproceso).
- **Navigation & Crowd Flow:** contratos de autoridad fijados; implementación/hardening activo sin duplicar BBSIS ni Animation.
- **BBPLFS:** desarrollo activo en `feature/bbplfs-v1`.
- **Climate & Weather:** implementación V1 existente; cierre final pendiente de validación/ratificación.
- **BB Furniture Finishes & Variants Authoring System (BBFFVAS):** IMPLEMENTACIÓN TÉCNICA V1 ACTIVA; núcleo, autoría, Acabado Automático, miniaturas, publicación, runtime binding e importación Smart Assets/Asset Studio BB validados en Unity 6000.3.19f1. Integración en producción pendiente.

## Integración actual

La versión `0.28.70` (30/12/2026) da a cada visita un ritmo creíble: se come más tiempo, la mesa se sirve junta y la paciencia del cliente se mide en segundos reales (D-054). [Contrato de servicio](../20_GAME_SYSTEMS/SERVICE_SYSTEMS.md).

La versión `0.28.68` (29/12/2026) liga los puestos de cocina a los muebles instalados y evita que los clientes se queden parados en la entrada. [Contrato de servicio](../20_GAME_SYSTEMS/SERVICE_SYSTEMS.md).

El 29/12/2026 se integra el servicio de camareros con gestos naturales y vajilla real: carta, comanda en tableta, pase, servicio, agua, vino, cuenta, cobro y limpieza, además del nuevo andar y del orden en el pase. Cada comensal recibe un plato y una bebida (D-053). Quedan roces breves de piernas y antebrazos con las sillas al llegar a la mesa. [Contrato de servicio](../20_GAME_SYSTEMS/SERVICE_SYSTEMS.md).

La versión `0.28.63` (29/12/2026) pone al cocinero a trabajar en los puestos reales de la cocina, resuelve las comandas sin existencias y avisa al jugador cuando la despensa está vacía (D-052). [Contrato de servicio](../20_GAME_SYSTEMS/SERVICE_SYSTEMS.md).

La versión `0.28.61` (24/12/2026) incorpora el marmitón: puesto contratable en Personal, turnos, nómina y requisito de apertura. En servicio lava la vajilla de cada mesa limpiada, con prioridad del lavavajillas sobre el fregadero. El catálogo de Cocina añade el lavavajillas y un fregadero de una pila, y el fregadero doble existente admite el lavado. [Contrato de servicio](../20_GAME_SYSTEMS/SERVICE_SYSTEMS.md).

La revisión `0.28.23-tilos-clima.20261130` añade impactos y salpicaduras sobre el asfalto del Barrio de los Tilos, charcos con reflejo planar y deformación de mallas de hojas y toldos durante las ráfagas. Los efectos consumen el clima canónico. Evidencia en `output/TilosClima`.

La build `0.28.22-tilos-materiales.20261127` vuelve al Barrio de los Tilos con materiales fotográficos en fachadas, cubiertas, aceras, asfalto, madera y vegetación. Los mapas PBR aportan relieve y variación de rugosidad. Los árboles se representan con hojas recortadas y los cristales y metales usan reflejos HDR. Evidencia en `output/TilosMateriales`.

La escena de trabajo `Assets/Scenes/Prototype_Restaurant.unity` referencia el prefab del Barrio de los Tilos como objeto raíz para poder inspeccionarlo en Unity. La escena de revisión seleccionada para compilar carga el mismo prefab al iniciar. Ambas rutas comparten materiales, geometría y control de las farolas.

La build `0.28.21-oviedo.20261127` incorpora una recreación del tramo de Miguel Ángel Blanco visto desde Manuel Cueto Guisasola. La geometría reproduce la composición de la panorámica de junio de 2025, con ladrillo visto, balcones retranqueados, comercios, plaza pavimentada y farolas de dos brazos controladas por el reloj. Evidencia en `output/OviedoMiguelAngelBlanco`. [Street View](https://www.google.com/maps/@43.3636084,-5.8644033,3a,60y,352.24h,92.61t/data=!3m6!1e1!3m4!1sxklcs1UTGhhbN8sQCekiMQ!2e0!7i16384!8i8192).

La build `0.28.20-barrio-detalle.20261127` revisa el entorno del Barrio de los Tilos. Las 13 viviendas combinan cubiertas inclinadas, mansardas y terrazas. La revisión mejora el detalle de fachadas, pavimentos, vehículos y jardines y añade suavizado de bordes a la cámara. El reloj de la partida gobierna las 32 farolas. Evidencia en `output/BarrioDeLosTilosDetalle`.

La build `0.28.18-catalogo.20261126` incorpora las 24 altas restantes y actualiza aceitunas aliñadas, fabada asturiana y tarta de queso conservando sus identificadores. Carta reúne 57 fichas únicas. El recorrido pasó 56 comprobaciones de nombres, identificadores, recetas, fotos, compra de ingredientes y compatibilidad. En una copia de la partida anterior conservó la carta original y sus precios, añadió las nuevas fichas, sirvió tres comandas y recuperó la carta ampliada al cargar. Evidencia en `output/Carta57/Catalogo`.

La build `0.28.17-carta.20261125` publica la segunda tanda del Catálogo Maestro y lleva Carta a 33 fichas. El recorrido del 26/11 pasó 51 comprobaciones. Parte del cierre de una partida de la versión anterior, añade ocho platos desde Carta, aprovecha la merluza disponible y recibe un pedido por 113,30 €. Los dos servicios cierran con ocho comandas por 165,80 €. Se recuperan Carta, Caja, existencias y recepción al cargar. Evidencia en `output/Tanda2/Carta2`.

La build `0.28.16-ciclo.20261125` integra la nómina de sala y cocina y la primera tanda de ocho platos del Catálogo Maestro. El recorrido de tres días comprueba una compra, la recepción física, la rotación del personal, el servicio de la tanda, los cierres y el guardado. La revisión de compatibilidad carga una copia de una partida de la build anterior y verifica las ofertas añadidas. Los informes y guardados de prueba se conservan en `output/Ciclo`.

La verificación detectó un cruce entre el puesto de horno y la pared norte, un rechazo al cargar una partida con otra plantilla y un bloqueo al cambiar de turno con el punto de servicio de una mesa ocupado. Los puestos de horno se trasladaron a la fila interior. Las referencias de la sesión se validan contra la plantilla restaurada. Cuando el punto habitual está ocupado, el camarero busca otro lado libre al que pueda llegar para atender la mesa.

La build pasó 55 comprobaciones del ciclo y 10 de compatibilidad. El recorrido liquidó ocho comandas por 156,20 €, un pedido con tres ingredientes por 46,95 € y tres nóminas de 186,03 €, 194,00 € y 186,03 €. La carga recuperó los tres cierres, las existencias, la reputación y los cargos únicos.

La build anterior `0.28.15-integrada.20261125` reunió el Editor V2, los diez bloques del Modo Juego y las revisiones de Carta, servicio y Personal. Sus recorridos de servicio y Horarios se conservan en `output/Integrada`.

Horarios y Personal están sincronizados en la apertura del modo normal. El segundo día permite editar el turno durante la preparación y exige cobertura en sala y cocina. El recorrido de revisión comprueba turnos vacíos e incompletos, el guardado y la carga con un turno diferente al día anterior, y la asignación de esos empleados durante la primera comanda del nuevo día. [Contrato de gestión](../20_GAME_SYSTEMS/MANAGEMENT_SYSTEMS.md).

La build aprobada local incorpora la regla de arroces y fideuá para 2–6 comensales y recupera el emplatado con tres plazas funcionales. La revisión de servicio aprobó 34 comprobaciones, desde el arranque normal hasta el cierre de cinco comandas con 136,50 € de ingresos. Se verificaron preparación, consumo, cobro y gasto de ingredientes. El fallo inicial de emplatado combinaba una plaza en conflicto con la pared norte y un permiso cancelado que impedía repetir la solicitud. La corrección reubica el puesto y permite solicitar de nuevo una plaza liberada. [Sistema de servicio](../20_GAME_SYSTEMS/SERVICE_SYSTEMS.md).

`playtest/all-current-20260912` contiene trabajo posterior a `integration/chat-final-20260911` y, al crear esta documentación, tenía conflictos de merge sin resolver. Esta rama documental se aisló deliberadamente para no tocar esa integración.

## Actualización 24/09/2026 — Nueva partida
Diseño marfil clásico de tres opciones aprobado y maqueta interactiva incorporada en integration/master-current-20260918. Pantalla nativa integrada con tres preparaciones, creación/carga y menú de retorno; no cambia el cierre funcional del servicio de apertura. Fuente: [Nueva partida](../30_UI_UX/NEW_GAME_APPROVED.md).

## Actualización UI — 25/09/2026
Barra superior del modo normal adaptada a la preview V3 en la rama codex/topbar-responsive-approved: composición nativa compacta, iconos originales independientes y hover. 66 comprobaciones PASS en siete resoluciones (800×600 a 3840×2160, incluido ultrawide). Candidata a revisión visual del usuario antes de integrar.

## Revisión visual UI — 26/09/2026
La revisión del usuario detectó nitidez insuficiente en la build por preferencias antiguas de resolución (1280×720 ampliado a pantalla completa). Corregido el arranque y la transición a pantalla completa para solicitar píxeles nativos; retirado también el dock antiguo superpuesto. Regresión responsive: 67 comprobaciones PASS. La revisión visual final sigue pendiente antes de integrar.

## Revisión UI — 28/09/2026
Ampliado el área útil de los iconos sin aumentar la barra, mejorado el filtrado al reducirlos y reforzado el texto. Hover y pulsación responden desde su evento, con asentamiento de 90 ms. 77 comprobaciones PASS; pendiente de conformidad visual del usuario e integración.

## Revisión UI — 29/09/2026
La candidata `codex/topbar-responsive-approved` incorpora `f86f97da` de `integration/master-current-20260918` para conservar las secciones actuales de edición, las miniaturas y las correcciones de paredes. Se corrigen solapamientos, selectores sin texto, contraste de Reputación y duplicación de acciones iniciales. La integración de esta candidata continúa pendiente de conformidad visual; no se declara cerrado 21A. [Evidencia y alcance](../40_TESTING/UI_VIDEO_AUDIT_2026-09-29.md).
## Integración UI autorizada — 29/09/2026
El usuario aprueba subir las correcciones de `9b70eafc` a `integration/master-current-20260918`. Se integra con el cambio remoto `702b7175` de Universal Preview V2 conservando ambos trabajos. El recorrido de UI combinado mantiene 305 comprobaciones PASS. Esto sustituye el estado pendiente de aprobación de la candidata; no declara cerrado el conjunto de 21A.

## Plan Editor V2 — 05/10/2026
Se aprueba el plan maestro de evolución del Modo Edición sin reescritura total. La implementación queda secuenciada por gates: primero B0 (baseline/protección), después cierre de la conexión Assets4All → SAVIC y, una vez superado ese gate, B1–B16 de Editor V2. BBSIS, Navigation, Finance, Save/Load, SAVIC, Placement, Construction Authoring, cámara 369 y Universal Preview conservan sus autoridades; Editor V2 añadirá coordinación común sin duplicarlas. Fuente: [Editor V2 Master Plan](../20_GAME_SYSTEMS/EDITOR_V2_MASTER_PLAN.md).

## Editor V2 B3 - 06/10/2026
B3 Selección común queda cerrado en PASS. Furniture, Construction y Surfaces proyectan su selección especializada a un contrato común con identidad, tipo y capacidades; la barra de edición usa ese contrato para habilitar acciones sin duplicar autoridades. Gate B3 28/28; regresiones B2 22/22, Core 84/84, Scene 77/77, Lifecycle 20/20 y Queen exit 0. B4 Undo/Redo global queda desbloqueado. Fuente: [Editor V2 B3 Selección común](../40_TESTING/EDITOR_V2_B3_COMMON_SELECTION_20261006.md).

## Editor V2 — Galería Viva nativa — 10/10/2026

Implementado el catálogo nativo a partir de la referencia detallada del usuario, con búsqueda, categorías, favoritos, recientes, ámbito, precios y ordenación reales sobre B9. Se desactivan los renderizadores anteriores del catálogo y el diagnóstico IMGUI provisional. B8/B10 y colocación provisional conservan sus autoridades. Validación nativa: 61 comprobaciones PASS; B9: 42/42 con 10.000 definiciones; capturas GPU en 1920 × 1080 y 1280 × 720 y build Windows independiente. La aprobación visual del conjunto y los productos fotografiados de la maqueta continúan pendientes. [Evidencia y alcance](../40_TESTING/EDITOR_V2_GALERIA_VIVA_NATIVE_20261010.md).
## Editor V2 — revisión gráfica R2 — 11/10/2026

La entrega visual del 10/10 queda rechazada por el usuario. R2 corrige medidas, marcos anidados, herramientas inferiores cortadas y coexistencia de inspectores B8/arquitectura. Ficha nativa compartida, acciones iniciales en menú V2, tipografía SDF y filtros canónicos; 106 comprobaciones Play Mode PASS. Vista de revisión HTML/CSS/JavaScript con controles funcionales y capturas completas en 4K. No se declara identidad visual por píxel ni se publican las ocho mesas de la imagen en el catálogo real; escena 3D y aceptación gráfica siguen pendientes. Trabajo aislado sin integración a principal. [Evidencia R2](../40_TESTING/EDITOR_V2_REFERENCE_R2_20261011.md).

## Editor V2 — R3 y pantalla completa — 11/10/2026

Disponible una nueva revisión separada con resolución nativa a pantalla completa, F11, catálogo medido desde la referencia completa, marcos sin restos de texto dibujado, fuentes SDF y selección de tarjetas coherente con B8. 106 comprobaciones nativas y 16 de navegador PASS; prueba GPU de pantalla completa y vuelta a ventana. R3 no cierra la igualdad visual ni sustituye los modelos del prototipo por los de la ilustración. [Evidencia R3](../40_TESTING/EDITOR_V2_REFERENCE_R3_20261011.md).


## Editor V2 — R4 Windows nativo — 12/10/2026

Destino de ejecución aclarado: EXE Unity de Windows; la revisión HTML es únicamente un banco de comparación. R4 incorpora medidas, iconos vectoriales SDF, pie sin divisores añadidos, tarjeta crema, corrección del recorte de precios y ficha ornamental en la interfaz nativa. 134 comprobaciones Play Mode y regresión B9 42/42 PASS; build sin errores (13 advertencias), capturas GPU, arranque directo y pantalla completa nativa 1920 × 1080. Igualdad visual absoluta y contenido artístico de la referencia siguen abiertos; rama sin integrar. [Evidencia R4 Windows](../40_TESTING/EDITOR_V2_REFERENCE_R4_WINDOWS_20261012.md).


## Editor V2 — R5: barra inferior compacta — 12/10/2026

Petición gráfica del usuario aplicada al EXE nativo: pie de 85 unidades, unido al borde inferior y al ancho de pantalla, papel opaco bajo las leyendas, títulos de 16 y botones de 54. 147 comprobaciones Play Mode PASS; build sin errores (13 advertencias), capturas reales GPU, pantalla completa 1920 × 1080 y regreso a ventana verificados. R4 se conserva como historia y la rama permanece sin integrar. [Evidencia R5 Windows](../40_TESTING/EDITOR_V2_FOOTER_R5_WINDOWS_20261012.md).


## Editor V2 — R6: cabecera y selector de luz — 12/10/2026

Petición gráfica aplicada al EXE nativo: cabecera al borde superior/ancho completo, papel opaco con marco encima y logo contenido. Corregido el enlace a la etiqueta de Día/Atardecer/Noche que antes sobrescribía el glifo del sol. 184 comprobaciones Play Mode PASS; build sin errores (13 advertencias), capturas reales de los tres presets y regreso a Día en 1920 × 1080, tamaños de ventana y retorno desde pantalla completa verificados. Se conserva el pie R5. Rama sin integrar. [Evidencia R6 Windows](../40_TESTING/EDITOR_V2_HEADER_R6_WINDOWS_20261012.md).


## Editor V2 — R7: botones de barra inferior — 13/10/2026

Mejora solicitada de los once botones: relieve fino, alineación común y estados de hover/pulsación/selección. Eliminar utiliza burdeos y una nueva papelera SDF, con estado desactivado legible y diferenciado. Se conserva la autoridad de disponibilidad/acciones y la geometría de las barras R5/R6. 293 comprobaciones Play Mode PASS; build Windows sin errores (13 advertencias), capturas GPU de los estados y fullscreen físico 1920 × 1080. Rama sin integrar. [Evidencia R7 Windows](../40_TESTING/EDITOR_V2_TOOLBAR_R7_WINDOWS_20261013.md).


## Editor V2 — R8: paneles, edición de ficha y scroll de Asientos — 13/10/2026

Título Catálogo, doce iconos SDF originales con relieve, fuentes aprobadas y etiquetas uniformes. Ficha centrada con centímetros, proporciones, presets y XYZ activos sobre creación/placement/BBSIS/historial/guardado canónicos. La nueva corrección de Asientos añade tarjetas uniformes, nombres multilínea, precios visibles, viewport dentro del marco y scroll de latón. 381 comprobaciones Play Mode PASS; regresión espacial PASS y B8 75/75 PASS; build Windows sin errores y revisión de capturas reales, fullscreen físico 1920 × 1080 con F11. EXE R8 separado; la rama sigue sin integrar y no se certifica igualdad absoluta de la referencia. [Evidencia R8](../40_TESTING/EDITOR_V2_PANELS_R8_WINDOWS_20261013.md).


## Editor V2 — R9: fotografía de sillas — 13/10/2026

Mejora solicitada tras aceptar el formato R8: cámara elevada, asiento visible, encuadre uniforme y seis miniaturas reales 1024 × 1024 centradas. Evolución del generador canónico SAVIC, GUID/prefabs/materiales preservados y reparación demostrada de la ficha Roja enlazada a otra silla. 56 comprobaciones de render y 393 de UI Play Mode PASS; build Windows sin errores y captura GPU de seis fichas, scroll, 1280 × 720 y fullscreen. Entrega EXE R9 independiente; rama sin integrar. [Evidencia R9](../40_TESTING/EDITOR_V2_CHAIR_PHOTOS_R9_WINDOWS_20261013.md).


## Proyecto conjunto Editor V2 + SAVIC — 2026-10-14

La ruta de revisión viva es `C:\Users\mruperez\ProyectoBB\BB_EditorV2_SAVIC`, un enlace al worktree `editor-v2-galeria-fiel/BistroBuilder` de `codex/editor-v2-galeria-viva`. Integra R9 y el receptor Assets4All–SAVIC mediante un delta contrastado y respaldado; ambos chats deben continuar sus cambios sobre este mismo worktree. La evidencia R9 independiente se conserva. MASTER continúa siendo `integration/master-current-20260918`.

Instrucciones para el usuario: [Proyecto unificado](../PROYECTO_UNIFICADO_EDITOR_V2_SAVIC.md). Evidencia conjunta: [Validación](../40_TESTING/EDITOR_V2_SAVIC_UNIFIED_20261014.md).


## Acabados estilizados en Editor V2 + SAVIC — 14/10/2026

Primer lote de 14 prefabs revestidos y tres prototipos eliminados definitivamente por decisión del creador. Catálogo de 28 artículos sin resolución legacy de los tres IDs. Miniaturas reales y protección SAVIC; escena de muestra recompuesta con diez mesas reales y las 28 sillas en plazas canónicas, sin modificar las reglas BBSIS. Lote validado; cierre general BBFFVAS sigue pendiente. [Galería](../30_UI_UX/STYLIZED_ASSETS_20261014.md) · [Validación](../40_TESTING/STYLIZED_ASSETS_20261014.md).

## Miniaturas y selector de luz — 15/10/2026

Revisión solicitada para el proyecto conjunto: fondo cálido de estudio, marco fino y sombra en las miniaturas; imágenes, nombres y precios centrados en tarjetas; sol, puesta de sol y luna distintos con etiquetas centradas. 528 comprobaciones Play Mode PASS, build Windows sin errores y capturas reales GPU en fullscreen 1920 × 1080. Nueva entrega `EditorV2_PreviewPolish_20261015`, con la anterior conservada. Valoración visual del usuario pendiente; sin publicación ni cierre global del Editor V2. [Paneles y evidencia](../40_TESTING/EDITOR_V2_PANELS_R8_WINDOWS_20261013.md#revisión-15102026--miniaturas-cálidas-y-tarjetas-centradas) · [Selector de luz](../40_TESTING/EDITOR_V2_HEADER_R6_WINDOWS_20261012.md#ampliación-15102026--iconos-distintos-por-iluminación).

## Catálogo editorial — 15/10/2026

Diseño de la segunda tarjeta aprobado y adaptado al catálogo nativo: imagen mayor, papel marfil limpio, serif centrada, precio destacado y favorito discreto; cuatro columnas y acciones B9 existentes. Filas de 164 ajustadas a la métrica real del título. 546 comprobaciones Play Mode PASS, build Windows sin errores y previsualización GPU fullscreen 1920 × 1080. Nueva entrega `EditorV2_EditorialCatalog_20261015`; valoración visual pendiente y sin publicación. [Evidencia y alcance](../40_TESTING/EDITOR_V2_PANELS_R8_WINDOWS_20261013.md#catálogo-editorial-aprobado--15102026).

## Muebles con ambiente de restaurante — 15/10/2026

La tarjeta editorial usa un fondo común de restaurante para todas las categorías de mobiliario. B9 excluye Structural solo en el catálogo nativo; construcción conserva sus talleres. 604 comprobaciones Play Mode PASS, build Windows sin errores y capturas GPU de siete familias de muebles reales. Previsualización y nueva build `EditorV2_RestaurantCatalog_20261015_R2`; sin publicación y pendiente de valoración visual. [Alcance y evidencia](../40_TESTING/EDITOR_V2_PANELS_R8_WINDOWS_20261013.md#mobiliario-con-fondo-de-restaurante--15102026).

## Catálogo con apoyo físico — 15/10/2026

Sustituye la composición fotográfica rechazada por el usuario: 28 muebles fotografiados junto con suelo y entorno 3D, sombras reales y cámara coherente. Desaparecen los fondos grises de los armarios. SAVIC y el catálogo comparten la autoridad de generación. 64 comprobaciones de pipeline + 604 de interfaz PASS; build Windows sin errores; capturas GPU CAPTURE_COMPLETE de siete familias. Nueva build `EditorV2_GroundedCatalog_20261015`, pendiente de valoración visual del usuario. [Alcance y evidencia](../40_TESTING/EDITOR_V2_PANELS_R8_WINDOWS_20261013.md#catálogo-con-apoyo-físico--15102026).

## Fondos fotográficos y barra B — 15/10/2026

El entorno 3D de GroundedCatalog fue rechazado por aspecto arcade. Se recupera el restaurante fotográfico para 26 muebles y se añaden perfiles de fotografía por artículo. Barra B (salón amplio oscuro) elegida por el usuario; campana B en perspectiva provisional. Escala y cámara de la barra adaptadas a sus 4,34 × 2,79 m; montaje y fondos de la campana coherentes con cada vista. 696 comprobaciones PASS, build Windows sin errores y recorrido GPU CAPTURE_COMPLETE. Entrega `EditorV2_PhotographicCatalog_20261015`; pendiente de valoración visual y elección de campana. [Alcance vigente](../40_TESTING/EDITOR_V2_PANELS_R8_WINDOWS_20261013.md#fondos-fotográficos-escala-y-contexto--15102026).

## Redimensionado directo E — 16/10/2026

Implementada la propuesta E · Grafito y oro elegida por el creador: tres aros sobre el asset, medidas y coste en directo, anclaje, feedback de superficie y tamaño anterior. Preview por gesto con Placement/BBSIS; cobro e historial compensable mediante Finance; la edición numérica comparte esa coordinación. Aceptación nativa 105/105 y regresión de UI 604/604; build Windows independiente y capturas GPU. La tarifa por volumen añadido y su factor por definición son balance ajustable. Valoración visual del ejecutable pendiente; sin integración en MASTER. [Diseño](../30_UI_UX/EDITOR_V2_RESIZE_E.md) · [Evidencia](../40_TESTING/EDITOR_V2_RESIZE_E_20261016.md).


## Mesas proporcionadas y plazas adaptativas — 16/10/2026

Sustituido el escalado deformante por perfiles de construcción en las tres mesas: pies/secciones conservados, tablero compensado y altura independiente. Ancho/profundidad actualizan slots/capacidad; las sillas reales se recolocan y habilitan las plazas utilizables. Redimensionado bloqueado en los demás muebles. Historial atómico, presupuesto, validación BBSIS del conjunto y guardado de plazas nuevas. 594 comprobaciones Windows, 465 Play Mode y 604 de regresión PASS. Build independiente y capturas reales; valoración visual pendiente. [Diseño](../30_UI_UX/EDITOR_V2_TABLE_RESIZE.md) · [Evidencia](../40_TESTING/EDITOR_V2_TABLE_RESIZE_20261016.md).


## Altura fija y reducción asistida — 16/10/2026

Implementada D-042: solo ancho/profundidad; altura bloqueada en UI y APIs. Las reducciones con sillas sobrantes muestran aviso, restauran el grupo y conservan resaltadas las afectadas para reubicar/vender. Sin almacén, ventas automáticas ni cargos. 630 pruebas Windows, 504 Play Mode y 607 de regresión PASS; build independiente a pantalla completa. [Evidencia](../40_TESTING/EDITOR_V2_WIDTH_DEPTH_20261016.md).


## Selección K5 y local delimitado — 16/10/2026

Envolvente satinada estrecha sobre la malla real con elevación/microoscilación visual acotadas; sustituye los recuadros de sillas. Retirada la barra gris y el bloque de cocina, conservando recogida de servicio. Barra publicada con variante funcional de cuatro plazas, cuatro taburetes reales independientes y compatibilidad del original para guardados. Perímetro original de 20 × 20 m con cuatro paredes, cuatro ventanas y entrada mediante el materializador existente. Corregidas dos regresiones demostradas de activación y comparación legacy del cuerpo compuesto. 682 pruebas Windows, 48 Play Mode del conjunto, 504 de mesas y 607 de UI PASS; contrato SAVIC de taburetes PASS. Build Windows sin errores, capturas GPU y acceso estable actualizado. D-043/D-044; valoración visual pendiente y sin integración en MASTER. [Diseño](../30_UI_UX/EDITOR_V2_K5_PREMISES.md) · [Evidencia](../40_TESTING/EDITOR_V2_ROOM_K5_20261016.md).


## Inspector B · Ficha editorial — 16/10/2026

El creador aclara su elección mediante la imagen B, que sustituye la mención inicial a D. Panel nativo compartido para catálogo y selección: arco fotográfico, categoría y título centrados, medidas en dos columnas, muestras/variantes reales y presupuesto al pie. Adaptación a 28 artículos publicados; capacidades y disponibilidad proceden del asset, sin habilitar altura ni tamaño fuera de mesas. El catálogo cotiza la ampliación y la compra configurada cobra precio base más ampliación en la transacción Finance existente; Undo/Redo compensa el total exacto. Layout horizontal protegido frente a la normalización 21C tras fallo nativo reproducido. 987 comprobaciones Windows y 607 de regresión UI PASS; capturas reales, build sin errores y acceso estable actualizado. Valoración visual pendiente; sin integración en MASTER. [Diseño](../30_UI_UX/EDITOR_V2_INSPECTOR_B.md) · [Evidencia](../40_TESTING/EDITOR_V2_INSPECTOR_B_20261016.md).


## Ficha B operativa — D-046 — 16/10/2026

Por petición del creador se conectan los controles de acabados pendientes: variantes y materiales por superficie en catálogo y mundo, preview flotante, foto sincronizada, historial global, Duplicar y persistencia canónica compatible con partidas anteriores. 28 artículos, cuatro variantes tonales por artículo, original preservado. 1540 comprobaciones Windows y 607 de regresión UI PASS. No hay tarifa de acabado autorada; se conserva el presupuesto Finance de ampliación. [Diseño](../30_UI_UX/EDITOR_V2_INSPECTOR_FINISHES.md) · [Evidencia](../40_TESTING/EDITOR_V2_INSPECTOR_FUNCTIONAL_20261016.md). Validación estética pendiente del creador; sin integración en MASTER.


## Taller contextual D — 17/10/2026

Construir y Superficies adoptan D: panel nativo contextual, medidas y herramientas reales, veinte acabados en cinco destinos, vista previa, presupuesto, Aplicar/Descartar, historial y persistencia. 323 comprobaciones Windows, 168 de dominio, 1540 de regresión nativa, regresión UI del catálogo y 341 assertions de construcción PASS. 1920 × 1080 y 1280 × 720 verificados; build sin errores. D-047. Valoración estética pendiente del creador; no supone cierre global de Editor V2 ni integración en MASTER. [Diseño](../30_UI_UX/EDITOR_V2_WORKSHOP_D.md) · [Evidencia](../40_TESTING/EDITOR_V2_WORKSHOP_D_20261017.md).

## Taller D — nitidez y fluidez — 19/10/2026

El creador confirma que la mejora de fluidez ya permite jugar. Revisión visual nativa: controles con bordes analíticos y relieve, diez iconos arquitectónicos proporcionados y fotografías de 2K preparadas desde 4K sin el corte negro del suelo. Build Windows, publicación de 26 fotografías y 355 comprobaciones nativas PASS. Carga visible de 1.000 fotogramas a 1080p: medianas de 16,75–16,92 ms salvo zoom de cámara a 21,48 ms; conserva el comportamiento habitual de la candidata previa y presenta picos puntuales. Sin errores en el recorrido, con advertencias anteriores registradas. Escena, tarifas y biblioteca de acabados preservadas. Valoración estética pendiente; no se declara cierre global ni integración en MASTER. [Diseño](../30_UI_UX/EDITOR_V2_WORKSHOP_D.md) · [Evidencia y límites](../40_TESTING/EDITOR_V2_WORKSHOP_POLISH_20261019.md).

## Construir — A · Miniaturas 3D — 19/10/2026

El creador elige A y sustituye los iconos geométricos de las seis herramientas de Construir por el arte original aprobado. Atlas compartido sin retoque del RGB, proporción original, marcos/títulos incluidos y selección dorada vinculada al modo real. Comparación de 63.000 píxeles: error medio de 0,009386/255 y cero píxeles por encima de 3/255; 370 verificaciones nativas PASS. Build Windows final, recorrido de fluidez visible de 1.000 fotogramas PASS y capturas reales. Conserva escena, tarifas, SurfaceLibrary y autoridades existentes; acceso estable actualizado a A. No declara el cierre global de Editor V2 ni integración en MASTER. [Diseño](../30_UI_UX/EDITOR_V2_WORKSHOP_D.md) · [Evidencia](../40_TESTING/EDITOR_V2_WORKSHOP_A_20261019.md).

## Revisión visual — 19/10/2026 · seis efectos de construcción

El creador selecciona A, C, E, I, K y T para probarlos en Windows. Selector nativo de seis variantes, demos sin crear geometría ni gastar dinero y efectos conectados a los gestos canónicos de Pared/Habitación. Presentación aislada de documentos, colliders, BBSIS, navegación y Finance; limpieza comprobada al cancelar y al interrumpir con historial. Aceptación nueva 124 PASS y regresión del taller 370 PASS; dos recorridos generales de 1.000 fotogramas sin errores, con contraste posterior contra la build anterior. Revisión estética del creador pendiente; no constituye cierre global ni integración en MASTER. [Diseño y alcance](../30_UI_UX/EDITOR_V2_CONSTRUCTION_EFFECTS.md), [evidencia](../40_TESTING/EDITOR_V2_CONSTRUCTION_EFFECTS_20261019.md). El lanzador actual abre EditorV2_ConstructionEffects_20261019 con el selector de prueba.
## Motor cinematográfico de construcción — 19/10/2026

Revisión aislada A/C/E/I/K/T siguiendo las seis láminas y la especificación del creador. Contratos por efecto, configuración editable, perfiles Optimizada/Ultra, buffers reutilizados, shaders URP con sombras y geometría temporal; resultado definitivo procedente del sistema canónico. La revisión 5 corrige el tono de entrega y optimiza el frente orgánico; la 6 depura E con guía neutra y superficie provisional en planta. Doce demostraciones nativas, 24 vídeos normales/lentos, montaje y doce inspecciones 4K. 124 comprobaciones funcionales repetidas en la build 6 PASS, regresión del taller 370 PASS en la 5 sin cambios posteriores del taller y 176 comprobaciones por ejecución de captura retenida. Procedencia de cada ensamblado registrada; las cinco implementaciones sin cambios conservan evidencia de la 5 verificada por hashes.

**Pendiente de revisión visual del creador.** Los 60 FPS no se consiguen en la escena medida con Iris Xe; 1440p nativo queda pendiente porque el equipo siguió renderizando a 1080p en los intentos realizados. Se verifican aparte las capturas de inspección 3840 × 2160. Sin integración en `integration/master-current-20260918`. [Diseño](../30_UI_UX/EDITOR_V2_CONSTRUCTION_EFFECTS.md) · [Matriz de doce casos, medios, métricas y límites](../40_TESTING/EDITOR_V2_CONSTRUCTION_CINEMATICS_20261019.md).

## Editor V2 — K2 Encaje laminar (20/10/2026)

- Selección directa del creador: K2. Implementación en la rama aislada de efectos; revisión visual nativa pendiente.
- Láminas curvas, avance métrico continuo en esquinas, fusión y sello; control de cámara lenta y previsualización Windows separada.
- Autoridades de construcción, Finance, historial y persistencia se mantienen en sus sistemas existentes. Sin integración en MASTER.
- Diseño: `docs/30_UI_UX/EDITOR_V2_CONSTRUCTION_EFFECTS.md`. Evidencia final: `docs/40_TESTING/EDITOR_V2_K2_LAMINAR_20261020.md`.

## Editor V2 — K2 breve, revisión 10 (20/10/2026)

- Autorizado: ritmo por habitación 650–900 ms, referencia 750 ms, respuesta 50 ms y sello 120 ms.
- Depuración de láminas, contraste, continuidad e independencia de dimensiones de la siguiente previsualización.
- Build separada y comparativa nativa con la revisión 9. K2 breve, revisión 10, aprobada visualmente por el creador el 20/10/2026 («ok, pues asi lo dejamos»); sin merge a MASTER.
- Evidencia: `docs/40_TESTING/EDITOR_V2_K2_BREVE_20261020.md`.

## Modo Juego — Personal y revisión de Carta — 10/11/2026

Personal se integra en la base aprobada del Editor V2 con Plantilla, Candidatos y Horarios bajo V21 y E5.5 y la tipografía Roboto Condensed aprobada. Reutiliza los servicios de contratación, formación y guardado. Horarios incluye previsión y autocompletado por puesto para sala y cocina. La nueva maqueta de Carta se revisa por separado en HTML/CSS/JS, con definiciones, recetas y fotos vinculadas por ID del catálogo de la rama de imágenes.

## Modo Juego — integración autorizada de Carta — 11/11/2026

El creador aprueba la distribución revisada de Cartas y reglas y autoriza su integración en Unity. La presentación nativa reúne esa vista y Platos bajo V21 y E5.5. La sesión canónica de edición admite cartas secundarias y guarda sus cambios sin activar la carta seleccionada. La previsión consulta el contexto del juego y la protección de servicio se aplica en las autoridades de Carta. El destino es Integration/ApprovedEditorV2/UnityProject y la build de revisión BistroBuilder_Carta_20261111.

Validación final de Carta en la build del 11/11/2026. Compilación con 0 errores y 12 avisos, recorrido real desde Ivory con 133 comprobaciones y contratos de portfolio/reglas 19/19. Edición de carta secundaria, previsión, selectores nativos, guardado/carga, borradores y bloqueo de servicio verificados a 1280×720 y 1920×1080. Evidencia en output/UIVisualMigration/2026-11-11/Carta del repositorio principal.

## Integración visual de Opciones — 12/11/2026

Las nueve categorías de Opciones están integradas en la copia aprobada `Integration/ApprovedEditorV2/UnityProject`, conservando V21/E5.5, las autoridades canónicas y las pantallas aprobadas anteriores. Build Windows e inicio Ivory verificados. La nueva presentación de Actividad permanece en HTML para aprobación; no se ha integrado en Unity. Esto no sustituye MASTER ni cierra el bloque visual global 21A. [Evidencia](../40_TESTING/UI_OPCIONES_APPROVED_20261112.md).

## Integración visual de Actividad — 12/11/2026

Actividad está aprobada e integrada en la copia completa, con arranque Ivory y regresiones reales verificadas. Se conservan el feed, las autoridades de contexto y Universal SaveGame. Modo Juego tiene 7/10 bloques visuales de esta tanda integrados; faltan Inventario, Proveedores y Reservas. Modo Edición conserva su base aprobada. Esto no cierra el bloque global 21A. [Validación](../40_TESTING/UI_ACTIVIDAD_APPROVED_20261112.md) · [Estado visual](../30_UI_UX/UI_VISUAL_MIGRATION_STATUS_20261112.md).


## Modo Juego — diez bloques visuales integrados — 13/11/2026

Inventario, Proveedores y Reservas completan los 10/10 bloques de esta tanda en el proyecto aprobado. Arranque Ivory real, diez mesas planificables antes de cargar, 527 comprobaciones del ejecutable, 60 aperturas de menús, 865 contratos y 135 comprobaciones de capacidad. Se corrigen las revisiones de compra, filtros/enlaces, la pertenencia inicial de las mesas y la carga de inventario al volver a un día anterior. Se conserva la escena aprobada y las autoridades canónicas. No se cierra el conjunto global 21A. [Guion y fallos](../40_TESTING/UI_GESTION_03_05_APPROVED_20261113.md).

## Legibilidad y nueva referencia de Edición — 16/11/2026

La revisión de legibilidad queda comprobada en la build del 13/11 `BistroBuilder_UI_Legible_20261113`: 700 comprobaciones del ejecutable, 170 capturas, 865 contratos y auditoría de títulos/máscaras sin hallazgos. [Evidencia](../40_TESTING/UI_READABILITY_APPROVED_20261113.md).

El creador pide reproducir la segunda imagen adjunta del 16/11 para todo el menú de Edición y el 17/11 confirma su alcance exclusivo, incluidos los relieves de iconos y controles. La build `BistroBuilder_EditorReferencia_20261116` supera 174 comprobaciones con 33 capturas y auditoría sin hallazgos, por el inicio normal. Conserva las autoridades y la escena aprobada. Pendiente de revisión visual del creador. [Referencia](../30_UI_UX/EDITOR_REFERENCE_20261116.md) · [Guion y evidencia](../40_TESTING/EDITOR_REFERENCE_ACCEPTANCE_20261116.md).

## Correcciones de Modo Edición — 17/11/2026

Las incidencias visuales aportadas por el creador quedan cubiertas en `BistroBuilder_EditorCorrecciones_20261117`: viewport limpio en cuatro proporciones, creación real de los 28 artículos, sustitución repetida de los ocho acabados de suelo/pared, textos acotados, hover efectivo, miniaturas y sombras mejoradas. La cuadrícula analítica solo aparece con las seis herramientas de construcción. Arranque normal y recorrido: 423 comprobaciones, 90 capturas, 0 errores; auditoría sin hallazgos. La build usa una copia aislada de la escena aprobada para preservar cambios externos de la escena de trabajo. Pendiente de revisión artística del creador; no cierra 21A. [Guion, fallos y evidencia](../40_TESTING/EDITOR_CORRECTIONS_20261117.md).

## Revisión del acabado de Edición — 17/11/2026

El creador rechaza el acabado y pide una revisión amplia con los recortes de la referencia. La entrega vigente `BistroBuilder_EditorAcabado_20261117` rehace relieve, sombras, estados, inspector, tarjetas, tipografía y selección, conservando las funciones y la cuadrícula contextual. Arranque normal, 428 comprobaciones, 93 capturas, 0 errores; auditoría sin hallazgos. Pendiente de aceptación artística del creador. [Comparación y evidencia](../40_TESTING/EDITOR_FINISH_20261117.md).

R4 incorpora el peso Semibold de las tres etiquetas de Opciones y el relieve de herramientas de la última referencia. Build vigente: BistroBuilder_EditorAcabadoR4_20261117, con 428 comprobaciones, 93 capturas y 0 errores de ejecución. Pendiente de aceptación artística.

R5 incorpora la banda central difuminada y la luz reflejada inferior de la referencia en la cara del botón activo. Build vigente BistroBuilder_EditorAcabadoR5_20261117: 428 comprobaciones, 93 capturas y 0 errores de ejecución. Medición y comparación real en EDITOR_FINISH_20261117.md; aceptación artística pendiente.

R6 establece el sombreado de bronce compartido, ligeramente más oscuro y suave, en herramientas y Añadir. Build BistroBuilder_EditorAcabadoR6_20261117: 428 comprobaciones, 93 capturas, 0 errores de ejecución y auditoría sin hallazgos. Referencia y validación en EDITOR_FINISH_20261117.md.

R7 amplía Estilo con cuatro tarjetas de variantes por página, imágenes aisladas de las configuraciones reales y filas completas para materiales. Añade una junta de papel elevado bajo los paneles.

R8 encuadra el mueble entero, ilumina las muestras y agrupa Deshacer y Rehacer en una bandeja.

R9 incorpora la fotografía del restaurante y una sombra de apoyo para los muebles del inspector. Build `BistroBuilder_EditorRestauranteR9_20261118` con arranque normal, 448 comprobaciones, 99 capturas y 0 errores de ejecución. Pendiente de aceptación artística. [Comparación y evidencia](../40_TESTING/EDITOR_STYLE_GALLERY_20261117.md).

## Variedad de Candidatos — 18/11/2026

La build `BistroBuilder_PersonalRetratosR10_20261118` amplía a 40 ilustraciones, 80 nombres y 80 apellidos. Los cinco candidatos activos reciben retratos distintos y la ficha conserva el de la fila. Las listas se cargan desde los recursos de Unity. Validación acotada al arranque normal y a Candidatos, con 11 comprobaciones, 9 capturas y 0 errores de ejecución. [Estado de Modo Juego](../30_UI_UX/UI_VISUAL_MIGRATION_STATUS_20261112.md).

## Ajustes de la auditoría visual — 18/11/2026

R11 mejora la lectura de las últimas categorías de Opciones, encuadra la fotografía completa en la ficha de Platos y añade la salida explícita y el plegado independiente en Edición. Las pruebas recorren el arranque normal y esas rutas. 32 comprobaciones, 12 capturas y 0 errores de ejecución.

La build vigente `BistroBuilder_CartaFotoR12_20261118` ajusta el marco de Platos a cada fotografía. Validación acotada al arranque normal y Platos, con 11 comprobaciones y 0 errores de ejecución. [Estado de interfaz](../30_UI_UX/UI_VISUAL_MIGRATION_STATUS_20261112.md).

## Construir · unión estructural con el perímetro — 16/12/2026

El creador aprueba la transición curva del tabique a la fachada. El
redondeo pertenece a la geometría del muro, se reproduce en borrador y tras
Aplicar y se reconstruye al cargar. El lanzador local del Editor V2 abre
la build `0.28.44-editor-v2-uniones.20261216`. La revisión pasó la prueba
de geometría, 325 comprobaciones del Taller y 26 comprobaciones nativas
desde Ivory. [Contrato D-050](../20_GAME_SYSTEMS/CONSTRUCTION_AUTHORING.md#encuentro-estructural-con-el-perímetro--d-050)
· [Evidencia](../../../../../docs/40_TESTING/EDITOR_V2_UNIONES_ESTRUCTURALES_20261216.md).
