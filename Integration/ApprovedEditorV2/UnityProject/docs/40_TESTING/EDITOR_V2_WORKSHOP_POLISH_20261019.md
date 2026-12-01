# Editor V2 — Nitidez del taller — 19/10/2026

## Alcance y resultado

Revisión nativa de Construir y Superficies solicitada después de que el creador confirmara la mejora de fluidez. Se corrigen controles dorados, símbolos y fotografías arquitectónicas. Windows Unity 6000.3.19f1, sin navegador en ejecución. La valoración estética final corresponde al creador; esta revisión no declara que todo Editor V2 esté cerrado ni libre de errores.

- Diez miniaturas vectoriales redibujadas, contenedores cuadrados y títulos centrados en fila independiente.
- Controles analíticos con antialias, degradado y relieve; cuatro vértices por superficie, material compartido y ningún render de cámara continuo añadido.
- Suelo continuo: se elimina el corte contra el fondo negro de las viñetas.
- 26 fotografías estándar preparadas a 4096 × 2048, publicadas a 2048 × 1024 con mipmaps, filtrado trilineal y BC7 de alta calidad. Las medidas personalizadas siguen renderizándose bajo demanda y usando caché.

## Validación ejecutada

Build `Builds/Windows/EditorV2_WorkshopPolish_20261019/BistroBuilder_EditorV2.exe`: Succeeded, cero errores y doce advertencias de compilación en código anterior ajeno a esta revisión. Guardia de SceneLock PASS. Shader UI soportado y sin error; publicación de las 26 fotografías PASS (tamaño, importador, BC7, mipmaps y fondo sin negro).

Recorrido visible del ejecutable: **355 comprobaciones PASS**. Incluye material gráfico activo, proporción de los seis iconos de Construir, separación de icono/título, raycast real sobre controles, acciones de construcción, colocación mediante ratón, parámetros, veinte acabados, selección de destino, presupuesto, Aplicar/Descartar, cargo exacto a Finance, Undo/Redo y Save/Load con validación de IDs. El panel y su pie se verifican dentro del área visible a 1920 × 1080 y 1280 × 720. Las capturas reales de Construir y las cinco familias de Superficies se han inspeccionado visualmente. Sin Error, Exception ni Assert inesperados durante el recorrido; persiste la advertencia anterior de un script ausente en GameSystems.

No se han repetido todos los gates globales de gameplay: no se modifican sus autoridades. El intento combinado del 17/10 alcanzó Workshop 168 y Construction 341 PASS y encontró un fallo en AdvancedFOH14ClosureGate; no se presenta ese intento como una regresión global superada.

## Fluidez visible

Misma carga optativa de 1.000 fotogramas, build visible a 1920 × 1080, i7-1355U / Iris Xe, límite de 60 FPS, 15 MeshFilters con LOD nativo y umbral 1. El recorrido mueve la cámara real, cambia los veinte acabados, selecciona muebles y abre/cierra su foto. Resultado PASS, errores registrados: cero.

| Carga | Fotogramas | Mediana ms | P95 ms | Máximo ms |
|---|---:|---:|---:|---:|
| Superficies en reposo | 180 | 16,76 | 27,09 | 50,36 |
| Zoom de cámara | 240 | 21,48 | 35,87 | 50,44 |
| Cambios de acabado en frío | 160 | 16,79 | 30,96 | 63,61 |
| Selección de mobiliario | 240 | 16,92 | 30,91 | 69,57 |
| Zoom de fotografía | 180 | 16,75 | 25,43 | 38,27 |

La mediana del zoom anterior era 21,45 ms y la de selección 16,85 ms: el comportamiento habitual se mantiene próximo. Los percentiles fluctúan entre ejecuciones; no demuestra una mejora universal ni 60 FPS constantes. La reducción de fotos a tamaño de publicación se hace antes de ejecutar el juego.

## Evidencia y reproducción

`docs/40_TESTING/evidence/workshop-polish-20261019/` conserva informes, captura de Construir, captura de Suelos y hashes. El resto de capturas está en la carpeta `WorkshopDQA` de la build; el informe detallado de rendimiento está en `FluidityQA/report.json`.

Abrir `ABRIR_EDITOR_V2_ACTUAL.cmd` en la raíz del worktree o `ABRIR_PANTALLA_COMPLETA.cmd` dentro de esta build. El acceso estable apunta a esta revisión. Se solicita resolución nativa y pantalla completa sin bordes. La prueba manual recomendada es alternar herramientas y acabados, revisar los contornos dorados y hacer zoom sobre la escena.

Se mantienen idénticos los hashes de la escena canónica, la tabla de tarifas y SurfaceLibrary. El manifiesto registra también las fuentes y las fotografías correspondientes a esta build. El índice Git real no se utiliza para preparar la actualización documental.
