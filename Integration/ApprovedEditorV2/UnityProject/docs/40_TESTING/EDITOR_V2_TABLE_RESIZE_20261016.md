# Editor V2 — mesas proporcionadas y comensales — 16/10/2026

## Entrega

Build Windows `Builds/Windows/EditorV2_TableResize_20261016`, nativa a pantalla completa. Entrada estable: `ABRIR_EDITOR_V2_ACTUAL.cmd` en la raíz del proyecto compartido. Sustituye el escalado global de la entrega E por construcción paramétrica en las tres mesas publicadas y restringe el cambio de tamaño a esas mesas.

Diseño vigente: [EDITOR_V2_TABLE_RESIZE.md](../30_UI_UX/EDITOR_V2_TABLE_RESIZE.md). Se conservan E · Grafito y oro, medidas/coste en directo y autoridades existentes. Las sillas se recolocan; las nuevas plazas necesitan sillas reales. No se generan sillas automáticamente.

## Resultados comprobados

- **594 comprobaciones nativas PASS**, con entrada sintética Input System por los manejadores de producción, capturas GPU 1920 × 1080 y Console sin Error/Exception/Assert inesperados.
- **465 comprobaciones Play Mode PASS** de las tres mesas, incluyendo límites, ausencia de inversión, geometría real dentro de 3 mm de las cotas publicadas, pies rígidos, grosor del tablero, capacidad, sillas, historial, economía y carga.
- **604 comprobaciones de regresión de interfaz PASS**, adaptadas a la política nueva: dimensiones de consulta en otros muebles, cadena solo ancho/profundidad, límites de construcción y edición/rotación/guardado de una mesa válida.
- BuildSucceeded, 0 errores. El informe conserva las advertencias del compilador, incluidas las previas; estas no se presentan como Console de juego limpia.

Los autotests instancian las mesas y las sillas mediante creación/colocación canónicas. Primero se prueba el restaurante original y el arrastre real; después se retiran los muebles de la sesión de QA mediante el ciclo de carga existente para dejar espacio a los tres conjuntos completos en el comedor original. No se amplían los límites del área ni se debilita BBSIS. Esta preparación solo ocurre con el indicador de QA, no al abrir el ejecutable interactivo.

Cada mesa conserva sus plazas originales (2/2/4), admite más plazas por ancho/profundidad y no las modifica por altura. La prueba añade sillas reales y comprueba `CanSeatGroup` para los grupos ampliados. La reducción con demasiadas sillas se rechaza sin borrarlas ni cobrar. Undo/Redo restaura mesa, sillas, capacidad y céntimos exactos. Un JSON real de disco conserva escalas, identidades, todos los enlaces nuevos y geometría compensada al cargar.

La validación previa del guardado calcula ahora las plazas según la escala persistida de cada mesa. Usar la capacidad del prefab original rechazaba enlaces legítimos de las plazas añadidas; ese caso se conserva en los intentos de diagnóstico y queda cubierto por la ronda final.

La regresión mantiene el recorrido XYZ de los campos del catálogo. La mesa colocada se prueba con giro horizontal válido, sujeto a BBSIS: inclinar una mesa no permite ignorar sus condiciones físicas ni de acceso.

## Evidencia

- [Aceptación nativa](evidence/TABLE_RESIZE_20261016/native.txt), [Play Mode](evidence/TABLE_RESIZE_20261016/playmode.txt), [regresión](evidence/TABLE_RESIZE_20261016/gallery-regression.txt), [build](evidence/TABLE_RESIZE_20261016/BUILD_REPORT.txt).
- [Mesa original](evidence/TABLE_RESIZE_20261016/table_1_original.png), [ampliación con presupuesto](evidence/TABLE_RESIZE_20261016/table_1_enlarging.png), [resultado con seis sillas](evidence/TABLE_RESIZE_20261016/table_1_full_capacity.png).
- [Pedestal central](evidence/TABLE_RESIZE_20261016/table_0_full_capacity.png), [apoyos contemporáneos](evidence/TABLE_RESIZE_20261016/table_2_full_capacity.png).
- [Estructura guardada](evidence/TABLE_RESIZE_20261016/table-structure.json) y [huellas del binario/fuentes](evidence/TABLE_RESIZE_20261016/verified-build.json).

Las imágenes son capturas del ejecutable, no propuestas generadas. La prueba humana y la valoración visual del creador siguen pendientes. No hay merge en MASTER ni publicación remota.